using UnityEngine;

/// <summary>
/// Gently breathes scale and color glow on eclipse corona rings, sun-disc relics,
/// and altar sigils so the Trypillian Eclipse Citadel pulses with living solar energy.
/// </summary>
public class Level06EclipsePulseGlow : MonoBehaviour
{
    [SerializeField] private float pulseFrequency = 1.8f;
    [SerializeField] private float scaleAmplitude = 0.04f;
    [SerializeField] private float phaseOffset = 0f;
    [SerializeField] private bool pulseColor;
    [SerializeField] private Color colorA = new Color(1.00f, 0.82f, 0.28f, 1f);
    [SerializeField] private Color colorB = new Color(1.00f, 0.50f, 0.22f, 1f);

    private Vector3 baseScale;
    private Renderer targetRenderer;
    private MaterialPropertyBlock propBlock;

    private void Awake()
    {
        baseScale = transform.localScale;
        if (pulseColor)
        {
            targetRenderer = GetComponent<Renderer>();
            propBlock = new MaterialPropertyBlock();
        }
    }

    private void Update()
    {
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseFrequency + phaseOffset);

        if (scaleAmplitude > 0.0001f)
        {
            float factor = 1f + (wave * 2f - 1f) * scaleAmplitude;
            transform.localScale = baseScale * factor;
        }

        if (pulseColor && targetRenderer != null)
        {
            Color c = Color.Lerp(colorA, colorB, wave);
            targetRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor("_Color", c);
            targetRenderer.SetPropertyBlock(propBlock);
        }
    }
}
