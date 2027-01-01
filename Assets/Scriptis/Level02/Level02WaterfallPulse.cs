using UnityEngine;
/// <summary>
/// Soft vertical stretch for waterfall ribbons so the river looks like it is
/// pouring off the cliff lip instead of reading as a frozen card.
/// </summary>
public class Level02WaterfallPulse : MonoBehaviour
{
    [SerializeField] private float pulseAmplitude = 0.08f;
    [SerializeField] private float pulseFrequency = 2.1f;
    [SerializeField] private float phaseOffset = 0f;
    private Vector3 baseScale;
    private void Awake()
    {
        baseScale = transform.localScale;
    }
    private void Update()
    {
        float s = 1f + Mathf.Sin((Time.time + phaseOffset) * pulseFrequency) * pulseAmplitude;
        transform.localScale = new Vector3(baseScale.x, baseScale.y, baseScale.z * s);
    }
}