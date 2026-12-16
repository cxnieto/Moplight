using UnityEngine;

public enum Job { Collect, TakeOut, Tidy, Dishes, Cook }

public static class Shift
{
    public const float RoundTime = 60f;
    public const int MaxNight = 10, JobCount = 5, GrimePerPlate = 3, SidesPerPancake = 2;
    public const float NeedleTime = 2.2f, GoldenCenter = 0.7f;

    public static int Count(Job job, int night)
    {
        night = Mathf.Clamp(night, 1, MaxNight);
        return job switch
        {
            Job.Collect or Job.TakeOut => night >= 4 ? 2 : 1,
            Job.Tidy => Mathf.Min(1 + (night + 1) / 2, 5),
            Job.Dishes => 1 + (night - 1) / 4,
            _ => night >= 6 ? 2 : 1
        };
    }

    public static int Total(int night)
    {
        int sum = 0;
        for (int i = 0; i < JobCount; i++) sum += Count((Job)i, night);
        return sum;
    }

    public static int Cars(int night) => night >= 8 ? 4 : night >= 4 ? 3 : 2;

    public static bool TrashHurts(Job job) => job is Job.Tidy or Job.Cook;

    public static int Effective(Job job, int level, bool carryingTrash) => carryingTrash && TrashHurts(job) ? level / 2 : level;

    public static float HoldTime(Job job, int level) => job switch
    {
        Job.Collect => 2.4f - 0.36f * level,
        Job.TakeOut => 2f - 0.3f * level,
        Job.Tidy => 4f - 0.55f * level,
        _ => 0f
    };

    public static int Scrubs(int level) => 12 - 2 * level;

    public static float GoldenWidth(int level) => 0.1f + 0.04f * level;

    public static bool IsGolden(float needle, int level) => Mathf.Abs(needle - GoldenCenter) <= GoldenWidth(level) * 0.5f;

    public static bool IsBurnt(float needle, int level) => needle > GoldenCenter + GoldenWidth(level) * 0.5f;

    public static int Stars(int done, int total)
    {
        if (done >= total) return 3;
        float p = done / (float)total;
        return p >= 0.75f ? 2 : p >= 0.5f ? 1 : 0;
    }

    public static int Score(int done, int total, float timeLeft) =>
        done * 100 + (done >= total ? Mathf.CeilToInt(Mathf.Max(0f, timeLeft)) * 20 : 0);

    public static string Title(Job job) => job switch
    {
        Job.Collect => "COLLECT",
        Job.TakeOut => "TAKE OUT",
        Job.Tidy => "TIDY",
        Job.Dishes => "DISHES",
        _ => "COOK"
    };

    public static string Effect(Job job, int level) => job switch
    {
        Job.Dishes => $"{Scrubs(level)} scrubs per stain",
        Job.Cook => $"golden zone {Mathf.RoundToInt(GoldenWidth(level) * 100f)}%",
        Job.Tidy => $"{HoldTime(job, level):0.0} s per table",
        _ => $"{HoldTime(job, level):0.0} s per bag"
    };
}
