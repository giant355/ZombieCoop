using UnityEngine;

[RequireComponent(typeof(Animator))]
public class WeaponSupportHand : MonoBehaviour
{
    [SerializeField] private Transform leftHandGrip;
    [SerializeField] private bool LeftHandIK_Enabled = true;
    [SerializeField] private Transform magazineGrip;
    private Animator animator;
    

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }
    public void SetSupportHandEnabled(bool active)
    {
        LeftHandIK_Enabled = active;
    }

    private void OnAnimatorIK(int layerIndex)
    {
        var state = animator.GetCurrentAnimatorStateInfo(layerIndex);
        if (magazineGrip != null && state.IsName("Upper Body Action.Reload_Rifle"))
        {
            float t = state.normalizedTime;
            float fadeIn = Mathf.InverseLerp(0.25f, 0.35f, t);
            float fadeOut = 1f - Mathf.InverseLerp(0.45f, 0.55f, t);
            float magazineWeight = Mathf.Min(fadeIn, fadeOut);
        
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, magazineWeight);
            animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
            if (magazineWeight > 0f) animator.SetIKPosition(AvatarIKGoal.LeftHand, magazineGrip.position);
            return;
        }
    
        bool useGrip = LeftHandIK_Enabled && leftHandGrip != null;

        float weight = useGrip ? 1f : 0f;
        animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight);
        animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, weight);
        if (useGrip)
        {
            animator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandGrip.position);
            animator.SetIKRotation(AvatarIKGoal.LeftHand, leftHandGrip.rotation);
        }
    }
}