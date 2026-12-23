using UnityEngine;

public class Traffic : MonoBehaviour
{
    public Transform[] cars;
    public float length = 1.85f;
    public float Pace { get; set; } = 1f;
    public float[] lanes;
    public float edge = 19f, minSpeed = 6f, maxSpeed = 9.5f;

    float[] speeds, waits;
    int running;

    void Awake()
    {
        running = cars.Length;
        speeds = new float[cars.Length];
        waits = new float[cars.Length];
        for (int i = 0; i < cars.Length; i++)
        {
            Launch(i);
            cars[i].position += cars[i].right * (edge * 2f * i / cars.Length);
        }
    }

    void Launch(int i)
    {
        int lane = i % lanes.Length;
        bool right = lane == 0;
        cars[i].SetPositionAndRotation(new Vector3(right ? -edge : edge, 0f, lanes[lane]), Quaternion.Euler(0f, right ? 0f : 180f, 0f));
        speeds[i] = Random.Range(minSpeed, maxSpeed);
        waits[i] = Random.Range(0.4f, 2.2f);
    }

    public void Open(int count)
    {
        running = Mathf.Min(count, cars.Length);
        for (int i = 0; i < cars.Length; i++) cars[i].gameObject.SetActive(i < running);
    }

    void Update()
    {
        for (int i = 0; i < running; i++)
        {
            if ((waits[i] -= Time.deltaTime) > 0f) continue;
            cars[i].position += cars[i].right * (speeds[i] * Pace * Time.deltaTime);
            if (Mathf.Abs(cars[i].position.x) > edge + 0.5f) Launch(i);
        }
    }

    public bool Hits(Vector3 p)
    {
        foreach (var c in cars)
        {
            if (!c.gameObject.activeSelf) continue;
            Vector3 d = p - c.position;
            if (Mathf.Abs(d.x) < length && Mathf.Abs(d.z) < 0.8f) return true;
        }
        return false;
    }
}
