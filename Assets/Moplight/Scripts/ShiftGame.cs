using System.Collections;
using System.Linq;
using Mop.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public enum Mode { Story, Endless, Daily }

/// Runs a shift from the time card to the receipt.
public class ShiftGame : MonoBehaviour
{
    enum State { Loading, Menu, Card, Countdown, Floor, Sink, Griddle, Closing, Paused, Results }

    [SerializeField] Catalog catalog;
    [SerializeField] Crumbs[] people;
    [SerializeField] Inspector inspector;
    [SerializeField] CamRig rig;
    [SerializeField] SinkStage sink;
    [SerializeField] GriddleStage griddle;

    State state, pausedFrom;
    Screens ui;
    Worker[] workers;
    readonly int[] made = new int[5];
    float left, countdown, banner, closing;
    int lastTick, done, score, seed, dayOf;
    bool shut;
    string dailyHero;

    public Catalog Catalog => catalog;
    public Venue Venue { get; private set; }
    public Plan Plan { get; private set; }
    public Mode Mode { get; private set; }
    public bool Together { get => Controls.Together; set => Controls.Together = value; }
    public int Round { get; private set; }
    public int Score => score + Nights.Score(done, 999, 0f);
    public string Hero => Mode == Mode.Daily && dailyHero != null ? dailyHero : Save.Me.hero;
    public static int Today => System.DateTime.Now.Year * 10000 + System.DateTime.Now.Month * 100 + System.DateTime.Now.Day;

    /// Pressing Play with a place open brings the rest of the game along.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (!FindAnyObjectByType<ShiftGame>() && FindAnyObjectByType<Venue>()) SceneManager.LoadScene("Game", LoadSceneMode.Additive); }

    void Awake()
    {
        Time.timeScale = 1f;
        catalog.Use();
        Sfx.Init();
        Save.Pace();
        workers = people.Select((c, i) => { c.Player = i; return new Worker(this, c); }).ToArray();
        if (!FindAnyObjectByType<EventSystem>()) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ui = new Screens(this, new Ui());
    }

    IEnumerator Start()
    {
        SceneManager.SetActiveScene(gameObject.scene);
        Venue = FindAnyObjectByType<Venue>();
        if (Venue) Venue.Light(); else yield return Travel(Save.Me.Reached / Nights.PerVenue);
        Menu();
    }

    IEnumerator Travel(int venue)
    {
        state = State.Loading;
        ui.Veil(true);
        if (Venue) { var old = Venue.gameObject.scene; Venue = null; yield return SceneManager.UnloadSceneAsync(old); }
        yield return SceneManager.LoadSceneAsync(catalog.venues[venue].scene, LoadSceneMode.Additive);
        Venue = FindAnyObjectByType<Venue>();
        Venue.Light();
        ui.Veil(false);
    }

    // ---- menus --------------------------------------------------------------------------------------

    public void Menu()
    {
        StopAllCoroutines();
        ui.Veil(false);
        Time.timeScale = 1f;
        state = State.Menu;
        Mode = Mode.Story;
        int v = System.Array.IndexOf(catalog.venues, Venue.Card);
        Plan = Nights.Story(v, 3);
        Venue.Dress(Plan, true);
        Cast(false);
        rig.Cut(null);
        rig.follow = false;
        Sfx.Song(catalog.menuSong, 1f);
        Cursor.visible = true;
        ui.Title();
    }

    /// Everybody in their clothes and at the door.
    void Cast(bool working)
    {
        for (int i = 0; i < people.Length; i++)
        {
            people[i].gameObject.SetActive(i == 0 || Together && working);
            string who = i == 0 ? Hero : Other();
            people[i].Doll.Wear(catalog.Sheet(who));
            people[i].Place(working ? Venue.Spawn(i) : new Vector3(1.2f, 0f, -0.4f));
            people[i].Take(Hands.None);
            people[i].CanMove = people[i].Cheer = false;
            people[i].Pace = Save.Me.Speed;
            workers[i].Reset();
        }
        rig.second = Together && working ? people[1].transform : null;
        inspector.gameObject.SetActive(false);
    }

