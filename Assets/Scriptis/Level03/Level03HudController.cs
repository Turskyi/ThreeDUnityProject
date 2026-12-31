using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Level03HudController : MonoBehaviour
{
    public static Level03HudController Instance { get; private set; }

    [Header("HUD References")]
    [SerializeField] private Text zoneTitleText;
    [SerializeField] private Text popupText;
    [SerializeField] private Text popupShadowText;
    [SerializeField] private RectTransform popupRoot;

    [Header("Initial Banner")]
    [SerializeField] private string initialZoneTitle = "Zone 1 · Crystal Foothills";
    [SerializeField] private string openingPopup = "AURORA SUN PEAKS";
    [SerializeField] private Color openingPopupColor = new Color(0.45f, 1.0f, 0.82f, 1f);

    private Coroutine activePopupRoutine;
    private Vector2 popupBaseAnchoredPos;

    private void Awake()
    {
        Instance = this;
        if (popupRoot != null)
        {
            popupBaseAnchoredPos = popupRoot.anchoredPosition;
        }
        if (popupText != null)
        {
            SetPopupAlpha(0f);
        }
    }

    private void Start()
    {
        if (!string.IsNullOrEmpty(initialZoneTitle))
        {
            SetZoneTitle(initialZoneTitle);
        }
        if (!string.IsNullOrEmpty(openingPopup))
        {
            ShowPopup(openingPopup, openingPopupColor, 2.5f);
        }
    }

    public void SetZoneTitle(string title)
    {
        if (zoneTitleText != null)
        {
            zoneTitleText.text = title;
        }
    }

    public void ShowPopup(string message, Color color, float duration = 2.6f)
    {
        if (popupText == null || string.IsNullOrEmpty(message))
        {
            return;
        }

        if (activePopupRoutine != null)
        {
            StopCoroutine(activePopupRoutine);
        }
        activePopupRoutine = StartCoroutine(AnimatePopup(message, color, duration));
    }

    private IEnumerator AnimatePopup(string message, Color color, float duration)
    {
        popupText.text = message;
        popupText.color = new Color(color.r, color.g, color.b, 1f);
        if (popupShadowText != null)
        {
            popupShadowText.text = message;
            popupShadowText.color = new Color(0.05f, 0.04f, 0.14f, 0.92f);
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Crisp retro pop-in, hover bob, smooth rise & fade-out
            float scale;
            if (t < 0.14f)
            {
                float k = t / 0.14f;
                scale = Mathf.Lerp(0.45f, 1.18f, 1f - Mathf.Pow(1f - k, 3f));
            }
            else if (t < 0.24f)
            {
                float k = (t - 0.14f) / 0.10f;
                scale = Mathf.Lerp(1.18f, 1.0f, k);
            }
            else
            {
                scale = 1.0f + Mathf.Sin(elapsed * 7.5f) * 0.03f;
            }

            float rise = Mathf.Lerp(0f, 38f, Mathf.Pow(t, 0.8f));
            float alpha = t > 0.72f ? Mathf.InverseLerp(1.0f, 0.72f, t) : 1.0f;

            if (popupRoot != null)
            {
                popupRoot.anchoredPosition = popupBaseAnchoredPos + Vector2.up * rise;
                popupRoot.localScale = new Vector3(scale, scale, 1f);
            }

            SetPopupAlpha(alpha);
            yield return null;
        }

        SetPopupAlpha(0f);
        if (popupRoot != null)
        {
            popupRoot.anchoredPosition = popupBaseAnchoredPos;
            popupRoot.localScale = Vector3.one;
        }
        activePopupRoutine = null;
    }

    private void SetPopupAlpha(float alpha)
    {
        if (popupText != null)
        {
            Color c = popupText.color;
            c.a = alpha;
            popupText.color = c;
        }
        if (popupShadowText != null)
        {
            Color sc = popupShadowText.color;
            sc.a = alpha * 0.92f;
            popupShadowText.color = sc;
        }
    }
}
