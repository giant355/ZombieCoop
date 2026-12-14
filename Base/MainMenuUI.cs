using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>只管理开始菜单和输入校验；不启动服务器、不查询目录、不创建假房间。</summary>
public sealed class MainMenuUI : MonoBehaviour
{
    [Serializable] public sealed class RoomNameEvent : UnityEvent<string> { }

    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject createRoomPanel;
    [SerializeField] private GameObject joinRoomPanel;
    [SerializeField] private Text createStatus;
    [SerializeField] private Text joinStatus;
    [SerializeField] private Button joinSelectedButton;
    [SerializeField] private InputField hostAddressInput;
    [SerializeField] private Text hostEndpointLabel;
    [SerializeField] private Button copyAddressButton;
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private Slider loadingProgress;
    [SerializeField] private Button pressAnyKeyButton;
    [SerializeField] private RoomNameEvent joinAddressRequested = new RoomNameEvent();
    private string hostEndpoint;
    public RoomNameEvent JoinAddressRequested => joinAddressRequested;
    [SerializeField] private UnityEvent createRoomRequested = new UnityEvent();

    public UnityEvent CreateRoomRequested => createRoomRequested;
    public string CurrentPanel => createRoomPanel.activeSelf ? "CreateRoomPanel" : joinRoomPanel.activeSelf ? "JoinRoomPanel" : "MainPanel";

    private void Awake() { if (mainPanel != null && createRoomPanel != null && joinRoomPanel != null) ShowMainPanel(); }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !mainPanel.activeSelf) ShowMainPanel();
    }

    /// <summary>返回两个入口所在的开始界面，不保留对子面板的键盘焦点。</summary>
    public void ShowMainPanel()
    {
        SetPanels(mainPanel);
    }

    public void ShowLoading()
    {
        SetHostReady(false);
        SetLoadingProgress(0f);
        loadingPanel.SetActive(true);
    }

    public void SetHostReady(bool ready)
    {
        loadingProgress.gameObject.SetActive(!ready);
        pressAnyKeyButton.gameObject.SetActive(ready);
    }

    public void SetLoadingProgress(float progress)
    {
        loadingProgress.value = Mathf.Clamp01(progress);
    }

    /// <summary>打开房主面板并请求开房。</summary>
    public void ShowCreateRoom()
    {
        SetPanels(createRoomPanel);
        createStatus.text = "";
        createRoomRequested.Invoke();
    }

    /// <summary>显示手动输入房主 IPv4 地址和端口的面板。</summary>
    public void ShowJoinRoom()
    {
        SetPanels(joinRoomPanel);
        joinSelectedButton.interactable = hostAddressInput != null;
        if (Application.isPlaying && hostAddressInput != null) hostAddressInput.ActivateInputField();
    }

    /// <summary>显示创建房间的处理结果。</summary>
    public void SetCreateStatus(string message) 
    {
        createStatus.text = message; 
    }

    /// <summary>显示加入房间的连接进度或结果。</summary>
    public void SetJoinStatus(string message)
    {
        if (joinStatus != null) joinStatus.text = message;
    }

    /// <summary>开房成功后显示本机可分享的局域网地址；不公开回环或通配地址。</summary>
    public void ShowHostAddress(int port)
    {
        string address = null;
        try
        {
            address = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                    n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                .Select(n => new { IsWifi = n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211, Properties = n.GetIPProperties() })
                .OrderByDescending(n => n.IsWifi)
                .ThenByDescending(n => n.Properties.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)))
                .SelectMany(n => n.Properties.UnicastAddresses)
                .Select(u => u.Address)
                .FirstOrDefault(ip => ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip) && !ip.Equals(IPAddress.Any)
                    && !(ip.GetAddressBytes()[0] == 169 && ip.GetAddressBytes()[1] == 254))
                ?.ToString();
        }
        catch (NetworkInformationException) { }
        catch (SocketException) { }
        ShowHostEndpoint(address == null ? null : address + ":" + port);
    }

    private void ShowHostEndpoint(string endpoint)
    {
        hostEndpoint = endpoint;
        if (hostEndpointLabel == null || copyAddressButton == null) return;
        hostEndpointLabel.text = endpoint ?? "未找到局域网 IPv4";
        hostEndpointLabel.transform.parent.gameObject.SetActive(true);
        copyAddressButton.gameObject.SetActive(true);
        copyAddressButton.interactable = endpoint != null;
    }

    /// <summary>把当前房间地址复制到系统剪贴板。</summary>
    public void CopyHostAddress()
    {
        if (!string.IsNullOrEmpty(hostEndpoint)) GUIUtility.systemCopyBuffer = hostEndpoint;
    }

    /// <summary>校验地址并通知房间控制器连接。</summary>
    public void ConfirmJoinRoom()
    {
        if (hostAddressInput == null) return;
        string[] parts = hostAddressInput.text.Trim().Split(':');
        if (parts.Length != 2 || !TryParseIPv4(parts[0], out var ip) || ip.Equals(IPAddress.Any) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int port) || port < 1 || port > 65535)
        {
            SetJoinStatus("请输入有效的 IPv4:端口。");
            return;
        }
        string endpoint = ip + ":" + port;
        hostAddressInput.text = endpoint;
        joinAddressRequested.Invoke(endpoint);
    }

    private static bool TryParseIPv4(string input, out IPAddress address)
    {
        address = null;
        string[] parts = input.Split('.');
        if (parts.Length != 4) return false;
        byte[] bytes = new byte[4];
        for (int i = 0; i < parts.Length; i++)
            if (!byte.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out bytes[i])) return false;
        address = new IPAddress(bytes);
        return true;
    }

    private void SetPanels(GameObject visible)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        mainPanel.SetActive(visible == mainPanel);
        createRoomPanel.SetActive(visible == createRoomPanel);
        joinRoomPanel.SetActive(visible == joinRoomPanel);
    }
}
