using HostAuthorityDemo.Protocol;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;

public sealed class LocalNetMessageBuilder
{
    public bool initialized {  get; private set; }

    private CharacterBlackboard bb;

    public void Initialize(CharacterManager characterManager)
    {
        bb = characterManager.BB;
        initialized = true;
    }
    
    public PlayerMovementInput GetPlayerMovementInput()
    {
        if (!initialized||bb==null)
        {
            Debug.LogError("NetMessageBuilder未初始化！");
            return null;
        }

        PlayerMovementInput playerMovementInput = new PlayerMovementInput();

        var Movement = bb.Movement;
        var Aim = bb.Aim;

        playerMovementInput.MoveInput = new Vec2 { X = Movement.moveInput.x, Y = Movement.moveInput.y };
        playerMovementInput.Running = Movement.wantsRun;
        playerMovementInput.ViewYaw = Aim.viewYaw;
        playerMovementInput.AimPitch = Aim.AimPitch;
        playerMovementInput.WantsCrouch = Movement.wantsCrouch;

        return playerMovementInput;
    }

    public void CaptureBlackboardRequest(ConcurrentQueue<byte[]> sendQueue,InputSnapshot inputSnapshot,int playerId)
    {
        if (!initialized||bb==null)
        {
            Debug.LogError("NetMessageBuilder未初始化！");
            return;
        }

        if (inputSnapshot.Jump.requested)
            sendQueue.Enqueue(MessageCodec.EncodeTcpMessage(MessageType.jump_Request, new JumpRequest { PlayerId = playerId }));
    }
}
