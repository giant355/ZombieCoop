using System;
using System.Collections.Generic;
using HostAuthorityDemo.Protocol;
using UnityEngine;

public sealed class PlayerReplicaRegistry
{
    private readonly Dictionary<int, GameObject> players = new Dictionary<int, GameObject>();
    private readonly List<int> departedPlayers = new List<int>(4);
    private ulong? latestRosterTick;

    public IReadOnlyDictionary<int, GameObject> Players => players;

    /// <summary>在 Unity 主线程根据完整快照同步玩家名单，不更新已有角色的位置</summary>
    public void SyncPlayerRoster(WorldSnapshot snapshot, Action<int, GameObject> onSpawned)
    {
        // 同一个 Tick 不处理两次；迟到的旧快照也不能把名单改回去
        if (latestRosterTick.HasValue && snapshot.Tick <= latestRosterTick.Value) return;
        latestRosterTick = snapshot.Tick;

        // 先收集要移除的 ID，避免遍历 players.Keys 时修改字典
        departedPlayers.Clear();
        foreach (int id in players.Keys)
            if (!snapshot.PlayerSnapshots.ContainsKey(id)) departedPlayers.Add(id);

        foreach (int id in departedPlayers)
        {
            UnityEngine.Object.Destroy(players[id]);
            players.Remove(id);
        }

        foreach (var pair in snapshot.PlayerSnapshots)
        {
            int id = pair.Key;
            var position = pair.Value.Position;
            if (position == null || players.ContainsKey(id)) continue;

            var prefab = Resources.Load<GameObject>($"Prefabs/Player_{id}");
            if (prefab == null) { Debug.LogError($"找不到 Player_{id} 对应的预制体"); continue; }

            var player = UnityEngine.Object.Instantiate(prefab, new Vector3(position.X, position.Y, position.Z), Quaternion.identity);
            player.name = $"Player_{id}";
            players.Add(id, player);
            onSpawned?.Invoke(id, player);
        }
    }
}