using System;
using System.Linq;
using Mop.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// Every menu and what is on screen during a shift. Pages are drawn again each time they open, so they are always up to date and in the right language.
public class Screens
{
    public class Receipt { public bool failed, clean, record; public int stars, total, tips; public float left; public int[] made; public Hero[] heroes; public Feat[] feats; }

    /// The bubble over the head of whoever can do something.
    class Bubble { public RectTransform root, box, zone; public Text key, text; public Image ring, bar; public GameObject meter; public Image[] arrows; }

    const float BarWidth = 940f;

    readonly ShiftGame game;
    readonly Ui ui;
    readonly RectTransform veil;
    RectTransform page, hud, over, needle, golden, burnt;
    Text clock, count, banner, round;
    Image clockFrame, eye;
    Ticket[] tickets;
    Bubble[] bubbles;
    GameObject sinkHint, cookHint, watch;
    Image[] strikes;
    int venue;
    bool sure, retold, onPad;
    string open;

    public Action OnBack { get; private set; }

    public Screens(ShiftGame game, Ui ui)
    {
        (this.game, this.ui) = (game, ui);
        veil = ui.Screen("Veil");
        ui.Dim(veil, 1f);
        ui.Label(veil, "...", 90, Ui.Middle, Vector2.zero, Ui.Mustard, true, TextAnchor.MiddleCenter);
    }

    static Profile Me => Save.Me;
    static Color Faint(float a) => new(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, a);

    public void Veil(bool on) { veil.gameObject.SetActive(on); veil.SetAsLastSibling(); }

    static void Drop(ref RectTransform r) { if (r) { r.gameObject.SetActive(false); Object.Destroy(r.gameObject); } r = null; }

    /// A page drawn again, with another place or another answer in it, does not come in again.
    RectTransform Open(string name, Action back)
    {
        bool again = open == name;
        open = name;
        Drop(ref over);
        OnBack = back;
        // on a break the page goes over the shift, which is still there
        if (Time.timeScale <= 0f) { Come(over = ui.Screen(name), again); return over; }
        Drop(ref page);
        Come(page = ui.Screen(name), again);
        return page;
    }

    static void Come(RectTransform p, bool again)
    {
        p.gameObject.AddComponent<CanvasGroup>();
        if (!again) p.gameObject.AddComponent<PageIn>();
    }

    void Focus(RectTransform on, Component first) => on.gameObject.AddComponent<MenuFocus>().Look(first.gameObject);

    static void Shade(Text label)
    {
        var o = label.gameObject.AddComponent<Outline>();
        o.effectColor = Ui.Ink;
        o.effectDistance = new Vector2(4f, -4f);
    }

    void Stars(Transform parent, int n, Vector2 anchor, Vector2 at, float size)
    {
        var star = Ui.Load("UI/star_flat");
        for (int i = 0; i < 3; i++)
        {
            ui.Picture(parent, star, anchor, at + new Vector2((i - 1) * size * 1.08f, 0f), Vector2.one * size).color = Ui.Ink;
            if (i < n) ui.Picture(parent, star, anchor, at + new Vector2((i - 1) * size * 1.08f, size * 0.1f), Vector2.one * size * 0.8f).color = Ui.Mustard;
            else ui.Picture(parent, star, anchor, at + new Vector2((i - 1) * size * 1.08f, size * 0.1f), Vector2.one * size * 0.8f).color = Ui.PaperShade;
        }
    }

    Image Face(Transform parent, string hero, Vector2 anchor, Vector2 at, float height, bool known = true)
    {
        var i = ui.Picture(parent, Doll.Portrait(game.Catalog.Sheet(hero)), anchor, at, new Vector2(height * 48f / 56f, height));
        i.color = known ? Color.white : Ui.Ink;
        return i;
    }

    /// Purse in the corner of the menus.
    void Purse(Transform parent)
    {
        var b = ui.Block(parent, Ui.TopRight, new Vector2(-60f, 46f), new Vector2(430f, 72f), Ui.Ink, Ui.Ink, 4f, 0f);
        ui.Picture(b, Ui.Load("UI/star_flat"), Ui.TopLeft, new Vector2(18f, 12f), Vector2.one * 48f).color = Ui.Mustard;
        ui.Label(b, $"{Me.Stars}/90", 38, Ui.TopLeft, new Vector2(78f, 11f), Ui.Paper);
        ui.Label(b, "$" + Me.tips, 38, Ui.TopRight, new Vector2(-24f, 11f), Ui.Mustard, true, TextAnchor.UpperRight, 200f);
    }

    RectTransform Desk(string title, Action back)
    {
        var p = Open(title, back);
        ui.Dim(p, 0.82f);
        var desk = ui.Box(p, "Desk", Ui.Middle, Vector2.zero, new Vector2(1920f, 1080f));
        ui.Label(desk, title, 76, Ui.TopLeft, new Vector2(70f, 34f), Ui.Paper);
        Purse(desk);
        ui.Button(desk, "BACK", Ui.TopLeft, new Vector2(74f, 974f), Ui.Night, Ui.Paper, () => back(), 300f, 72f);
        return desk;
    }

    // ---- menus --------------------------------------------------------------------------------------

