using UnityEngine;

public enum Hands { None, Bag, Crate, Plate }

/// The body of whoever is on shift: walks, carries things over the head and slips on what nobody mopped.
[RequireComponent(typeof(CharacterController), typeof(Doll))]
public class Crumbs : MonoBehaviour
{
    [SerializeField] float speed = 6.4f;
    [SerializeField, Tooltip("Bag, crate, plate")] GameObject[] loads;

    CharacterController body;
    Vector3 velocity, slide;
    float slip;

    public Doll Doll { get; private set; }
    public int Player { get; set; }
    public bool CanMove { get; set; }
    public float Pace { get; set; } = 1f;
    public float Slow { get; set; } = 1f;
    public Hands Hands { get; private set; }
    public bool Slipping => slip > 0f;
    public Vector3 Facing => Doll.Facing;
    public float Speed => velocity.magnitude;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        Doll = GetComponent<Doll>();
        Take(Hands.None);
    }

    public void Place(Vector3 at)
    {
        body.enabled = false;
        transform.position = at;
        body.enabled = true;
        velocity = Vector3.zero;
        slip = 0f;
        Doll.Turn();
    }

    public void Take(Hands what)
    {
        Hands = what;
        for (int i = 0; i < loads.Length; i++) loads[i].SetActive((int)what == i + 1);
    }

    public void Slip(float seconds)
    {
        if (seconds <= 0f) return;
        slip = seconds;
        slide = velocity.normalized * 7.5f;
    }

    void Update()
    {
        if ((slip -= Time.deltaTime) > 0f) velocity = slide * Mathf.Clamp01(slip * 2f + 0.3f);
        else
        {
            Vector2 m = CanMove ? Controls.Move(Player) : Vector2.zero;
            velocity = Vector3.MoveTowards(velocity, new Vector3(m.x, 0f, m.y) * (speed * Pace * Slow), Time.deltaTime * 55f);
        }
        body.Move((velocity + Vector3.down * 3f) * Time.deltaTime);
        if (Doll.Walk(velocity, Hands != Hands.None, slip > 0f ? Mathf.Sin(slip * 30f) * 16f : 0f)) Sfx.Step();
        foreach (var l in loads) l.transform.localPosition = new Vector3(0f, (1.42f + Doll.Bob) * Doll.Stretch, 0f);
    }
}
