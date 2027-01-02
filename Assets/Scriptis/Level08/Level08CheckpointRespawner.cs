using UnityEngine;

/// <summary>Catches falls above the Aurora void and returns Dim to the last shrine.</summary>
public class Level08CheckpointRespawner : MonoBehaviour
{
    [SerializeField] private float fallCatchY = -3.0f;
    [SerializeField] private AudioSource respawnSound;

    private bool hasCheckpoint;
    private Vector3 checkpointPosition;
    private float nextAllowedRespawnTime;

    public void SetCheckpoint(Vector3 position)
    {
        hasCheckpoint = true;
        checkpointPosition = position;
    }

    private void Update()
    {
        if (!hasCheckpoint || Time.time < nextAllowedRespawnTime)
        {
            return;
        }

        if (transform.position.y >= fallCatchY)
        {
            return;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        transform.SetParent(null);
        transform.position = checkpointPosition;
        nextAllowedRespawnTime = Time.time + 0.35f;

        if (respawnSound != null)
        {
            respawnSound.Play();
        }
        if (Level08HudController.Instance != null)
        {
            Level08HudController.Instance.ShowPopup(
                "SOLAR CHECKPOINT RESTORED",
                new Color(1.0f, 0.84f, 0.36f, 1.0f),
                1.5f);
        }
    }
}
