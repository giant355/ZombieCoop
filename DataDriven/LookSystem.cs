using System.Threading;
using UnityEngine;

public class LookSystem : CharacterSystem
{
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private float mouseSensitivity = 2f;
    public float ViewYaw => bb.Aim.viewYaw;

    public override void Initialize(CharacterBlackboard bb)
    {
        base.Initialize(bb);

        bb.Aim.viewYaw = transform.eulerAngles.y;
        if (cameraPivot != null)
            bb.Aim.AimPitch = Mathf.Clamp(-Mathf.DeltaAngle(0f, cameraPivot.localEulerAngles.x), -85f, 85f);
    }

    public override void Advance(float dt)
    {
        bb.Aim.viewYaw = Mathf.Repeat(bb.Aim.viewYaw + bb.Aim.mouseX * mouseSensitivity, 360f);
        bb.Aim.AimPitch = Mathf.Clamp(bb.Aim.AimPitch + bb.Aim.mouseY * mouseSensitivity, -85f, 85f);

        transform.rotation = Quaternion.Euler(0f, bb.Aim.viewYaw, 0f);
        if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(-bb.Aim.AimPitch, 0f, 0f);
    }
}