    string Other() { int i = System.Array.FindIndex(Heroes.All, h => h.Key == Save.Me.hero); return Heroes.All[(i + 1) % Heroes.All.Length].Key; }

    public void Story(int venue, int night) { Mode = Mode.Story; Go(Nights.Story(venue, night)); }

    public void Endless(int venue)
    {
        Mode = Mode.Endless;
        Round = 0;
        score = 0;
        seed = Random.Range(1, 99999);
        left = 0f;
        Go(Nights.Round(venue, 0, (uint)seed));
    }

    public void Daily()
    {
        Mode = Mode.Daily;
        Together = false;
        // the shift belongs to the day it started, also when it ends after midnight
        dayOf = Today;
        Go(Nights.Daily(dayOf, out dailyHero));
    }

    public void Again() { if (Mode == Mode.Endless) Endless(Plan.venue); else Go(Plan); }
    public void Next() => Story(Plan.step + 1 < Nights.Total ? (Plan.step + 1) / Nights.PerVenue : 0, (Plan.step + 1) % Nights.PerVenue);

    void Go(Plan p)
    {
        Plan = p;
        Time.timeScale = 1f;
        StartCoroutine(Load());

        IEnumerator Load()
        {
            if (Venue.Card != catalog.venues[p.venue]) yield return Travel(p.venue);
            Punchcard();
        }
    }

    void Punchcard()
    {
        state = State.Card;
        if (Mode != Mode.Endless || Round == 0) score = 0;
        done = 0;
        System.Array.Clear(made, 0, 5);
        Save.Card.Fit(Plan, Save.Me.Points);
        Venue.Dress(Plan, true);
        Venue.Traffic.Pace = Save.Me.Traffic;
        Cast(true);
        rig.Cut(null);
        rig.follow = true;
        Cursor.visible = true;
        Sfx.Song(Venue.Card.song, 0.85f);
        ui.Card();
    }

    /// Going home between two rounds of the night shift still writes the score down.
    public void Home() { Time.timeScale = 1f; if (Mode == Mode.Endless && Round > 0) Close(false); else Menu(); }

    public void Punch()
    {
        Save.Write();
        left = (Mode == Mode.Endless && Round > 0 ? left + 24f : Nights.Time) + (Round == 0 || Mode != Mode.Endless ? Save.Me.Extra : 0f) + (PlayerPrefs.GetInt("Moplight.Calm", 0) == 1 ? 25f : 0f);
        countdown = 3f;
        lastTick = 4;
        banner = 0f;
        foreach (var m in Venue.Mice) m.Escape = Jobs.Escape(Save.Card[Job.Critters]);
        if (Plan.inspector) inspector.Begin(catalog.inspector, Venue.Post);
        state = State.Countdown;
        Cursor.visible = false;
        Sfx.Stamp();
        ui.StartHud();
        Refresh();
    }

    public void Pause()
    {
        pausedFrom = state;
        state = State.Paused;
        Time.timeScale = 0f;
        Cursor.visible = true;
        Controls.Still();
        ui.Pause();
    }

    /// Nobody loses a shift because somebody called.
    void OnApplicationFocus(bool on) { if (!on && !Application.isEditor && Working) Pause(); }
    void OnApplicationQuit() { Controls.Still(); Save.Write(); }
    bool Working => state is State.Countdown or State.Floor or State.Sink or State.Griddle;

    public void Resume()
    {
        Time.timeScale = 1f;
        state = pausedFrom;
        Cursor.visible = state == State.Sink;
        ui.Close();
    }

    // ---- frame --------------------------------------------------------------------------------------

