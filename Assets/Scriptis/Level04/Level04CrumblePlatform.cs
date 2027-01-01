using System.Collections;
using UnityEngine;

/// <summary>
/// Crystal stalactite platform that shakes with a glowing warning tint shortly
/// after Dim lands on it, drops away, then cleanly reforms so the player is never soft-locked.
/// </summary>
public class Level04CrumblePlatform : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField] private float warnDelay = 0.65f;
    [SerializeField] private float dropDuration = 1.05f;
    [SerializeField] private float respawnDelay = 2.15f;

    [Header("Motion")]
    [SerializeField] private float shakeAmplitude = 0.08f;
    [SerializeField] private float dropDistance = 6.5f;

    [Header("References")]
    [SerializeField] private Collider solidCollider;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Renderer[] tintRenderers;
    [SerializeField] private Color warnColor = new Color(1.00f, 0.56f, 0.20f, 1f);
    [SerializeField] private AudioSource crackSound;

    private Vector3 baseVisualLocalPos;
    private Color[] baseColors;
    private bool isCycling;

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
        baseVisualLocalPos = visualRoot.localPosition;

        if (tintRenderers != null && tintRenderers.Length > 0)
        {
            baseColors = new Color[tintRenderers.Length];
            for (int i = 0; i < tintRenderers.Length; i++)
            {
                if (tintRenderers[i] != null && tintRenderers[i].sharedMaterial != null && tintRenderers[i].sharedMaterial.HasProperty("_Color"))
                {
                    baseColors[i] = tintRenderers[i].sharedMaterial.GetColor("_Color");
                }
                else
                {
                    baseColors[i] = Color.white;
                }
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isCycling || !IsPlayer(collision.gameObject))
        {
            return;
        }

        // Only trigger when Dim lands near or above the deck top
        if (collision.transform.position.y >= transform.position.y - 0.15f)
        {
            StartCoroutine(CrumbleRoutine());
        }
    }

    private IEnumerator CrumbleRoutine()
    {
        isCycling = true;

        if (crackSound != null)
        {
            crackSound.Play();
        }

        // Warning phase: tremble & shift toward glowing amber-coral
        float t = 0f;
        while (t < warnDelay)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / warnDelay);
            float jitterX = Mathf.Sin(t * 58f) * shakeAmplitude * (0.4f + k * 0.8f);
            float jitterZ = Mathf.Cos(t * 49f) * shakeAmplitude * (0.4f + k * 0.8f);
            visualRoot.localPosition = baseVisualLocalPos + new Vector3(jitterX, -k * 0.08f, jitterZ);
            ApplyTint(k * (0.65f + 0.35f * Mathf.Sin(t * 28f)));
            yield return null;
        }

        // Detach Dim if somehow parented, disable collider, and drop away
        DetachPlayerChildren();
        if (solidCollider != null)
        {
            solidCollider.enabled = false;
        }

        t = 0f;
        while (t < dropDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dropDuration);
            float ease = k * k;
            visualRoot.localPosition = baseVisualLocalPos + Vector3.down * (ease * dropDistance);
            yield return null;
        }

        // Hide while reforming
        SetRenderersEnabled(false);
        yield return new WaitForSeconds(respawnDelay);

        // Reform smoothly back into position
        ApplyTint(0f);
        visualRoot.localPosition = baseVisualLocalPos + Vector3.down * 0.35f;
        SetRenderersEnabled(true);

        float reformTime = 0.30f;
        t = 0f;
        while (t < reformTime)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / reformTime), 3f);
            visualRoot.localPosition = Vector3.Lerp(baseVisualLocalPos + Vector3.down * 0.35f, baseVisualLocalPos, k);
            yield return null;
        }

        visualRoot.localPosition = baseVisualLocalPos;
        if (solidCollider != null)
        {
            solidCollider.enabled = true;
        }
        isCycling = false;
    }

    private void ApplyTint(float blend)
    {
        if (tintRenderers == null || baseColors == null) return;
        for (int i = 0; i < tintRenderers.Length; i++)
        {
            Renderer r = tintRenderers[i];
            if (r != null && r.material != null && r.material.HasProperty("_Color"))
            {
                r.material.SetColor("_Color", Color.Lerp(baseColors[i], warnColor, Mathf.Clamp01(blend)));
            }
        }
    }

    private void SetRenderersEnabled(bool state)
    {
        if (tintRenderers == null) return;
        for (int i = 0; i < tintRenderers.Length; i++)
        {
            if (tintRenderers[i] != null)
            {
                tintRenderers[i].enabled = state;
            }
        }
    }

    private void DetachPlayerChildren()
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