    public void Title()
    {
        Drop(ref hud);
        var p = Open("Menu", null);
        sure = false;
        var logo = Resources.Load<Texture2D>("UI/logo");
        ui.Picture(p, Ui.Load("UI/logo"), Ui.TopLeft, new Vector2(96f, 96f), new Vector2(720f, 720f * logo.height / logo.width));
        int step = Me.Reached;
        var start = ui.Button(p, "CLOCK IN", Ui.TopLeft, new Vector2(114f, 372f), Ui.Pink, Color.white, () => { venue = step / Nights.PerVenue; Story(); }, 664f, 104f);
        void Small(string text, int i, Color fill, Color ink, Action go) => ui.Button(p, text, Ui.TopLeft, new Vector2(114f + i % 2 * 340f, 510f + i / 2 * 104f), fill, ink, () => go(), 324f, 76f);
        Small("NIGHT SHIFT", 0, Ui.Cyan, Ui.Ink, Endless);
        Small("SHIFT OF THE DAY", 1, Ui.Cyan, Ui.Ink, Today);
        Small("CREW", 2, Ui.Mustard, Ui.Ink, Crew);
        Small("LOCKER", 3, Ui.Mustard, Ui.Ink, Locker);
        Small("TROPHIES", 4, Ui.Night, Ui.Paper, Trophies);
        Small(game.Together ? "PLAYERS: 2" : "PLAYERS: 1", 5, Ui.Night, Ui.Paper, () => { game.Together = !game.Together; Title(); });
        Small("OPTIONS", 6, Ui.Night, Ui.Paper, Options);
        Small("QUIT", 7, Ui.Night, Ui.Paper, game.Quit);
        if (game.Together) ui.Lines(p, "Two on one keyboard: WASD and E, arrows and Enter. A gamepad also works for the second player.", 26, Ui.TopLeft, new Vector2(118f, 938f), Ui.Mustard, new Vector2(660f, 76f));
        else ui.Lines(p, "WASD or arrows to walk, E or Space to work. A gamepad works too.", 26, Ui.TopLeft, new Vector2(118f, 938f), Ui.Paper, new Vector2(660f, 76f));
        Purse(p);
        ui.Label(p, "A game by Christian Xavier Nieto", 26, new Vector2(1f, 0f), new Vector2(-60f, -34f), Ui.Paper, false, TextAnchor.LowerRight, 700f);
        Focus(p, start);
    }

    bool Unlocked(int v) => Me.Open(v * Nights.PerVenue);
    int VenueStars(int v) => Me.stars.Skip(v * Nights.PerVenue).Take(Nights.PerVenue).Sum();

    PushButton Place(Transform desk, int v, float y, bool chosen, string line, Action go)
    {
        var card = game.Catalog.venues[v];
        bool open = Unlocked(v);
        var t = ui.Tile(desk, Ui.TopLeft, new Vector2(76f + v * 358f, y), new Vector2(326f, 312f), open ? Ui.Paper : Ui.SteelDark, chosen ? Ui.Pink : Ui.Ink, () => go());
        t.interactable = open;
        var pic = ui.Picture(t.transform, Ui.Of(card.picture), Ui.Top, new Vector2(0f, 14f), new Vector2(298f, 184f));
        if (!open) pic.color = new Color(0.25f, 0.22f, 0.36f);
        ui.Fit(t.transform, card.title, 38, Ui.Top, new Vector2(0f, 204f), open ? Ui.Ink : Ui.Paper, 300f);
        ui.Fit(t.transform, open ? line : "Clear the place before first", 26, Ui.Top, new Vector2(0f, 258f), open ? Ui.Ink : Ui.Paper, 300f, TextAnchor.MiddleCenter, false);
        return t;
    }

    void Story()
    {
        var desk = Desk("WHERE TONIGHT?", Title);
        PushButton first = null;
        for (int i = 0; i < Nights.Venues; i++)
        {
            int v = i;
            Place(desk, v, 150f, v == venue, L.F("{0} of 18 stars", VenueStars(v)), () => { venue = v; Story(); });
        }
        ui.Lines(desk, game.Catalog.venues[venue].text, 30, Ui.TopLeft, new Vector2(80f, 494f), Ui.Paper, new Vector2(1740f, 44f));
        for (int i = 0; i < Nights.PerVenue; i++)
        {
            int n = i, step = venue * Nights.PerVenue + n;
            var plan = Nights.Story(venue, n);
            bool open = Me.Open(step);
            var t = ui.Tile(desk, Ui.TopLeft, new Vector2(76f + n * 298f, 556f), new Vector2(270f, 380f), open ? Ui.Paper : Ui.SteelDark, Ui.Ink, () => game.Story(venue, n));
            t.interactable = open;
            var ink = open ? Ui.Ink : Ui.Paper;
            ui.Fit(t.transform, L.F("NIGHT {0}", n + 1), 40, Ui.Top, new Vector2(0f, 12f), ink, 240f);
            Stars(t.transform, Me.stars[step], Ui.Top, new Vector2(0f, 66f), 46f);
            for (int k = 0; k < 5; k++)
            {
                ui.Fit(t.transform, Jobs.Titles[(int)plan.jobs[k]], 26, Ui.TopLeft, new Vector2(22f, 126f + k * 36f), ink, 180f, TextAnchor.MiddleLeft, false);
                ui.Label(t.transform, "×" + plan.counts[k], 26, Ui.TopRight, new Vector2(-22f, 126f + k * 36f), ink, false, TextAnchor.UpperRight, 60f);
            }
            ui.Fit(t.transform, plan.inspector ? "Inspection" : Me.best[step] > 0 ? L.F("Best {0}", Me.best[step]) : " ", 26, Ui.Top, new Vector2(0f, 324f), plan.inspector ? open ? Ui.Alert : Ui.Mustard : ink, 240f);
            if (open) first = t;
        }
        Focus(page, first ? first : desk.GetComponentInChildren<PushButton>());
    }