    void Update()
    {
        float dt = Time.deltaTime;
        Controls.Tick();
        if (Working && (Controls.Lost || state == State.Countdown && Controls.PausePressed)) { Pause(); return; }
        if ((banner -= dt) <= 0f) ui.Banner(null);
#if UNITY_EDITOR
        if (Bot) Drive(dt);
#endif
        switch (state)
        {
            case State.Menu: case State.Results: if (Controls.BackPressed && ui.OnBack != null) ui.OnBack(); break;
            case State.Card: if (Controls.PausePressed) Home(); break;
            case State.Paused: if (Controls.BackPressed && ui.OnBack != null) ui.OnBack(); else if (Controls.PausePressed) Resume(); break;
            case State.Closing: if ((closing -= dt) <= 0f) Close(shut); break;
            case State.Countdown: Countdown(dt); break;
            case State.Floor: case State.Sink: case State.Griddle: Work(dt); break;
        }
        if (Venue) foreach (var m in Venue.Mice) if (m.gameObject.activeInHierarchy) m.Run(Closest(m.transform.position), state == State.Paused ? 0f : dt);
    }

    Vector3 Closest(Vector3 p) => people.Where(c => c.gameObject.activeSelf).Select(c => c.transform.position).OrderBy(q => (q - p).sqrMagnitude).First();

    void Countdown(float dt)
    {
        countdown -= dt;
        int n = Mathf.CeilToInt(countdown);
        if (n != lastTick && n > 0) Sfx.Beep();
        lastTick = n;
        ui.Count(n > 0 ? n.ToString() : "");
        if (countdown > 0f) return;
        state = State.Floor;
        foreach (var c in people) c.CanMove = true;
        lastTick = 99;
        Say(Plan.inspector ? "Mr. Dill is here. Look busy!" : "Clean up!");
        Sfx.Go();
        Sfx.Song(Venue.Card.song, 1f);
    }

    public void Say(string text)
    {
        ui.Banner(L.T(text));
        banner = 1.7f;
    }

    public void Shake() => rig.Shake(1f);
    public int Waiting(Job j) => Venue.Spots.Count(s => s.job == j && !s.source && s.Active) - people.Count(c => c.gameObject.activeSelf && c.Hands == (j == Job.Restock ? Hands.Crate : Hands.Plate));

    void Work(float dt)
    {
        if (Controls.PausePressed) { Pause(); return; }
        left -= dt;
        int seconds = Mathf.CeilToInt(left);
        if (seconds != lastTick && seconds is <= 10 and > 0)
        {
            Sfx.Tick();
            if (seconds == 10) Sfx.Song(Venue.Card.song, 1.18f);
        }
        lastTick = seconds;

        if (state == State.Floor) foreach (var w in workers) { if (w.Body.gameObject.activeSelf && state == State.Floor) w.Tick(dt); }
        else if (state == State.Sink) Wash(dt);
        else Cook(dt);
        if (state is State.Closing or State.Results or State.Card) return;

        if (Plan.inspector && inspector.Tick(Venue.Spots, dt))
        {
            Save.Me.strikes++;
            Sfx.Stamp();
            Say("He wrote that down");
            if (inspector.Notes >= Inspector.Strikes) { Finish(true); return; }
        }
        Refresh();
        if (left <= 0f) { left = 0f; Finish(false); }
    }

    /// Arrows over the dumpster, the pantry and the pass only when somebody can use them.
    void Guide()
    {
        foreach (var s in Venue.Spots) if (s.source || s.job == Job.TakeOut) s.Point(workers.Any(w => w.Body.gameObject.activeSelf && w.Open(s)));
    }

    void Refresh()
    {
        Guide();
        ui.Hud(left, made, state == State.Floor || state == State.Countdown ? workers.Where(w => w.Body.gameObject.activeSelf && state == State.Floor).ToArray() : System.Array.Empty<Worker>(),
            state == State.Sink ? Job.Dishes : state == State.Griddle ? Job.Cook : null, Plan.inspector ? inspector : null);
        if (state == State.Griddle) ui.Heat(griddle.Needle, griddle.Level);
    }

    // ---- work ---------------------------------------------------------------------------------------

