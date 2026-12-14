using UnityEngine;

public class HeadBobSystem : CharacterSystem
{
    [SerializeField] private float frequency = 2.5f;
    [SerializeField] private float horizontalAmount = 0.03f; // 左右晃动幅度
    [SerializeField] private float verticalAmount = 0.04f;   // 上下晃动幅度
    [SerializeField] private float returnSpeed = 10f;
    [SerializeField] private float runAmountMultiplier = 1.3f;
    [SerializeField] private float crouchAmountMultiplier = 0.65f;

    private Vector3 startPosition;
    private float phase;

    private void Start()
    {
        startPosition = transform.localPosition;
    }

    public override void Advance(float dt)
    {
        //只想知道controller有没有水平移动
        Vector3 velocity = bb.Movement.controllerWorldVelocity;
        velocity.y = 0f;

        Vector3 target = startPosition;

        if (bb.Movement.isGrounded && velocity.sqrMagnitude > 0.01f)
        {
            phase += velocity.magnitude * frequency * Time.deltaTime;

            float amountMultiplier = bb.Movement.isCrouching ? crouchAmountMultiplier : (bb.Movement.isRunning ? runAmountMultiplier : 1f);

            target.x += Mathf.Sin(phase) * horizontalAmount * amountMultiplier;
            target.y += Mathf.Sin(phase * 2f) * verticalAmount * amountMultiplier;//上下周期的频率是左右的两倍
        }

        float smoothing = 1f - Mathf.Exp(-returnSpeed * Time.deltaTime);
        transform.localPosition = Vector3.Lerp(transform.localPosition, target, smoothing);
    }
}