    void Endless()
    {
        var desk = Desk("NIGHT SHIFT", Title);
        PushButton first = null;
        for (int i = 0; i < Nights.Venues; i++)
        {
            int v = i;
            var t = Place(desk, v, 230f, false, "Clock in here", () => game.Endless(v));
            if (!first) first = t;
        }
        ui.Lines(desk, "The shift never ends. Finish the five jobs before the clock runs out and five more come in, with 24 extra seconds. Each round there is more of everything.", 34, Ui.TopLeft, new Vector2(80f, 620f), Ui.Paper, new Vector2(1740f, 100f));
        ui.Label(desk, L.F("Best {0}   Round {1}", Me.endlessBest, Me.endlessRounds), 46, Ui.TopLeft, new Vector2(80f, 760f), Ui.Mustard);
        Focus(page, first);
    }

    void Today()
    {
        var desk = Desk("SHIFT OF THE DAY", Title);
        var plan = Nights.Daily(ShiftGame.Today, out string who);
        var card = game.Catalog.venues[plan.venue];
        var b = ui.Block(desk, Ui.Top, new Vector2(0f, 180f), new Vector2(1240f, 620f), Ui.Paper, Ui.Ink);
        ui.Picture(b, Ui.Of(card.picture), Ui.TopLeft, new Vector2(40f, 40f), new Vector2(560f, 346f));
        ui.Fit(b, card.title, 54, Ui.TopLeft, new Vector2(40f, 400f), Ui.Ink, 560f);
        Face(b, who, Ui.TopLeft, new Vector2(60f, 472f), 128f);
        ui.Lines(b, L.F("Today it is {0}'s turn.", L.T(Heroes.Of(who).Name)), 30, Ui.TopLeft, new Vector2(190f, 500f), Ui.Ink, new Vector2(400f, 80f));
        for (int k = 0; k < 5; k++)
        {
            ui.Label(b, Jobs.Titles[(int)plan.jobs[k]], 40, Ui.TopLeft, new Vector2(660f, 48f + k * 66f), Ui.Ink);
            ui.Label(b, "×" + plan.counts[k], 40, Ui.TopRight, new Vector2(-50f, 48f + k * 66f), Ui.Ink, true, TextAnchor.UpperRight, 120f);
        }
        if (plan.inspector) ui.Label(b, "Inspection", 36, Ui.TopLeft, new Vector2(660f, 390f), Ui.Alert);
        ui.Label(b, Me.dailyDay == ShiftGame.Today ? L.F("Best today {0}", Me.dailyBest) : "Not played yet", 32, Ui.TopLeft, new Vector2(660f, 446f), Ui.Ink, false);
        var go = ui.Button(b, "CLOCK IN", Ui.TopLeft, new Vector2(660f, 504f), Ui.Pink, Color.white, game.Daily, 530f);
        Focus(page, go);
    }

    void Crew()
    {
        var desk = Desk("CREW", Title);
        PushButton first = null;
        for (int i = 0; i < Heroes.All.Length; i++)
        {
            var h = Heroes.All[i];
            bool open = Me.Stars >= h.Stars, on = Me.hero == h.Key;
            var t = ui.Tile(desk, Ui.TopLeft, new Vector2(76f + i % 3 * 598f, 160f + i / 3 * 398f), new Vector2(566f, 360f), open ? Ui.Paper : Ui.SteelDark, on ? Ui.Pink : Ui.Ink, () => { Me.hero = h.Key; Save.Write(); Crew(); });
            t.interactable = open;
            var ink = open ? Ui.Ink : Ui.Paper;
            Face(t.transform, h.Key, Ui.TopLeft, new Vector2(20f, 40f), 280f, open);
            ui.Fit(t.transform, h.Name, 50, Ui.TopLeft, new Vector2(276f, 44f), ink, 270f, TextAnchor.MiddleLeft);
            ui.Lines(t.transform, open ? h.Text : L.F("Get {0} stars", h.Stars), 30, Ui.TopLeft, new Vector2(276f, 118f), ink, new Vector2(266f, 150f));
            if (on) ui.Label(t.transform, "On shift", 32, Ui.TopLeft, new Vector2(276f, 290f), Ui.Pink);
            if (on) first = t;
        }
        Focus(page, first);
    }

    void Locker(int keep)
    {
        var desk = Desk("LOCKER", Title);
        PushButton first = null;
        for (int i = 0; i < Mop.Core.Locker.All.Length; i++)
        {
            int g = i, have = Me.gear[g];
            var gear = Mop.Core.Locker.All[g];
            bool full = have >= Mop.Core.Locker.Levels;
            int price = full ? 0 : Mop.Core.Locker.Price(g, have);
            var t = ui.Tile(desk, Ui.TopLeft, new Vector2(76f + i % 2 * 898f, 160f + i / 2 * 196f), new Vector2(862f, 160f), Ui.Paper, Ui.Ink, () =>
            {
                if (Me.Buy(g)) { Sfx.Ding(); Feats.Check(Me); Save.Write(); Locker(g); } else Sfx.Buzzer();
            });
            ui.Fit(t.transform, gear.Name, 42, Ui.TopLeft, new Vector2(28f, 14f), Ui.Ink, 520f, TextAnchor.MiddleLeft);
            ui.Lines(t.transform, gear.Text, 28, Ui.TopLeft, new Vector2(28f, 72f), Ui.Ink, new Vector2(560f, 76f));
            for (int k = 0; k < Mop.Core.Locker.Levels; k++)
            {
                ui.Fill(t.transform, Ui.TopRight, new Vector2(-28f - (2 - k) * 72f, 22f), new Vector2(60f, 44f), Ui.Ink);
                ui.Fill(t.transform, Ui.TopRight, new Vector2(-32f - (2 - k) * 72f, 26f), new Vector2(52f, 36f), k < have ? Ui.Green : Ui.PaperShade);
            }
            ui.Label(t.transform, full ? "Full" : "$" + price, 44, Ui.TopRight, new Vector2(-28f, 84f), full ? Ui.Green : Me.tips >= price ? Ui.Ink : Ui.Alert, true, TextAnchor.UpperRight, 220f);
            if (i == keep) first = t;
        }
        Focus(page, first);
    }

