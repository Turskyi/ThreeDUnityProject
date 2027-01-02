using UnityEngine;

/// <summary>Level08 zone, checkpoint, secret, and victory trigger.</summary>
public class Level08TriggerEvent : MonoBehaviour
{
    [Header("Text & HUD")]
    [SerializeField] private string zoneTitleUpdate;
    [SerializeField] private string popupMessage;
    [SerializeField] private Color popupColor = new Color(1.0f, 0.84f, 0.36f, 1.0f);
    [SerializeField] private float popupDuration = 2.8f;

    [Header("Trigger Rules")]
    [SerializeField] private bool triggerOnce = true;
    [SerializeField] private bool isCheckpoint;
    [SerializeField] private Transform checkpointSpawnPoint;
    [SerializeField] private Level08BossSentinel requiredBoss;
    [SerializeField] private bool requireBossDefeated;

    [Header("Feedback")]
    [SerializeField] private Renderer[] activateGlowRenderers;
    [SerializeField] private Color activatedColor = new Color(1.0f, 0.86f, 0.36f, 1.0f);
    [SerializeField] private GameObject[] objectsToEnableOnTrigger;
    [SerializeField] private AudioSource triggerSound;
    [SerializeField] private GameObject worldPopupObject;

    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other.gameObject) || (triggerOnce && hasTriggered))
        {
            return;
        }

        if (requireBossDefeated && requiredBoss != null && !requiredBoss.IsDefeated)
        {
            if (Level08HudController.Instance != null)
            {
                Level08HudController.Instance.ShowPopup(
                    "STOMP THE SOLAR CORE WEAK POINTS!",
                    new Color(1.0f, 0.42f, 0.24f, 1.0f),
                    1.8f);
            }
            return;
        }

        hasTriggered = true;

        if (Level08HudController.Instance != null)
        {
            if (!string.IsNullOrEmpty(zoneTitleUpdate))
            {
                Level08HudController.Instance.SetZoneTitle(zoneTitleUpdate);
            }
            if (!string.IsNullOrEmpty(popupMessage))
            {
                Level08HudController.Instance.ShowPopup(popupMessage, popupColor, popupDuration);
            }
        }

        if (isCheckpoint)
        {
            Level08CheckpointRespawner respawner = other.GetComponent<Level08CheckpointRespawner>();
            if (respawner == null)
            {
                respawner = other.GetComponentInParent<Level08CheckpointRespawner>();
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
