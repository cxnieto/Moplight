using UnityEngine;

public class Chore : MonoBehaviour
{
    public ChoreKind kind;
    public GameObject mess;
    public Transform marker;
    public Transform chair;
    public Vector3 downPosition, downEuler, upPosition, upEuler;

    public bool Active { get; private set; }
    public float Progress => Shift.HoldTime(kind) <= 0f ? 0f : held / Shift.HoldTime(kind);

    float held, flip = 1f, markerHeight;
    Collider chairCollider;

    void Awake()
    {
        if (chair) chairCollider = chair.GetComponent<Collider>();
        if (marker) markerHeight = marker.localPosition.y;
    }

    public void Arm()
    {
        Active = true;
        held = 0f;
        if (mess) mess.SetActive(true);
        if (marker) marker.gameObject.SetActive(true);
        if (chair) SetChair(0f);
    }

    public void Disarm()
    {
        Active = false;
        held = 0f;
        if (mess) mess.SetActive(false);
        if (marker) marker.gameObject.SetActive(false);
        if (chair) SetChair(1f);
    }

    public bool Work(float dt)
    {
        held += dt;
        if (mess && kind != ChoreKind.Chair)
        {
            float k = 1f - Mathf.Clamp01(Progress);
            mess.transform.localScale = Vector3.Lerp(Vector3.zero, Vector3.one, 0.25f + k * 0.75f);
        }
        return held >= Shift.HoldTime(kind);
    }

    public void ResetHold()
    {
        held = 0f;
        if (mess && kind != ChoreKind.Chair) mess.transform.localScale = Vector3.one;
    }

    public void Complete()
    {
        Active = false;
        held = 0f;
        if (marker) marker.gameObject.SetActive(false);
        if (mess)
        {
            mess.SetActive(false);
            mess.transform.localScale = Vector3.one;
        }
        if (chair) flip = 0f;
    }

    void SetChair(float t)
    {
        flip = t;
        chair.localPosition = Vector3.Lerp(downPosition, upPosition, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.6f;
        chair.localRotation = Quaternion.Slerp(Quaternion.Euler(downEuler), Quaternion.Euler(upEuler), t);
        if (chairCollider) chairCollider.enabled = t < 0.5f;
    }

    void Update()
    {
        if (marker && Active)
        {
            marker.localPosition = new Vector3(marker.localPosition.x, markerHeight + Mathf.Sin(Time.time * 4f + transform.position.x) * 0.08f, marker.localPosition.z);
            marker.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
        }
        if (chair && !Active && flip < 1f) SetChair(Mathf.MoveTowards(flip, 1f, Time.deltaTime * 3.5f));
    }
}
