using UnityEngine;

public class Level03IceGlide : MonoBehaviour
{
    [SerializeField] private float inertiaBlend = 0.86f;
    [SerializeField] private float maxGlideSpeed = 6.2f;

    private BoxCollider iceTrigger;
    private Rigidbody cachedPlayerRb;
    private Vector3 glideVelocity;
    private bool playerOnIce;

    private void Awake()
    {
        iceTrigger = GetComponent<BoxCollider>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other.gameObject)) return;
        cachedPlayerRb = other.GetComponent<Rigidbody>();
        if (cachedPlayerRb != null)
        {
            glideVelocity = new Vector3(cachedPlayerRb.velocity.x, 0f, cachedPlayerRb.velocity.z);
            playerOnIce = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other.gameObject)) return;
        ClearIce();
    }

    private void ClearIce()
    {
        playerOnIce = false;
        cachedPlayerRb = null;
    }

    private void LateUpdate()
    {
        if (!playerOnIce || cachedPlayerRb == null || cachedPlayerRb.isKinematic)
        {
            return;
        }

        if (iceTrigger != null)
        {
            Bounds expanded = iceTrigger.bounds;
            expanded.Expand(0.6f);
            if (!expanded.Contains(cachedPlayerRb.position))
            {
                ClearIce();
                return;
            }
        }

        Vector3 current = new Vector3(cachedPlayerRb.velocity.x, 0f, cachedPlayerRb.velocity.z);
        float step = Mathf.Clamp01(Time.deltaTime * 3.8f);
        glideVelocity = Vector3.Lerp(glideVelocity, current, Mathf.Lerp(1f - inertiaBlend, 1f, step));
        Vector3 blended = Vector3.Lerp(current, glideVelocity, inertiaBlend * 0.62f);

        if (blended.magnitude > maxGlideSpeed)
        {
            blended = blended.normalized * maxGlideSpeed;
        }

        cachedPlayerRb.velocity = new Vector3(blended.x, cachedPlayerRb.velocity.y, blended.z);
    }

    private static bool IsPlayer(GameObject obj)
    {
        return obj.CompareTag("Player") || obj.name == "Player" || obj.name == "DimPlayer";
    }
}
