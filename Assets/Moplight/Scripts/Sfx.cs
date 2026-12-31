using UnityEngine;

public static class Sfx
{
    const int Rate = 44100;
    static readonly AudioSource[] voices = new AudioSource[8];
    static AudioSource source, music, last;
    static int voice;
    static AudioClip squeak, pickup, dishes, thud, ding, fanfare, tick, beep, go, buzzer, click, step, flip, horn, stamp, slip, eek;
    public static float Volume
    {
        get => PlayerPrefs.GetFloat("Moplight.Volume", 0.8f);
        set { PlayerPrefs.SetFloat("Moplight.Volume", value); foreach (var v in voices) v.volume = value; }
    }

    public static float Music
    {
        get => PlayerPrefs.GetFloat("Moplight.Music", 0.6f);
        set => PlayerPrefs.SetFloat("Moplight.Music", value);
    }

    static float Tone(float t, float f) => Mathf.Sin(t * Mathf.PI * 2f * f);

    static void Ensure()
    {
        if (source) return;
        var holder = new GameObject("Sfx");
        Object.DontDestroyOnLoad(holder);
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = holder.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
            voices[i].volume = Volume;
        }
        source = voices[0];
        holder.AddComponent<Ticker>().tick = Turn;
        var rng = new System.Random(3);
        float Noise() => (float)rng.NextDouble() * 2f - 1f;

