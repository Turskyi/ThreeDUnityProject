using UnityEngine;

/// <summary>Reports a player stomp before PlayerMovement removes the weak-point pivot.</summary>
public class Level08BossWeakPoint : MonoBehaviour
{
    [SerializeField] private Level08BossSentinel boss;
    [SerializeField] private int hitIndex;

    private bool registered;

    private void OnCollisionEnter(Collision collision)
    {
        Register(collision.gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        Register(other.gameObject);
    }

    private void Register(GameObject other)
    {
        if (registered || (!other.CompareTag("Player") && other.name != "Player" && other.name != "DimPlayer"))
        {
            return;
        }

        registered = true;
        if (boss != null)
        {
            boss.RegisterHit(hitIndex);
        }
    }
}
