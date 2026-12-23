using System;

namespace Mop.Core
{
    public enum Job { Collect, TakeOut, Tidy, Dishes, Cook, Mop, Windows, Restock, Serve, Plants, Fuses, Critters }

    /// What you do at the spot: hold, tap many times, rub while walking, stop on green, copy arrows, run after it, or go to its own close-up.
    public enum How { Hold, Tap, Rub, Fill, Arrows, Chase, Sink, Griddle }

    public static class Jobs
    {
        public const int Count = 12, MaxLevel = 5;

        public static readonly string[] Titles = { "Collect", "Take out", "Tidy", "Dishes", "Cook", "Mop", "Windows", "Restock", "Serve", "Water", "Fuses", "Mice" };
        public static readonly string[] Prompts = { "Hold: tie up bag", "Hold: throw it in", "Hold: clear up", "Wash dishes", "Cook pancakes", "Hold and walk: mop", "Tap fast: wipe", "Hold: stock shelf", "Hold: serve", "Hold, let go on green", "Copy the arrows", "Run into it" };

        public static How Way(Job j, bool together) => j switch
        {
            Job.Dishes => together ? How.Tap : How.Sink,
            Job.Cook => together ? How.Fill : How.Griddle,
            Job.Mop => How.Rub,
            Job.Windows => How.Tap,
            Job.Plants => How.Fill,
            Job.Fuses => How.Arrows,
            Job.Critters => How.Chase,
            _ => How.Hold
        };

        public static float HoldTime(Job j, int level) => j switch
        {
            Job.Collect => 2.4f - 0.36f * level,
            Job.TakeOut => 2f - 0.3f * level,
            Job.Tidy => 3.6f - 0.5f * level,
            Job.Restock => 2.4f - 0.36f * level,
            Job.Serve => 1.5f - 0.22f * level,
            _ => 1f
        };

        public static int Taps(int level) => 15 - 2 * level;
        public static float Metres(int level) => 7f - 1.1f * level;
        public static int Arrows(int level) => 8 - level;
        public static float Escape(int level) => 5.4f - 0.55f * level;
        public static float FillWidth(int level) => 0.14f + 0.05f * level;
        public const float FillTime = 1.5f, FillCenter = 0.72f;
        public static bool Filled(float f, int level) => Math.Abs(f - FillCenter) <= FillWidth(level) * 0.5f;

        public static int Scrubs(int level) => 12 - 2 * level;
        public const int GrimePerPlate = 3, SidesPerPancake = 2;
        public const float NeedleTime = 2.2f, GoldenCenter = 0.7f;
        public static float GoldenWidth(int level) => 0.1f + 0.04f * level;
        public static bool IsGolden(float needle, int level) => Math.Abs(needle - GoldenCenter) <= GoldenWidth(level) * 0.5f;
        public static bool IsBurnt(float needle, int level) => needle > GoldenCenter + GoldenWidth(level) * 0.5f;

        /// A bag in your hands gets in the way of work that needs both.
        public static int Level(Job j, int level, bool bag) => bag && j is Job.Tidy or Job.Cook && bag ? level / 2 : level;

        /// The number on the card and the words that go with it.
        public static (string format, float value) Effect(Job j, int level) => j switch
        {
            Job.Dishes => ("{0} scrubs per stain", Scrubs(level)),
            Job.Cook => ("golden zone {0}%", (float)Math.Round(GoldenWidth(level) * 100f)),
            Job.Mop => ("{0} steps per puddle", (float)Math.Round(Metres(level) * 1.5f)),
            Job.Windows => ("{0} wipes per window", Taps(level)),
            Job.Plants => ("green zone {0}%", (float)Math.Round(FillWidth(level) * 100f)),
            Job.Fuses => ("{0} arrows per box", Arrows(level)),
            Job.Critters => ("mice run at {0}%", (float)Math.Round(Escape(level) / Escape(0) * 100f)),
            _ => ("{0} s each", (float)Math.Round(HoldTime(j, level), 1))
        };

        /// About how long one takes, walking included. Used to check that every night can be finished.
        public static float Seconds(Job j, int level) => j switch
        {
            Job.Collect => HoldTime(j, level) + 1.1f,
            Job.TakeOut => HoldTime(j, level) + 5.6f,
            Job.Dishes => Scrubs(level) * GrimePerPlate * 0.5f / 11f + 1.4f,
            Job.Cook => SidesPerPancake * (NeedleTime * GoldenCenter + 0.4f) + 0.5f + (5 - level) * 0.25f,
            Job.Mop => Metres(level) / 3.6f + 1.1f,
            Job.Windows => Taps(level) / 7f + 1.3f,
            Job.Restock => HoldTime(j, level) + 2.6f,
            Job.Serve => HoldTime(j, level) + 2.2f,
            Job.Plants => FillTime * FillCenter + 1.2f + (5 - level) * 0.2f,
            Job.Fuses => Arrows(level) / 4f + 1.5f,
            Job.Critters => 1.4f + 5f / (6.4f - Escape(level) + 1f),
            _ => HoldTime(j, level) + 1.1f
        };
    }
}
