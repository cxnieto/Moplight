using UnityEngine;

public class Spot : MonoBehaviour
{
    public Job job;
    public GameObject mess;
    public Transform marker;
    public bool station;

    public bool Active { get; private set; }
    public float Held { get; set; }

    float markerHeight;

    void Awake() => markerHeight = marker.localPosition.y;

    public void SetActive(bool on)
    {
        Active = on;
        Held = 0f;
        if (mess) mess.SetActive(on);
        marker.gameObject.SetActive(on);
    }

    void Update()
    {
        if (!Active) return;
        marker.localPosition = new Vector3(marker.localPosition.x, markerHeight + Mathf.Sin(Time.time * 4f + transform.position.x) * 0.08f, marker.localPosition.z);
        marker.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
        if (mess && job == Job.Tidy) mess.transform.localRotation = Quaternion.Euler(0f, Held > 0f ? Mathf.Sin(Time.time * 40f) * 4f : 0f, 0f);
    }
}
