using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FootStepSystem : CharacterPresentationSystem
{
    [SerializeField] private AudioCollection footsteps;
    [SerializeField] private float stepDistance = 1.2f;
    [SerializeField] private AudioClip landingClip;
    [SerializeField, Range(0f, 1f)] private float crouchVolume = 0.2f;

    private float distance;

    public override void Advance(float dt)
    {
        var audio = AudioManager.Instance;
        if (footsteps == null || audio == null) return;

        var movement = bb.Movement;
        if (movement.justLanded && landingClip != null)
        {
            float strength = Mathf.InverseLerp(3f, 11f, movement.fallSpeed);
            if (strength > 0f) audio.PlayOneShotSound(footsteps.audioGroup, landingClip, transform.position, footsteps.volume * 2f * strength, footsteps.spatialBlend, footsteps.priority);
        }

        Vector3 velocity = movement.controllerWorldVelocity;
        velocity.y = 0f;
        if (!movement.isGrounded || movement.isCrouching || stepDistance <= 0f || velocity.sqrMagnitude <= 0.01f)
        {
            distance = 0f;
            return;
        }

        distance += velocity.magnitude * dt;
        if (distance < stepDistance) return;

        distance = Mathf.Repeat(distance, stepDistance);
        AudioClip clip = footsteps[0];
        if (clip != null) audio.PlayOneShotSound(footsteps.audioGroup, clip, transform.position, footsteps.volume, footsteps.spatialBlend, footsteps.priority);
    }
}
