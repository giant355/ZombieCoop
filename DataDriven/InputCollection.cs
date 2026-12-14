public class InputCollector
{
    private InputSnapshot pending = new();

    public void Submit_Move(MovePacket packet)
    {
        pending.Move = packet;
    }

    public void Submit_Crouch(CrouchPacket packet)
    {
        pending.Crouch = packet;
    }

    public void Submit_Look(LookPacket packet)
    {
        pending.Look = packet;
    }

    public void Submit_Jump(JumpPacket packet)
    {
        pending.Jump = packet;
    }

    public void Submit_Reload(ReloadPacket packet)
    {
        pending.Reload = packet;
    }

    /// <summary>
    /// 收集快照并清空pending
    /// </summary>

    public InputSnapshot Collect()
    {
        InputSnapshot snapshot = pending;
        pending = new InputSnapshot();
        return snapshot;
    }
}