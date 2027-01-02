using UnityEngine;

/// <summary>Tracks the three solar weak points and opens the arena on a full trial clear.</summary>
public class Level08BossSentinel : MonoBehaviour
{
    [SerializeField] private int requiredHits = 3;
    [SerializeField] private GameObject[] disableOnDefeat;
    [SerializeField] private AudioSource hitSound;
    [SerializeField] private AudioSource defeatSound;
    [SerializeField] private GameObject victoryLabel;

    private bool[] hitFlags;

    public bool IsDefeated { get; private set; }
    public int HitCount { get; private set; }

    private void Awake()
    {
        hitFlags = new bool[Mathf.Max(1, requiredHits)];
    }

    public void RegisterHit(int index)
    {
        if (IsDefeated || hitFlags == null || index < 0 || index >= hitFlags.Length || hitFlags[index])
        {
            return;
        }

        hitFlags[index] = true;
        HitCount++;
        if (hitSound != null)
        {
            hitSound.Play();
        }

        if (Level08HudController.Instance != null)
        {
            Level08HudController.Instance.ShowPopup(
                "SOLAR CORE HIT " + HitCount + "/" + requiredHits,
                new Color(1.0f, 0.82f, 0.32f, 1.0f),
                1.25f);
        }

        if (HitCount < requiredHits)
        {
            return;
        }

        IsDefeated = true;
        if (disableOnDefeat != null)
        {
            for (int i = 0; i < disableOnDefeat.Length; i++)
            {
                if (disableOnDefeat[i] != null)
                {
                    disableOnDefeat[i].SetActive(false);
                }
            }
        }
        if (victoryLabel != null)
        {
            victoryLabel.SetActive(true);
        }
        if (defeatSound != null)
        {
            defeatSound.Play();
        }
        if (Level08HudController.Instance != null)
        {
            Level08HudController.Instance.ShowPopup(
                "SOLAR CORE SENTINEL DEFEATED!",
                new Color(1.0f, 0.88f, 0.38f, 1.0f),
                3.2f);
        }
    }
}
