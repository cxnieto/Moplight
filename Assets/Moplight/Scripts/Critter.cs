using UnityEngine;

/// A mouse: looks for crumbs until somebody comes close, and then it runs.
public class Critter : MonoBehaviour
{
    [SerializeField] SpriteRenderer face;
    [SerializeField] Texture2D sheet;
    [SerializeField] Rect room = new(-6.2f, -3.4f, 12.4f, 5.6f);

    Sprite[] frames;
    Vector3 home, goal, velocity;
    float wait;
    Spot spot;

    public float Escape { get; set; } = 5f;

    void Awake()
    {
        spot = GetComponent<Spot>();
        home = transform.position;
        frames = new[] { Sprite.Create(sheet, new Rect(0, 0, 24, 12), new Vector2(0.5f, 0f), 26f), Sprite.Create(sheet, new Rect(24, 0, 24, 12), new Vector2(0.5f, 0f), 26f) };
    }

    void OnEnable() { transform.position = goal = home; }

    Vector3 Any() => new(Random.Range(room.xMin, room.xMax), 0f, Random.Range(room.yMin, room.yMax));

    public void Run(Vector3 from, float dt)
    {
        if (!spot.Active) return;
        var away = transform.position - from;
        away.y = 0f;
        bool scared = away.magnitude < 3f;
        if (scared && (wait <= 0f || (goal - transform.position).magnitude < 0.4f))
        {
            wait = 0.5f;
            float best = -1f;
            for (int i = 0; i < 7; i++)
            {
                var p = Any();
                float d = (p - from).magnitude + Vector3.Dot((p - transform.position).normalized, away.normalized) * 3f;
                if (d > best && !Blocked(p)) { best = d; goal = p; }
            }
        }
        else if (!scared && (goal - transform.position).magnitude < 0.3f && wait <= -1f) { goal = Any(); wait = Random.Range(0.4f, 1.2f); if (Blocked(goal)) goal = transform.position; }
        wait -= dt;
        var to = goal - transform.position;
        to.y = 0f;
        velocity = to.magnitude < 0.15f ? Vector3.zero : to.normalized * (scared ? Escape : 1.6f);
        transform.position += velocity * dt;
        bool go = velocity.sqrMagnitude > 0.1f;
        face.sprite = frames[go && (int)(Time.time * (scared ? 16f : 8f)) % 2 == 1 ? 1 : 0];
        if (go) face.flipX = velocity.x < 0f;
    }

    bool Blocked(Vector3 p) => Physics.Linecast(transform.position + Vector3.up * 0.3f, p + Vector3.up * 0.3f) || Physics.CheckSphere(p + Vector3.up * 0.4f, 0.25f);
}
