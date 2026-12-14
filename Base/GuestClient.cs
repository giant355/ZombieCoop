using Google.Protobuf;
using HostAuthorityDemo.Protocol;
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.Windows;

public class GuestClient : Client
{
    private int localPlayerId = -1;


    /// <summary>
    /// 临时使用cube，之后会换成FPS controller rig
    /// </summary>
    /// TODO
    private readonly PlayerReplicaRegistry playerReplicas = new PlayerReplicaRegistry();
    private IReadOnlyDictionary<int, GameObject> players => playerReplicas.Players;
    
    [SerializeField] private SceneSwitcher sceneSwitcher;
    /// <summary>收到startGame时，此值为true</summary>
    private bool startSceneRequested;
    private bool returningToMenu;


    private Socket tcpSocket;
    private Socket udpSocket;
    private ConcurrentQueue<byte[]> sendQueue = new ConcurrentQueue<byte[]>();
    private ConcurrentQueue<IMessage> receiveQueue = new ConcurrentQueue<IMessage>();



    /// <summary> 用于在发送操作之间进行线程同步的自动重置信号，减少发送线程空转导致的性能消耗 </summary>
    private AutoResetEvent sendSignal = new AutoResetEvent(false);
    private Thread tcpSendThread;
    private Thread tcpReceiveThread;
    private Thread udpReceiveThread;


    private volatile bool connected;
    private volatile bool stopping;

    /// <summary>已连接，未断联，已被分配id</summary>
    public bool HasJoinedRoom => connected && !stopping && localPlayerId > 0;
    public bool ConnectionStopped => stopping;
    public int AssignedPlayerId => localPlayerId;


    [SerializeField] private string serverIp = "127.0.0.1";
    [SerializeField] private int serverPort = 5050;


    private readonly RemotePlayerInterpolation remoteInterpolation = new RemotePlayerInterpolation();


    private LocalPlayerInput localInput;
    private CharacterManager localCharacterManager;
    private LocalNetMessageBuilder localNetMessageBuilder = new LocalNetMessageBuilder();


    //消息类型&解析器注册表
    private readonly Dictionary<MessageType, MessageParser> messageTypeRegistry = new Dictionary<MessageType, MessageParser>();
    //消息处理器注册表
    private readonly Dictionary<Type, Action<IMessage>> handlersRegistry = new Dictionary<Type, Action<IMessage>>();


    private readonly LocalPlayerPrediction localPrediction = new LocalPlayerPrediction();

    private bool sendingUdpInput;


    private const double NormalHeartbeatTimeout = 5.0;
    private const double LoadingHeartbeatTimeout = 40.0;//加载场景时，心跳设定为40秒才超时
    private double heartbeatTimeoutSeconds = NormalHeartbeatTimeout;
    private double heartbeatDeadline;


    //-----------------------------------------------------------------------开始相关
    public void ConnectToHost(string ip, int port)
    {
        if (tcpSocket != null) return;
        serverIp = ip;
        serverPort = port;

        //为类型解析器注册表添加数据
        messageTypeRegistry[MessageType.worldSnapshot] = WorldSnapshot.Parser;
        messageTypeRegistry[MessageType.playerAssigned] = PlayerAssigned.Parser;
        messageTypeRegistry[MessageType.startGame] = StartGame.Parser;
        messageTypeRegistry[MessageType.beginMatch] = BeginMatch.Parser;
        messageTypeRegistry[MessageType.heartbeat] = Heartbeat.Parser;

        //为消息处理器注册表添加数据
        handlersRegistry[typeof(WorldSnapshot)] = (message) => { Handle_WorldSnapshot((WorldSnapshot)message); }; 
        handlersRegistry[typeof(PlayerAssigned)] = (message) => { Handle_PlayerAssigned((PlayerAssigned)message); };
        handlersRegistry[typeof(StartGame)] = _ => Handle_StartGame();
        handlersRegistry[typeof(BeginMatch)] = _ => Handle_BeginMatch();
        handlersRegistry[typeof(Heartbeat)] = _ => Handle_Heartbeat();

        try
        {
            udpSocket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            udpSocket.Bind(new IPEndPoint(IPAddress.Any, 0));

            tcpSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            tcpSocket.BeginConnect(IPAddress.Parse(serverIp), serverPort, OnConnected, null);
        }
        catch (Exception error)
        {
            Debug.LogError("发起连接失败：" + error.Message);
            StopSending();
        }
    }

