using UnityEngine;

public class HostClient : Client
{
    private LocalPlayerInput localInput;

    /// <summary>绑定房主自己的角色</summary>
    public void BindLocalPlayer(CharacterManager manager)
    {
        localInput = manager.GetComponent<LocalPlayerInput>();

        if (localInput == null)
            localInput = manager.gameObject.AddComponent<LocalPlayerInput>();

        localInput.Initialize(manager.InputCollector);
    }

    public void CaptureHostInput()
    {
        if (localInput == null) return;

        localInput.CaptureInput();
    }

    protected override void Send_PlayerMovementInput() { }

    protected override void SendSomeRequests() { }
}