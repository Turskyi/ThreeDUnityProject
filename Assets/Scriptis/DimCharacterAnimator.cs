using UnityEngine;

public enum DimAnimState
{
    Idle,
    Running,
    Jumping,
    Falling,
    Death
}

public class DimCharacterAnimator : MonoBehaviour
{
    [Header("Rig References")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Transform bodyPivot;
    [SerializeField] private Transform headPivot;
    [SerializeField] private Transform leftArmPivot;
    [SerializeField] private Transform rightArmPivot;
    [SerializeField] private Transform leftLegPivot;
    [SerializeField] private Transform rightLegPivot;
    [SerializeField] private Animator stateAnimator;

    [Header("Motion Tuning")]
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float runCycleSpeed = 13f;
    [SerializeField] private float legSwingAngle = 38f;
    [SerializeField] private float armSwingAngle = 34f;
    [SerializeField] private float runBobHeight = 0.08f;
    [SerializeField] private float forwardLeanAngle = 11f;
    [SerializeField] private float turnBankAngle = 8f;
    [SerializeField] private float deathAnimDuration = 0.55f;

    public DimAnimState CurrentState { get; private set; } = DimAnimState.Idle;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
    private static readonly int DieHash = Animator.StringToHash("Die");

    private Vector3 bodyBaseLocalPos;
    private Vector3 bodyBaseLocalScale = Vector3.one;
    private Quaternion bodyBaseLocalRot = Quaternion.identity;
    private Quaternion headBaseLocalRot = Quaternion.identity;
    private Quaternion leftArmBaseLocalRot = Quaternion.identity;
    private Quaternion rightArmBaseLocalRot = Quaternion.identity;
    private Quaternion leftLegBaseLocalRot = Quaternion.identity;
    private Quaternion rightLegBaseLocalRot = Quaternion.identity;

    private float cyclePhase;
    private float squashVelocity;
    private Vector3 currentScale = Vector3.one;
    private Vector3 targetScale = Vector3.one;
    private float lastYaw;
    private bool wasGrounded = true;
    private bool isDead;
    private float deathTimer;
    private bool initialized;

    private void Awake()
    {
        CacheBasePose();
    }

    public void ConfigureRig(
        Transform visualRootRef,
        Transform bodyPivotRef,
        Transform headPivotRef,
        Transform leftArmPivotRef,
        Transform rightArmPivotRef,
        Transform leftLegPivotRef,
        Transform rightLegPivotRef,
        Animator animatorRef)
    {
        visualRoot = visualRootRef;
        bodyPivot = bodyPivotRef;
        headPivot = headPivotRef;
        leftArmPivot = leftArmPivotRef;
        rightArmPivot = rightArmPivotRef;
        leftLegPivot = leftLegPivotRef;
        rightLegPivot = rightLegPivotRef;
        stateAnimator = animatorRef;
        CacheBasePose();
    }

    private void CacheBasePose()
    {
        if (bodyPivot != null)
        {
            bodyBaseLocalPos = bodyPivot.localPosition;
            bodyBaseLocalScale = bodyPivot.localScale;
            bodyBaseLocalRot = bodyPivot.localRotation;
        }
        if (headPivot != null) headBaseLocalRot = headPivot.localRotation;
        if (leftArmPivot != null) leftArmBaseLocalRot = leftArmPivot.localRotation;
        if (rightArmPivot != null) rightArmBaseLocalRot = rightArmPivot.localRotation;
        if (leftLegPivot != null) leftLegBaseLocalRot = leftLegPivot.localRotation;
        if (rightLegPivot != null) rightLegBaseLocalRot = rightLegPivot.localRotation;
        if (visualRoot != null) lastYaw = visualRoot.localEulerAngles.y;

        currentScale = Vector3.one;
        targetScale = Vector3.one;
        initialized = true;
    }

    public void UpdateMotion(Vector3 horizontalVelocity, float verticalVelocity, bool isGrounded, float deltaTime)
    {
        if (!initialized) CacheBasePose();
        if (isDead || deltaTime <= 0f) return;

        float horizontalSpeed = new Vector3(horizontalVelocity.x, 0f, horizontalVelocity.z).magnitude;
        float normalizedSpeed = Mathf.Clamp01(horizontalSpeed / 5f);

        // Smooth facing rotation on visualRoot only (never rotates root Player / Main Camera)
        float turnRate = 0f;
        if (visualRoot != null && horizontalSpeed > 0.1f)
        {
            Vector3 moveDir = new Vector3(horizontalVelocity.x, 0f, horizontalVelocity.z).normalized;
            Quaternion desiredRot = Quaternion.LookRotation(moveDir, Vector3.up);
            visualRoot.localRotation = Quaternion.Slerp(
                visualRoot.localRotation,
                desiredRot,
                1f - Mathf.Exp(-rotationSpeed * deltaTime)
            );

            float currentYaw = visualRoot.localEulerAngles.y;
            turnRate = Mathf.Clamp(Mathf.DeltaAngle(lastYaw, currentYaw) / (deltaTime * 240f), -1f, 1f);
            lastYaw = currentYaw;
        }
        else if (visualRoot != null)
        {
            lastYaw = visualRoot.localEulerAngles.y;
        }

        // Landing squash impulse
        if (!wasGrounded && isGrounded && verticalVelocity < -0.5f)
        {
            currentScale = new Vector3(1.22f, 0.78f, 1.22f);
        }
        wasGrounded = isGrounded;

        // Determine state
        if (!isGrounded)
        {
            CurrentState = verticalVelocity >= 0.05f ? DimAnimState.Jumping : DimAnimState.Falling;
        }
        else if (horizontalSpeed > 0.15f)
        {
            CurrentState = DimAnimState.Running;
        }
        else
        {
            CurrentState = DimAnimState.Idle;
        }

        // Update Animator state graph if attached
        if (stateAnimator != null && stateAnimator.runtimeAnimatorController != null)
        {
            stateAnimator.SetFloat(SpeedHash, horizontalSpeed);
            stateAnimator.SetBool(IsGroundedHash, isGrounded);
            stateAnimator.SetFloat(VerticalVelocityHash, verticalVelocity);
        }

        ApplyProceduralPose(normalizedSpeed, verticalVelocity, turnRate, deltaTime);
    }

    public void TriggerJumpImpulse()
    {
        if (!initialized) CacheBasePose();
        if (isDead) return;

        currentScale = new Vector3(0.84f, 1.22f, 0.84f);
        CurrentState = DimAnimState.Jumping;
    }

    public void TriggerDeath()
    {
        if (!initialized) CacheBasePose();
        if (isDead) return;

        isDead = true;
        deathTimer = 0f;
        CurrentState = DimAnimState.Death;

        if (stateAnimator != null && stateAnimator.runtimeAnimatorController != null)
        {
            stateAnimator.SetTrigger(DieHash);
        }
    }

    private void LateUpdate()
    {
        if (!isDead || bodyPivot == null) return;

        deathTimer += Time.deltaTime;
        float t = Mathf.Clamp01(deathTimer / Mathf.Max(0.1f, deathAnimDuration));
        float hop = Mathf.Sin(t * Mathf.PI) * 0.65f;
        float spin = t * 360f;
        float tilt = t * 75f;
        float shrink = t < 0.6f ? Mathf.Lerp(1f, 1.08f, t / 0.6f) : Mathf.Lerp(1.08f, 0.01f, (t - 0.6f) / 0.4f);

        bodyPivot.localPosition = bodyBaseLocalPos + new Vector3(0f, hop, 0f);
        bodyPivot.localRotation = bodyBaseLocalRot * Quaternion.Euler(-tilt, spin, tilt * 0.4f);
        bodyPivot.localScale = bodyBaseLocalScale * shrink;

        if (leftArmPivot != null) leftArmPivot.localRotation = leftArmBaseLocalRot * Quaternion.Euler(-135f, 0f, -20f);
        if (rightArmPivot != null) rightArmPivot.localRotation = rightArmBaseLocalRot * Quaternion.Euler(-135f, 0f, 20f);
    }

    private void ApplyProceduralPose(float normalizedSpeed, float verticalVelocity, float turnRate, float deltaTime)
    {
        float smooth = 1f - Mathf.Exp(-14f * deltaTime);

        Vector3 targetBodyOffset = Vector3.zero;
        Vector3 targetBodyEuler = Vector3.zero;
        Vector3 targetHeadEuler = Vector3.zero;
        Vector3 leftArmEuler = Vector3.zero;
        Vector3 rightArmEuler = Vector3.zero;
        Vector3 leftLegEuler = Vector3.zero;
        Vector3 rightLegEuler = Vector3.zero;

        switch (CurrentState)
        {
            case DimAnimState.Idle:
            {
                float breath = Mathf.Sin(Time.time * 2.8f);
                targetScale = new Vector3(1f - breath * 0.025f, 1f + breath * 0.03f, 1f - breath * 0.025f);
                targetBodyOffset.y = breath * 0.018f;
                targetHeadEuler.x = breath * 2.5f;
                leftArmEuler.z = -6f - breath * 2.5f;
                rightArmEuler.z = 6f + breath * 2.5f;
                break;
            }
            case DimAnimState.Running:
            {
                cyclePhase += deltaTime * runCycleSpeed * Mathf.Lerp(0.6f, 1.25f, normalizedSpeed);
                float swing = Mathf.Sin(cyclePhase);
                float bounce = Mathf.Abs(Mathf.Sin(cyclePhase));

                targetScale = new Vector3(1f + (1f - bounce) * 0.04f, 1f + bounce * 0.05f, 1f + (1f - bounce) * 0.04f);
                targetBodyOffset.y = bounce * runBobHeight * normalizedSpeed;
                targetBodyEuler = new Vector3(forwardLeanAngle * normalizedSpeed, swing * 4f, -turnRate * turnBankAngle);
                targetHeadEuler = new Vector3(-forwardLeanAngle * 0.35f * normalizedSpeed, -swing * 3f, 0f);

                float legAngle = swing * legSwingAngle * normalizedSpeed;
                float armAngle = swing * armSwingAngle * normalizedSpeed;
                leftLegEuler.x = legAngle;
                rightLegEuler.x = -legAngle;
                leftArmEuler = new Vector3(-armAngle, 0f, -10f);
                rightArmEuler = new Vector3(armAngle, 0f, 10f);
                break;
            }
            case DimAnimState.Jumping:
            {
                targetScale = new Vector3(0.92f, 1.12f, 0.92f);
                targetBodyEuler = new Vector3(-6f, 0f, -turnRate * turnBankAngle * 0.6f);
                targetHeadEuler = new Vector3(-10f, 0f, 0f);
                leftArmEuler = new Vector3(-115f, 0f, -18f);
                rightArmEuler = new Vector3(-115f, 0f, 18f);
                leftLegEuler.x = -26f;
                rightLegEuler.x = 24f;
                break;
            }
            case DimAnimState.Falling:
            {
                float fallFactor = Mathf.Clamp01(-verticalVelocity / 8f);
                float flail = Mathf.Sin(Time.time * 16f) * 8f;
                targetScale = new Vector3(1f - fallFactor * 0.07f, 1f + fallFactor * 0.1f, 1f - fallFactor * 0.07f);
                targetBodyEuler = new Vector3(8f * fallFactor, 0f, -turnRate * turnBankAngle * 0.5f);
                targetHeadEuler = new Vector3(10f * fallFactor, 0f, 0f);
                leftArmEuler = new Vector3(-145f + flail, 0f, -26f);
                rightArmEuler = new Vector3(-145f - flail, 0f, 26f);
                leftLegEuler.x = 18f + flail * 0.7f;
                rightLegEuler.x = -14f - flail * 0.7f;
                break;
            }
        }

        currentScale = Vector3.Lerp(currentScale, targetScale, 1f - Mathf.Exp(-12f * deltaTime));

        if (bodyPivot != null)
        {
            bodyPivot.localPosition = Vector3.Lerp(bodyPivot.localPosition, bodyBaseLocalPos + targetBodyOffset, smooth);
            bodyPivot.localRotation = Quaternion.Slerp(bodyPivot.localRotation, bodyBaseLocalRot * Quaternion.Euler(targetBodyEuler), smooth);
            bodyPivot.localScale = Vector3.Scale(bodyBaseLocalScale, currentScale);
        }
        if (headPivot != null)
        {
            headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, headBaseLocalRot * Quaternion.Euler(targetHeadEuler), smooth);
        }
        if (leftArmPivot != null)
        {
            leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, leftArmBaseLocalRot * Quaternion.Euler(leftArmEuler), smooth);
        }
        if (rightArmPivot != null)
        {
            rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, rightArmBaseLocalRot * Quaternion.Euler(rightArmEuler), smooth);
        }
        if (leftLegPivot != null)
        {
            leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation, leftLegBaseLocalRot * Quaternion.Euler(leftLegEuler), smooth);
        }
        if (rightLegPivot != null)
        {
            rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, rightLegBaseLocalRot * Quaternion.Euler(rightLegEuler), smooth);
        }
    }
}