    void Locker() => Locker(0);

    void Trophies()
    {
        var desk = Desk("TROPHIES", Title);
        ui.Label(desk, $"{Me.feats.Count}/{Feats.All.Length}", 50, Ui.TopLeft, new Vector2(560f, 56f), Ui.Mustard);
        for (int i = 0; i < Feats.All.Length; i++)
        {
            var f = Feats.All[i];
            var (have, need) = f.Look(Me);
            bool won = Me.feats.Contains(f.Name);
            var b = ui.Block(desk, Ui.TopLeft, new Vector2(74f + i % 4 * 447f, 146f + i / 4 * 101f), new Vector2(426f, 80f), won ? Ui.Paper : Ui.Night, Ui.Ink, 4f, 4f);
            var ink = won ? Ui.Ink : Ui.Paper;
            ui.Picture(b, Ui.Load("UI/star_flat"), Ui.TopLeft, new Vector2(10f, 16f), Vector2.one * 48f).color = won ? Ui.Pink : Ui.SteelDark;
            ui.Fit(b, f.Name, 28, Ui.TopLeft, new Vector2(68f, 6f), ink, 260f, TextAnchor.MiddleLeft);
            ui.Fit(b, f.Text, 21, Ui.TopLeft, new Vector2(68f, 42f), ink, 346f, TextAnchor.MiddleLeft, false);
            if (!won) ui.Label(b, $"{have}/{need}", 24, Ui.TopRight, new Vector2(-14f, 10f), Ui.Mustard, true, TextAnchor.UpperRight, 120f);
        }
        ui.Lines(desk, L.F("{0} shifts, {1} spotless. Hit {2} times, slipped {3}. ${4} in tips.", Me.shifts, Me.clean, Me.hits, Me.slips, Me.earned), 30, Ui.TopLeft, new Vector2(420f, 984f), Ui.Paper, new Vector2(1420f, 60f), TextAnchor.MiddleRight);
        Focus(page, desk.GetComponentInChildren<PushButton>());
    }

    void Options() => Options(0);

    void Options(int keep)
    {
        bool waiting = Time.timeScale <= 0f;
        var desk = Desk("OPTIONS", waiting ? Pause : Title);
        PushButton first = null;
        int n = 0;
        void Row(string text, string value, Action go)
        {
            int k = n++;
            var t = ui.Tile(desk, Ui.Top, new Vector2(0f, 150f + k * 90f), new Vector2(1000f, 68f), Ui.Paper, Ui.Ink, () => { if (k != 8) sure = false; go(); Options(k); });
            ui.Label(t.transform, text, 34, Ui.TopLeft, new Vector2(30f, 12f), Ui.Ink);
            ui.Label(t.transform, value, 34, Ui.TopRight, new Vector2(-30f, 12f), Ui.Pink, true, TextAnchor.UpperRight, 400f);
            if (k == keep) first = t;
        }
        static float Turn(float v) => v >= 0.99f ? 0f : Mathf.Round(v * 5f + 1f) / 5f;
        static bool Is(string key, int normal) => PlayerPrefs.GetInt("Moplight." + key, normal) == 1;
        static void Flip(string key, int normal) => PlayerPrefs.SetInt("Moplight." + key, Is(key, normal) ? 0 : 1);
        Row("Music", $"{Sfx.Music * 100f:0}%", () => Sfx.Music = Turn(Sfx.Music));
        Row("Sound", $"{Sfx.Volume * 100f:0}%", () => Sfx.Volume = Turn(Sfx.Volume));
        Row("Language", L.Spanish ? "Español" : "English", () => { L.Spanish = !L.Spanish; retold = waiting; });
        Row("Camera shake", Is("Shake", 1) ? "On" : "Off", () => Flip("Shake", 1));
        Row("Gamepad vibration", Controls.Buzzes ? "On" : "Off", () => Controls.Buzzes = !Controls.Buzzes);
        Row("Relaxed clock: 25 more seconds", Is("Calm", 0) ? "On" : "Off", () => Flip("Calm", 0));
        Row("Full screen", Screen.fullScreen ? "On" : "Off", () => Screen.fullScreen = !Screen.fullScreen);
        Row("Follow the screen (VSync)", Save.Sync ? "On" : "Off", () => Save.Sync = !Save.Sync);
        if (!waiting) Row("Erase progress", sure ? "Sure?" : " ", () => { if (sure) { Save.Clear(); sure = false; } else sure = true; });
        Focus(waiting ? over : page, first);
    }

    // ---- time card ----------------------------------------------------------------------------------

