using System;
using UnityEngine;

/// Something stamped on the receipt: it waits its turn, comes down big and stays.
public class Stamp : MonoBehaviour
{
    public float after;
    public Action landed;
    float t;

    void Start() => transform.localScale = Vector3.zero;

    void Update()
    {
        if ((after -= Time.unscaledDeltaTime) > 0f) return;
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.15f);
        transform.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, t * t);
        if (t < 1f) return;
        landed?.Invoke();
        Destroy(this);
    }
}