        squeak = Make(0.12f, (t, k) => Tone(t, 1800f + 500f * Tone(t, 23f)) * Mathf.Sin(k * Mathf.PI) * 0.1f);
        pickup = Make(0.14f, (t, k) => Tone(t, Mathf.Lerp(380f, 760f, k)) * (1f - k) * 0.2f);
        dishes = Make(0.35f, (t, k) => (Tone(t, 2100f) + Tone(t, 3170f) * 0.7f + Tone(t, 4400f) * 0.4f) * Mathf.Exp(-k * 9f) * 0.12f
                                       + (k > 0.25f ? (Tone(t, 2600f) + Tone(t, 3900f) * 0.6f) * Mathf.Exp(-(k - 0.25f) * 12f) * 0.1f : 0f));
        thud = Make(0.25f, (t, k) => (Tone(t, Mathf.Lerp(110f, 50f, k)) + Noise() * 0.3f * Mathf.Exp(-k * 20f)) * Mathf.Exp(-k * 8f) * 0.5f);
        ding = Make(0.6f, (t, k) => (Tone(t, k < 0.2f ? 880f : 1318.5f) + 0.3f * Tone(t, 2637f)) * Mathf.Exp(-k * 4f) * 0.2f);
        fanfare = Make(1.4f, (t, k) =>
        {
            float[] notes = { 523.3f, 659.3f, 784f, 1046.5f };
            int i = Mathf.Min(3, (int)(k * 6f));
            float env = i == 3 ? Mathf.Exp(-(k - 0.5f) * 4f) : Mathf.Exp(-(k * 6f - i) * 3f);
            return (Tone(t, notes[i]) + 0.3f * Tone(t, notes[i] * 2f)) * env * 0.22f;
        });
        tick = Make(0.06f, (t, k) => Tone(t, 1600f) * (1f - k) * 0.15f);
        beep = Make(0.2f, (t, k) => Tone(t, 587.3f) * (1f - k) * 0.25f);
        go = Make(0.5f, (t, k) => (Tone(t, 1174.7f) + 0.4f * Tone(t, 880f)) * (1f - k) * 0.22f);
        buzzer = Make(0.8f, (t, k) => Mathf.Sign(Tone(t, 140f)) * Mathf.Min(1f, (1f - k) * 4f) * 0.12f);
        step = Make(0.06f, (t, k) => (Tone(t, 190f) * 0.5f + Noise() * 0.5f) * (1f - k) * (1f - k) * 0.06f);
        flip = Make(0.3f, (t, k) => (Tone(t, Mathf.Lerp(300f, 1100f, k)) * 0.6f + Noise() * 0.25f) * Mathf.Sin(k * Mathf.PI) * 0.2f);
        horn = Make(0.5f, (t, k) => (Mathf.Sign(Tone(t, 392f)) + Mathf.Sign(Tone(t, 494f))) * Mathf.Min(1f, (1f - k) * 6f) * 0.09f);
        stamp = Make(0.16f, (t, k) => (Tone(t, Mathf.Lerp(180f, 70f, k)) + Noise() * 0.4f * Mathf.Exp(-k * 14f)) * Mathf.Exp(-k * 6f) * 0.4f);
        slip = Make(0.4f, (t, k) => Tone(t, Mathf.Lerp(900f, 260f, k * k)) * Mathf.Sin(k * Mathf.PI) * 0.16f);
        eek = Make(0.22f, (t, k) => Tone(t, 2300f + 700f * Mathf.Sin(k * 9f)) * Mathf.Sin(k * Mathf.PI) * 0.1f);
        music = holder.AddComponent<AudioSource>();
        last = holder.AddComponent<AudioSource>();
        music.loop = last.loop = true;
        music.playOnAwake = last.playOnAwake = false;
        click = Make(0.05f, (t, k) => Tone(t, 1400f) * (1f - k) * 0.15f);
    }

    /// Changes the record; the same one only changes speed.
    public static void Song(AudioClip clip, float pitch)
    {
        Ensure();
        if (music.clip == clip && music.isPlaying) { music.pitch = pitch; return; }
        (last, music) = (music, last);
        music.clip = clip;
        music.pitch = pitch;
        music.volume = 0f;
        music.Play();
    }

    /// One record goes out while the other comes in, and both go down on a break.
    static void Turn()
    {
        float d = Time.unscaledDeltaTime * 0.9f;
        music.volume = Mathf.MoveTowards(music.volume, Music * 0.7f * (Time.timeScale > 0f ? 1f : 0.4f), d);
        if (!last.isPlaying) return;
        last.volume = Mathf.MoveTowards(last.volume, 0f, d);
        if (last.volume <= 0f) last.Stop();
    }

    static AudioClip Make(float seconds, System.Func<float, float, float> f)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = f(i / (float)Rate, i / (float)n);
        var clip = AudioClip.Create("sfx", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(AudioClip clip, float jitter = 0f)
    {
        Ensure();
        // each sound on its own voice, so that a squeak does not bend a bell
        source = voices[voice = (voice + 1) % voices.Length];
        source.pitch = 1f + Random.Range(-jitter, jitter);
        source.PlayOneShot(clip);
    }

    public static void Init() => Ensure();
    public static void Squeak() { Ensure(); Play(squeak, 0.15f); }
    public static void Pickup() { Ensure(); Play(pickup, 0.05f); }
    public static void Dishes() { Ensure(); Play(dishes, 0.05f); }
    public static void Thud() { Ensure(); Play(thud, 0.08f); }
    public static void Ding() { Ensure(); Play(ding); }
    public static void Fanfare() { Ensure(); Play(fanfare); }
    public static void Tick() { Ensure(); Play(tick); }
    public static void Beep() { Ensure(); Play(beep); }
    public static void Go() { Ensure(); Play(go); }
    public static void Buzzer() { Ensure(); Play(buzzer); }
    public static void Click() { Ensure(); Play(click); }
    public static void Step() { Ensure(); Play(step, 0.2f); }
    public static void Flip() { Ensure(); Play(flip, 0.05f); }
    public static void Horn() { Ensure(); Play(horn, 0.05f); }
    public static void Stamp() { Ensure(); Play(stamp, 0.05f); }
    public static void Slip() { Ensure(); Play(slip, 0.05f); }
    public static void Eek() { Ensure(); Play(eek, 0.1f); }
}
