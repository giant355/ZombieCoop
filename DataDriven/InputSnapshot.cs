using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InputSnapshot
{
    public MovePacket Move;
    public LookPacket Look;
    public JumpPacket Jump;
    public CrouchPacket Crouch;
    public ReloadPacket Reload;

    /// <summary>
    /// 用当前输入快照的各个输入包根据黑板判断适用条件，并依照顺序修改黑板数据
    /// </summary>
    public void Process(CharacterBlackboard bb)
    {
        if (Move.CanApply(bb))   Move.Apply(bb);
        if (Jump.CanApply(bb))   Jump.Apply(bb);
        if (Crouch.CanApply(bb)) Crouch.Apply(bb);
        if (Look.CanApply(bb))   Look.Apply(bb);
        if (Reload.CanApply(bb)) Reload.Apply(bb);
    }
}

public interface IInputPacket
{
    bool CanApply(CharacterBlackboard bb);

    void Apply(CharacterBlackboard bb);
}

public struct MovePacket:IInputPacket
{
    public Vector2 moveInput;
    public bool wantsRun;

    public bool CanApply(CharacterBlackboard bb)
    {
        return !bb.Health.IsDead;
    }

    public void Apply(CharacterBlackboard bb)
    {
        bb.Movement.moveInput = moveInput;
        bb.Movement.wantsRun = wantsRun;
    }
}

public struct LookPacket : IInputPacket
{
    public float mouseX;
    public float mouseY;

    public bool CanApply(CharacterBlackboard bb)
    {
        return !bb.Health.IsDead;
    }

    public void Apply(CharacterBlackboard bb)
    {
        bb.Aim.mouseX = mouseX;
        bb.Aim.mouseY = mouseY;
    }
}

public struct JumpPacket:IInputPacket
{
    public bool requested;

    public bool CanApply(CharacterBlackboard bb)
    {
        return requested && bb.Movement.isGrounded && !bb.Movement.isCrouching && !bb.Health.IsDead;
    }

    public void Apply(CharacterBlackboard bb)
    {
        bb.Movement.jumpPending = true;
    }
}

public struct CrouchPacket:IInputPacket
{
    public bool wantsCrouch;

    public bool CanApply(CharacterBlackboard bb)
    {
        return !bb.Health.IsDead;
    }

    public void Apply(CharacterBlackboard bb)
    {
        bb.Movement.wantsCrouch = wantsCrouch;
    }
}

public struct ReloadPacket : IInputPacket
{
    public bool requested;

    public bool CanApply(CharacterBlackboard bb)
    {
        return requested && !bb.Health.IsDead;
    }

    public void Apply(CharacterBlackboard bb)
    {
        bb.Weapon.reloadPending = true;
    }
}
