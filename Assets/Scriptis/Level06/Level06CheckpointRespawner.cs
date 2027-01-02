using UnityEngine;

public class Level06CheckpointRespawner : MonoBehaviour
{
    [SerializeField] private float fallCatchY = -3.2f;
    [SerializeField] private AudioSource respawnSound;

    private bool hasCheckpoint;
    private Vector3 checkpointPosition;
    private float nextAllowedRespawnTime;

    public bool HasCheckpoint => hasCheckpoint;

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

        if (transform.position.y < fallCatchY)
        {
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            transform.SetParent(null);
            transform.position = checkpointPosition;
            nextAllowedRespawnTime = Time.time + 0.35f;

            if (respawnSound != null)
            {
                respawnSound.Play();
            }
            if (Level06HudController.Instance != null)
            {
                Level06HudController.Instance.ShowPopup("ECLIPSE CHECKPOINT", new Color(1.00f, 0.82f, 0.36f, 1f), 1.4f);
            }
        }
    }
}
