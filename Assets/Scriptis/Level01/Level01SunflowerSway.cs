using UnityEngine;
/// <summary>
/// Gentle meadow wind that turns sunflower heads to follow the noon sun.
/// A lightweight alternative to Level03AmbientMotion for rotating flower
/// heads: the stem stays put while the head tracks a swaying sunward arc.
/// </summary>
public class Level01SunflowerSway : MonoBehaviour
{
    [SerializeField] private float swayAmplitude = 7f;
    [SerializeField] private float swaySpeed = 1.1f;
    [SerializeField] private float phaseOffset = 0f;
    [SerializeField] private Vector3 baseEuler = new Vector3(-24f, 0f, 0f);

    private void Start()
    {
        transform.localEulerAngles = baseEuler;
    }

    private void Update()
    {
        float t = Time.time * swaySpeed + phaseOffset;
        float pitch = Mathf.Sin(t) * swayAmplitude;
        float roll = Mathf.Sin(t * 0.63f + 1.3f) * swayAmplitude * 0.45f;
        transform.localEulerAngles = baseEuler + new Vector3(pitch, 0f, roll);
    }
}