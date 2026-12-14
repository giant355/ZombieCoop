using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimationSystem:CharacterPresentationSystem
{
    [SerializeField] private Animator animator;
    [SerializeField] private Transform worldAvatar;

    private bool wasReloading;

    private int MoveX_hash = Animator.StringToHash("MoveX");
    private int MoveZ_hash = Animator.StringToHash("MoveZ");
    private int IsCrouching_hash = Animator.StringToHash("IsCrouching");
    private int AimPitch_hash = Animator.StringToHash("AimPitch");
    private int AimYaw_hash = Animator.StringToHash("AimYaw");
    private int TurnInPlace_hash = Animator.StringToHash("TurnInPlace");
    private int IsGrounded_hash = Animator.StringToHash("IsGrounded");
    private static readonly int Reload_hash = Animator.StringToHash("Reload");


    // Update is called once per frame
    public override void Advance(float dt)
    {
        worldAvatar.rotation = Quaternion.Euler(0f, bb.Aim.modelYaw, 0f);
        Vector3 velocity = bb.Movement.controllerWorldVelocity;
        velocity.y = 0f;
        Vector3 localVelocity = worldAvatar.InverseTransformDirection(velocity);

        animator.SetFloat(MoveX_hash, localVelocity.x, 0.1f, dt);
        animator.SetFloat(MoveZ_hash, localVelocity.z, 0.1f, dt);
        animator.SetBool(IsCrouching_hash, bb.Movement.isCrouching);
        animator.SetBool(IsGrounded_hash, bb.Movement.isGrounded);
        animator.SetFloat(AimPitch_hash, bb.Aim.AimPitch);
        animator.SetFloat(AimYaw_hash, bb.Aim.AimYaw);
        animator.SetInteger(TurnInPlace_hash, bb.Aim.TurnInPlace);

        if (bb.Weapon.isReloading && !wasReloading) //…œ“ª÷°Œ¥‘⁄ªªµØ
            animator.SetTrigger(Reload_hash);
        wasReloading = bb.Weapon.isReloading;
    }
}
