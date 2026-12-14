using UnityEngine;

public class ReloadHandIK : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        SetGrip(animator, false);
    }
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        SetGrip(animator, true);
    }

    private void SetGrip(Animator animator, bool active)
    {
        var hand = animator.GetComponent<WeaponSupportHand>();
        if (hand != null) hand.SetSupportHandEnabled(active);
    }
}