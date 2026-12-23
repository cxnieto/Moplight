using Mop.Core;
using UnityEngine;

/// Somewhere with work to do.
public class Spot : MonoBehaviour
{
    public Job job;
    [Tooltip("Where crates and plates come from")] public bool source;
    [Tooltip("Shown while there is work here, and after it is done")] public GameObject mess, neat;
    public Transform marker;

    public bool Active { get; private set; }
    public float Held { get; set; }
    public int Step { get; set; }
    public int[] Arrows { get; set; }

    float height;

    void Awake() => height = marker.localPosition.y;

    public void SetActive(bool on)
    {
        Active = on;
        Held = 0f;
        Step = 0;
        Arrows = null;
        if (mess) mess.SetActive(on);
        if (neat) neat.SetActive(!on);
        marker.gameObject.SetActive(on);
    }

    public void Point(bool on) { if (marker.gameObject.activeSelf != on) marker.gameObject.SetActive(on); }

    void Update()
    {
        if (!marker.gameObject.activeSelf) return;
        marker.localPosition = new Vector3(marker.localPosition.x, height + Mathf.Sin(Time.time * 4f + transform.position.x) * 0.08f, marker.localPosition.z);
        marker.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
        if (!mess || !Active) return;
        if (job == Job.Tidy) mess.transform.localRotation = Quaternion.Euler(0f, Held > 0f ? Mathf.Sin(Time.time * 40f) * 4f : 0f, 0f);
        if (job is Job.Mop or Job.Windows) mess.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, Held);
    }
}
