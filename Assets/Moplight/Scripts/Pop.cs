using UnityEngine;
using UnityEngine.UI;

/// The points of a job, going up from where it was done.
public class Pop : MonoBehaviour
{
    const float Seconds = 0.9f;
    public Vector3 from;
    public Text label;
    float t;

    void LateUpdate()
    {
        t += Time.deltaTime / Seconds;
        if (t >= 1f || !Camera.main) { Destroy(gameObject); return; }
        transform.position = Camera.main.WorldToScreenPoint(from + Vector3.up * (0.6f + (1f - (1f - t) * (1f - t)) * 1.3f));
        transform.localScale = Vector3.one * (t < 0.15f ? Mathf.Lerp(0.4f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 1f, (t - 0.15f) * 6f));
        var c = label.color;
        label.color = new Color(c.r, c.g, c.b, Mathf.Clamp01((1f - t) * 3f));
    }
}
