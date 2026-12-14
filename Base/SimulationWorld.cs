using HostAuthorityDemo.Protocol;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class SimulationWorld : MonoBehaviour
{
    //需要被模拟的变量在这里



    private Dictionary<int,PlayerMovementInput> clientsLastestInput;


    //玩家列表
    //以后会改成Fps Controller Rig
    //TODO
    private readonly Dictionary<int, CharacterManager> players = new Dictionary<int, CharacterManager>();


    private ulong tick = 0;

    /// <summary>由服务器在游戏场景加载后提供玩家输入表</summary>
    public void Initialize(Server server)
    {
        clientsLastestInput = server.ClientLastestInputs;
    }

    public WorldSnapshot Simulate()
    {
        WorldSnapshot worldSnapshot = new WorldSnapshot();
        worldSnapshot.Tick = tick;

        SimulateEnemies(worldSnapshot);
        SimulatePlayers(worldSnapshot);

        return worldSnapshot;
    }

    private void SimulateEnemies(WorldSnapshot worldSnapshot)
    {

    }

    private void SimulatePlayers(WorldSnapshot worldSnapshot)
    {
        foreach (var pair in players)
        {
            int id = pair.Key;
            CharacterManager manager = pair.Value;

            double timeStamp = 0;

            // 游客需要从网络消息中获取输入
            if (id != 0)
            {
                if (!clientsLastestInput.TryGetValue(id, out var playerMovementInput)) continue;

                //move
                manager.InputCollector.Submit_Move(new MovePacket
                {
                    moveInput = new Vector2(playerMovementInput.MoveInput?.X ?? 0f, playerMovementInput.MoveInput?.Y ?? 0f),
                    wantsRun = playerMovementInput.Running
                });
                //crouch
                manager.InputCollector.Submit_Crouch(new CrouchPacket { wantsCrouch = playerMovementInput.WantsCrouch });

                manager.BB.Aim.viewYaw = playerMovementInput.ViewYaw;
                manager.BB.Aim.AimPitch = Mathf.Clamp(playerMovementInput.AimPitch, -85f, 85f);

                timeStamp = playerMovementInput.TimeStamp;
            }

            // 所有角色统一模拟
            InputSnapshot inputSnapshot = manager.InputCollector.Collect();
            manager.Simulate(inputSnapshot, Time.deltaTime);

            // 构建权威快照
            var bb = manager.BB;
            Vector3 position = manager.transform.position;
            Vector3 velocity = bb.Movement.controllerWorldVelocity;

            worldSnapshot.PlayerSnapshots.Add(id, new PlayerSnapshot
            {
                Position = new Vec3 { X = position.x, Y = position.y, Z = position.z },
                Velocity = new Vec3 { X = velocity.x, Y = velocity.y, Z = velocity.z },

                TimeStamp = timeStamp,

                IsGrounded = bb.Movement.isGrounded,
                IsCrouching = bb.Movement.isCrouching,

                ViewYaw = bb.Aim.viewYaw,
                ModelYaw = bb.Aim.modelYaw,
                AimPitch = bb.Aim.AimPitch,
                TurnInPlace = bb.Aim.TurnInPlace
            });
        }
    }

    //---------------------------------------------------------供服务器调用的方法
    /// <summary>创建并登记指定玩家的权威角色；重复登记时不再创建。</summary>
    public void AddPlayer(int playerId)
    {
        if (players.ContainsKey(playerId)) return;

        GameObject prefab = Resources.Load<GameObject>($"Prefabs/Player_{playerId}");
        if (prefab == null) { Debug.LogError("找不到预制体"); return; }

        GameObject player = Instantiate(prefab,prefab.transform.position, Quaternion.identity);

        if (!player.TryGetComponent<CharacterManager>(out var manager))
        {
            Debug.LogError($"Player_{playerId} 缺少 CharacterManager");
            Destroy(player);
            return;
        }

        player.name = $"Player_{playerId}";

        if (playerId == 0)//如果是房主控制的角色，要进行的操作
        {
            Camera cam = player.GetComponentInChildren<Camera>();
            if (cam != null) cam.enabled = true;

            if (player.TryGetComponent<AudioListener>(out var listener))
            {
                listener.enabled = true;
                AudioManager.Instance.SetListener(listener.transform);
            }
        }


        players.Add(playerId, manager);
    }

    /// <summary>移除指定玩家的登记，并销毁其权威角色；玩家不存在时不处理。</summary>
    public void RemovePlayer(int playerId)
    {
        if (!players.TryGetValue(playerId, out var manager)) return;

        players.Remove(playerId);
        Destroy(manager.gameObject);
    }

    public bool TryGetPlayer(int playerId, out CharacterManager manager)
    {
        return players.TryGetValue(playerId, out manager);
    }

    public void TickAdvance()
    {
        tick++;
    }
}
