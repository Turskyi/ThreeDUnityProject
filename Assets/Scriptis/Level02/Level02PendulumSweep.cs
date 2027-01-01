using UnityEngine;
/// <summary>
/// Wraps this transform between anchorA and anchorB and back again.
/// Used by the Trypillian Riverlands builder for sweeping rotating temple-gantry
/// bars: the raw Rotate script only spins constant-speed arms, while a pendulums
/// sweep gives a readable, dodgeable rhythm on narrow terraces.
/// </summary>
public class Level02PendulumSweep : MonoBehaviour
{
    [SerializeField] private float swingAngle = 42f;
    [SerializeField] private float swingFrequency = 0.42f;
    [SerializeField] private float phaseOffset = 0f;
    private Quaternion baseLocalRot;
    private void Awake()
    {
        baseLocalRot = transform.localRotation;
    }
    private void Update()
    {
        float a = Mathf.Sin((Time.time + phaseOffset) * swingFrequency * Mathf.PI * 2f) * swingAngle;
        transform.localRotation = baseLocalRot * Quaternion.Euler(0f, a, 0f);
    }
}