using UnityEngine;

public class Level03AmbientMotion : MonoBehaviour
{
    [Header("Bobbing")]
    [SerializeField] private float bobAmplitude = 0f;
    [SerializeField] private float bobFrequency = 1.6f;

    [Header("Rotation")]
    [SerializeField] private Vector3 spinDegreesPerSecond = Vector3.zero;

    [Header("Sway / Wave")]
    [SerializeField] private Vector3 swayEulerAmplitude = Vector3.zero;
    [SerializeField] private float swayFrequency = 1.5f;

    [SerializeField] private float phaseOffset = 0f;

    private Vector3 baseLocalPos;
    private Quaternion baseLocalRot;

    private void Awake()
    {
        baseLocalPos = transform.localPosition;
        baseLocalRot = transform.localRotation;
    }

    private void Update()
    {
        float t = Time.time + phaseOffset;

        if (bobAmplitude > 0.0001f)
        {
            transform.localPosition = baseLocalPos + Vector3.up * (Mathf.Sin(t * bobFrequency) * bobAmplitude);
        }

        if (swayEulerAmplitude.sqrMagnitude > 0.0001f)
        {
            float s = Mathf.Sin(t * swayFrequency);
            transform.localRotation = baseLocalRot * Quaternion.Euler(swayEulerAmplitude * s);
        }
        else if (spinDegreesPerSecond.sqrMagnitude > 0.0001f)
        {
            transform.Rotate(spinDegreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