    private void OnConnected(IAsyncResult result)
    {
        try
        {
            tcpSocket.EndConnect(result);
            if (stopping) return;
            tcpSendThread = new Thread(TcpSendLoop) { IsBackground = true };
            tcpSendThread.Start();

            tcpReceiveThread = new Thread(TcpReceiveLoop) { IsBackground = true };
            tcpReceiveThread.Start();

            udpReceiveThread = new Thread(UdpReceiveLoop) { IsBackground= true };
            udpReceiveThread.Start();

            connected = true;
            Debug.Log("已连接房主");
            // 下一步：开始接收房主消息。
        }
        catch (ObjectDisposedException) { } // 退出游戏时可能已经关闭。
        catch (SocketException error)
        {
            Debug.LogError("连接失败：" + error.SocketErrorCode);
            StopSending();
        }
    }
    //-----------------------------------------------------------------------发送循环和接收循环
    private void TcpSendLoop()
    {
        try
        {
            while (!stopping)
            {
                if (!sendQueue.TryDequeue(out byte[] packet))
                {
                    sendSignal.WaitOne(); // 没消息，阻塞当前发送线程。
                    continue;
                }

                int offset = 0;
                while (!stopping && offset < packet.Length)
                {
                    int sent = tcpSocket.Send(packet, offset, packet.Length - offset, SocketFlags.None);
                    if (sent == 0) throw new System.IO.IOException("无法继续发送。");
                    offset += sent;
                }
            }
        }
        catch (Exception error)
        {
            if (!stopping) print("发送失败：" + error.Message);
            StopSending();
        }
    }

    /// <summary>
    /// 从socket里面取出字节解析为IMessage，放入receiveQueue
    /// </summary>
    private void TcpReceiveLoop()
    {
        try
        {
            while (!stopping)
            {
                // 长度包含两字节类型编号和正文，不包含长度字段自身
                byte[] header = new byte[4];
                MessageCodec.ReceiveExactly(tcpSocket, header);
                int length = IPAddress.NetworkToHostOrder(BitConverter.ToInt32(header, 0));
                if (length < 2 || length > MessageCodec.MaxMessageLength) throw new System.IO.IOException("消息长度不合法");

                byte[] body = new byte[length];
                MessageCodec.ReceiveExactly(tcpSocket, body);
                if (stopping) break;

                MessageType messageType = (MessageType)((body[0] << 8) | body[1]);

                if (messageType == MessageType.heartbeat)
                    Debug.Log("receive hb");
                // 按类型编号寻找解析器；未注册的类型跳过
                if (messageTypeRegistry.TryGetValue(messageType, out MessageParser parser))
                {
                    // 使用找到的解析器，跳过两字节类型编号，解析剩余正文
                    IMessage message = parser.ParseFrom(body, 2, body.Length - 2);
                    // 交给主线程处理
                    receiveQueue.Enqueue(message);
                }
            }
        }
        catch (Exception error)
        {
            if (!stopping) Debug.LogWarning("接收失败：" + error.Message);
        }
        finally
        {
            StopSending(); // 关闭 Socket、清理连接标志并唤醒发送线程。
        }
    }

    //只接收世界快照
    private void UdpReceiveLoop()
    {
        byte[] buffer = new byte[65535];
        try
        {
            while (!stopping)
            {
                EndPoint sender = new IPEndPoint(IPAddress.Any, 0);
                int count = udpSocket.ReceiveFrom(buffer, ref sender);
                if (count < 2 || !tcpSocket.RemoteEndPoint.Equals(sender)) continue;

                MessageType type = (MessageType)((buffer[0] << 8) | buffer[1]);
                if (type != MessageType.worldSnapshot) continue;

                try { receiveQueue.Enqueue(WorldSnapshot.Parser.ParseFrom(buffer, 2, count - 2)); }
                catch (InvalidProtocolBufferException) { } // 丢掉坏包，继续接收。
            }
        }
        catch (SocketException ex) { if (!stopping) Debug.LogWarning($"UDP 接收失败：{ex.SocketErrorCode}"); }
        catch (ObjectDisposedException) when (stopping) { }
    }

    //-----------------------------------------------------------------------其他生命周期函数

