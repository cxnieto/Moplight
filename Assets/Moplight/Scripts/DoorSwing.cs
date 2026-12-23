using UnityEngine;

public class DoorSwing : MonoBehaviour
{
    public Transform target;
    public float range = 2.2f;

    float angle, side = 1f;

    void Update()
    {
        if (!target) { var c = FindAnyObjectByType<Crumbs>(); if (!c) return; target = c.transform; }
        Vector3 to = target.position - transform.parent.position;
        bool near = to.sqrMagnitude < range * range;
        if (near && Mathf.Abs(angle) < 2f) side = to.z > 0f ? 1f : -1f;
        float goal = near ? 100f * side : 0f;
        angle = Mathf.Lerp(angle, goal, 1f - Mathf.Exp(-Time.deltaTime * 9f));
        transform.localRotation = Quaternion.Euler(0f, angle, 0f);
    }
}
