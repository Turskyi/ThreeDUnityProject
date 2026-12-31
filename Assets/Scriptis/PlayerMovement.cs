using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private new Rigidbody rigidbody;
    [SerializeField] float movementSpeed = 5f;
    [SerializeField] float jumpForce = 5f;

    [SerializeField] Transform groundCheck;
    [SerializeField] LayerMask ground;
    [SerializeField] float groundCheckRadius = 0.12f;

    [SerializeField] AudioSource jumpSound;
    [SerializeField] DimCharacterAnimator characterAnimator;

    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("The game has start");

        rigidbody = GetComponent<Rigidbody>();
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

        rigidbody.velocity = new Vector3(
            inputDirection.x * movementSpeed,
            rigidbody.velocity.y,
            inputDirection.z * movementSpeed
        );

        bool grounded = IsGrounded();
        if (Input.GetButtonDown("Jump") && grounded)
        {
            Jump();
            grounded = false;
        }

        if (characterAnimator != null)
        {
            characterAnimator.UpdateMotion(
                new Vector3(rigidbody.velocity.x, 0f, rigidbody.velocity.z),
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
        }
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
