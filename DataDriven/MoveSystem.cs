using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class MoveSystem : CharacterSystem
{
    private CharacterController characterController;

    [Header("Movement")]
    [SerializeField] private float gravity = -20f;
    private float verticalSpeed;
    private float walkSpeed = 2f;
    private float crouchSpeed = 1.05f;
    private float runSpeed = 4.2f;
    private float jumpHeight = 1.5f;

    [Header("Crouch")]
    [SerializeField] private float crouchHeightMultiplier = 0.5f;
    [SerializeField] private float crouchTransitionSpeed = 4f;
    [SerializeField] private Transform crouchPivot;
    private Vector3 standingPivotPosition;
    private Vector3 standingCenter;
    private float standingHeight;

    private bool beginTurningFeet;
    private bool bodyYawInitialized;

    public float CrouchOffset => standingHeight - characterController.height;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        standingHeight = characterController.height;
        standingCenter = characterController.center;
        if (crouchPivot != null) standingPivotPosition = crouchPivot.localPosition;

        walkSpeed = MovementData.walkSpeed;
        crouchSpeed = MovementData.crouchSpeed;
        runSpeed = MovementData.runSpeed;
        jumpHeight = MovementData.jumpHeight;
    }

    /// <summary>
    /// 输入moveInput的x和z以及一个yaw角度，得到旋转yaw后的向量
    /// </summary>
    public static Vector3 GetPlanarDirection(float x, float z, float yaw)
    {
        return Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, 0f, z);
    }

    public override void Advance(float dt)
    {
        UpdateCrouch(bb, dt);
        bb.Movement.isRunning = bb.Movement.wantsRun && !bb.Movement.isCrouching;

        float speed = bb.Movement.isCrouching ? crouchSpeed : (bb.Movement.isRunning ? runSpeed : walkSpeed);
        Vector3 direction = GetPlanarDirection(bb.Movement.moveInput.x, bb.Movement.moveInput.y, bb.Aim.viewYaw);
        Vector3 horizontalVelocity = direction * speed;

        if (characterController.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        if (bb.Movement.jumpPending && characterController.isGrounded && !bb.Movement.isCrouching)
            verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);

        bb.Movement.jumpPending = false;
        verticalSpeed += gravity * dt;

        Vector3 desiredVelocity = horizontalVelocity + Vector3.up * verticalSpeed;
        bool wasGrounded = characterController.isGrounded;
        bb.Movement.fallSpeed = Mathf.Max(0f, -verticalSpeed);
        CollisionFlags flags = characterController.Move(desiredVelocity * dt);

        bb.Movement.position = transform.position;
        bb.Movement.controllerWorldVelocity = characterController.velocity;
        bb.Movement.isGrounded = (flags & CollisionFlags.Below) != 0;

        if (!wasGrounded && bb.Movement.isGrounded)//刚才着陆了
        {
            Debug.Log($"落地，下降速度：{bb.Movement.fallSpeed:F2} m/s");
            bb.Movement.justLanded = true;
        }
        else
        {
            bb.Movement.justLanded = false;
        }

        UpdateBodyYaw(bb, dt);
        bb.Aim.AimYaw = Mathf.DeltaAngle(bb.Aim.modelYaw, bb.Aim.viewYaw);

        if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
    }

    private void UpdateCrouch(CharacterBlackboard bb, float dt)
    {
        float crouchHeight = Mathf.Max(standingHeight * crouchHeightMultiplier, characterController.radius * 2f);
        bool blocked = bb.Movement.isCrouching && !bb.Movement.wantsCrouch && !HasStandingSpace();
        bool shouldCrouch = bb.Movement.wantsCrouch || blocked;

        float targetHeight = shouldCrouch ? crouchHeight : standingHeight;
        float height = Mathf.MoveTowards(characterController.height, targetHeight, crouchTransitionSpeed * dt);

        characterController.height = height;
        characterController.center = standingCenter + Vector3.down * ((standingHeight - height) * 0.5f);
        bb.Movement.isCrouching = shouldCrouch || height < standingHeight - 0.001f;
    }

    private void UpdateBodyYaw(CharacterBlackboard bb, float dt)
    {
        float viewYaw = bb.Aim.viewYaw; // LookSystem 写入，MoveSystem 只读。
        if (!bodyYawInitialized)
        {
            bb.Aim.modelYaw = viewYaw;
            bodyYawInitialized = true;
        }

        float gap = Mathf.DeltaAngle(bb.Aim.modelYaw, viewYaw);
        Vector3 v = characterController.velocity;
        bool isMoving = v.x * v.x + v.z * v.z > 0.01f;

        if (Mathf.Abs(gap) > 90f) beginTurningFeet = true;

        bb.Aim.TurnInPlace = 0;
        if (isMoving || beginTurningFeet)
        {
            float previousYaw = bb.Aim.modelYaw;
            bb.Aim.modelYaw = Mathf.MoveTowardsAngle(previousYaw, viewYaw, 240f * dt);
            float step = Mathf.DeltaAngle(previousYaw, bb.Aim.modelYaw);

            if (!isMoving && bb.Movement.isGrounded && !bb.Movement.isCrouching && Mathf.Abs(step) > 0.001f)
                bb.Aim.TurnInPlace = step > 0f ? 1 : -1;

            if (Mathf.Abs(Mathf.DeltaAngle(bb.Aim.modelYaw, viewYaw)) < 0.1f) beginTurningFeet = false;
        }
    }

    private bool HasStandingSpace()
    {
        float radius = characterController.radius * 0.95f;
        Vector3 currentTop = transform.TransformPoint(characterController.center + Vector3.up * (characterController.height * 0.5f - radius));
        Vector3 standingTop = transform.TransformPoint(standingCenter + Vector3.up * (standingHeight * 0.5f - radius));
        int mask = ~LayerMask.GetMask("Player");
        Collider[] hits = Physics.OverlapCapsule(currentTop, standingTop, radius, mask, QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            return false;
        }

        return true;
    }

    private void LateUpdate()
    {
        if (crouchPivot == null) return;
        crouchPivot.localPosition = standingPivotPosition - Vector3.up * CrouchOffset;
    }
}