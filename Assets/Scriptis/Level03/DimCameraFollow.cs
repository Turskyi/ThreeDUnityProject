using UnityEngine;

/// <summary>
/// Smooth third-person follow camera for Play Time 3D: Dim's Adventure.
/// Tracks the player's world position with gentle damping so jumping between
/// floating sky islands stays readable, including while riding StickyPlatforms.
/// </summary>
public class DimCameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Framing")]
    [SerializeField] private Vector3 followOffset = new Vector3(0f, 6.6f, -8.6f);
    [SerializeField] private float lookAheadDistance = 3.2f;
    [SerializeField] private float lookAtHeight = 1.2f;

    [Header("Damping")]
    [SerializeField] private float positionSmoothTime = 0.16f;
    [SerializeField] private float rotationSmoothSpeed = 8f;
    [SerializeField] private float maxLeadSpeed = 9f;

    private Vector3 velocity;
    private Vector3 lastTargetPosition;
    private bool hasLastTargetPosition;
    private bool snapNextFrame;

    public void SetTarget(Transform newTarget, bool snap = true)
    {
        target = newTarget;
        hasLastTargetPosition = false;
        snapNextFrame = snap;
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        // Dim's world position already includes any StickyPlatform ride, so tracking
        // it directly keeps the camera glued to him across moving platforms.
        Vector3 anchor = target.position;

        // Keep a gentle lead in the direction the player is travelling so the
        // next platform is already in frame before the jump lands.
        Vector3 lead = Vector3.zero;
        if (hasLastTargetPosition)
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 speed = (anchor - lastTargetPosition) / dt;
            speed = new Vector3(speed.x, 0f, speed.z);
            speed = Vector3.ClampMagnitude(speed, maxLeadSpeed);
            lead = speed * (lookAheadDistance * 0.08f);
            lead = Vector3.ClampMagnitude(lead, lookAheadDistance);
        }
        lastTargetPosition = anchor;
        hasLastTargetPosition = true;

        Vector3 desiredPosition = anchor + followOffset + lead;
        Vector3 lookPoint = anchor + Vector3.up * lookAtHeight + lead * 0.5f;
        Quaternion desiredRotation = Quaternion.LookRotation(lookPoint - desiredPosition, Vector3.up);

        if (snapNextFrame)
        {
            snapNextFrame = false;
            velocity = Vector3.zero;
            transform.position = desiredPosition;
            transform.rotation = desiredRotation;
            return;
        }

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref velocity,
            positionSmoothTime,
            Mathf.Infinity,
            Time.deltaTime
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            desiredRotation,
            Mathf.Clamp01(rotationSmoothSpeed * Time.deltaTime)
        );
    }
}