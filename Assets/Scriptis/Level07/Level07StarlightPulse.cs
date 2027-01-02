using UnityEngine;

/// <summary>
/// Gently breathes scale and stellar shimmer color on golden starlight crystals,
/// Inuksuk spirit beacons, and cosmic finish stars across the Great Shield Granite Abyss.
/// </summary>
public class Level07StarlightPulse : MonoBehaviour
{
    [SerializeField] private float pulseFrequency = 2.0f;
    [SerializeField] private float scaleAmplitude = 0.045f;
    [SerializeField] private float phaseOffset = 0f;
    [SerializeField] private bool pulseColor;
    [SerializeField] private Color colorA = new Color(1.00f, 0.84f, 0.38f, 1f);
    [SerializeField] private Color colorB = new Color(0.84f, 0.56f, 1.00f, 1f);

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