    public void Enter(Job job, int level)
    {
        people[0].CanMove = false;
        if (job == Job.Dishes)
        {
            state = State.Sink;
            rig.Cut(sink.view);
            sink.Begin(level);
            Cursor.visible = true;
            Sfx.Dishes();
        }
        else
        {
            state = State.Griddle;
            rig.Cut(griddle.view);
            griddle.Begin(level);
            Sfx.Click();
        }
    }

    void Leave()
    {
        state = State.Floor;
        banner = 0f;
        people[0].CanMove = true;
        rig.Cut(null);
        Cursor.visible = false;
    }

    bool Enough(Job j) => made[Plan.Slot(j)] >= Plan.counts[Plan.Slot(j)];

    void Wash(float dt)
    {
        if (sink.Tick(dt)) Complete(Job.Dishes, sink.transform.position + Vector3.up * 0.5f);
        if (state == State.Sink && (Controls.BackPressed || Enough(Job.Dishes))) Leave();
    }

    void Cook(float dt)
    {
        var r = griddle.Tick(dt, Controls.Pressed(0) || Controls.ClickPressed);
        if (r == GriddleStage.Outcome.Burnt) { Save.Me.burnt++; Say("Burnt! New pancake"); }
        else if (r == GriddleStage.Outcome.Raw) Say("Still raw");
        else if (r == GriddleStage.Outcome.Flipped) Save.Me.perfectPancakes++;
        else if (r == GriddleStage.Outcome.Done) { Save.Me.perfectPancakes++; Complete(Job.Cook, griddle.transform.position + Vector3.up * 0.5f); }
        if (state == State.Griddle && (Controls.BackPressed || Enough(Job.Cook))) Leave();
    }

    public void Complete(Job job, Vector3 at)
    {
        int i = Plan.Slot(job);
        made[i]++;
        done++;
        Save.Me.done[(int)job]++;
        Fx.Sparkle(at);
        Sfx.Ding();
        ui.Points(at, 100);
        Controls.Buzz(0.1f, 0.35f, 0.12f);
        if (made[i] >= Plan.counts[i] && job is Job.Dishes or Job.Cook) foreach (var s in Venue.Spots) if (s.job == job && made[i] >= Plan.counts[i]) s.SetActive(false);
        if (done < Plan.Total) return;
        Refresh();
        if (Mode != Mode.Endless) { Finish(false); return; }
        score += Nights.Score(done, Plan.Total, 0f);
        Round++;
        Plan = Nights.Round(Plan.venue, Round, (uint)seed);
        Sfx.Fanfare();
        Punchcard();
    }

    public void Undo(Job job)
    {
        made[Plan.Slot(job)]--;
        done--;
        Save.Me.done[(int)job]--;
    }

    /// The last look at the place before the receipt.
    void Finish(bool failed)
    {
        bool clean = done >= Plan.Total && !failed;
        (state, closing, shut) = (State.Closing, clean ? 1.6f : 1.1f, failed);
        foreach (var c in people)
        {
            c.CanMove = false;
            c.Cheer = clean;
            if (clean) { c.Take(Hands.None); Fx.Sparkle(c.transform.position + Vector3.up * 1.4f, 40); }
        }
        rig.Cut(null);
        Refresh();
        if (clean) Sfx.Fanfare(); else Sfx.Buzzer();
        Say(failed ? "SHUT DOWN" : clean ? "SPOTLESS!" : "Time's up!");
    }

