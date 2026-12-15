using UnityEngine;

public class CamFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new(0f, 11f, -8.5f);
    public Vector2 minXZ = new(-4f, -4f), maxXZ = new(4f, 2.5f);
    public Vector3 overview = new(0f, 0f, 0f);
    public bool follow;

    void LateUpdate()
    {
        Vector3 focus = follow && target ? target.position : overview;
        focus.x = Mathf.Clamp(focus.x, minXZ.x, maxXZ.x);
        focus.z = Mathf.Clamp(focus.z, minXZ.y, maxXZ.y);
        Vector3 wanted = focus + (follow ? offset : offset * 1.35f);
        transform.position = Vector3.Lerp(transform.position, wanted, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 5f));
        transform.rotation = Quaternion.LookRotation(-offset.normalized, Vector3.up);
    }
}
