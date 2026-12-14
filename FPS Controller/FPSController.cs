using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class FPSController : MonoBehaviour
{
    private CharacterController characterController;

    [Header("Movement")]
    [SerializeField] private float gravity = -20f;
    private float verticalVelocity;
    private bool jumpPending;
    public bool IsRunning { get; private set; }
    public Vector3 Velocity => characterController.velocity;
    public bool IsGrounded => characterController.isGrounded;
    private const float walkSpeed = 2f;
    private const float crouchSpeed = 1.05f;
    private const float runSpeed = 4.2f;
    private const float jumpHeight = 1.5f;
    public event System.Action<float> Landed;


    [Header("Crouch")]
    [SerializeField] private float crouchHeightMultiplier = 0.5f;
    [SerializeField] private float crouchTransitionSpeed = 4f;
    [SerializeField] private Transform crouchPivot;
    private Vector3 standingPivotPosition;
    private Vector3 standingCenter;
    private float standingHeight;
    private bool wantsCrouch;
    private bool isCrouching;
    public bool IsCrouching => isCrouching;


    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 2f;
    private float cameraPitch;
    public float CameraPitch => cameraPitch;
    private float modelYaw;
    public float ModelYaw => modelYaw;
    private bool beginTurningFeet;
    public int TurnInPlace { get; private set; } // -1 左转，0 不播原地转身，1 右转


    /// <summary>当前胶囊高度比站立时减少了多少</summary>
    public float CrouchOffset => standingHeight - characterController.height;
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        standingHeight = characterController.height;
        standingCenter = characterController.center;

        if (crouchPivot != null) 
            standingPivotPosition = crouchPivot.localPosition;

        if (crouchPivot != null) 
            cameraPitch = Mathf.DeltaAngle(0f, crouchPivot.localEulerAngles.x);

        modelYaw = transform.eulerAngles.y;
    }

    public void UpdateMovement(Vector2 moveInput, float dt, bool isRunning = false)
    {
        UpdateCrouch(dt);

        IsRunning = isRunning && !isCrouching;

        moveInput = Vector2.ClampMagnitude(moveInput, 1f);

        float speed = isCrouching ? crouchSpeed : (isRunning ? runSpeed : walkSpeed);

        Vector3 direction = transform.right * moveInput.x + transform.forward * moveInput.y;
        Vector3 horizontalVelocity = direction * speed;

        if (characterController.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        if(jumpPending && characterController.isGrounded && !isCrouching)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        jumpPending = false;

        verticalVelocity += gravity * dt;

        Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;

        bool wasGrounded = characterController.isGrounded;//这一帧调用move前看看是否着陆
        float fallSpeed = Mathf.Max(0f, -verticalVelocity);
        CollisionFlags flags = characterController.Move(velocity * dt);

        if (!wasGrounded && (flags & CollisionFlags.Below) != 0)//调用move前没有着陆，调用move后着陆了
        {
            Debug.Log($"落地，下降速度：{fallSpeed:F2} m/s");//F2意为保留两位小数
            Landed?.Invoke(fallSpeed);//着陆后要做的事
        }

        UpdateBodyYaw(dt);

        if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            verticalVelocity = 0f;
    }

    /// <summary>改变控制器碰撞体到下蹲时的状态</summary>
    private void UpdateCrouch(float dt)
    {
        float crouchHeight = Mathf.Max(standingHeight * crouchHeightMultiplier, characterController.radius * 2f);

        bool blocked = isCrouching && !wantsCrouch && !HasStandingSpace();
        bool shouldCrouch = wantsCrouch || blocked;

        float targetHeight = shouldCrouch ? crouchHeight : standingHeight;
        float height = Mathf.MoveTowards(characterController.height, targetHeight, crouchTransitionSpeed * dt);

        characterController.height = height;
        characterController.center = standingCenter + Vector3.down * ((standingHeight - height) * 0.5f);

        isCrouching = shouldCrouch || height < standingHeight - 0.001f;
    }

    private void UpdateBodyYaw(float dt)
    {
        float viewYaw = transform.eulerAngles.y;
        float gap = Mathf.DeltaAngle(modelYaw, viewYaw);

        Vector3 v = characterController.velocity;
        bool isMoving = v.x * v.x + v.z * v.z > 0.01f;//假如开始移动了模型就立刻转向

        if (Mathf.Abs(gap) > 90f) beginTurningFeet = true;

        TurnInPlace = 0; //每次先清零，转完不会残留上一帧的方向
        if (isMoving || beginTurningFeet)
        {
            float previousYaw = modelYaw; //记住转动前的朝向
            modelYaw = Mathf.MoveTowardsAngle(modelYaw, viewYaw, 240f * dt);
            float step = Mathf.DeltaAngle(previousYaw, modelYaw); //这一帧实际转了多少度
            if (!isMoving && IsGrounded && !IsCrouching && Mathf.Abs(step) > 0.001f) TurnInPlace = step > 0f ? 1 : -1;
            if (Mathf.Abs(Mathf.DeltaAngle(modelYaw, viewYaw)) < 0.1f) beginTurningFeet = false;
        }
    }

    private bool HasStandingSpace()
    {
        //用胶囊半径的 95% 做检测，给接触面留一点余量，减少因为边缘刚好贴着墙而误判的情况
        float radius = characterController.radius * 0.95f;

        Vector3 currentTop = transform.TransformPoint(characterController.center + Vector3.up * (characterController.height * 0.5f - radius));
        Vector3 standingTop = transform.TransformPoint(standingCenter + Vector3.up * (standingHeight * 0.5f - radius));

        //mask是排除了Player之后的其他层
        int mask = ~LayerMask.GetMask("Player");
        //从当前头顶到站起来的头顶之间，有没有东西挡住
        Collider[] hits = Physics.OverlapCapsule(currentTop, standingTop, radius, mask, QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {   //如果玩家某个子物体没设成 Player 层，作为额外保护
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;

            return false;
        }

        return true;
    }

    /// <summary>yaw转动整个controller，pitch转动cameraPivot</summary>
    public void Look(float mouseX, float mouseY)
    {
        transform.Rotate(0f, mouseX * mouseSensitivity, 0f);

        //pitch为负数时抬头
        cameraPitch -= mouseY * mouseSensitivity;
        cameraPitch = Mathf.Clamp(cameraPitch, -85f, 85f);

        if (crouchPivot != null)
            crouchPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    private void LateUpdate()
    {
        if (crouchPivot == null) return;
        crouchPivot.localPosition = standingPivotPosition - Vector3.up * CrouchOffset;
    }

    public void Jump()
    {
        jumpPending = true;
    }
    public void Crouch(bool value)
    {
        wantsCrouch = value;
    }
}