using UnityEngine;

public class DoorSwing : MonoBehaviour
{
    public Transform target;
    public float range = 2.2f;

    float angle, side = 1f;

    void Update()
    {
        // it opens for whoever is closest, and there can be two on shift
        Vector3 to = Vector3.positiveInfinity;
        if (target) to = target.position - transform.parent.position;
        else foreach (var c in Crumbs.Here) { var d = c.transform.position - transform.parent.position; if (!(d.sqrMagnitude >= to.sqrMagnitude)) to = d; }
        bool near = to.sqrMagnitude < range * range;
        if (near && Mathf.Abs(angle) < 2f) side = to.z > 0f ? 1f : -1f;
        float goal = near ? 100f * side : 0f;
        angle = Mathf.Lerp(angle, goal, 1f - Mathf.Exp(-Time.deltaTime * 9f));
        transform.localRotation = Quaternion.Euler(0f, angle, 0f);
    }
}