    protected override void Update()
    {
        if (returningToMenu) return;

        if (startSceneRequested && ConnectionStopped)
        {
            returningToMenu = true;
            Debug.LogWarning("房主连接已断开，准备返回主界面。");

            StartCoroutine(ReturnToMainMenu());

            return;
        }

        base.Update();

        while(receiveQueue.TryDequeue(out IMessage message))
        {
            HandleMessage(message);
        }

        if (HasJoinedRoom && Time.realtimeSinceStartupAsDouble >= heartbeatDeadline)
        {
            Debug.LogWarning($"房主心跳超时（{heartbeatTimeoutSeconds:0} 秒），断开连接。");
            StopSending();
            return;
        }

        remoteInterpolation.AdvanceAndApply(Time.unscaledDeltaTime, players, localPlayerId);

        sendSignal.Set();
    }

    private void OnDestroy() 
    {
        StopSending();
    }
    //-----------------------------------------------------------------------消息处理及其辅助函数
    private void HandleMessage(IMessage message)
    {
        Type type = message.GetType();

        if (handlersRegistry.TryGetValue(type, out Action<IMessage> handler))
        {
            handler(message);
        }
    }
    /// <summary>
    /// 每次收到世界快照要做的事
    /// </summary>
    private void Handle_WorldSnapshot(WorldSnapshot snapshot)
    {
        if (snapshot == null || SceneManager.GetActiveScene().name != "GameScene") 
            return;

        playerReplicas.SyncPlayerRoster(snapshot, BindLocalPlayer);//同步玩家名单

        remoteInterpolation.PushSnapshot(snapshot);

        //对本地玩家开始回滚重演
        if (snapshot.PlayerSnapshots.TryGetValue(localPlayerId, out var localState))
            ReconcileLocalPlayer(localState);
    }

    private void Handle_PlayerAssigned(PlayerAssigned playerAssigned)
    {
        localPlayerId = playerAssigned.PlayerId;

        RefreshHeartbeatDeadline();//准备开始接收心跳
        Debug.Log($"房主分配的玩家 ID：{localPlayerId}");

        if (localPlayerId <= 0) return;

        byte[] packet = MessageCodec.EncodeUdpMessage(MessageType.udpHello, new UdpHello { PlayerId = localPlayerId });
        var host = new IPEndPoint(IPAddress.Parse(serverIp), serverPort);
        try { udpSocket.SendTo(packet, SocketFlags.None, host); }
        catch (SocketException ex) { if (!stopping) Debug.LogWarning($"UdpHello 发送失败：{ex.SocketErrorCode}"); }
        catch (ObjectDisposedException) when (stopping) { }
    }
    
    private void Handle_StartGame()
    {
        if (startSceneRequested) return;
        if (sceneSwitcher == null)
        {
            Debug.LogError("GuestClient 未绑定 SceneSwitcher。", this);
            return;
        }
    
        startSceneRequested = true;

        heartbeatTimeoutSeconds = LoadingHeartbeatTimeout;
        RefreshHeartbeatDeadline();

        DontDestroyOnLoad(gameObject);
        sceneSwitcher.StartGame(SendSceneReady);
    }

    private void Handle_BeginMatch()
    {
        if (!startSceneRequested || sceneSwitcher == null) return;
        if (!sceneSwitcher.TryEnterGame()) { Debug.LogWarning("收到开局通知，但本地游戏场景还没准备好。"); return; }
    
        heartbeatTimeoutSeconds = NormalHeartbeatTimeout;
        RefreshHeartbeatDeadline();
    
    }

    private void Handle_Heartbeat()
    {
        RefreshHeartbeatDeadline();
        Debug.Log("Heartbeat");
    }
    //-----------------------------------------------------------------------杂项函数

    /// <summary>
    /// 更新心跳超时时间线
    /// </summary>
    private void RefreshHeartbeatDeadline()
    {
        heartbeatDeadline = Time.realtimeSinceStartupAsDouble + heartbeatTimeoutSeconds;//截止时间 = 游戏已运行的真实秒数 + 允许等待的秒数
    }

    private IEnumerator ReturnToMainMenu()
    {
        //获取sceneSwitcher的operation
        AsyncOperation loadingOperation = sceneSwitcher != null ? sceneSwitcher.GameLoadOperation : null;
        if (loadingOperation != null && !loadingOperation.isDone) 
            yield return loadingOperation;

        yield return SceneManager.LoadSceneAsync("MainMenu_CoopUI", LoadSceneMode.Single);
        Destroy(gameObject);
    }

