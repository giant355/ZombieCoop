using System.Collections.Generic;
using UnityEngine;

public readonly struct PredictionStep
{
    public readonly Vector3 Velocity;
    public readonly float Yaw;
    public readonly float Dt;

    public PredictionStep(Vector3 velocity, float yaw, float dt) 
    {
        Velocity = velocity; Yaw = yaw; Dt = dt; 
    }
}
public sealed class LocalPlayerPrediction
{
    private readonly SortedDictionary<double, PredictionStep> history = new();
    private double lastAck;

    /// <summary>
    /// 返回预测后的位置，并将其加入预测历史
    /// </summary>
    public void PutIntoHistory(Vector3 position,double stamp, PredictionStep predictionStep)
    {
        history.Add(stamp, predictionStep);
    }

    /// <summary>从房主的权威位置重播尚未确认的本地输入，计算平滑校正后的位置。</summary>
    /// <param name="current">本地角色当前的预测位置。</param>
    /// <param name="authoritative">房主快照中该角色的权威位置。</param>
    /// <param name="ack">同一份快照中的输入确认时间戳，只重播比它更新的输入。</param>
    /// <param name="corrected">校正后的位置；如果确认时间戳没有更新，则等于 <paramref name="current"/>。</param>
    /// <returns>处理了新的确认时间戳时返回 <c>true</c>，否则返回 <c>false</c>。</returns>
    public bool TryReconcile(Vector3 current, Vector3 authoritative, double ack, out Vector3 corrected)
    {
        corrected = current;
        if (ack <= lastAck) return false;

        var confirmedKeys = new List<double>();
        foreach (var entry in history)
        {
            //小于ack的部分直接跳过，加入待删除列表
            if (entry.Key <= ack) { confirmedKeys.Add(entry.Key); continue; }

            var predicationStep = entry.Value;
            authoritative += predicationStep.Velocity * predicationStep.Dt;
        }

        foreach (double key in confirmedKeys)
        {
            history.Remove(key);
        }
        lastAck = ack;
        corrected = current + (authoritative - current) * 0.1f;
        return true;
    }
}