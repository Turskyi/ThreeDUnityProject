using System.Collections;
using UnityEngine;

/// <summary>Golden spire that warns, drops, and reforms so the finale cannot soft-lock.</summary>
public class Level08CrumblePlatform : MonoBehaviour
{
    [SerializeField] private Collider solidCollider;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private float warningDelay = 0.55f;
    [SerializeField] private float dropDuration = 0.80f;
    [SerializeField] private float respawnDelay = 1.40f;
    [SerializeField] private float dropDistance = 5.0f;

    private Vector3 baseVisualLocalPosition;
    private bool cycling;

    private void Awake()
    {
        if (solidCollider == null)
        {
            solidCollider = GetComponent<Collider>();
        }
        if (visualRoot == null)
        {
            visualRoot = transform;
        }
        baseVisualLocalPosition = visualRoot.localPosition;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (cycling || !IsPlayer(collision.gameObject))
        {
            return;
        }
        if (collision.transform.position.y >= transform.position.y - 0.25f)
        {
            StartCoroutine(CrumbleRoutine());
        }
    }

    private IEnumerator CrumbleRoutine()
    {
        cycling = true;
        float elapsed = 0.0f;
        while (elapsed < warningDelay)
        {
            elapsed += Time.deltaTime;
            float strength = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, warningDelay));
            visualRoot.localPosition = baseVisualLocalPosition + new Vector3(
                Mathf.Sin(elapsed * 58.0f) * 0.07f * strength,
                -0.06f * strength,
                Mathf.Cos(elapsed * 49.0f) * 0.07f * strength);
            yield return null;
        }

        DetachPlayers();
        if (solidCollider != null)
        {
            solidCollider.enabled = false;
        }

        elapsed = 0.0f;
        while (elapsed < dropDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, dropDuration));
            visualRoot.localPosition = baseVisualLocalPosition + Vector3.down * (t * t * dropDistance);
            yield return null;
        }

        yield return new WaitForSeconds(respawnDelay);
        visualRoot.localPosition = baseVisualLocalPosition + Vector3.down * 0.35f;
        float reformTime = 0.30f;
        elapsed = 0.0f;
        while (elapsed < reformTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / reformTime);
            visualRoot.localPosition = Vector3.Lerp(
                baseVisualLocalPosition + Vector3.down * 0.35f,
                baseVisualLocalPosition,
                1.0f - Mathf.Pow(1.0f - t, 3.0f));
            yield return null;
        }

        visualRoot.localPosition = baseVisualLocalPosition;
        if (solidCollider != null)
        {
            solidCollider.enabled = true;
        }
        cycling = false;
    }

    private void DetachPlayers()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (IsPlayer(child.gameObject))
            {
                child.SetParent(null);
            }
        }
    }

    private static bool IsPlayer(GameObject obj)
    {
        return obj.CompareTag("Player") || obj.name == "Player" || obj.name == "DimPlayer";
    }
}
