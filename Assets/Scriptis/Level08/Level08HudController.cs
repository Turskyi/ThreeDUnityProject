using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Compact Level08 zone banner and animated cultural popup HUD.</summary>
public class Level08HudController : MonoBehaviour
{
    public static Level08HudController Instance { get; private set; }

    [Header("HUD References")]
    [SerializeField] private Text zoneTitleText;
    [SerializeField] private Text popupText;
    [SerializeField] private Text popupShadowText;
    [SerializeField] private RectTransform popupRoot;

    [Header("Initial Banner")]
    [SerializeField] private string initialZoneTitle = "Zone 1 - Rift Citadel Gateway";
    [SerializeField] private string openingPopup = "MULTIVERSE TRYZUB CORE";
    [SerializeField] private Color openingPopupColor = new Color(1.0f, 0.84f, 0.36f, 1.0f);

    private Coroutine activePopupRoutine;
    private Vector2 popupBaseAnchoredPos;

    private void Awake()
    {
        Instance = this;
        if (popupRoot != null)
        {
            popupBaseAnchoredPos = popupRoot.anchoredPosition;
        }
        SetPopupAlpha(0.0f);
    }

    private void Start()
    {
        if (!string.IsNullOrEmpty(initialZoneTitle))
        {
            SetZoneTitle(initialZoneTitle);
        }
        if (!string.IsNullOrEmpty(openingPopup))
        {
            ShowPopup(openingPopup, openingPopupColor, 3.0f);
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
        popupText.color = new Color(color.r, color.g, color.b, 1.0f);
        if (popupShadowText != null)
        {
            popupShadowText.text = message;
            popupShadowText.color = new Color(0.08f, 0.03f, 0.14f, 0.95f);
        }

        float elapsed = 0.0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            float scale = t < 0.16f
                ? Mathf.Lerp(0.55f, 1.10f, t / 0.16f)
                : Mathf.Lerp(1.10f, 1.0f, Mathf.Clamp01((t - 0.16f) / 0.12f));
            float rise = Mathf.Lerp(0.0f, 30.0f, Mathf.Pow(t, 0.8f));
            float alpha = t > 0.76f ? 1.0f - (t - 0.76f) / 0.24f : 1.0f;

            if (popupRoot != null)
            {
                popupRoot.anchoredPosition = popupBaseAnchoredPos + Vector2.up * rise;
                popupRoot.localScale = new Vector3(scale, scale, 1.0f);
            }
            SetPopupAlpha(alpha);
            yield return null;
        }

        SetPopupAlpha(0.0f);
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
            Color c = popupShadowText.color;
            c.a = alpha * 0.95f;
            popupShadowText.color = c;
        }
    }
}