    public void Card()
    {
        Drop(ref hud);
        var p = Open("Time card", null);
        ui.Dim(p, 0.8f);
        var plan = game.Plan;
        var card = Save.Card;
        var desk = ui.Box(p, "Desk", Ui.Middle, Vector2.zero, new Vector2(1920f, 1080f));
        var paper = ui.Block(desk, Ui.TopLeft, new Vector2(90f, 70f), new Vector2(1160f, 940f), Ui.Paper, Ui.Ink);
        ui.Label(paper, "TIME CARD", 76, Ui.TopLeft, new Vector2(50f, 34f), Ui.Ink);
        ui.Label(paper, Tonight(), 30, Ui.TopLeft, new Vector2(52f, 130f), Ui.Ink, false);
        Face(paper, game.Hero, Ui.TopRight, new Vector2(-40f, 12f), 168f);
        var rows = new SkillRow[5];
        Text left = null;
        void Paint()
        {
            for (int i = 0; i < 5; i++)
            {
                var j = plan.jobs[i];
                var (format, value) = Jobs.Effect(j, card[j]);
                rows[i].Show(card[j], L.F(format, value));
            }
            left.text = card.Left(plan, Me.Points).ToString();
        }
        for (int i = 0; i < 5; i++)
        {
            var j = plan.jobs[i];
            rows[i] = Row(paper, j, plan.counts[i], 196f + i * 122f, level => { card.Set(plan, j, level, Me.Points); Sfx.Tick(); Paint(); });
        }
        ui.Lines(paper, "Each point makes that job faster. With a bag in your hands you walk slower, and Tidy and Cook drop to half.", 28, Ui.TopLeft, new Vector2(52f, 836f), Ui.Ink, new Vector2(1060f, 86f));
        var machine = ui.Block(desk, Ui.TopLeft, new Vector2(1330f, 70f), new Vector2(500f, 440f), Ui.SteelDark, Ui.Ink);
        ui.Fit(machine, "POINTS LEFT", 34, Ui.Top, new Vector2(0f, 36f), Ui.Paper, 440f);
        var window = ui.Block(machine, Ui.Top, new Vector2(0f, 100f), new Vector2(330f, 190f), Ui.Ink, Ui.Cyan, 8f, 0f);
        left = ui.Label(window, "", 130, Ui.Middle, new Vector2(0f, -2f), Ui.Paper, true, TextAnchor.MiddleCenter, 330f);
        ui.Fill(machine, Ui.Top, new Vector2(0f, 346f), new Vector2(360f, 30f), Ui.Ink);
        var punch = ui.Button(desk, "PUNCH IN", Ui.TopLeft, new Vector2(1335f, 566f), Ui.Pink, Color.white, game.Punch, 490f, 110f);
        ui.Button(desk, "SHARE FOR ME", Ui.TopLeft, new Vector2(1335f, 716f), Ui.Cyan, Ui.Ink, () => { Nights.Best(plan, Me.Points, 1f, card); Paint(); }, 490f, 78f);
        ui.Button(desk, "CLEAR CARD", Ui.TopLeft, new Vector2(1335f, 824f), Ui.Night, Ui.Paper, () => { foreach (var j in plan.jobs) card.Set(plan, j, 0, Me.Points); Paint(); }, 490f, 78f);
        ui.Button(desk, "MENU", Ui.TopLeft, new Vector2(1335f, 932f), Ui.Night, Ui.Paper, game.Home, 490f, 78f);
        Paint();
        Focus(p, punch);
    }

    string Tonight()
    {
        var plan = game.Plan;
        string place = L.T(game.Catalog.venues[plan.venue].title);
        return game.Mode switch
        {
            Mode.Endless => L.F("{0}, round {1}", place, game.Round + 1),
            Mode.Daily => L.F("{0}, shift of the day", place),
            _ => L.F("{0}, night {1}", place, plan.night + 1)
        } + (plan.inspector ? ". " + L.T("Mr. Dill inspects tonight") : "");
    }

    SkillRow Row(Transform parent, Job job, int much, float y, Action<int> set)
    {
        var root = ui.Box(parent, Jobs.Titles[(int)job], Ui.TopLeft, new Vector2(40f, y), new Vector2(1080f, 110f));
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
        ui.Fill(root, Ui.Bottom, Vector2.zero, new Vector2(1050f, 3f), Faint(0.22f), false);
        ui.Fit(root, Jobs.Titles[(int)job], 44, Ui.TopLeft, new Vector2(20f, 26f), Ui.Ink, 250f, TextAnchor.MiddleLeft);
        ui.Label(root, "×" + much, 36, Ui.TopLeft, new Vector2(280f, 32f), Ui.Pink);
        row.slots = new Image[Jobs.MaxLevel];
        for (int i = 0; i < row.slots.Length; i++)
        {
            ui.Fill(root, Ui.TopLeft, new Vector2(356f + i * 62f, 20f), new Vector2(50f, 68f), Ui.Ink);
            row.slots[i] = ui.Fill(root, Ui.TopLeft, new Vector2(360f + i * 62f, 24f), new Vector2(42f, 60f), Ui.PaperShade);
        }
        row.effect = ui.Fit(root, "", 28, Ui.TopRight, new Vector2(-24f, 37f), Ui.Ink, 370f, TextAnchor.MiddleRight, false);
        row.set = set;
        return row;
    }

    // ---- shift --------------------------------------------------------------------------------------

    public void StartHud()
    {
        Drop(ref page);
        Drop(ref over);
        Drop(ref hud);
        (OnBack, open) = (null, null);
        hud = ui.Screen("HUD");
        ui.Fill(hud, Ui.TopLeft, new Vector2(-20f, 34f), new Vector2(1400f, 22f), Ui.Steel, false);
        tickets = new Ticket[5];
        for (int i = 0; i < 5; i++) tickets[i] = Ticket.Make(ui, hud, Jobs.Titles[(int)game.Plan.jobs[i]], new Vector2(50f + i * 262f, 52f));
        var c = ui.Block(hud, Ui.TopRight, new Vector2(-50f, 44f), new Vector2(234f, 116f), Ui.Ink, Ui.Cyan);
        clockFrame = c.GetChild(1).GetComponent<Image>();
        clock = ui.Label(c, "", 76, Ui.Middle, new Vector2(0f, -2f), Ui.Paper, true, TextAnchor.MiddleCenter, 250f);
        round = ui.Label(hud, game.Mode == Mode.Endless ? L.F("ROUND {0}", game.Round + 1) : game.Mode == Mode.Daily ? "TODAY" : L.F("NIGHT {0}", game.Plan.night + 1), 34, Ui.TopRight, new Vector2(-50f, 184f), Ui.Mustard, true, TextAnchor.UpperCenter, 234f);
        Shade(round);
        count = ui.Label(hud, "", 240, Ui.Middle, new Vector2(0f, -20f), Ui.Paper, true, TextAnchor.MiddleCenter);
        Shade(count);
        banner = ui.Label(hud, "", 60, Ui.Middle, new Vector2(0f, -190f), Ui.Mustard, true, TextAnchor.MiddleCenter, 1400f);
        Shade(banner);

        var w = ui.Block(hud, Ui.TopRight, new Vector2(-50f, 246f), new Vector2(234f, 74f), Ui.Paper, Ui.Ink, 6f, 6f);
        watch = w.gameObject;
        strikes = new Image[Inspector.Strikes];
        for (int i = 0; i < strikes.Length; i++)
        {
            ui.Fill(w, Ui.TopLeft, new Vector2(16f + i * 52f, 14f), new Vector2(46f, 46f), Ui.Ink);
            strikes[i] = ui.Fill(w, Ui.TopLeft, new Vector2(20f + i * 52f, 18f), new Vector2(38f, 38f), Ui.PaperShade);
        }
        eye = Ring(hud, 70f);
        eye.color = Ui.Alert;
        Signs();
        veil.SetAsLastSibling();
    }

