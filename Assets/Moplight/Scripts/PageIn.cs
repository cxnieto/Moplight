using UnityEngine;

/// Brings a page in: it fades and drops into place, also while the shift is stopped.
[RequireComponent(typeof(CanvasGroup))]
public class PageIn : MonoBehaviour
{
    const float Seconds = 0.16f;
    CanvasGroup all;
    float t;

    void Awake() { all = GetComponent<CanvasGroup>(); Show(); }

    void Update()
    {
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / Seconds);
        Show();
        if (t >= 1f) Destroy(this);
    }

    void Show()
    {
        float k = 1f - (1f - t) * (1f - t);
        all.alpha = k;
        ((RectTransform)transform).anchoredPosition = new Vector2(0f, 40f * (1f - k));
    }
}
