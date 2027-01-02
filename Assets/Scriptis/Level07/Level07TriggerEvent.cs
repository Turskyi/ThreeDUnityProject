using UnityEngine;

public class Level07TriggerEvent : MonoBehaviour
{
    [Header("Text & HUD")]
    [SerializeField] private string zoneTitleUpdate;
    [SerializeField] private string popupMessage;
    [SerializeField] private Color popupColor = new Color(1.00f, 0.84f, 0.40f, 1f);
    [SerializeField] private float popupDuration = 2.8f;

    [Header("Trigger Rules")]
    [SerializeField] private bool triggerOnce = true;

    [Header("Checkpoint (Optional)")]
    [SerializeField] private bool isCheckpoint;
    [SerializeField] private Transform checkpointSpawnPoint;
    [SerializeField] private Renderer[] activateGlowRenderers;
    [SerializeField] private Color activatedColor = new Color(1.00f, 0.86f, 0.36f, 1f);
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

        if (Level07HudController.Instance != null)
        {
            if (!string.IsNullOrEmpty(zoneTitleUpdate))
            {
                Level07HudController.Instance.SetZoneTitle(zoneTitleUpdate);
            }
            if (!string.IsNullOrEmpty(popupMessage))
            {
                Level07HudController.Instance.ShowPopup(popupMessage, popupColor, popupDuration);
            }
        }

        if (isCheckpoint)
        {
            Level07CheckpointRespawner respawner = other.GetComponent<Level07CheckpointRespawner>();
            if (respawner == null)
            {
                respawner = other.GetComponentInParent<Level07CheckpointRespawner>();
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
