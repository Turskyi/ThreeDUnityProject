using UnityEngine;

/// <summary>
/// Frameless, framerate-independent glacial ice momentum zone for Level 5.
/// Pairs with Slippery.physicMaterial to give Dim crisp icy drift and gentle
/// skate speed boost while preserving clean jump impulses.
/// </summary>
public class Level05IceSlide : MonoBehaviour
{
    [SerializeField] private float momentumCarry = 0.90f;
    [SerializeField] private float maxSlideSpeed = 5.9f;
    [SerializeField] private float velocityBlendRate = 3.2f;

    private BoxCollider iceTrigger;
    private Rigidbody cachedRb;
    private Vector3 slideVelocity;
    private bool playerOnIce;

    private void Awake()
    {
        iceTrigger = GetComponent<BoxCollider>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other.gameObject))
        {
            return;
        }

        Rigidbody rb = other.GetComponent<Rigidbody>();
        if (rb != null)
        {
            cachedRb = rb;
            slideVelocity = new Vector3(rb.velocity.x, 0f, rb.velocity.z);
            playerOnIce = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other.gameObject))
        {
            return;
        }
        ClearIce();
    }

    private void LateUpdate()
    {
        if (!playerOnIce || cachedRb == null || cachedRb.isKinematic)
        {
            return;
        }

        if (iceTrigger != null)
        {
            Bounds expanded = iceTrigger.bounds;
            expanded.Expand(0.55f);
            if (!expanded.Contains(cachedRb.position))
            {
                ClearIce();
                return;
            }
        }

        Vector3 desired = new Vector3(cachedRb.velocity.x, 0f, cachedRb.velocity.z);
        float blend = 1f - Mathf.Exp(-velocityBlendRate * Time.deltaTime);
        slideVelocity = Vector3.Lerp(slideVelocity, desired, Mathf.Lerp(1f - momentumCarry, 1f, blend));

        // Carry momentum noticeably when the player releases directional keys
        float carryWeight = desired.sqrMagnitude < 0.15f ? momentumCarry * 0.88f : momentumCarry * 0.56f;
        Vector3 finalHoriz = Vector3.Lerp(desired, slideVelocity, carryWeight);

        if (finalHoriz.magnitude > maxSlideSpeed)
        {
            finalHoriz = finalHoriz.normalized * maxSlideSpeed;
        }

        cachedRb.velocity = new Vector3(finalHoriz.x, cachedRb.velocity.y, finalHoriz.z);
    }

    private void ClearIce()
    {
        playerOnIce = false;
        cachedRb = null;
        slideVelocity = Vector3.zero;
    }

    private static bool IsPlayer(GameObject obj)
    {
        return obj.CompareTag("Player") || obj.name == "Player" || obj.name == "DimPlayer";
    }
}