    /// What names a key, written again when somebody changes between the keyboard and the gamepad.
    void Signs()
    {
        if (bubbles != null) foreach (var b in bubbles) if (b.root) Object.Destroy(b.root.gameObject);
        if (sinkHint) Object.Destroy(sinkHint);
        if (cookHint) Object.Destroy(cookHint);
        onPad = Controls.OnPad;
        bool pad = onPad && !game.Together;
        bubbles = new Bubble[2];
        for (int i = 0; i < 2; i++) bubbles[i] = MakeBubble(i);

        sinkHint = Hint("Sink hints", (pad ? "A" : "Click", "Hold and rub the stains off", -250f), (pad ? "B" : "Q", "Leave the sink", 350f));
        cookHint = Hint("Cook hints", (pad ? "A" : "Space", "Flip on golden", -210f), (pad ? "B" : "Q", "Leave the griddle", 250f));
        var bar = ui.Block(cookHint.transform, Ui.Bottom, new Vector2(0f, -160f), new Vector2(BarWidth + 16f, 66f), Ui.Ink, Ui.Paper, 6f, 6f);
        var strip = ui.Box(bar, "Strip", Ui.Middle, Vector2.zero, new Vector2(BarWidth, 50f));
        ui.Fill(strip, Ui.TopLeft, Vector2.zero, new Vector2(BarWidth, 50f), Ui.Steel, false);
        burnt = ui.Fill(strip, Ui.TopLeft, Vector2.zero, new Vector2(100f, 50f), Ui.Alert, false).rectTransform;
        golden = ui.Fill(strip, Ui.TopLeft, Vector2.zero, new Vector2(100f, 50f), Ui.Green, false).rectTransform;
        needle = ui.Fill(strip, Ui.TopLeft, new Vector2(0f, -16f), new Vector2(20f, 82f), Ui.Ink, false).rectTransform;
        ui.Fill(needle, Ui.Middle, Vector2.zero, new Vector2(12f, 74f), Ui.Mustard, false);
    }

    public void Points(Vector3 at, int points)
    {
        if (!hud) return;
        var label = ui.Label(hud, "+" + points, 56, Vector2.zero, Vector2.zero, Ui.Mustard, true, TextAnchor.MiddleCenter, 300f);
        label.rectTransform.pivot = Ui.Middle;
        Shade(label);
        var p = label.gameObject.AddComponent<Pop>();
        (p.from, p.label) = (at, label);
    }

    GameObject Hint(string name, params (string key, string text, float x)[] keys)
    {
        var s = ui.Screen(name);
        s.SetParent(hud, false);
        foreach (var k in keys) ui.KeyHint(s, k.key, k.text, Ui.Bottom, new Vector2(k.x, -40f));
        return s.gameObject;
    }

    Image Ring(Transform parent, float size)
    {
        var r = ui.Picture(parent, Ui.Load("UI/ring"), Ui.Middle, Vector2.zero, Vector2.one * size);
        r.type = Image.Type.Filled;
        r.fillMethod = Image.FillMethod.Radial360;
        r.fillOrigin = (int)Image.Origin360.Top;
        return r;
    }

    Bubble MakeBubble(int player)
    {
        var b = new Bubble { root = ui.Box(hud, "Bubble", Vector2.zero, Vector2.zero, Vector2.zero) };
        b.ring = Ring(b.root, 84f);
        b.ring.rectTransform.anchoredPosition = new Vector2(0f, 72f);
        b.ring.color = Ui.Mustard;
        string key = L.T(Controls.Key(player));
        float cap = 30f + key.Length * 16f;
        b.box = ui.Block(b.root, Ui.Middle, Vector2.zero, new Vector2(100f, 54f), Ui.Ink, player == 0 ? Ui.Ink : Ui.Cyan, 4f, 0f);
        ui.Fill(b.box, Ui.TopLeft, new Vector2(6f, 5f), new Vector2(cap, 44f), Ui.Paper);
        b.key = ui.Label(b.box, key, 30, Ui.TopLeft, new Vector2(6f, 7f), Ui.Ink, true, TextAnchor.UpperCenter, cap);
        b.text = ui.Label(b.box, "", 28, Ui.TopLeft, new Vector2(cap + 22f, 7f), Ui.Paper, false);
        var m = ui.Block(b.root, Ui.Middle, new Vector2(0f, -64f), new Vector2(260f, 30f), Ui.Steel, Ui.Ink, 5f, 0f);
        b.zone = ui.Fill(m, Ui.TopLeft, Vector2.zero, new Vector2(40f, 30f), Ui.Green, false).rectTransform;
        b.bar = ui.Fill(m, Ui.TopLeft, new Vector2(0f, 7f), new Vector2(10f, 16f), Ui.Mustard, false);
        b.meter = m.gameObject;
        b.arrows = new Image[8];
        for (int i = 0; i < 8; i++) b.arrows[i] = ui.Picture(b.root, Ui.Load("UI/arrow"), Ui.Middle, Vector2.zero, Vector2.one * 56f);
        return b;
    }