    void Close(bool failed)
    {
        state = State.Results;
        foreach (var c in people) c.CanMove = c.Cheer = false;
        rig.Cut(null);
        Cursor.visible = true;
        Controls.Still();
        var me = Save.Me;
        bool clean = done >= Plan.Total;
        int stars = failed ? 0 : Nights.Stars(done, Plan.Total), total = Mode == Mode.Endless ? score + done * 100 : Nights.Score(done, Plan.Total, left), was = me.Stars;
        bool record = false;
        me.shifts++;
        if (!me.played.Contains(Hero)) me.played.Add(Hero);
        if (Together) me.together++;
        if (clean) { me.clean++; me.fastest = Mathf.Max(me.fastest, Mathf.CeilToInt(left)); }
        if (Plan.inspector && !failed && stars > 0) me.inspections++;
        switch (Mode)
        {
            case Mode.Story:
                record = total > me.best[Plan.step];
                me.best[Plan.step] = Mathf.Max(total, me.best[Plan.step]);
                me.stars[Plan.step] = Mathf.Max(stars, me.stars[Plan.step]);
                break;
            case Mode.Endless:
                record = total > me.endlessBest;
                me.endlessBest = Mathf.Max(total, me.endlessBest);
                me.endlessRounds = Mathf.Max(me.endlessRounds, Round);
                stars = Mathf.Min(3, Round / 2);
                break;
            case Mode.Daily:
                if (me.dailyDay != dayOf) { me.dailyDay = dayOf; me.dailyBest = 0; me.dailies++; }
                record = total > me.dailyBest;
                me.dailyBest = Mathf.Max(total, me.dailyBest);
                break;
        }
        int tips = me.Tips(total, stars);
        me.Earn(tips);
        var fresh = Heroes.All.Where(h => h.Stars > was && h.Stars <= me.Stars).ToArray();
        var feats = Feats.Check(me);
        Save.Write();
        Sfx.Song(Venue.Card.song, 0.85f);
        if (Mode == Mode.Endless && record) Sfx.Fanfare();
        ui.Results(new Screens.Receipt { failed = failed, clean = clean, stars = stars, total = total, tips = tips, record = record, left = left, made = (int[])made.Clone(), heroes = fresh, feats = feats.ToArray() });
    }

    public void Quit()
    {
        Save.Write();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

#if UNITY_EDITOR
    // ---- shortcuts for testing ------------------------------------------------------------------------

    public bool Bot { get; set; }
    float wait;

    public void TestNight(int step) => Story(step / 6, step % 6);
    public void TestStars(int n) { for (int i = 0; i < 30; i++) Save.Me.stars[i] = n; Save.Me.tips = 900; }
    public void TestTime(float t) => left = t;
    public void TestPage(string p) => ui.Test(p);
    public void TestPut(float x, float z) => people[0].Place(new Vector3(x, 0f, z));
    public void TestPhoto(bool on) => ui.Photo(on);
    public void TestTogether(bool on) => Together = on;
    public string TestState() => $"{state} {done}/{(Plan == null ? 0 : Plan.Total)} left {left:0} round {Round} near {workers[0].Near} hands {people[0].Hands}";

    /// Goes to each job and does it, slowly and without looking at the traffic.
    void Drive(float dt)
    {
        if (state == State.Card) { if ((wait += dt) > 1f) { wait = 0f; Nights.Best(Plan, Save.Me.Points, 1f, Save.Card); Punch(); } return; }
        if (state is State.Sink or State.Griddle) { if ((wait += dt) > 1.2f) { wait = 0f; var j = state == State.Sink ? Job.Dishes : Job.Cook; Complete(j, Vector3.zero); if (state is State.Sink or State.Griddle && Enough(j)) Leave(); } return; }
        if (state != State.Floor) return;
        var w = workers[0];
        var at = w.Body.transform.position;
        Spot goal = Venue.Spots.Where(w.Open).OrderBy(s => (s.transform.position - at).sqrMagnitude + (s.job == Job.TakeOut ? -500f : s.source ? 60f : 0f)).FirstOrDefault();
        if (!goal) return;
        var d = goal.transform.position - at;
        d.y = 0f;
        if (d.magnitude > 1f) { w.Body.Place(at + d.normalized * Mathf.Min(d.magnitude, 5f * dt)); return; }
        if ((wait += dt) < 0.8f) return;
        wait = 0f;
        w.Force(goal);
    }
#endif
}
