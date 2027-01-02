using UnityEngine;

public class Level05TriggerEvent : MonoBehaviour
{
    [Header("Text & HUD")]
    [SerializeField] private string zoneTitleUpdate;
    [SerializeField] private string popupMessage;
    [SerializeField] private Color popupColor = new Color(0.68f, 0.92f, 1.00f, 1f);
    [SerializeField] private float popupDuration = 2.8f;

    [Header("Trigger Rules")]
    [SerializeField] private bool triggerOnce = true;

    [Header("Checkpoint (Optional)")]
    [SerializeField] private bool isCheckpoint;
    [SerializeField] private Transform checkpointSpawnPoint;
    [SerializeField] private Renderer[] activateGlowRenderers;
    [SerializeField] private Color activatedColor = new Color(0.95f, 0.88f, 0.42f, 1f);
    [SerializeField] private GameObject[] objectsToEnableOnTrigger;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource triggerSound;

    [Header("World-Space Floating Label (Optional)")]
    [SerializeField] private GameObject worldPopupObject;

    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (triggerOnce && hasTriggered)
        {
            return;
        }

        if (!IsPlayer(other.gameObject))
        {
            return;
        }

        hasTriggered = true;

        if (Level05HudController.Instance != null)
        {
            if (!string.IsNullOrEmpty(zoneTitleUpdate))
            {
                Level05HudController.Instance.SetZoneTitle(zoneTitleUpdate);
            }
            if (!string.IsNullOrEmpty(popupMessage))
            {
                Level05HudController.Instance.ShowPopup(popupMessage, popupColor, popupDuration);
            }
        }

        if (isCheckpoint)
        {
            Level05CheckpointRespawner respawner = other.GetComponent<Level05CheckpointRespawner>();
            if (respawner == null)
            {
                respawner = other.GetComponentInParent<Level05CheckpointRespawner>();
            }
            if (respawner != null)
            {
                Vector3 spawnPos = checkpointSpawnPoint != null
                    ? checkpointSpawnPoint.position
                    : transform.position + Vector3.up * 0.9f;
                respawner.SetCheckpoint(spawnPos);
            }
        }

        if (activateGlowRenderers != null)
        {
            for (int i = 0; i < activateGlowRenderers.Length; i++)
            {
                Renderer r = activateGlowRenderers[i];
                if (r != null && r.material != null && r.material.HasProperty("_Color"))
                {
                    r.material.SetColor("_Color", activatedColor);
                }
            }
        }

        if (objectsToEnableOnTrigger != null)
        {
            for (int i = 0; i < objectsToEnableOnTrigger.Length; i++)
            {
                if (objectsToEnableOnTrigger[i] != null)
                {
                    objectsToEnableOnTrigger[i].SetActive(true);
                }
            }
        }

        if (worldPopupObject != null)
        {
            worldPopupObject.SetActive(true);
        }

        if (triggerSound != null)
        {
            triggerSound.Play();
        }
    }

    private static bool IsPlayer(GameObject obj)
    {
        return obj.CompareTag("Player") || obj.name == "Player" || obj.name == "DimPlayer";
    }
}