    private void SendSceneReady()
    {
        if (!HasJoinedRoom) return;

        sendQueue.Enqueue(MessageCodec.EncodeTcpMessage(MessageType.sceneReady, new SceneReady { PlayerId = localPlayerId }));
    }

    private void BindLocalPlayer(int id, GameObject player)
    {
        if (id != localPlayerId) return;

        localCharacterManager = player.GetComponent<CharacterManager>();
        if (localCharacterManager == null) return;

        if (localInput == null) localInput = player.AddComponent<LocalPlayerInput>();

        localInput.Initialize(localCharacterManager.InputCollector);
        localNetMessageBuilder.Initialize(localCharacterManager);

        if (player.TryGetComponent<AudioListener>(out var listener))
        {
            listener.enabled = true;
            AudioManager.Instance.SetListener(listener.transform);
        }

        Camera cam = player.GetComponentInChildren<Camera>(true);
        if (cam != null) cam.enabled = true;
    }

    protected override void Send_PlayerMovementInput()
    {
        if (!connected || stopping || localPlayerId <= 0 || sendingUdpInput) return;

        byte[] packet = MessageCodec.EncodeUdpMessage(MessageType.move_Input, playerMovementInput);
        var host = new IPEndPoint(IPAddress.Parse(serverIp), serverPort);
        _ = SendUdpInputAsync(packet, host);
    }

    /// <summary>
    /// 重演并删除权威确认过的快照历史
    /// </summary>
    private void ReconcileLocalPlayer(PlayerSnapshot snapshot)
    {
        if (snapshot.Position == null || !players.TryGetValue(localPlayerId, out var player) || player == null) return;
        var authoritative = new Vector3(snapshot.Position.X, snapshot.Position.Y, snapshot.Position.Z);
        if (localPrediction.TryReconcile(player.transform.position, authoritative, snapshot.TimeStamp, out var corrected))
            player.transform.position = corrected;
    }

    private async Task SendUdpInputAsync(byte[] packet, IPEndPoint host)
    {
        sendingUdpInput = true;
        try 
        {
            await udpSocket.SendToAsync(new ArraySegment<byte>(packet), SocketFlags.None, host); 
        }
        catch (SocketException ex) 
        {
            if (!stopping) Debug.LogWarning($"UDP 输入发送失败：{ex.SocketErrorCode}"); 
        }
        catch (ObjectDisposedException) when (stopping) { }
        finally { sendingUdpInput = false; }
    }

    protected override void SendSomeRequests()
    {

    }

    private void StopSending()
    {
        stopping = true;
        connected = false;
        sendSignal.Set(); // 唤醒可能正在等待的线程，让它检查退出标志。
        tcpSocket?.Close();  // 解除可能正在阻塞的 Send。
        udpSocket?.Close();
    }

    /// <summary>
    /// 在插值时钟和本地玩家就绪后，采集移动与视角输入，发送带时间戳的移动消息，并立即更新本地预测位置。
    /// 本次预测步骤会存入历史，供收到权威快照后校正和重播。
    /// </summary>
    protected override void ProcessLocalMovementInput()
    {
        if (!players.TryGetValue(localPlayerId, out var localPlayer) || localPlayer == null)
            return;

        if (localInput == null || localCharacterManager == null) return;
        localInput.CaptureInput();//采集输入后，inputSnapshot发生变化
        InputSnapshot inputSnapshot = localCharacterManager.InputCollector.Collect();//取得这次的inputSnapshot，此操作会顺带将inputSnapshot换成新的
        Debug.Log($"游客输入：{inputSnapshot.Move.moveInput}");
        localNetMessageBuilder.CaptureBlackboardRequest(sendQueue,inputSnapshot,localPlayerId);
        localCharacterManager.Simulate(inputSnapshot,Time.deltaTime);
        playerMovementInput = localNetMessageBuilder.GetPlayerMovementInput();

        double tickStamp = Time.unscaledTimeAsDouble;
        playerMovementInput.TimeStamp = tickStamp;

        Send_PlayerMovementInput();

        var bb = localCharacterManager.BB;
        var step = new PredictionStep(bb.Movement.controllerWorldVelocity, bb.Aim.viewYaw, Time.deltaTime);
        localPrediction.PutIntoHistory(localPlayer.transform.position, tickStamp, step);
    }
}


