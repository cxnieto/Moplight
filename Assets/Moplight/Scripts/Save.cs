using Mop.Core;
using UnityEngine;

public static class Save
{
    const string Key = "Moplight.Profile";
    static Profile me;

    public static Profile Me
    {
        get
        {
            if (me != null) return me;
            me = Read();
            // whoever played the ten nights of version 2 keeps the diner they had opened
            if (!PlayerPrefs.HasKey(Key)) for (int i = 0, n = Mathf.Min(PlayerPrefs.GetInt("Moplight.NightV2", 1) - 1, 6); i < n; i++) me.stars[i] = 1;
            return me;
        }
    }

    /// A profile that cannot be read starts again instead of keeping the door closed.
    static Profile Read()
    {
        try
        {
            var p = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key));
            var fresh = new Profile();
            if (p != null && p.stars?.Length == fresh.stars.Length && p.best?.Length == fresh.best.Length && p.gear?.Length == fresh.gear.Length && p.cards?.Length == fresh.cards.Length && p.done?.Length == fresh.done.Length) return p;
        }
        catch (System.ArgumentException e) { Debug.LogWarning("Could not read the profile: " + e.Message); }
        return new Profile();
    }

    /// Follows the screen, or runs at 120 at most.
    public static bool Sync { get => PlayerPrefs.GetInt("Moplight.Sync", 1) == 1; set { PlayerPrefs.SetInt("Moplight.Sync", value ? 1 : 0); Pace(); } }
    public static void Pace() { QualitySettings.vSyncCount = Sync ? 1 : 0; Application.targetFrameRate = 120; }

    static Card card;
    public static Card Card
    {
        get
        {
            if (card != null) return card;
            card = new Card();
            System.Array.Copy(Me.cards, card.levels, card.levels.Length);
            return card;
        }
    }

    public static void Write() { if (card != null) System.Array.Copy(card.levels, Me.cards, card.levels.Length); PlayerPrefs.SetString(Key, JsonUtility.ToJson(Me)); PlayerPrefs.Save(); }
    public static void Clear() { me = new Profile(); card = null; Write(); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { me = null; card = null; }
}
