using UnityEngine;

public class Level03CheckpointRespawner : MonoBehaviour
{
    [SerializeField] private float fallCatchY = -5.5f;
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
            if (Level03HudController.Instance != null)
            {
                Level03HudController.Instance.ShowPopup("CHECKPOINT", new Color(0.45f, 0.96f, 1f, 1f), 1.4f);
            }
        }
    }
}
