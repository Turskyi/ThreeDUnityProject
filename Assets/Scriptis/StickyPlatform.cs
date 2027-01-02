using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class StickyPlatform : MonoBehaviour
{
    private const float TopLandingTolerance = 0.22f;
    private Collider platformCollider;

    private void Awake()
    {
        platformCollider = GetComponent<Collider>();

        Rigidbody platformBody = GetComponent<Rigidbody>();
        if (platformBody == null)
        {
            platformBody = gameObject.AddComponent<Rigidbody>();
        }

        platformBody.isKinematic = true;
        platformBody.useGravity = false;
        platformBody.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private bool IsPlayer(GameObject obj)
    {
        return obj.CompareTag("Player") || obj.name.Contains("DimPlayer") || obj.name == "Player";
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

    private void AttachPlayer(Collision collision)
    {
        if (!isActiveAndEnabled || !IsPlayer(collision.gameObject) || !IsPlayerStandingOnTop(collision)) return;

        Transform playerTransform = collision.gameObject.transform;
        if (playerTransform.parent != transform)
        {
            playerTransform.SetParent(transform, true);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        AttachPlayer(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        if (!isActiveAndEnabled || !IsPlayer(collision.gameObject)) return;

        Transform playerTransform = collision.gameObject.transform;
        if (IsPlayerStandingOnTop(collision))
        {
            if (playerTransform.parent != transform)
            {
                playerTransform.SetParent(transform, true);
            }
        }
        else if (playerTransform.parent == transform)
        {
            playerTransform.SetParent(null, true);
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (IsPlayer(collision.gameObject) && collision.gameObject.transform.parent == transform)
        {
            collision.gameObject.transform.SetParent(null, true);
        }
    }

    private void OnDisable()
    {
        DetachPlayers();
    }

    private void OnDestroy()
    {
        DetachPlayers();
    }

    private void DetachPlayers()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (IsPlayer(child.gameObject))
            {
                child.SetParent(null, true);
            }
        }
    }
}
