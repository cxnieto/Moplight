public class TimeCard
{
    public const int Points = 10, MaxLevel = 5;

    readonly int[] levels = new int[Shift.JobCount];

    public int this[Job job] => levels[(int)job];

    public int Left
    {
        get
        {
            int left = Points;
            foreach (int l in levels) left -= l;
            return left;
        }
    }

    public void Set(Job job, int level)
    {
        int room = Left + levels[(int)job];
        levels[(int)job] = System.Math.Max(0, System.Math.Min(level, System.Math.Min(MaxLevel, room)));
    }

    public void Clear() => System.Array.Clear(levels, 0, levels.Length);

    public string Save() => string.Join(",", levels);

    public static TimeCard Load(string saved)
    {
        var card = new TimeCard();
        string[] parts = (saved ?? "").Split(',');
        for (int i = 0; i < parts.Length && i < Shift.JobCount; i++)
            if (int.TryParse(parts[i], out int level)) card.Set((Job)i, level);
        return card;
    }
}
