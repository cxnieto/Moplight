using UnityEngine;

public class CamRig : MonoBehaviour
{
    public Transform target;
    public Vector3 inside = new(0f, 10.5f, -8.2f), street = new(0f, 13f, -4.6f), menuFocus = new(-1.5f, 0f, 0.5f);
    public float doorZ = 4.1f;
    public bool follow;

    Camera view;
    Transform stage;
    Vector3 focus;
    float outside, shake;

    void Awake() => view = GetComponent<Camera>();

    public void Cut(Transform to)
    {
        stage = to;
        if (!to) focus = target.position;
    }

    public void Shake(float amount) => shake = Mathf.Max(shake, amount);

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        shake = Mathf.MoveTowards(shake, 0f, dt * 1.5f);
        Vector3 jitter = Random.insideUnitSphere * shake * 0.4f;
        if (stage)
        {
            transform.SetPositionAndRotation(stage.position + jitter, stage.rotation);
            view.fieldOfView = 38f;
            return;
        }
        Vector3 wanted = follow ? target.position : menuFocus;
        wanted.x = Mathf.Clamp(wanted.x, -3.5f, 5f);
        wanted.z = Mathf.Clamp(wanted.z, -0.9f, 8.5f) + outside * 1.6f;
        wanted.y = 0f;
        focus = Vector3.Lerp(focus, wanted, 1f - Mathf.Exp(-dt * 7f));
        outside = Mathf.MoveTowards(outside, follow && target.position.z > doorZ - 0.6f ? 1f : 0f, dt * 3.5f);
        Vector3 offset = Vector3.Lerp(inside, street, Mathf.SmoothStep(0f, 1f, outside));
        transform.SetPositionAndRotation(focus + offset + jitter, Quaternion.LookRotation(Vector3.up * 0.6f - offset));
        view.fieldOfView = 40f;
    }
}
