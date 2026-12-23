using Mop.Core;
using UnityEngine;

public class GriddleStage : MonoBehaviour
{
    public enum Outcome { None, Flipped, Done, Raw, Burnt }

    const float FlipTime = 0.4f, Rest = 0.08f;

    public Transform view, pancake, spatula;

    public float Needle { get; private set; }
    public int Level { get; private set; }

    int side;
    float flip, wobble, lift, smoke;
    bool serving;

    public void Begin(int level)
    {
        Level = level;
        NewPancake();
    }

    void NewPancake()
    {
        side = 0;
        flip = wobble = lift = Needle = 0f;
        serving = false;
        pancake.localPosition = Vector3.up * Rest;
        pancake.localRotation = Quaternion.identity;
    }

    public Outcome Tick(float dt, bool press)
    {
        wobble = Mathf.MoveTowards(wobble, 0f, dt * 3f);
        lift = Mathf.MoveTowards(lift, 0f, dt * 5f);
        spatula.localPosition = new Vector3(Mathf.Lerp(1.9f, 0.5f, lift), Mathf.Lerp(0f, 0.35f, lift), -0.8f);

        if (flip > 0f)
        {
            flip -= dt / FlipTime;
            float k = 1f - Mathf.Clamp01(flip);
            float from = (side - 1) * 180f;
            pancake.localRotation = Quaternion.Euler(from + k * 180f, 0f, 0f);
            pancake.localPosition = new Vector3(serving ? k * 6f : 0f, Rest + Mathf.Sin(k * Mathf.PI) * 1.5f, 0f);
            if (flip > 0f) return Outcome.None;
            if (!serving)
            {
                Needle = 0f;
                return Outcome.Flipped;
            }
            NewPancake();
            return Outcome.Done;
        }

        Needle += dt / Jobs.NeedleTime;
        pancake.localPosition = new Vector3(Mathf.Sin(Time.time * 50f) * wobble * 0.06f, Rest, 0f);
        if ((smoke -= dt) <= 0f)
        {
            smoke = 0.15f;
            Fx.Steam(transform.position + new Vector3(Random.Range(-0.8f, 0.8f), 0.2f, 0.4f), Needle > 0.85f ? 3 : 1);
        }
        if (Needle >= 1f) return Burn();
        if (!press) return Outcome.None;
        lift = 1f;
        if (Jobs.IsGolden(Needle, Level))
        {
            side++;
            flip = 1f;
            serving = side >= Jobs.SidesPerPancake;
            Sfx.Flip();
            Fx.Sparkle(transform.position + Vector3.up * 0.5f, 8);
            return Outcome.None;
        }
        if (Jobs.IsBurnt(Needle, Level)) return Burn();
        wobble = 1f;
        Sfx.Tick();
        return Outcome.Raw;
    }

    Outcome Burn()
    {
        Fx.Burnt(transform.position + Vector3.up * 0.3f);
        Sfx.Buzzer();
        NewPancake();
        return Outcome.Burnt;
    }
}
