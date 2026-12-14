using System.Collections.Generic;
using HostAuthorityDemo.Protocol;
using UnityEngine;

public sealed class RemotePlayerInterpolation
{
    private readonly InterpolationClock clock = new InterpolationClock();
    private readonly SnapshotBuffer<WorldSnapshot> snapshotBuffer = new SnapshotBuffer<WorldSnapshot>();

    /// <summary>用快照的 Tick 更新插值时钟，并将快照交给缓冲区供后续采样</summary>
    public void PushSnapshot(WorldSnapshot snapshot)
    {
        clock.OnSnapshotArrive(snapshot.Tick);
        snapshotBuffer.Add(snapshot.Tick, snapshot);
    }

    /// <summary>推进显示时间线，从快照缓冲区采样，插值并更新已有远端玩家的位置，并改变并插值远端玩家的黑板里面的表现性数据</summary>
    /// <param name="players">按玩家 ID 索引的场景对象</param>
    public void AdvanceAndApply(double dt, IReadOnlyDictionary<int, GameObject> players, int localPlayerId_to_ingore)
    {
        clock.Advance(dt);

        if (!snapshotBuffer.TrySample(clock.RenderTick, out var from, out var to, out var alpha)) return;

        foreach (var pair in players)
        {
            int id = pair.Key;

            if (id == localPlayerId_to_ingore || pair.Value == null) continue;//跳过本地玩家
            if (!pair.Value.TryGetComponent<CharacterManager>(out var manager)) continue;

            if (!from.PlayerSnapshots.TryGetValue(id, out var from_PlayerSnapshot) ||
                !to.PlayerSnapshots.TryGetValue(id, out var to_PlayerSnapshot)) continue;

            var a_pos = from_PlayerSnapshot.Position;
            var b_pos = to_PlayerSnapshot.Position;

            if (a_pos == null || b_pos == null) continue;

            // 插值位置
            Vector3 position = Vector3.Lerp(new Vector3(a_pos.X, a_pos.Y, a_pos.Z), new Vector3(b_pos.X, b_pos.Y, b_pos.Z), (float)alpha);

            // 更新黑板
            ApplyPresentationState(manager, from_PlayerSnapshot, to_PlayerSnapshot, (float)alpha);

            var bb = manager.BB;
            bb.Movement.position = position;

            // 插值缓冲耗尽，停止移动表现
            if (clock.RenderTick > to.Tick)
                bb.Movement.controllerWorldVelocity = Vector3.zero;

            // 更新角色位置和旋转
            pair.Value.transform.position = position;
            pair.Value.transform.rotation = Quaternion.Euler(0f, bb.Aim.viewYaw, 0f);

            // 执行表现系统
            manager.AdvancePresentation((float)dt);
        }
    }

    private void ApplyPresentationState(CharacterManager manager, PlayerSnapshot from, PlayerSnapshot to, float alpha)
    {
        var bb = manager.BB;
        var movement = bb.Movement;
        var aim = bb.Aim;

        // 速度插值
        var a = from.Velocity;
        var b = to.Velocity;

        if (a != null && b != null)
        {
            Vector3 fromVelocity = new Vector3(a.X, a.Y, a.Z);
            Vector3 toVelocity = new Vector3(b.X, b.Y, b.Z);

            movement.controllerWorldVelocity = Vector3.Lerp(fromVelocity, toVelocity, alpha);
        }
        else
        {
            movement.controllerWorldVelocity = Vector3.zero;
        }

        // 视角与模型朝向
        aim.viewYaw = Mathf.LerpAngle(from.ViewYaw, to.ViewYaw, alpha);
        aim.modelYaw = Mathf.LerpAngle(from.ModelYaw, to.ModelYaw, alpha);
        aim.AimPitch = Mathf.Lerp(from.AimPitch, to.AimPitch, alpha);

        // 根据两个水平角度计算上半身扭转角度
        aim.AimYaw = Mathf.DeltaAngle(aim.modelYaw, aim.viewYaw);

        // 离散状态
        PlayerSnapshot state = alpha >= 1f ? to : from;

        movement.isGrounded = state.IsGrounded;
        movement.isCrouching = state.IsCrouching;
        aim.TurnInPlace = state.TurnInPlace;
    }
}