    static readonly float[] turns = { 0f, -90f, 180f, 90f };

    void Show(Bubble b, Worker w)
    {
        var s = w?.Near;
        b.root.gameObject.SetActive(s);
        if (!s) return;
        var at = Camera.main.WorldToScreenPoint(w.Body.transform.position + Vector3.up * 2.75f);
        float edge = Screen.width * 0.1f;
        b.root.position = new Vector3(Mathf.Clamp(at.x, edge, Screen.width - edge), Mathf.Min(at.y, Screen.height * 0.72f), 0f);
        var way = s.source ? How.Hold : Jobs.Way(s.job, game.Together);
        string text = L.T(s.source ? s.job == Job.Restock ? "Hold: take a box" : "Hold: take a plate" : way switch
        {
            How.Tap when s.job == Job.Dishes => "Tap fast: wash",
            How.Fill when s.job == Job.Cook => "Hold, let go on green",
            _ => Jobs.Prompts[(int)s.job]
        });
        if (b.text.text != text)
        {
            b.text.text = text;
            float width = b.text.rectTransform.anchoredPosition.x + b.text.preferredWidth + 22f;
            b.box.sizeDelta = new Vector2(width, 54f);
            for (int i = 0; i < 3; i++) ((RectTransform)b.box.GetChild(i)).sizeDelta = new Vector2(width + (i == 2 ? 0f : 8f), i == 2 ? 54f : 62f);
        }
        bool fill = way == How.Fill, code = s.Arrows != null;
        b.ring.gameObject.SetActive(!fill && !code && s.Held > 0f);
        b.ring.fillAmount = s.Held;
        b.meter.SetActive(fill);
        b.box.gameObject.SetActive(!code);
        if (fill)
        {
            float width = Jobs.FillWidth(Save.Card[s.job]);
            b.zone.anchoredPosition = new Vector2((Jobs.FillCenter - width * 0.5f) * 260f, 0f);
            b.zone.sizeDelta = new Vector2(width * 260f, 30f);
            b.bar.rectTransform.sizeDelta = new Vector2(Mathf.Clamp01(s.Held) * 260f, 16f);
        }
        for (int i = 0; i < b.arrows.Length; i++)
        {
            bool on = code && i < s.Arrows.Length;
            b.arrows[i].gameObject.SetActive(on);
            if (!on) continue;
            b.arrows[i].rectTransform.anchoredPosition = new Vector2((i - (s.Arrows.Length - 1) * 0.5f) * 60f, 20f);
            b.arrows[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, turns[s.Arrows[i]]);
            b.arrows[i].color = i < s.Step ? Ui.Green : i == s.Step ? Ui.Mustard : Ui.Paper;
        }
    }

