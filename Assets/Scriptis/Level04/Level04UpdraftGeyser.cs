using UnityEngine;

/// <summary>
/// Vertical wind geyser column that lifts Dim upward to elevated cavern ledges.
/// Also gently animates rising visual wind ring meshes inside the column.
/// </summary>
public class Level04UpdraftGeyser : MonoBehaviour
{
    [Header("Updraft Physics")]
    [SerializeField] private float targetLiftSpeed = 7.6f;
    [SerializeField] private float liftAcceleration = 34f;
    [SerializeField] private float maxUpSpeed = 9.0f;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource updraftSound;
    [SerializeField] private float sfxCooldown = 0.8f;

    [Header("Visual Wind Rings (Optional)")]
    [SerializeField] private Transform[] windRings;
    [SerializeField] private float ringRiseHeight = 4.6f;
    [SerializeField] private float ringSpeed = 2.6f;

    private float nextAllowedSfxTime;

    private void Update()
    {
        if (windRings == null || windRings.Length == 0)
        {
            return;
        }

        float count = windRings.Length;
        for (int i = 0; i < windRings.Length; i++)
        {
            Transform ring = windRings[i];
            if (ring == null) continue;

            float phase = Mathf.Repeat((Time.time * (ringSpeed / Mathf.Max(0.5f, ringRiseHeight))) + (i / count), 1f);
            float y = 0.25f + phase * ringRiseHeight;
            ring.localPosition = new Vector3(0f, y, 0f);
            float pulseScale = Mathf.Lerp(0.85f, 1.32f, phase);
            ring.localScale = new Vector3(pulseScale, pulseScale, 0.28f);
            ring.localRotation = Quaternion.Euler(90f, (Time.time * 110f) + i * 90f, 0f);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other.gameObject)) return;

        if (updraftSound != null && Time.time >= nextAllowedSfxTime)
        {
            updraftSound.Play();
            nextAllowedSfxTime = Time.time + sfxCooldown;
        }

        Rigidbody rb = other.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic && rb.velocity.y < 2.5f)
        {
            rb.velocity = new Vector3(rb.velocity.x, Mathf.Max(rb.velocity.y, 4.2f), rb.velocity.z);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (!IsPlayer(other.gameObject)) return;

        Rigidbody rb = other.GetComponent<Rigidbody>();
        if (rb == null || rb.isKinematic) return;

        float newY = Mathf.MoveTowards(rb.velocity.y, targetLiftSpeed, liftAcceleration * Time.fixedDeltaTime);
        newY = Mathf.Min(newY, maxUpSpeed);
        rb.velocity = new Vector3(rb.velocity.x, newY, rb.velocity.z);
    }

    private static bool IsPlayer(GameObject obj)
    {
        return obj.CompareTag("Player") || obj.name == "Player" || obj.name == "DimPlayer";
    }
}
