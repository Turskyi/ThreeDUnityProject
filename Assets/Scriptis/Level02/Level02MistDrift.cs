using UnityEngine;
/// <summary>
/// Slow horizontal drift used for the morning river mist banks so the Trypillian
/// Riverlands always feels alive.
/// </summary>
public class Level02MistDrift : MonoBehaviour
{
    [SerializeField] private Vector3 driftVector = new Vector3(0.35f, 0f, 0.1f);
    [SerializeField] private float bobAmplitude = 0.25f;
    [SerializeField] private float bobFrequency = 0.35f;
    [SerializeField] private float phaseOffset = 0f;
    private Vector3 baseLocalPos;
    private void Awake()
    {
        baseLocalPos = transform.localPosition;
    }
    private void Update()
    {
        float t = Time.time + phaseOffset;
        transform.localPosition = baseLocalPos
            + driftVector * Mathf.Sin(t * 0.22f) * 0.85f
            + Vector3.up * (Mathf.Sin(t * bobFrequency * Mathf.PI * 2f) * bobAmplitude);
    }
}