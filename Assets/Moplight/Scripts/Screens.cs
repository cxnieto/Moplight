using System;
using UnityEngine;
using UnityEngine.UI;

public class Screens
{
    public readonly RectTransform Menu, Card, Hud, Pause, Results;
    public readonly Text NightButton, VolumeButton, Best, CardNight, PointsLeft, Clock, HudNight, Count, Banner, ResultTitle, ResultNight, ResultTotal, ResultLine, PromptText;
    public readonly PushButton PunchIn, Next;
    public readonly SkillRow[] Rows = new SkillRow[Shift.JobCount];
    public readonly Ticket[] Tickets = new Ticket[Shift.JobCount];
    public readonly Text[] ResultCounts = new Text[Shift.JobCount];
    public readonly Image[] Stars = new Image[3];
    public readonly RectTransform Prompt, Needle, Golden, Burnt;
    public readonly GameObject CarryNote, SinkHint, CookHint, HeatBar, NextObject;
    public readonly Image Ring, ClockFrame;
    public readonly MenuFocus ResultFocus;

    const float BarWidth = 940f;

    public class Actions
    {
        public Action Start, Night, Volume, Quit, ClearCard, Punch, Resume, Retry, Menu, Next;
        public Action<Job, int> SetLevel;
    }

    public Screens(Ui ui, Actions on)
    {
        Menu = ui.Screen("Menu");
        var logo = Resources.Load<Texture2D>("UI/logo");
        ui.Picture(Menu, Ui.Load("UI/logo"), Ui.TopLeft, new Vector2(96f, 70f), new Vector2(760f, 760f * logo.height / logo.width));
        var clockIn = ui.Button(Menu, "CLOCK IN", Ui.TopLeft, new Vector2(114f, 400f), Ui.Pink, Color.white, () => on.Start());
        NightButton = ui.Button(Menu, "", Ui.TopLeft, new Vector2(114f, 530f), Ui.Cyan, Ui.Ink, () => on.Night()).label;
        VolumeButton = ui.Button(Menu, "", Ui.TopLeft, new Vector2(114f, 660f), Ui.Night, Ui.Paper, () => on.Volume()).label;
        ui.Button(Menu, "QUIT", Ui.TopLeft, new Vector2(114f, 790f), Ui.Night, Ui.Paper, () => on.Quit());
        var best = ui.Block(Menu, Ui.TopLeft, new Vector2(114f, 936f), new Vector2(400f, 52f), Ui.Ink, Ui.Ink, 4f, 0f);
        Best = ui.Label(best, "", 28, Ui.Middle, Vector2.zero, Ui.Mustard, false, TextAnchor.MiddleCenter, 400f);
        Menu.gameObject.AddComponent<MenuFocus>().first = clockIn.gameObject;

        Card = ui.Screen("Time card");
        ui.Dim(Card, 0.8f);
        var desk = ui.Box(Card, "Desk", Ui.Middle, Vector2.zero, new Vector2(1920f, 1080f));
        var paper = ui.Block(desk, Ui.TopLeft, new Vector2(90f, 70f), new Vector2(1160f, 940f), Ui.Paper, Ui.Ink);
        ui.Label(paper, "TIME CARD", 76, Ui.TopLeft, new Vector2(50f, 34f), Ui.Ink);
        CardNight = ui.Label(paper, "", 28, Ui.TopLeft, new Vector2(52f, 130f), Ui.Ink, false);
        for (int i = 0; i < Shift.JobCount; i++) Rows[i] = Row(ui, paper, (Job)i, 196f + i * 122f, on);
        ui.Label(paper, "Trash in hand: half speed, and TIDY and COOK drop to half.", 28, Ui.TopLeft, new Vector2(52f, 850f), Ui.Alert, false);
        var machine = ui.Block(desk, Ui.TopLeft, new Vector2(1330f, 70f), new Vector2(500f, 520f), Ui.SteelDark, Ui.Ink);
        ui.Label(machine, "POINTS LEFT", 34, Ui.Top, new Vector2(0f, 46f), Ui.Paper, true, TextAnchor.UpperCenter, 500f);
        var window = ui.Block(machine, Ui.Top, new Vector2(0f, 116f), new Vector2(330f, 200f), Ui.Ink, Ui.Cyan, 8f, 0f);
        PointsLeft = ui.Label(window, "10", 130, Ui.Middle, new Vector2(0f, -2f), Ui.Paper, true, TextAnchor.MiddleCenter, 330f);
        ui.Fill(machine, Ui.Top, new Vector2(0f, 392f), new Vector2(360f, 30f), Ui.Ink);
        ui.Label(machine, "Card goes in here", 24, Ui.Top, new Vector2(0f, 440f), Ui.Paper, false, TextAnchor.UpperCenter, 500f);
        PunchIn = ui.Button(desk, "PUNCH IN", Ui.TopLeft, new Vector2(1380f, 660f), Ui.Pink, Color.white, () => on.Punch());
        ui.Button(desk, "CLEAR CARD", Ui.TopLeft, new Vector2(1380f, 790f), Ui.Night, Ui.Paper, () => on.ClearCard());
        ui.Button(desk, "BACK", Ui.TopLeft, new Vector2(1380f, 920f), Ui.Night, Ui.Paper, () => on.Menu());
        Card.gameObject.AddComponent<MenuFocus>().first = Rows[0].gameObject;

        Hud = ui.Screen("HUD");
        ui.Fill(Hud, Ui.TopLeft, new Vector2(-20f, 34f), new Vector2(1400f, 22f), Ui.Steel, false);
        for (int i = 0; i < Shift.JobCount; i++) Tickets[i] = Ticket.Make(ui, Hud, (Job)i, new Vector2(50f + i * 262f, 52f));
        var clock = ui.Block(Hud, Ui.TopRight, new Vector2(-50f, 44f), new Vector2(234f, 116f), Ui.Ink, Ui.Cyan);
        ClockFrame = clock.GetChild(1).GetComponent<Image>();
        Clock = ui.Label(clock, "", 76, Ui.Middle, new Vector2(0f, -2f), Ui.Paper, true, TextAnchor.MiddleCenter, 250f);
        HudNight = ui.Label(Hud, "", 34, Ui.TopRight, new Vector2(-50f, 184f), Ui.Mustard, true, TextAnchor.UpperCenter, 234f);
        Shade(HudNight);
        Count = ui.Label(Hud, "", 240, Ui.Middle, new Vector2(0f, -20f), Ui.Paper, true, TextAnchor.MiddleCenter);
        Shade(Count);
        Banner = ui.Label(Hud, "", 60, Ui.Middle, new Vector2(0f, -190f), Ui.Mustard, true, TextAnchor.MiddleCenter, 1400f);
        Shade(Banner);
        var note = ui.Block(Hud, Ui.Bottom, new Vector2(0f, -44f), new Vector2(540f, 66f), Ui.Alert, Ui.Ink, 6f, 6f);
        ui.Label(note, "Carrying trash: half speed", 30, Ui.Middle, Vector2.zero, Color.white, false, TextAnchor.MiddleCenter, 540f);
        CarryNote = note.gameObject;

        Prompt = ui.Box(Hud, "Prompt", Vector2.zero, Vector2.zero, Vector2.zero);
        var ring = ui.Picture(Prompt, Ui.Load("UI/ring"), Ui.Middle, new Vector2(0f, -66f), new Vector2(84f, 84f));
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.color = Ui.Mustard;
        Ring = ring;
        var bubble = ui.Block(Prompt, Ui.Middle, Vector2.zero, new Vector2(330f, 54f), Ui.Ink, Ui.Ink, 4f, 0f);
        ui.Fill(bubble, Ui.TopLeft, new Vector2(6f, 5f), new Vector2(46f, 44f), Ui.Paper);
        ui.Label(bubble, "E", 32, Ui.TopLeft, new Vector2(6f, 6f), Ui.Ink, true, TextAnchor.UpperCenter, 46f);
        PromptText = ui.Label(bubble, "", 28, Ui.TopLeft, new Vector2(68f, 7f), Ui.Paper, false);

        SinkHint = ui.Screen("Sink hints").gameObject;
        SinkHint.transform.SetParent(Hud, false);
        ui.KeyHint(SinkHint.transform, "Click", "Hold and rub the stains off", Ui.Bottom, new Vector2(-230f, -44f));
        ui.KeyHint(SinkHint.transform, "Q", "Leave the sink", Ui.Bottom, new Vector2(330f, -44f));
        CookHint = ui.Screen("Cook hints").gameObject;
        CookHint.transform.SetParent(Hud, false);
        ui.KeyHint(CookHint.transform, "Space", "Flip on golden", Ui.Bottom, new Vector2(-190f, -36f));
        ui.KeyHint(CookHint.transform, "Q", "Leave the griddle", Ui.Bottom, new Vector2(230f, -36f));

        var bar = ui.Block(CookHint.transform, Ui.Bottom, new Vector2(0f, -160f), new Vector2(BarWidth + 16f, 66f), Ui.Ink, Ui.Paper, 6f, 6f);
        HeatBar = bar.gameObject;
        var strip = ui.Box(bar, "Strip", Ui.Middle, Vector2.zero, new Vector2(BarWidth, 50f));
        ui.Fill(strip, Ui.TopLeft, Vector2.zero, new Vector2(BarWidth, 50f), Ui.Steel, false);
        Burnt = ui.Fill(strip, Ui.TopLeft, Vector2.zero, new Vector2(100f, 50f), Ui.Alert, false).rectTransform;
        Golden = ui.Fill(strip, Ui.TopLeft, Vector2.zero, new Vector2(100f, 50f), Ui.Green, false).rectTransform;
        Needle = ui.Fill(strip, Ui.TopLeft, new Vector2(0f, -16f), new Vector2(20f, 82f), Ui.Ink, false).rectTransform;
        ui.Fill(Needle, Ui.Middle, Vector2.zero, new Vector2(12f, 74f), Ui.Mustard, false);

        Pause = ui.Screen("Pause");
        ui.Dim(Pause, 0.75f);
        ui.Label(Pause, "ON BREAK", 120, Ui.Middle, new Vector2(0f, -270f), Ui.Paper, true, TextAnchor.MiddleCenter);
        var resume = ui.Button(Pause, "BACK TO WORK", Ui.Middle, new Vector2(0f, -90f), Ui.Pink, Color.white, () => on.Resume());
        ui.Button(Pause, "RESTART", Ui.Middle, new Vector2(0f, 40f), Ui.Cyan, Ui.Ink, () => on.Retry());
        ui.Button(Pause, "MENU", Ui.Middle, new Vector2(0f, 170f), Ui.Night, Ui.Paper, () => on.Menu());
        Pause.gameObject.AddComponent<MenuFocus>().first = resume.gameObject;

        Results = ui.Screen("Results");
        ui.Dim(Results, 0.7f);
        var receipt = ui.Block(Results, Ui.Top, new Vector2(0f, -20f), new Vector2(800f, 1010f), Ui.Paper, Ui.Ink);
        ResultTitle = ui.Label(receipt, "", 76, Ui.Top, new Vector2(0f, 64f), Ui.Ink, true, TextAnchor.UpperCenter, 800f);
        ResultNight = ui.Label(receipt, "", 28, Ui.Top, new Vector2(0f, 160f), Ui.Ink, false, TextAnchor.UpperCenter, 800f);
        for (int i = 0; i < Shift.JobCount; i++)
        {
            ui.Label(receipt, Shift.Title((Job)i), 36, Ui.TopLeft, new Vector2(80f, 232f + i * 66f), Ui.Ink);
            ResultCounts[i] = ui.Label(receipt, "", 36, Ui.TopRight, new Vector2(-80f, 232f + i * 66f), Ui.Green, true, TextAnchor.UpperRight, 300f);
        }
        ui.Fill(receipt, Ui.Top, new Vector2(0f, 576f), new Vector2(640f, 4f), new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.3f), false);
        ui.Label(receipt, "TOTAL", 46, Ui.TopLeft, new Vector2(80f, 598f), Ui.Ink);
        ResultTotal = ui.Label(receipt, "", 46, Ui.TopRight, new Vector2(-80f, 598f), Ui.Ink, true, TextAnchor.UpperRight, 400f);
        var star = Ui.Load("UI/star_flat");
        for (int i = 0; i < 3; i++)
        {
            ui.Picture(receipt, star, Ui.Top, new Vector2((i - 1) * 150f, 690f), new Vector2(136f, 136f)).color = Ui.Ink;
            Stars[i] = ui.Picture(receipt, star, Ui.Top, new Vector2((i - 1) * 150f, 702f), new Vector2(110f, 110f));
        }
        ResultLine = ui.Label(receipt, "", 30, Ui.Top, new Vector2(0f, 868f), Ui.Ink, false, TextAnchor.UpperCenter, 780f);
        Next = ui.Button(Results, "NEXT NIGHT", Ui.Middle, new Vector2(690f, -130f), Ui.Pink, Color.white, () => on.Next());
        NextObject = Next.gameObject;
        var retry = ui.Button(Results, "RETRY", Ui.Middle, new Vector2(690f, 0f), Ui.Cyan, Ui.Ink, () => on.Retry());
        ui.Button(Results, "MENU", Ui.Middle, new Vector2(690f, 130f), Ui.Night, Ui.Paper, () => on.Menu());
        ResultFocus = Results.gameObject.AddComponent<MenuFocus>();
        ResultFocus.first = retry.gameObject;
    }

    static SkillRow Row(Ui ui, Transform parent, Job job, float y, Actions on)
    {
        var root = ui.Box(parent, Shift.Title(job), Ui.TopLeft, new Vector2(40f, y), new Vector2(1080f, 110f));
        var back = ui.Fill(root, Ui.Middle, Vector2.zero, new Vector2(1080f, 106f), Color.white);
        back.raycastTarget = true;
        var row = root.gameObject.AddComponent<SkillRow>();
        row.targetGraphic = back;
        var c = row.colors;
        c.normalColor = c.highlightedColor = Ui.Paper;
        c.selectedColor = c.pressedColor = Color.Lerp(Ui.Paper, Ui.Mustard, 0.55f);
        c.fadeDuration = 0.05f;
        row.colors = c;
        row.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        ui.Fill(root, Ui.Bottom, Vector2.zero, new Vector2(1050f, 3f), new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.22f), false);
        ui.Label(root, Shift.Title(job), 44, Ui.TopLeft, new Vector2(20f, 27f), Ui.Ink);
        row.slots = new Image[TimeCard.MaxLevel];
        for (int i = 0; i < row.slots.Length; i++)
        {
            ui.Fill(root, Ui.TopLeft, new Vector2(310f + i * 62f, 20f), new Vector2(50f, 68f), Ui.Ink);
            row.slots[i] = ui.Fill(root, Ui.TopLeft, new Vector2(314f + i * 62f, 24f), new Vector2(42f, 60f), Ui.PaperShade);
        }
        row.effect = ui.Label(root, "", 28, Ui.TopRight, new Vector2(-24f, 35f), Ui.Ink, false, TextAnchor.UpperRight, 400f);
        row.set = level => on.SetLevel(job, level);
        return row;
    }

    static void Shade(Text label)
    {
        var o = label.gameObject.AddComponent<Outline>();
        o.effectColor = Ui.Ink;
        o.effectDistance = new Vector2(4f, -4f);
    }

    public void SetHeat(float needle, int level)
    {
        float width = Shift.GoldenWidth(level), from = Shift.GoldenCenter - width * 0.5f;
        Golden.anchoredPosition = new Vector2(from * BarWidth, 0f);
        Golden.sizeDelta = new Vector2(width * BarWidth, 50f);
        Burnt.anchoredPosition = new Vector2((from + width) * BarWidth, 0f);
        Burnt.sizeDelta = new Vector2((1f - from - width) * BarWidth, 50f);
        Needle.anchoredPosition = new Vector2(Mathf.Clamp01(needle) * BarWidth - 10f, 16f);
    }

    public void Show(RectTransform screen)
    {
        Menu.gameObject.SetActive(screen == Menu);
        Card.gameObject.SetActive(screen == Card);
        Hud.gameObject.SetActive(screen == Hud || screen == Pause);
        Pause.gameObject.SetActive(screen == Pause);
        Results.gameObject.SetActive(screen == Results);
    }
}
