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
            me = PlayerPrefs.HasKey(Key) ? JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key)) : new Profile();
            // whoever played the ten nights of version 2 keeps the diner they had opened
            if (!PlayerPrefs.HasKey(Key)) for (int i = 0, n = Mathf.Min(PlayerPrefs.GetInt("Moplight.NightV2", 1) - 1, 6); i < n; i++) me.stars[i] = 1;
            return me;
        }
    }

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
