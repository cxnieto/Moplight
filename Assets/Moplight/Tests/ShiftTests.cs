using NUnit.Framework;

public class ShiftTests
{
    [Test]
    public void LaterNightsNeverHaveLessWork()
    {
        for (int n = 1; n < Shift.MaxNight; n++)
            Assert.LessOrEqual(Shift.Total(n), Shift.Total(n + 1));
    }

    [Test]
    public void CountsFitTheSpotsInTheDiner()
    {
        Assert.LessOrEqual(Shift.Count(ChoreKind.Wipe, 99), 6);
        Assert.LessOrEqual(Shift.Count(ChoreKind.Mop, 99), 5);
        Assert.LessOrEqual(Shift.Count(ChoreKind.Dishes, 99), 5);
        Assert.LessOrEqual(Shift.Count(ChoreKind.Trash, 99), 3);
        Assert.LessOrEqual(Shift.Count(ChoreKind.Chair, 99), 8);
    }

    [Test]
    public void HardestNightStillFitsTheClock()
    {
        float holdTime = 0f;
        foreach (ChoreKind k in System.Enum.GetValues(typeof(ChoreKind)))
            holdTime += Shift.HoldTime(k) * Shift.Count(k, Shift.MaxNight);
        float walking = Shift.Total(Shift.MaxNight) * 2.2f;
        Assert.Less(holdTime + walking, Shift.RoundTime);
    }

    [TestCase(10, 10, 3)]
    [TestCase(8, 10, 2)]
    [TestCase(5, 10, 1)]
    [TestCase(4, 10, 0)]
    public void Stars(int done, int total, int expected)
    {
        Assert.AreEqual(expected, Shift.Stars(done, total));
    }

    [Test]
    public void TimeBonusOnlyWhenEverythingIsDone()
    {
        Assert.AreEqual(500, Shift.Score(5, 30f, false));
        Assert.AreEqual(500 + 30 * 20, Shift.Score(5, 30f, true));
    }

    [Test]
    public void OnlyDishesAndTrashAreCarried()
    {
        Assert.IsTrue(Shift.Carried(ChoreKind.Dishes));
        Assert.IsTrue(Shift.Carried(ChoreKind.Trash));
        Assert.IsFalse(Shift.Carried(ChoreKind.Wipe));
        Assert.AreEqual(0f, Shift.HoldTime(ChoreKind.Chair));
    }
}
