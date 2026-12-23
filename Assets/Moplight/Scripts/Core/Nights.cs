using System;
using System.Collections.Generic;

namespace Mop.Core
{
    public sealed class Plan
    {
        public int venue, night, step, hazards;
        public bool inspector;
        public Job[] jobs = new Job[5];
        public int[] counts = new int[5];
        public int Total { get { int n = 0; foreach (int c in counts) n += c; return n; } }
        public int Slot(Job j) => Array.IndexOf(jobs, j);
    }

    /// Small repeatable generator, so the shift of the day is the same for everybody.
    public sealed class Dice
    {
        uint s;
        public Dice(uint seed) { s = seed * 2654435761u + 97u; if (s == 0) s = 1; for (int i = 0; i < 4; i++) Next(); }
        uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public int Range(int n) => (int)(Next() % (uint)Math.Max(1, n));
        public void Shuffle<T>(IList<T> l) { for (int i = l.Count - 1; i > 0; i--) { int k = Range(i + 1); (l[i], l[k]) = (l[k], l[i]); } }
    }

    public static class Nights
    {
        public const int Venues = 5, PerVenue = 6, Total = Venues * PerVenue;
        public const float Time = 60f;

        /// Which five jobs each night brings. Comes from the place cards in Data.
        public static Job[][] Table { get; private set; }
        public static void Use(Job[][] table) => Table = table;

        static readonly int[] first = { 1, 1, 2, 1, 1, 2, 2, 2, 2, 2, 1, 2 }, every = { 9, 9, 8, 12, 12, 11, 13, 14, 12, 13, 16, 12 }, most = { 3, 3, 5, 3, 3, 4, 4, 4, 4, 4, 3, 4 };

        public static int Count(Job j, int step) => Math.Min(most[(int)j], first[(int)j] + step / every[(int)j]);
        /// How many places of each kind a scene has to have.
        public static int Most(Job j) => j is Job.Collect ? 5 : most[(int)j];

        public static Plan Story(int venue, int night)
        {
            int step = venue * PerVenue + night;
            return Fill(new Plan { venue = venue, night = night, step = step, inspector = night == PerVenue - 1, jobs = (Job[])Table[step].Clone() });
        }

        static Plan Fill(Plan p)
        {
            for (int i = 0; i < 5; i++) p.counts[i] = Count(p.jobs[i], Math.Min(p.step, Total - 1));
            p.hazards = p.step % PerVenue >= 3 ? 4 : p.step % PerVenue >= 1 ? 3 : 2;
            return p;
        }

        /// One more round of an endless shift: always in the same place, always other jobs.
        public static Plan Round(int venue, int round, uint seed)
        {
            var d = new Dice(seed + (uint)round * 31u);
            int step = Math.Min(Total - 1, 2 + round * 2);
            var p = new Plan { venue = venue, night = round, step = step, jobs = (Job[])Table[venue * PerVenue + d.Range(PerVenue)].Clone() };
            Fill(p);
            p.hazards = Math.Min(4, 2 + round / 2);
            return p;
        }

        public static Plan Daily(int day, out string hero)
        {
            var d = new Dice((uint)day);
            var p = Story(d.Range(Venues), d.Range(PerVenue));
            p.inspector = d.Range(3) == 0;
            hero = Heroes.All[d.Range(Heroes.All.Length)].Key;
            return p;
        }

        public static int Stars(int done, int total)
        {
            if (done >= total) return 3;
            float p = done / (float)total;
            return p >= 0.75f ? 2 : p >= 0.5f ? 1 : 0;
        }

        public static int Score(int done, int total, float left) => done * 100 + (done >= total ? (int)Math.Ceiling(Math.Max(0f, left)) * 20 : 0);

        /// The best card for a night: points go one by one where they save the most time.
        public static float Best(Plan p, int points, float gear, Card card)
        {
            card.Clear();
            for (int k = 0; k < points; k++)
            {
                int best = -1; float win = 0f;
                for (int i = 0; i < 5; i++)
                {
                    int l = card[p.jobs[i]];
                    if (l >= Jobs.MaxLevel) continue;
                    float w = p.counts[i] * (Jobs.Seconds(p.jobs[i], l) - Jobs.Seconds(p.jobs[i], l + 1));
                    if (w > win) { win = w; best = i; }
                }
                if (best < 0) break;
                card.Set(p, p.jobs[best], card[p.jobs[best]] + 1, points);
            }
            float sum = 0f;
            for (int i = 0; i < 5; i++) sum += p.counts[i] * Jobs.Seconds(p.jobs[i], card[p.jobs[i]]);
            return sum * gear;
        }
    }

    /// The time card: points to share between the five jobs of the night. It remembers what you gave each job before.
    public sealed class Card
    {
        public readonly int[] levels = new int[Jobs.Count];
        public int this[Job j] => levels[(int)j];

        public int Left(Plan p, int points) { foreach (var j in p.jobs) points -= levels[(int)j]; return points; }

        public void Set(Plan p, Job j, int level, int points)
        {
            int room = Left(p, points) + levels[(int)j];
            levels[(int)j] = Math.Max(0, Math.Min(level, Math.Min(Jobs.MaxLevel, room)));
        }

        /// Takes points away until what is left fits tonight.
        public void Fit(Plan p, int points)
        {
            while (Left(p, points) < 0)
            {
                int top = 0;
                for (int i = 1; i < 5; i++) if (levels[(int)p.jobs[i]] > levels[(int)p.jobs[top]]) top = i;
                levels[(int)p.jobs[top]]--;
            }
        }

        public void Clear() => Array.Clear(levels, 0, levels.Length);
    }
}
