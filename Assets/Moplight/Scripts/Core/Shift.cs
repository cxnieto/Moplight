using UnityEngine;

public enum ChoreKind { Wipe, Mop, Dishes, Trash, Chair }

public static class Shift
{
    public const float RoundTime = 90f;
    public const int MaxNight = 10;

    public static int Count(ChoreKind kind, int night)
    {
        night = Mathf.Clamp(night, 1, MaxNight);
        return kind switch
        {
            ChoreKind.Wipe => Mathf.Min(1 + night, 6),
            ChoreKind.Mop => Mathf.Min(night, 5),
            ChoreKind.Dishes => Mathf.Min(1 + night / 2, 5),
            ChoreKind.Trash => Mathf.Min(1 + night / 3, 3),
            _ => Mathf.Min(2 + night, 8)
        };
    }

    public static int Total(int night)
    {
        int sum = 0;
        foreach (ChoreKind k in System.Enum.GetValues(typeof(ChoreKind))) sum += Count(k, night);
        return sum;
    }

    public static float HoldTime(ChoreKind kind) => kind switch
    {
        ChoreKind.Wipe => 0.9f,
        ChoreKind.Mop => 1.3f,
        _ => 0f
    };

    public static bool Carried(ChoreKind kind) => kind is ChoreKind.Dishes or ChoreKind.Trash;

    public static int Stars(int done, int total)
    {
        if (total <= 0 || done >= total) return 3;
        float p = done / (float)total;
        return p >= 0.75f ? 2 : p >= 0.5f ? 1 : 0;
    }

    public static int Score(int done, float timeLeft, bool allDone) =>
        done * 100 + (allDone ? Mathf.CeilToInt(Mathf.Max(0f, timeLeft)) * 20 : 0);

    public static string Label(ChoreKind kind) => kind switch
    {
        ChoreKind.Wipe => "Wipe tables",
        ChoreKind.Mop => "Mop spills",
        ChoreKind.Dishes => "Dishes to sink",
        ChoreKind.Trash => "Trash out",
        _ => "Chairs up"
    };

    public static string Verb(ChoreKind kind) => kind switch
    {
        ChoreKind.Wipe => "WIPE",
        ChoreKind.Mop => "MOP",
        ChoreKind.Dishes => "PICK UP DISHES",
        ChoreKind.Trash => "PICK UP TRASH",
        _ => "CHAIR UP"
    };
}
