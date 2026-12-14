using UnityEngine;

public class SurvivorAnimation : MonoBehaviour
{
    [SerializeField] private FPSController controller;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform worldAvatar;

    private int MoveX_hash = Animator.StringToHash("MoveX");
    private int MoveZ_hash = Animator.StringToHash("MoveZ");
    private int IsCrouching_hash = Animator.StringToHash("IsCrouching");
    private int AimPitch_hash = Animator.StringToHash("AimPitch");
    private int AimYaw_hash = Animator.StringToHash("AimYaw");
    private int TurnInPlace_hash = Animator.StringToHash("TurnInPlace");
    private int IsGrounded_hash = Animator.StringToHash("IsGrounded");

    private void LateUpdate()
    {
        if (controller == null || animator == null || worldAvatar == null) return;

        worldAvatar.rotation = Quaternion.Euler(0f, controller.ModelYaw, 0f);

        Vector3 velocity = controller.Velocity;
        velocity.y = 0f;

        //将世界坐标向量转换为avatar本地坐标向量
        Vector3 localVelocity = worldAvatar.InverseTransformDirection(velocity);

        animator.SetFloat(MoveX_hash, localVelocity.x, 0.1f, Time.deltaTime);
        animator.SetFloat(MoveZ_hash, localVelocity.z, 0.1f, Time.deltaTime);
        animator.SetBool(IsCrouching_hash, controller.IsCrouching);
        animator.SetBool(IsGrounded_hash, controller.IsGrounded);
        animator.SetFloat(AimPitch_hash, -controller.CameraPitch);

        float viewYaw = controller.transform.eulerAngles.y;//controller在世界坐标的欧拉角朝向
        float aimYaw = Mathf.DeltaAngle(controller.ModelYaw, viewYaw);//aimYaw是相对于模型的
        animator.SetFloat(AimYaw_hash, aimYaw);

        animator.SetInteger(TurnInPlace_hash, controller.TurnInPlace); 
    }
}