using HostAuthorityDemo.Protocol;
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>本机玩家的客户端公共流程；不负责权威模拟。</summary>
public abstract class Client : MonoBehaviour
{
    protected PlayerMovementInput playerMovementInput;
    protected virtual void Update()
    {
        ProcessLocalMovementInput();
    }

    protected abstract void Send_PlayerMovementInput();
    protected abstract void SendSomeRequests();
    /// <summary>
    /// 为当前帧的playerMove的x和z赋值
    /// 为当前帧的moveInput的x和z赋值
    /// </summary>
    protected virtual void ProcessLocalMovementInput()
    {
        
    }
}