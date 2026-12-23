using Mop.Core;
using UnityEngine;

public class SinkStage : MonoBehaviour
{
    const float ScrubDistance = 0.5f, Reach = 0.5f, Rim = 1.45f, Surface = 0.13f;

    public Transform view, plate, sponge;
    public SpriteRenderer[] grime;
    public Texture2D grimeSheet;

    Camera cam;
    Sprite[] shapes;
    readonly float[] rubbed = new float[Jobs.GrimePerPlate];
    int scrubs;
    float slide, squeak;
    Vector3 at, lastMouse;
    bool leaving;

    public float Progress
    {
        get
        {
            float sum = 0f;
            foreach (float r in rubbed) sum += Mathf.Clamp01(r / (scrubs * ScrubDistance));
            return sum / rubbed.Length;
        }
    }

    void Awake()
    {
        cam = Camera.main;
        shapes = new Sprite[3];
        for (int i = 0; i < 3; i++) shapes[i] = Sprite.Create(grimeSheet, new Rect(i * 32, 0, 32, 32), new Vector2(0.5f, 0.5f), 36f);
    }

    public void Begin(int level)
    {
        scrubs = Jobs.Scrubs(level);
        NewPlate();
        at = new Vector3(0.9f, 0f, -0.9f);
        lastMouse = Controls.Pointer;
    }

    void NewPlate()
    {
        leaving = false;
        slide = 1f;
        float turn = Random.value * 360f;
        for (int i = 0; i < grime.Length; i++)
        {
            rubbed[i] = 0f;
            Vector3 p = Quaternion.Euler(0f, turn + i * 120f + Random.Range(-25f, 25f), 0f) * Vector3.forward * Random.Range(0.45f, 0.95f);
            grime[i].transform.localPosition = new Vector3(p.x, Surface, p.z);
            grime[i].transform.localRotation = Quaternion.Euler(90f, Random.value * 360f, 0f);
            grime[i].sprite = shapes[Random.Range(0, shapes.Length)];
            grime[i].color = Color.white;
            grime[i].gameObject.SetActive(true);
        }
    }

    public bool Tick(float dt)
    {
        if (leaving)
        {
            slide = Mathf.MoveTowards(slide, -1f, dt * 4f);
            PlacePlate();
            if (slide > -1f) return false;
            NewPlate();
            return true;
        }
        slide = Mathf.MoveTowards(slide, 0f, dt * 4f);
        PlacePlate();

        Vector3 before = at;
        Vector3 mouse = Controls.Pointer;
        if ((mouse - lastMouse).sqrMagnitude > 0.5f)
        {
            lastMouse = mouse;
            Ray ray = cam.ScreenPointToRay(mouse);
            float t = (transform.position.y + Surface - ray.origin.y) / ray.direction.y;
            at = ray.GetPoint(t) - transform.position;
        }
        Vector2 stick = Controls.Move(0);
        at += new Vector3(stick.x, 0f, stick.y) * (6f * dt);
        at.y = 0f;
        at = Vector3.ClampMagnitude(at, Rim);
        bool pressing = Controls.ClickHeld || Controls.Held(0);
        sponge.localPosition = Vector3.Lerp(sponge.localPosition, at + Vector3.up * (pressing ? Surface : Surface + 0.25f), 1f - Mathf.Exp(-dt * 30f));

        float moved = Mathf.Min(0.5f, (at - before).magnitude);
        if (!pressing || moved < 0.001f) return false;
        bool clean = true;
        for (int i = 0; i < grime.Length; i++)
        {
            float need = scrubs * ScrubDistance;
            if (rubbed[i] < need && Flat(grime[i].transform.localPosition - at) < Reach)
            {
                rubbed[i] += moved;
                grime[i].color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.35f, rubbed[i] / need));
                if ((squeak -= moved) <= 0f)
                {
                    squeak = 0.9f;
                    Sfx.Squeak();
                    Fx.Suds(transform.position + at + Vector3.up * 0.2f, 3);
                }
                if (rubbed[i] >= need)
                {
                    grime[i].gameObject.SetActive(false);
                    Fx.Suds(transform.position + at + Vector3.up * 0.2f, 10);
                    Sfx.Pickup();
                }
            }
            clean &= rubbed[i] >= need;
        }
        if (clean)
        {
            leaving = true;
            Fx.Sparkle(transform.position + Vector3.up * 0.4f, 14);
            Sfx.Dishes();
        }
        return false;
    }

    static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;

    void PlacePlate() => plate.localPosition = new Vector3(slide * 7f, Mathf.Abs(slide) * 0.6f, 0f);
}
