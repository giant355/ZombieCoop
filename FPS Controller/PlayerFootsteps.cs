using UnityEngine;

public class PlayerFootsteps : MonoBehaviour
{
    [SerializeField] private FPSController controller;
    [SerializeField] private AudioCollection footsteps;
    [SerializeField] private float stepDistance = 1.2f;
    [SerializeField] private AudioClip landingClip;
    [SerializeField, Range(0f, 1f)] private float crouchVolume = 0.2f;

    private float distance;

    private void Update()
    {
        if (controller == null || footsteps == null || stepDistance <= 0f) return;

        Vector3 velocity = controller.Velocity;
        velocity.y = 0f;

        if (!controller.IsGrounded || controller.IsCrouching || velocity.sqrMagnitude <= 0.01f)
        {
            distance = 0f;
            return;
        }

        distance += velocity.magnitude * Time.deltaTime;

        if (distance < stepDistance) return;

        distance = Mathf.Repeat(distance, stepDistance);

        AudioClip clip = footsteps[0];
        if (clip == null || AudioManager.Instance == null) return;

        AudioManager.Instance.PlayOneShotSound(footsteps.audioGroup, clip, transform.position, footsteps.volume, footsteps.spatialBlend, footsteps.priority);
    }

    private void OnEnable()
    {
        if (controller != null) controller.Landed += OnLanded;
    }

    private void OnDisable()
    {
        if (controller != null) controller.Landed -= OnLanded;
    }

    private void OnLanded(float fallSpeed)
    {
        if (landingClip == null || footsteps == null || AudioManager.Instance == null) return;
        float strength = Mathf.InverseLerp(3f, 11f, fallSpeed);
        if (strength <= 0f) return;
        AudioManager.Instance.PlayOneShotSound(footsteps.audioGroup, landingClip, transform.position, footsteps.volume * 2 * strength, footsteps.spatialBlend, footsteps.priority);
    }
}