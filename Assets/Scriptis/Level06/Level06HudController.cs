using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Level06HudController : MonoBehaviour
{
    public static Level06HudController Instance { get; private set; }

    [Header("HUD References")]
    [SerializeField] private Text zoneTitleText;
    [SerializeField] private Text popupText;
    [SerializeField] private Text popupShadowText;
    [SerializeField] private RectTransform popupRoot;

    [Header("Initial Banner")]
    [SerializeField] private string initialZoneTitle = "Zone 1 · Eclipse Gateway Terrace";
    [SerializeField] private string openingPopup = "TRYPILLIAN ECLIPSE CITADEL";
    [SerializeField] private Color openingPopupColor = new Color(1.00f, 0.82f, 0.36f, 1f);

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
            ShowPopup(openingPopup, openingPopupColor, 2.8f);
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
            popupShadowText.color = new Color(0.08f, 0.03f, 0.14f, 0.95f);
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float scale;
            if (t < 0.14f)
            {
                float k = t / 0.14f;
                scale = Mathf.Lerp(0.45f, 1.15f, 1f - Mathf.Pow(1f - k, 3f));
            }
            else if (t < 0.24f)
            {
                float k = (t - 0.14f) / 0.10f;
                scale = Mathf.Lerp(1.15f, 1.0f, k);
            }
            else
            {
                scale = 1.0f + Mathf.Sin(elapsed * 7.0f) * 0.025f;
            }

            float rise = Mathf.Lerp(0f, 36f, Mathf.Pow(t, 0.8f));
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
            sc.a = alpha * 0.95f;
            popupShadowText.color = sc;
        }
    }
}
