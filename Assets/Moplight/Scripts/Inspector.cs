using UnityEngine;

/// Mr. Dill. Walks from mess to mess and writes down the ones that are still there.
[RequireComponent(typeof(Doll))]
public class Inspector : MonoBehaviour
{
    public const int Strikes = 4;
    const float Pace = 2.1f, Patience = 3.6f, Writing = 5f;

    readonly System.Collections.Generic.HashSet<Spot> noted = new();
    Doll doll;
    Spot goal;
    float look, rest;

    public int Notes { get; private set; }
    public float Looking => goal && look > 0f ? look / Patience : 0f;
    public Vector3 Top => transform.position + Vector3.up * 2.9f;

    void Awake() => doll = GetComponent<Doll>();

    public void Begin(Texture2D sheet, Vector3 at)
    {
        gameObject.SetActive(true);
        doll.Wear(sheet);
        transform.position = at;
        noted.Clear();
        goal = null;
        Notes = 0;
        look = 0f;
        rest = 9f;
        doll.Walk(Vector3.zero, false);
    }

    /// True when he writes one down.
    public bool Tick(Spot[] spots, float dt)
    {
        if ((rest -= dt) > 0f) { doll.Walk(Vector3.zero, false); return false; }
        if (goal && !goal.Active) { goal = null; look = 0f; }
        if (!goal)
        {
            float best = float.MaxValue;
            foreach (var s in spots)
            {
                if (!s.Active || noted.Contains(s) || s.source || s.job is Mop.Core.Job.Critters or Mop.Core.Job.Dishes or Mop.Core.Job.Cook || s.transform.position.z > 4f) continue;
                float d = (s.transform.position - transform.position).sqrMagnitude;
                if (d < best) { best = d; goal = s; }
            }
            if (!goal) { doll.Walk(Vector3.zero, false); return false; }
        }
        var to = goal.transform.position + Vector3.right * 0.9f - transform.position;
        to.y = 0f;
        if (to.magnitude > 0.2f)
        {
            transform.position += to.normalized * (Pace * dt);
            doll.Walk(to.normalized * Pace, false);
            return false;
        }
        doll.Walk(Vector3.zero, false);
        if ((look += dt) < Patience) return false;
        noted.Add(goal);
        goal = null;
        look = 0f;
        rest = Writing;
        Notes++;
        return true;
    }
}
