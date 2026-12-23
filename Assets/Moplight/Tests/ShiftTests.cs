using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Mop.Core;

public class ShiftTests
{
    [OneTimeSetUp]
    public void Open() => Sample.Use();

    static IEnumerable<Plan> Story() { for (int s = 0; s < Nights.Total; s++) yield return Nights.Story(s / 6, s % 6); }

    [Test]
    public void EveryNightHasFiveJobs()
    {
        foreach (var p in Story())
        {
            Assert.AreEqual(5, p.jobs.Distinct().Count(), p.step.ToString());
            Assert.AreEqual(p.Slot(Job.Collect) >= 0, p.Slot(Job.TakeOut) >= 0);
            if (p.Slot(Job.Collect) >= 0) Assert.AreEqual(p.counts[p.Slot(Job.Collect)], p.counts[p.Slot(Job.TakeOut)]);
            Assert.AreEqual(p.night == 5, p.inspector);
        }
        Assert.AreEqual(12, Story().SelectMany(p => p.jobs).Distinct().Count());
    }

    [Test]
    public void EveryNightCanBeFinished()
    {
        var card = new Card();
        foreach (var p in Story())
        {
            float gear = 1f - 0.012f * p.step / 3f, t = Nights.Best(p, 11 + p.step / 12, gear, card);
            Assert.Less(t, 57f, $"night {p.step} takes {t}");
        }
    }

    [Test]
    public void NightsGetHarder()
    {
        var card = new Card();
        float first = Nights.Best(Nights.Story(0, 0), 10, 1f, card), last = Nights.Best(Nights.Story(4, 5), 10, 1f, card);
        Assert.Greater(last, first * 1.25f);
        for (int j = 0; j < Jobs.Count; j++) for (int s = 1; s < Nights.Total; s++) Assert.GreaterOrEqual(Nights.Count((Job)j, s), Nights.Count((Job)j, s - 1));
    }

    [Test]
    public void EveryPointHelps()
    {
        for (int j = 0; j < Jobs.Count; j++)
            for (int l = 1; l <= Jobs.MaxLevel; l++)
            {
                Assert.Less(Jobs.Seconds((Job)j, l), Jobs.Seconds((Job)j, l - 1), ((Job)j).ToString());
                Assert.AreNotEqual(Jobs.Effect((Job)j, l).value, Jobs.Effect((Job)j, l - 1).value);
                Assert.Greater(Jobs.HoldTime((Job)j, l), 0.2f);
            }
    }

    [Test]
    public void TheCardNeverGivesMoreThanItHas()
    {
        var p = Nights.Story(0, 0);
        var c = new Card();
        foreach (var j in p.jobs) c.Set(p, j, 5, 10);
        Assert.AreEqual(0, c.Left(p, 10));
        Assert.AreEqual(5, c[p.jobs[0]]);
        Assert.AreEqual(0, c[p.jobs[2]]);
        c.Set(p, p.jobs[0], -3, 10);
        Assert.AreEqual(5, c.Left(p, 10));
        for (int i = 0; i < c.levels.Length; i++) c.levels[i] = 5;
        c.Fit(p, 10);
        Assert.AreEqual(0, c.Left(p, 10));
        Assert.AreEqual(2, p.jobs.Min(j => c[j]));
    }

    [Test]
    public void ABagOnlySlowsTwoHandedJobs()
    {
        Assert.AreEqual(2, Jobs.Level(Job.Tidy, 5, true));
        Assert.AreEqual(5, Jobs.Level(Job.Tidy, 5, false));
        Assert.AreEqual(5, Jobs.Level(Job.Collect, 5, true));
        Assert.AreEqual(5, Jobs.Level(Job.Cook, 5, false));
    }

    [Test]
    public void PancakesAndPlantsHaveAGoodMoment()
    {
        for (int l = 0; l <= 5; l++)
        {
            Assert.IsTrue(Jobs.IsGolden(Jobs.GoldenCenter, l));
            Assert.IsTrue(Jobs.IsBurnt(0.95f, l));
            Assert.IsFalse(Jobs.IsGolden(0.3f, l));
            Assert.IsTrue(Jobs.Filled(Jobs.FillCenter, l));
            Assert.IsFalse(Jobs.Filled(0.98f, l));
            Assert.Greater(Jobs.FillWidth(l) * Jobs.FillTime, 0.19f);
        }
    }

    [Test]
    public void StarsAndScore()
    {
        Assert.AreEqual(3, Nights.Stars(8, 8));
        Assert.AreEqual(2, Nights.Stars(6, 8));
        Assert.AreEqual(1, Nights.Stars(4, 8));
        Assert.AreEqual(0, Nights.Stars(3, 8));
        Assert.AreEqual(800 + 5 * 20, Nights.Score(8, 8, 4.2f));
        Assert.AreEqual(700, Nights.Score(7, 8, 30f));
    }

    [Test]
    public void OneNightOpensTheNext()
    {
        var p = new Profile();
        Assert.IsTrue(p.Open(0));
        Assert.IsFalse(p.Open(1));
        Assert.AreEqual(0, p.Reached);
        for (int i = 0; i < 7; i++) p.stars[i] = 1;
        Assert.AreEqual(7, p.Reached);
    }

    [Test]
    public void GearCostsAndCounts()
    {
        var p = new Profile { tips = 1000 };
        Assert.IsTrue(p.Buy(3));
        Assert.AreEqual(850, p.tips);
        Assert.AreEqual(12, p.Points);
        Assert.IsTrue(p.Buy(3));
        Assert.IsTrue(p.Buy(3));
        Assert.IsFalse(p.Buy(3));
        Assert.AreEqual(14, p.Points);
        p.tips = 10;
        Assert.IsFalse(p.Buy(0));
        p.gear[5] = 3;
        Assert.Less(p.Load(0.5f), 0.8f);
        p.hero = "scoop";
        Assert.AreEqual(0f, p.Slip);
    }

    [Test]
    public void AGoodPlayerFillsTheLockerNearTheEnd()
    {
        var p = new Profile();
        foreach (var n in Story()) p.Earn(p.Tips(Nights.Score(n.Total, n.Total, 6f), 3));
        int all = Enumerable.Range(0, 8).Sum(g => Enumerable.Range(0, 3).Sum(l => Locker.Price(g, l)));
        Assert.Greater(p.earned, all / 4);
        Assert.Less(p.earned, all);
    }

    [Test]
    public void TheShiftOfTheDayIsTheSameForEverybody()
    {
        var venues = new HashSet<int>();
        for (int d = 20260101; d < 20260160; d++)
        {
            var a = Nights.Daily(d, out string h);
            var b = Nights.Daily(d, out string k);
            Assert.AreEqual((a.venue, a.night, a.inspector, h), (b.venue, b.night, b.inspector, k));
            venues.Add(a.venue);
        }
        Assert.AreEqual(5, venues.Count);
    }

    [Test]
    public void TheNightShiftNeverRunsOut()
    {
        for (int r = 0; r < 40; r++)
        {
            var p = Nights.Round(r % 5, r, 7);
            Assert.AreEqual(5, p.jobs.Distinct().Count());
            Assert.IsTrue(p.counts.All(c => c > 0));
            Assert.AreEqual(r % 5, p.venue);
        }
    }

    [Test]
    public void FeatsUnlockOnce()
    {
        Assert.AreEqual(32, Feats.All.Length);
        Assert.AreEqual(32, Feats.All.Select(f => f.Name).Distinct().Count());
        var p = new Profile { shifts = 1 };
        Assert.AreEqual(1, Feats.Check(p).Count);
        Assert.AreEqual(0, Feats.Check(p).Count);
    }
}