    public void Hud(float left, int[] made, Worker[] workers, Job? stage, Inspector inspector)
    {
        if (!hud) return;
        if (onPad != Controls.OnPad) Signs();
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, left));
        clock.text = $"{seconds / 60}:{seconds % 60:00}";
        bool late = seconds <= 10;
        clock.color = late ? Ui.Alert : Ui.Paper;
        clockFrame.color = late && seconds % 2 == 0 ? Ui.Alert : Ui.Cyan;
        for (int i = 0; i < 5; i++)
        {
            var j = game.Plan.jobs[i];
            tickets[i].Show(made[i], game.Plan.counts[i], stage == j || workers.Any(w => w.Near && w.Near.job == j));
        }
        for (int i = 0; i < 2; i++) Show(bubbles[i], i < workers.Length ? workers[i] : null);
        if (sinkHint.activeSelf != (stage == Job.Dishes)) sinkHint.SetActive(stage == Job.Dishes);
        if (cookHint.activeSelf != (stage == Job.Cook)) cookHint.SetActive(stage == Job.Cook);
        watch.SetActive(inspector);
        eye.gameObject.SetActive(inspector && stage == null && inspector.Looking > 0f);
        if (!inspector) return;
        for (int i = 0; i < strikes.Length; i++) strikes[i].color = i < inspector.Notes ? Ui.Alert : Ui.PaperShade;
        eye.fillAmount = inspector.Looking;
        eye.rectTransform.position = Camera.main.WorldToScreenPoint(inspector.Top);
    }

    public void Heat(float at, int level)
    {
        float width = Jobs.GoldenWidth(level), from = Jobs.GoldenCenter - width * 0.5f;
        golden.anchoredPosition = new Vector2(from * BarWidth, 0f);
        golden.sizeDelta = new Vector2(width * BarWidth, 50f);
        burnt.anchoredPosition = new Vector2((from + width) * BarWidth, 0f);
        burnt.sizeDelta = new Vector2((1f - from - width) * BarWidth, 50f);
        needle.anchoredPosition = new Vector2(Mathf.Clamp01(at) * BarWidth - 10f, 16f);
    }

    public void Banner(string text) { if (banner) banner.text = text ?? ""; }
    public void Count(string text) { if (count) count.text = text; }
    public void Photo(bool on) => ui.Root.GetComponent<Canvas>().enabled = !on;

    public void Pause()
    {
        Open("Pause", game.Resume);
        ui.Dim(over, 0.75f);
        ui.Label(over, "ON BREAK", 120, Ui.Middle, new Vector2(0f, -290f), Ui.Paper, true, TextAnchor.MiddleCenter);
        var resume = ui.Button(over, "BACK TO WORK", Ui.Middle, new Vector2(0f, -120f), Ui.Pink, Color.white, game.Resume, 460f);
        ui.Button(over, "RESTART", Ui.Middle, new Vector2(0f, 6f), Ui.Cyan, Ui.Ink, game.Again, 460f);
        ui.Button(over, "OPTIONS", Ui.Middle, new Vector2(0f, 132f), Ui.Mustard, Ui.Ink, Options, 460f);
        ui.Button(over, "MENU", Ui.Middle, new Vector2(0f, 258f), Ui.Night, Ui.Paper, game.Home, 460f);
        Focus(over, resume);
    }

    public void Close()
    {
        Drop(ref over);
        (OnBack, open) = (null, null);
        PlayerPrefs.Save();
        if (retold) StartHud();
        retold = false;
    }

    public void Results(Receipt r)
    {
        Drop(ref hud);
        var p = Open("Results", game.Menu);
        ui.Dim(p, 0.7f);
        var plan = game.Plan;
        var paper = ui.Block(p, Ui.Middle, new Vector2(0f, 0f), new Vector2(800f, 1000f), Ui.Paper, Ui.Ink);
        ui.Fit(paper, r.failed ? "SHUT DOWN" : game.Mode == Mode.Endless ? L.F("ROUND {0}", game.Round + 1) : r.clean ? "SPOTLESS!" : r.stars > 0 ? "GOOD ENOUGH" : "STILL A MESS", 76, Ui.Top, new Vector2(0f, 40f), Ui.Ink, 740f);
        ui.Fit(paper, Tonight(), 28, Ui.Top, new Vector2(0f, 142f), Ui.Ink, 740f, TextAnchor.MiddleCenter, false);
        for (int i = 0; i < 5; i++)
        {
            ui.Label(paper, Jobs.Titles[(int)plan.jobs[i]], 36, Ui.TopLeft, new Vector2(80f, 204f + i * 58f), Ui.Ink);
            ui.Label(paper, $"{r.made[i]}/{plan.counts[i]}", 36, Ui.TopRight, new Vector2(-80f, 204f + i * 58f), r.made[i] >= plan.counts[i] ? Ui.Green : Ui.Alert, true, TextAnchor.UpperRight, 300f);
        }
        ui.Fill(paper, Ui.Top, new Vector2(0f, 504f), new Vector2(640f, 4f), Faint(0.3f), false);
        ui.Label(paper, "TOTAL", 46, Ui.TopLeft, new Vector2(80f, 520f), Ui.Ink);
        ui.Label(paper, r.total.ToString(), 46, Ui.TopRight, new Vector2(-80f, 520f), Ui.Ink, true, TextAnchor.UpperRight, 400f);
        ui.Label(paper, "Tips", 36, Ui.TopLeft, new Vector2(80f, 586f), Ui.Ink);
        ui.Label(paper, "$" + r.tips, 36, Ui.TopRight, new Vector2(-80f, 586f), Ui.Green, true, TextAnchor.UpperRight, 400f);
        // the stars are stamped one by one
        Stars(paper, 0, Ui.Top, new Vector2(0f, 652f), 132f);
        for (int i = 0; i < r.stars; i++)
        {
            var star = ui.Picture(paper, Ui.Load("UI/star_flat"), Ui.Top, new Vector2((i - 1) * 132f * 1.08f, 652f + 13.2f), Vector2.one * 132f * 0.8f);
            star.color = Ui.Mustard;
            star.rectTransform.pivot = Ui.Middle;
            star.rectTransform.anchoredPosition += new Vector2(0f, -52.8f);
            var d = star.gameObject.AddComponent<Stamp>();
            (d.after, d.landed) = (0.35f + i * 0.3f, Sfx.Stamp);
        }
        string line = r.failed ? L.T("Mr. Dill wrote down four messes.") : r.record ? L.T("New best!") : r.clean ? L.F("{0} seconds to spare", Mathf.CeilToInt(r.left)) : L.T("Three stars when every ticket is done");
        ui.Fit(paper, line, 30, Ui.Top, new Vector2(0f, 804f), Ui.Ink, 740f, TextAnchor.MiddleCenter, false);
        string news = string.Join("\n", r.heroes.Select(h => L.F("{0} joins the crew", L.T(h.Name))).Concat(r.feats.Take(3).Select(f => L.F("Trophy: {0}", L.T(f.Name)))));
        ui.Lines(paper, news, 30, Ui.Top, new Vector2(0f, 854f), Ui.Pink, new Vector2(740f, 128f), TextAnchor.UpperCenter);

        Face(p, game.Hero, Ui.Middle, new Vector2(-680f, 40f), 460f);
        bool next = game.Mode == Mode.Story && plan.step + 1 < Nights.Total && Me.Open(plan.step + 1);
        PushButton first = null;
        if (next) first = ui.Button(p, "NEXT NIGHT", Ui.Middle, new Vector2(680f, -130f), Ui.Pink, Color.white, game.Next, 420f);
        var again = ui.Button(p, "AGAIN", Ui.Middle, new Vector2(680f, 0f), Ui.Cyan, Ui.Ink, game.Again, 420f);
        ui.Button(p, "MENU", Ui.Middle, new Vector2(680f, 130f), Ui.Night, Ui.Paper, game.Menu, 420f);
        Focus(p, first && r.stars > 0 ? first : again);
    }

#if UNITY_EDITOR
    public void Test(string name)
    {
        switch (name)
        {
            case "title": Title(); break;
            case "story": Story(); break;
            case "endless": Endless(); break;
            case "today": Today(); break;
            case "crew": Crew(); break;
            case "locker": Locker(); break;
            case "trophies": Trophies(); break;
            case "options": Options(); break;
        }
    }
#endif
}
