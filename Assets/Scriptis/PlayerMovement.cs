using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private new Rigidbody rigidbody;
    private Collider playerCollider;

    [SerializeField] float movementSpeed = 5f;
    [SerializeField] float jumpForce = 5f;

    [SerializeField] Transform groundCheck;
    [SerializeField] LayerMask ground;
    [SerializeField] float groundCheckRadius = 0.12f;

    [Header("Ledge Forgiveness")]
    [SerializeField] float ledgeMantleMaxRise = 0.65f;
    [SerializeField] float ledgeMantleUpSpeed = 4.6f;
    [SerializeField] float ledgeContactGrace = 0.15f;

    [SerializeField] AudioSource jumpSound;
    [SerializeField] DimCharacterAnimator characterAnimator;

    private Vector3 currentInputDirection;
    private float lastLedgeTouchTime = -10f;
    private float lastLedgeMantleTime = -10f;

    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("The game has start");

        rigidbody = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();
        if (characterAnimator == null)
        {
            characterAnimator = GetComponent<DimCharacterAnimator>();
        }
    }

    // Update is called once per frame
    void Update()
    {
        // controlling any direction in 3D space
        float horizontalInput = Input.GetAxis("Horizontal");
        float verticalInput = Input.GetAxis("Vertical");
        Vector3 inputDirection = new Vector3(horizontalInput, 0f, verticalInput);
        if (inputDirection.sqrMagnitude > 1f)
        {
            inputDirection.Normalize();
        }
        currentInputDirection = inputDirection;

        bool grounded = IsGrounded();
        WaypointFollower carrier = GetGroundCarrier();
        Vector3 carrierVelocity = carrier != null ? carrier.Velocity : Vector3.zero;
        float verticalVelocity = rigidbody.velocity.y;

        Vector3 inputVelocity = new Vector3(
            inputDirection.x * movementSpeed,
            0f,
            inputDirection.z * movementSpeed
        );

        rigidbody.velocity = new Vector3(
            inputVelocity.x + carrierVelocity.x,
            verticalVelocity,
            inputVelocity.z + carrierVelocity.z
        );
        bool nearLedge = !grounded && (Time.time - lastLedgeTouchTime) <= ledgeContactGrace;

        if (Input.GetButtonDown("Jump") && (grounded || nearLedge))
        {
            lastLedgeTouchTime = -10f;
            Jump();
            grounded = false;
        }

        if (characterAnimator != null)
        {
            characterAnimator.UpdateMotion(
                inputVelocity,
                rigidbody.velocity.y,
                grounded,
                Time.deltaTime
            );
        }
    }

    private void Jump()
    {
        rigidbody.velocity = new Vector3(rigidbody.velocity.x, jumpForce, rigidbody.velocity.z);
        if (jumpSound != null)
        {
            jumpSound.Play();
        }
        if (characterAnimator != null)
        {
            characterAnimator.TriggerJumpImpulse();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!enabled) return;

        if (collision.gameObject.CompareTag("Enemy Head"))
        {
            Transform enemyRoot = collision.transform.parent;
            if (enemyRoot != null)
            {
                Destroy(enemyRoot.gameObject);
            }
            else
            {
                Destroy(collision.gameObject);
            }
            Jump();
            return;
        }

        TryLedgeAssist(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        if (!enabled) return;
        TryLedgeAssist(collision);
    }

    private void TryLedgeAssist(Collision collision)
    {
        if (rigidbody == null || playerCollider == null || collision.collider == null)
        {
            return;
        }

        // Only assist on platforms belonging to the ground LayerMask
        if (((1 << collision.gameObject.layer) & ground.value) == 0)
        {
            return;
        }

        if (IsGrounded())
        {
            return;
        }

        float platformTopY = collision.collider.bounds.max.y;
        float playerBottomY = playerCollider.bounds.min.y;
        float riseNeeded = platformTopY - playerBottomY;

        // Only trigger when Dim's feet/shins are right below the top lip of a platform
        if (riseNeeded < -0.05f || riseNeeded > ledgeMantleMaxRise)
        {
            return;
        }

        // Check we hit a side edge (not directly from underneath the slab)
        if (collision.contactCount == 0)
        {
            return;
        }

        bool hitSideFace = false;
        Vector3 avgPushIntoPlatform = Vector3.zero;
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint cp = collision.GetContact(i);
            // In Unity, cp.normal points from the other collider into this collider (player),
            // so -cp.normal points horizontally into the platform.
            if (Mathf.Abs(cp.normal.y) < 0.45f)
            {
                hitSideFace = true;
                Vector3 intoPlat = new Vector3(-cp.normal.x, 0f, -cp.normal.z);
                if (intoPlat.sqrMagnitude > 0.0001f)
                {
                    avgPushIntoPlatform += intoPlat.normalized;
                }
            }
        }

        if (!hitSideFace)
        {
            return;
        }

        // Always allow jumping off/up when touching a platform lip
        lastLedgeTouchTime = Time.time;

        // Auto-mantle smoothly upward if the player is actively holding movement toward the ledge
        if (currentInputDirection.sqrMagnitude > 0.04f && (Time.time - lastLedgeMantleTime) > 0.14f)
        {
            Vector3 pushDir = avgPushIntoPlatform.sqrMagnitude > 0.0001f
                ? avgPushIntoPlatform.normalized
                : Vector3.zero;
            if (pushDir == Vector3.zero || Vector3.Dot(currentInputDirection.normalized, pushDir) > 0.30f)
            {
                float targetVy = Mathf.Max(rigidbody.velocity.y, ledgeMantleUpSpeed);
                rigidbody.velocity = new Vector3(
                    rigidbody.velocity.x,
                    targetVy,
                    rigidbody.velocity.z
                );
                lastLedgeMantleTime = Time.time;
            }
        }
    }

    private WaypointFollower GetGroundCarrier()
    {
        if (transform.parent != null)
        {
            StickyPlatform parentPlatform = transform.parent.GetComponent<StickyPlatform>();
            if (parentPlatform != null)
            {
                return parentPlatform.GetComponent<WaypointFollower>();
            }
        }

        if (groundCheck == null) return null;

        Collider[] groundColliders = Physics.OverlapSphere(
            groundCheck.position,
            groundCheckRadius,
            ground.value
        );

        foreach (Collider groundCollider in groundColliders)
        {
            StickyPlatform platform = groundCollider.GetComponentInParent<StickyPlatform>();
            if (platform != null)
            {
                return platform.GetComponent<WaypointFollower>();
            }
        }

        return null;
    }

    bool IsGrounded()
    {
        if (groundCheck == null) return false;
        return Physics.CheckSphere(groundCheck.position, groundCheckRadius, ground);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
