using UnityEngine;

public class StickyPlatform : MonoBehaviour
{
    private bool IsPlayer(GameObject obj)
    {
        return obj.CompareTag("Player") || obj.name == "Player" || obj.name == "DimPlayer";
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (IsPlayer(collision.gameObject))
        {
            collision.gameObject.transform.SetParent(transform);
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
