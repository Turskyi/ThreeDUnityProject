using UnityEngine;

public class StickyPlatform : MonoBehaviour
{
    private const float TopLandingTolerance = 0.22f;
    private Collider platformCollider;

    private void Awake()
    {
        platformCollider = GetComponent<Collider>();
    }

    private bool IsPlayer(GameObject obj)
    {
        return obj.CompareTag("Player") || obj.name == "Player" || obj.name == "DimPlayer";
    }

    private bool IsPlayerStandingOnTop(Collision collision)
    {
        if (platformCollider == null)
        {
            platformCollider = GetComponent<Collider>();
        }

        if (platformCollider != null && collision.collider != null)
        {
            float platformTopY = platformCollider.bounds.max.y;
            float playerBottomY = collision.collider.bounds.min.y;
            return playerBottomY >= platformTopY - TopLandingTolerance;
        }

        return collision.transform.position.y >= transform.position.y;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsPlayer(collision.gameObject)) return;

        if (IsPlayerStandingOnTop(collision))
        {
            collision.gameObject.transform.SetParent(transform);
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        if (!IsPlayer(collision.gameObject)) return;

        bool onTop = IsPlayerStandingOnTop(collision);
        Transform playerTransform = collision.gameObject.transform;

        if (onTop && playerTransform.parent != transform)
        {
            playerTransform.SetParent(transform);
        }
        else if (!onTop && playerTransform.parent == transform)
        {
            playerTransform.SetParent(null);
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (IsPlayer(collision.gameObject) && collision.gameObject.transform.parent == transform)
        {
            collision.gameObject.transform.SetParent(null);
        }
    }
}
