using NUnit.Framework;

public class ShiftTests
{
    const float BagTrip = 6.5f, Walking = 8f, SecondsPerScrub = 0.1f;

    static float Estimate(int night, TimeCard card)
    {
        float t = Walking + Shift.Count(Job.Collect, night) * BagTrip;
        foreach (Job job in new[] { Job.Collect, Job.TakeOut, Job.Tidy })
            t += Shift.Count(job, night) * Shift.HoldTime(job, card[job]);
        t += Shift.Count(Job.Dishes, night) * Shift.GrimePerPlate * Shift.Scrubs(card[Job.Dishes]) * SecondsPerScrub;
        t += Shift.Count(Job.Cook, night) * Shift.SidesPerPancake * Shift.NeedleTime * Shift.GoldenCenter;
        return t;
    }

    static TimeCard Card(params int[] levels) => TimeCard.Load(string.Join(",", levels));

    [Test]
    public void LaterNightsNeverHaveLessWork()
    {
        for (int n = 1; n < Shift.MaxNight; n++) Assert.LessOrEqual(Shift.Total(n), Shift.Total(n + 1));
    }

    [Test]
    public void EveryBagCollectedHasToBeTakenOut()
    {
        for (int n = 1; n <= Shift.MaxNight; n++) Assert.AreEqual(Shift.Count(Job.Collect, n), Shift.Count(Job.TakeOut, n));
    }

    [Test]
    public void LastNightNeedsAGoodTimeCard()
    {
        Assert.Greater(Estimate(Shift.MaxNight, new TimeCard()), Shift.RoundTime);
        Assert.Less(Estimate(Shift.MaxNight, Card(0, 0, 5, 5, 0)), Shift.RoundTime);
    }

    [Test]
    public void FirstNightIsForgiving()
    {
        Assert.Less(Estimate(1, new TimeCard()), Shift.RoundTime * 0.75f);
    }

    [Test]
    public void CardNeverSpendsMoreThanTenPoints()
    {
        var card = new TimeCard();
        for (int i = 0; i < Shift.JobCount; i++) card.Set((Job)i, 9);
        Assert.AreEqual(0, card.Left);
        Assert.AreEqual(TimeCard.MaxLevel, card[Job.Collect]);
        Assert.AreEqual(0, card[Job.Tidy]);
        card.Set(Job.Collect, 2);
        Assert.AreEqual(3, card.Left);
    }

    [Test]
    public void CardSurvivesSavingAndBadData()
    {
        var card = Card(1, 2, 3, 4, 0);
        Assert.AreEqual(card.Save(), TimeCard.Load(card.Save()).Save());
        Assert.AreEqual(TimeCard.Points, TimeCard.Load("x,,").Left);
        Assert.AreEqual(TimeCard.Points, TimeCard.Load(null).Left);
    }

    [Test]
    public void TrashHalvesTidyAndCookOnly()
    {
        Assert.AreEqual(2, Shift.Effective(Job.Tidy, 5, true));
        Assert.AreEqual(2, Shift.Effective(Job.Cook, 4, true));
        Assert.AreEqual(5, Shift.Effective(Job.Dishes, 5, true));
        Assert.AreEqual(5, Shift.Effective(Job.Tidy, 5, false));
    }

    [Test]
    public void PointsAlwaysHelp()
    {
        for (int l = 0; l < TimeCard.MaxLevel; l++)
        {
            foreach (Job job in new[] { Job.Collect, Job.TakeOut, Job.Tidy }) Assert.Less(Shift.HoldTime(job, l + 1), Shift.HoldTime(job, l));
            Assert.Less(Shift.Scrubs(l + 1), Shift.Scrubs(l));
            Assert.Greater(Shift.GoldenWidth(l + 1), Shift.GoldenWidth(l));
        }
        Assert.Greater(Shift.HoldTime(Job.Tidy, TimeCard.MaxLevel), 0f);
        Assert.Greater(Shift.Scrubs(TimeCard.MaxLevel), 0);
    }

    [TestCase(10, 10, 3)]
    [TestCase(8, 10, 2)]
    [TestCase(5, 10, 1)]
    [TestCase(4, 10, 0)]
    public void Stars(int done, int total, int expected) => Assert.AreEqual(expected, Shift.Stars(done, total));

    [Test]
    public void TrafficGrowsWithTheNights()
    {
        Assert.AreEqual(2, Shift.Cars(1));
        Assert.AreEqual(4, Shift.Cars(Shift.MaxNight));
    }

    [Test]
    public void TimeBonusOnlyWhenEverythingIsDone()
    {
        Assert.AreEqual(500, Shift.Score(5, 6, 30f));
        Assert.AreEqual(600 + 30 * 20, Shift.Score(6, 6, 30f));
    }
}
