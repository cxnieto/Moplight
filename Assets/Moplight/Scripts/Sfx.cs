using UnityEngine;

public static class Sfx
{
    const int Rate = 44100;
    static AudioSource source, music;
    static AudioClip squeak, pickup, dishes, thud, ding, fanfare, tick, beep, go, buzzer, click, step, flip, horn, stamp;
    static float volume = 1f;

    public static float Volume
    {
        get => volume;
        set
        {
            volume = Mathf.Clamp01(value);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat("Moplight.Volume", volume);
        }
    }

    static float Tone(float t, float f) => Mathf.Sin(t * Mathf.PI * 2f * f);

    static void Ensure()
    {
        if (source) return;
        var holder = new GameObject("Sfx");
        Object.DontDestroyOnLoad(holder);
        source = holder.AddComponent<AudioSource>();
        source.playOnAwake = false;
        volume = PlayerPrefs.GetFloat("Moplight.Volume", 0.8f);
        AudioListener.volume = volume;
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
        music = holder.AddComponent<AudioSource>();
        music.clip = Diner();
        music.loop = true;
        music.volume = 0.5f;
        click = Make(0.05f, (t, k) => Tone(t, 1400f) * (1f - k) * 0.15f);
    }

    static AudioClip Diner()
    {
        const float beat = 60f / 132f;
        int[] roots = { 0, 0, 5, 0, 7, 5, 0, 7 };
        int[] walk = { 0, 4, 7, 9 };
        var rng = new System.Random(11);
        int n = (int)(roots.Length * 4 * beat * Rate);
        var data = new float[n];
        float Note(int semis, float octave) => octave * Mathf.Pow(2f, semis / 12f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate, b = t / beat;
            int bar = (int)(b / 4f) % roots.Length, inBar = (int)b % 4;
            float k = b - (int)b;
            float bass = Note(roots[bar] + walk[inBar], 98f);
            float v = (Tone(t, bass) + 0.4f * Tone(t, bass * 2f)) * Mathf.Exp(-k * 3f) * 0.2f;
            float swing = k < 0.66f ? -1f : (k - 0.66f) / 0.34f;
            if (swing >= 0f)
                foreach (int c in new[] { 4, 7, 10 }) v += Tone(t, Note(roots[bar] + c, 392f)) * Mathf.Exp(-swing * 4f) * 0.035f;
            float hat = inBar % 2 == 1 ? k : swing >= 0f ? swing : 1f;
            v += ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-hat * 22f) * 0.035f;
            data[i] = v;
        }
        var clip = AudioClip.Create("diner", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static void Music(float pitch)
    {
        Ensure();
        music.pitch = pitch;
        if (!music.isPlaying) music.Play();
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
}
