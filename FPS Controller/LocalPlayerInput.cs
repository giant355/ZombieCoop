using UnityEngine;

public class LocalPlayerInput : MonoBehaviour
{
    private InputCollector collector;

    public void Initialize(InputCollector collector)
    {
        this.collector = collector;
    }

    private void Update()
    {
        if(Input.GetKeyDown(KeyCode.Mouse0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if(Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void CaptureInput()
    {
        Vector2 direction = new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
        Vector2 _moveInput = Vector2.ClampMagnitude(direction, 1f);
        bool _wantsRun = Input.GetKey(KeyCode.LeftShift);

        bool _wantCrouch = Input.GetKey(KeyCode.LeftControl);

        float _mouseX = Input.GetAxisRaw("Mouse X");
        float _mouseY = Input.GetAxisRaw("Mouse Y");

        bool jumpRequsted = Input.GetKeyDown(KeyCode.Space);

        bool reloadRequested = Input.GetKeyDown(KeyCode.R);
        
        MovePacket move = new MovePacket(){ moveInput = _moveInput,wantsRun = _wantsRun };
        CrouchPacket crouch = new CrouchPacket() { wantsCrouch = _wantCrouch };
        LookPacket look = new LookPacket() { mouseX = _mouseX,mouseY = _mouseY };
        JumpPacket jump = new JumpPacket() { requested = jumpRequsted };
        ReloadPacket reload = new ReloadPacket(){ requested = reloadRequested };

        collector.Submit_Move(move);
        collector.Submit_Jump(jump);
        collector.Submit_Look(look);
        collector.Submit_Reload(reload);
        collector.Submit_Crouch(crouch);
    }
}