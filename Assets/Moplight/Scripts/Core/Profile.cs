using System;
using System.Collections.Generic;

namespace Mop.Core
{
    [Serializable] public sealed class Hero { public string Key, Name, Text; public int Stars; }
    [Serializable] public sealed class Gear { public string Name, Text; public int Price; }

    public static class Heroes
    {
        public static Hero[] All { get; private set; }
        public static void Use(Hero[] all) => All = all;
        public static Hero Of(string key) => Array.Find(All, h => h.Key == key) ?? All[0];
    }

    public static class Locker
    {
        public const int Levels = 3;
        public static Gear[] All { get; private set; }
        public static void Use(Gear[] all) => All = all;
        public static int Price(int gear, int owned) => All[gear].Price * (owned + 1);
    }

    [Serializable]
    public sealed class Profile
    {
        public int[] stars = new int[Nights.Total], best = new int[Nights.Total], gear = new int[8], cards = new int[Jobs.Count], done = new int[Jobs.Count];
        public int tips, earned, spent, shifts, clean, hits, slips, burnt, perfectPancakes, inspections, strikes, endlessBest, endlessRounds, dailies, dailyDay, dailyBest, together, fastest;
        public string hero = "crumbs";
        public List<string> feats = new List<string>(), played = new List<string>();

        public int Stars { get { int n = 0; foreach (int s in stars) n += s; return n; } }
        public bool Open(int step) => step % Nights.PerVenue == 0 ? step == 0 || stars[step - 1] > 0 : stars[step - 1] > 0;
        public int Reached { get { int n = 0; while (n + 1 < Nights.Total && Open(n + 1)) n++; return n; } }

        public Hero Hero => Heroes.Of(hero);
        public int Points => 10 + gear[3] + (hero == "crumbs" ? 1 : 0);
        public float Speed => (1f + 0.05f * gear[0]) * (hero == "kernel" ? 1.08f : 1f);
        public float Hold => (1f - 0.07f * gear[1]) * (hero == "nori" ? 0.85f : 1f);
        public float Extra => 2f * gear[2] + (hero == "tako" ? 4f : 0f);
        public float Slip => hero == "scoop" ? 0f : 1f / (1f + gear[4]);
        public float Load(float slow) => slow + (1f - slow) * 0.17f * gear[5];
        public float Traffic => 1f - 0.08f * gear[7];
        public int Tips(int score, int stars) => (int)Math.Round((score / 40f + stars * 10f) * (1f + 0.1f * gear[6]) * (hero == "donna" ? 1.25f : 1f));

        public bool Buy(int i)
        {
            if (gear[i] >= Locker.Levels || tips < Locker.Price(i, gear[i])) return false;
            tips -= Locker.Price(i, gear[i]);
            spent += Locker.Price(i, gear[i]);
            gear[i]++;
            return true;
        }

        public void Earn(int n) { tips += n; earned += n; }
    }

    public sealed class Feat { public string Name, Text; public Func<Profile, (int have, int need)> Look; }

    public static class Feats
    {
        static Feat F(string name, string text, int need, Func<Profile, int> have) => new Feat { Name = name, Text = text, Look = p => (Math.Min(need, have(p)), need) };
        static int Sum(int[] a) { int n = 0; foreach (int v in a) n += v; return n; }
        static int Venue(Profile p, int v) { int n = 0; for (int i = 0; i < Nights.PerVenue; i++) n += p.stars[v * Nights.PerVenue + i]; return n; }

        public static readonly Feat[] All =
        {
            F("First night", "Finish a shift", 1, p => p.shifts), F("Spotless", "Finish every job in a shift", 1, p => p.clean), F("Regular", "Finish 25 shifts", 25, p => p.shifts), F("Part of the furniture", "Finish 80 shifts", 80, p => p.shifts),
            F("Diner keys", "Get a star on every night at the diner", 6, p => Lit(p, 0)), F("Park keys", "Get a star on every night at the park", 6, p => Lit(p, 1)), F("Cinema keys", "Get a star on every night at the cinema", 6, p => Lit(p, 2)), F("Ship keys", "Get a star on every night on the ship", 6, p => Lit(p, 3)), F("Station keys", "Get a star on every night at the station", 6, p => Lit(p, 4)),
            F("Shining diner", "Get all 18 stars at the diner", 18, p => Venue(p, 0)), F("Constellation", "Get all 90 stars", 90, p => p.Stars), F("Half the sky", "Get 45 stars", 45, p => p.Stars),
            F("Bag man", "Take out 40 bags", 40, p => p.done[1]), F("Table manners", "Tidy 100 places", 100, p => p.done[2]), F("Dishpan hands", "Wash 50 plates", 50, p => p.done[3]), F("Golden", "Flip 60 sides on golden", 60, p => p.perfectPancakes), F("Mop light", "Mop 80 puddles", 80, p => p.done[5]), F("Clear view", "Wipe 60 windows", 60, p => p.done[6]), F("Stocked", "Fill 60 shelves", 60, p => p.done[7]), F("Coming through", "Serve 80 plates", 80, p => p.done[8]), F("Green thumb", "Water 60 plants", 60, p => p.done[9]), F("Let there be light", "Fix 30 fuse boxes", 30, p => p.done[10]), F("House cat", "Catch 60 mice", 60, p => p.done[11]),
            F("Passed", "Pass an inspection", 1, p => p.inspections), F("By the book", "Pass 5 inspections", 5, p => p.inspections), F("Ten to spare", "Finish with 10 seconds left", 10, p => p.fastest), F("Overtime", "Reach round 5 of the night shift", 5, p => p.endlessRounds), F("Daily bread", "Play 7 shifts of the day", 7, p => p.dailies),
            F("Two mops", "Finish 5 shifts together", 5, p => p.together), F("Full locker", "Buy every piece of gear", 24, p => Sum(p.gear)), F("Look both ways", "Get hit 20 times", 20, p => p.hits), F("Staff photo", "Finish a shift with everybody", 6, p => p.played.Count)
        };

        static int Lit(Profile p, int v) { int n = 0; for (int i = 0; i < Nights.PerVenue; i++) if (p.stars[v * Nights.PerVenue + i] > 0) n++; return n; }

        public static List<Feat> Check(Profile p)
        {
            var l = new List<Feat>();
            foreach (var f in All) { var (have, need) = f.Look(p); if (have >= need && !p.feats.Contains(f.Name)) { p.feats.Add(f.Name); l.Add(f); } }
            return l;
        }
    }
}
