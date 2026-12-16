using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class ShiftGame : MonoBehaviour
{
    enum State { Menu, Card, Countdown, Floor, Sink, Griddle, Paused, Results }

    const float Reach = 1.75f;

    public Crumbs crumbs;
    public CamRig rig;
    public Spot[] spots;
    public SinkStage sink;
    public GriddleStage griddle;
    public Traffic traffic;
    public Transform spawn;

    State state, pausedFrom;
    Screens ui;
    TimeCard card;
    readonly int[] goal = new int[Shift.JobCount], made = new int[Shift.JobCount];
    int night, unlocked, best, done, total;
    float timeLeft, countdown, banner;
    int lastTick;
    Spot near, bagSpot;

    void Awake()
    {
        Time.timeScale = 1f;
        Sfx.Init();
        unlocked = Mathf.Clamp(PlayerPrefs.GetInt("Moplight.NightV2", 1), 1, Shift.MaxNight);
        best = PlayerPrefs.GetInt("Moplight.BestV2", 0);
        card = TimeCard.Load(PlayerPrefs.GetString("Moplight.Card", ""));
        night = unlocked;
        if (!FindAnyObjectByType<EventSystem>()) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ui = new Screens(new Ui(), new Screens.Actions
        {
            Start = OpenCard,
            Night = () => { night = night >= unlocked ? 1 : night + 1; RefreshMenu(); },
            Volume = () => { Sfx.Volume = Sfx.Volume > 0.99f ? 0f : Mathf.Round((Sfx.Volume + 0.2f) * 5f) / 5f; RefreshMenu(); },
            Quit = Quit,
            SetLevel = SetLevel,
            ClearCard = () => { card.Clear(); RefreshCard(); },
            Punch = Punch,
            Resume = Resume,
            Retry = OpenCard,
            Menu = OpenMenu,
            Next = () => { night = Mathf.Min(night + 1, Shift.MaxNight); OpenCard(); }
        });
    }

    void Start() => OpenMenu();

    void OpenMenu()
    {
        Time.timeScale = 1f;
        state = State.Menu;
        crumbs.CanMove = false;
        Dress(Mathf.Max(night, 5));
        crumbs.Place(new Vector3(1.2f, 0f, -0.4f));
        crumbs.SetTrash(false);
        rig.Cut(null);
        rig.follow = false;
        RefreshMenu();
        Show(ui.Menu);
        Sfx.Music(0.85f);
    }

    void RefreshMenu()
    {
        ui.NightButton.text = $"NIGHT {night}";
        ui.VolumeButton.text = $"VOLUME {Mathf.RoundToInt(Sfx.Volume * 100f)}%";
        ui.Best.text = best > 0 ? $"Best shift: {best}" : "First shift tonight";
    }

    void OpenCard()
    {
        Time.timeScale = 1f;
        state = State.Card;
        crumbs.CanMove = false;
        crumbs.SetTrash(false);
        crumbs.Place(spawn.position);
        rig.Cut(null);
        rig.follow = true;
        Dress(night);
        ui.CardNight.text = $"Night {night}: {goal[0]} bag{(goal[0] > 1 ? "s" : "")}, {goal[2]} tables, {goal[3]} plate{(goal[3] > 1 ? "s" : "")}, {goal[4]} pancake{(goal[4] > 1 ? "s" : "")}. Punch ten points.";
        RefreshCard();
        Show(ui.Card);
        Sfx.Music(0.85f);
    }

    void SetLevel(Job job, int level)
    {
        int before = card[job];
        card.Set(job, level);
        if (card[job] == before) Sfx.Tick();
        else Sfx.Stamp();
        RefreshCard();
    }

    void RefreshCard()
    {
        for (int i = 0; i < Shift.JobCount; i++) ui.Rows[i].Show(card[(Job)i], Shift.Effect((Job)i, card[(Job)i]));
        ui.PointsLeft.text = card.Left.ToString();
        ui.PointsLeft.color = card.Left > 0 ? Ui.Mustard : Ui.Paper;
        ui.PunchIn.interactable = card.Left == 0;
    }

    void Dress(int forNight)
    {
        done = total = 0;
        for (int i = 0; i < Shift.JobCount; i++)
        {
            var job = (Job)i;
            goal[i] = Shift.Count(job, forNight);
            made[i] = 0;
            total += goal[i];
            var pool = System.Array.FindAll(spots, s => s.job == job);
            for (int k = pool.Length - 1; k > 0; k--)
            {
                int j = Random.Range(0, k + 1);
                (pool[k], pool[j]) = (pool[j], pool[k]);
            }
            for (int k = 0; k < pool.Length; k++) pool[k].SetActive(k < goal[i] && job != Job.TakeOut);
            ui.Tickets[i].Clear();
        }
        bagSpot = near = null;
        traffic.Open(Shift.Cars(forNight));
    }

    void Punch()
    {
        PlayerPrefs.SetString("Moplight.Card", card.Save());
        timeLeft = Shift.RoundTime;
        countdown = 3f;
        lastTick = 4;
        banner = 0f;
        ui.HudNight.text = $"NIGHT {night}";
        state = State.Countdown;
        Show(ui.Hud);
        RefreshHud();
        Sfx.Stamp();
    }

    void Resume()
    {
        Time.timeScale = 1f;
        state = pausedFrom;
        Show(ui.Hud);
    }

    void Show(RectTransform screen)
    {
        ui.Show(screen);
        Cursor.visible = screen != ui.Hud || state == State.Sink;
    }

    void Finish()
    {
        state = State.Results;
        crumbs.CanMove = false;
        rig.Cut(null);
        bool clean = done >= total;
        int score = Shift.Score(done, total, timeLeft), stars = Shift.Stars(done, total);
        bool record = score > best;
        if (record) PlayerPrefs.SetInt("Moplight.BestV2", best = score);
        bool opened = clean && night == unlocked && unlocked < Shift.MaxNight;
        if (opened) PlayerPrefs.SetInt("Moplight.NightV2", ++unlocked);
        PlayerPrefs.Save();

        ui.ResultTitle.text = clean ? "SPOTLESS!" : "SHIFT OVER";
        ui.ResultNight.text = $"Night {night} at the diner";
        for (int i = 0; i < Shift.JobCount; i++)
        {
            ui.ResultCounts[i].text = $"{made[i]}/{goal[i]}";
            ui.ResultCounts[i].color = made[i] >= goal[i] ? Ui.Green : Ui.Alert;
        }
        ui.ResultTotal.text = score.ToString();
        for (int i = 0; i < 3; i++) ui.Stars[i].color = i < stars ? Ui.Mustard : Ui.PaperShade;
        int missing = total - done;
        ui.ResultLine.text = clean ? night == Shift.MaxNight ? "Ten nights. The keys are yours now." : $"{Mathf.CeilToInt(timeLeft)} seconds to spare{(record ? ". New best!" : ".")}"
            : $"{missing} job{(missing > 1 ? "s" : "")} short of a clean shift.";
        bool next = night < unlocked;
        ui.NextObject.SetActive(next);
        ui.ResultFocus.first = next ? ui.NextObject : ui.Results.Find("RETRY").gameObject;
        Show(ui.Results);
        Sfx.Music(0.85f);
        if (clean) Sfx.Fanfare();
        else Sfx.Buzzer();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        ui.Banner.gameObject.SetActive((banner -= dt) > 0f);
        switch (state)
        {
            case State.Countdown: Countdown(dt); break;
            case State.Floor: case State.Sink: case State.Griddle: Work(dt); break;
            case State.Paused when Controls.PausePressed: Resume(); break;
            case State.Card when Controls.PausePressed: OpenMenu(); break;
        }
#if UNITY_EDITOR
        var k = UnityEngine.InputSystem.Keyboard.current;
        if (k != null && k.f5Key.wasPressedThisFrame && state is State.Menu or State.Card)
        {
            unlocked = Shift.MaxNight;
            night = night % Shift.MaxNight + 1;
            if (state == State.Card) OpenCard();
            else RefreshMenu();
        }
        if (k != null && k.f6Key.wasPressedThisFrame) timeLeft += 60f;
#endif
    }

    void Countdown(float dt)
    {
        countdown -= dt;
        int n = Mathf.CeilToInt(countdown);
        if (n != lastTick && n > 0) Sfx.Beep();
        lastTick = n;
        ui.Count.text = n > 0 ? n.ToString() : "";
        if (countdown > 0f) return;
        state = State.Floor;
        crumbs.CanMove = true;
        lastTick = 99;
        Say("CLEAN UP!");
        Sfx.Go();
        Sfx.Music(1f);
    }

    void Say(string text)
    {
        ui.Banner.text = text;
        banner = 1.6f;
    }

    void Work(float dt)
    {
        if (Controls.PausePressed)
        {
            pausedFrom = state;
            state = State.Paused;
            Time.timeScale = 0f;
            banner = 0f;
            Show(ui.Pause);
            return;
        }
        timeLeft -= dt;
        int seconds = Mathf.CeilToInt(timeLeft);
        if (seconds != lastTick && seconds is <= 10 and > 0)
        {
            Sfx.Tick();
            if (seconds == 10) Sfx.Music(1.2f);
        }
        lastTick = seconds;

        if (state == State.Floor) Floor(dt);
        else if (state == State.Sink) Wash(dt);
        else Cook(dt);

        if (state is State.Results) return;
        RefreshHud();
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            Finish();
        }
    }

    void Floor(float dt)
    {
        if (traffic.Hits(crumbs.transform.position))
        {
            Sfx.Horn();
            Sfx.Thud();
            rig.Shake(1f);
            Fx.Dust(crumbs.transform.position + Vector3.up, 24);
            if (crumbs.HasTrash)
            {
                crumbs.SetTrash(false);
                bagSpot.SetActive(true);
                Undo(Job.Collect);
                Say("HIT! THE BAG IS BACK INSIDE");
            }
            else Say("LOOK BOTH WAYS!");
            crumbs.Place(spawn.position);
        }

        var before = near;
        near = Nearest();
        if (before && before != near) before.Held = 0f;
        if (!near) return;
        if (near.station)
        {
            if (!Controls.UsePressed) return;
            if (near.job == Job.Dishes) EnterSink();
            else EnterGriddle();
            return;
        }
        crumbs.CanMove = !Controls.UseHeld;
        if (!Controls.UseHeld)
        {
            near.Held = 0f;
            return;
        }
        if (near.Held <= 0f) Fx.Dust(near.transform.position + Vector3.up * 0.5f, 5);
        near.Held += dt;
        if (near.Held < Shift.HoldTime(near.job, Level(near.job))) return;
        crumbs.CanMove = true;
        var spot = near;
        if (spot.job == Job.TakeOut)
        {
            crumbs.SetTrash(false);
            spot.Held = 0f;
            Sfx.Thud();
        }
        else
        {
            spot.SetActive(false);
            if (spot.job == Job.Collect)
            {
                bagSpot = spot;
                crumbs.SetTrash(true);
                Sfx.Pickup();
            }
        }
        near = null;
        Complete(spot.job, spot.transform.position + Vector3.up);
    }

    int Level(Job job) => Shift.Effective(job, card[job], crumbs.HasTrash);

    Spot Nearest()
    {
        Spot found = null;
        float nearest = float.MaxValue;
        foreach (var s in spots)
        {
            bool open = s.job switch
            {
                Job.TakeOut => crumbs.HasTrash,
                Job.Collect => s.Active && !crumbs.HasTrash,
                _ => s.Active
            };
            s.marker.gameObject.SetActive(open);
            if (!open) continue;
            Vector3 d = s.transform.position - crumbs.transform.position;
            d.y = 0f;
            if (d.magnitude >= Reach) continue;
            float score = d.magnitude - Vector3.Dot(d.normalized, crumbs.Facing) * 0.7f;
            if (score >= nearest) continue;
            nearest = score;
            found = s;
        }
        return found;
    }

    void EnterSink()
    {
        state = State.Sink;
        crumbs.CanMove = false;
        rig.Cut(sink.view);
        sink.Begin(Level(Job.Dishes));
        Cursor.visible = true;
        Sfx.Dishes();
    }

    void EnterGriddle()
    {
        state = State.Griddle;
        crumbs.CanMove = false;
        rig.Cut(griddle.view);
        griddle.Begin(Level(Job.Cook));
        Sfx.Click();
    }

    void Leave()
    {
        state = State.Floor;
        banner = 0f;
        crumbs.CanMove = true;
        rig.Cut(null);
        Cursor.visible = false;
    }

    void Wash(float dt)
    {
        if (sink.Tick(dt)) Complete(Job.Dishes, sink.transform.position + Vector3.up * 0.5f);
        if (state == State.Sink && (Controls.BackPressed || made[(int)Job.Dishes] >= goal[(int)Job.Dishes])) Leave();
    }

    void Cook(float dt)
    {
        var outcome = griddle.Tick(dt, Controls.UsePressed || Controls.ClickPressed);
        if (outcome == GriddleStage.Outcome.Burnt) Say("BURNT! NEW PANCAKE");
        else if (outcome == GriddleStage.Outcome.Raw) Say("STILL RAW");
        else if (outcome == GriddleStage.Outcome.Done) Complete(Job.Cook, griddle.transform.position + Vector3.up * 0.5f);
        if (state == State.Griddle && (Controls.BackPressed || made[(int)Job.Cook] >= goal[(int)Job.Cook])) Leave();
    }

    void Complete(Job job, Vector3 at)
    {
        made[(int)job]++;
        done++;
        Fx.Sparkle(at);
        Sfx.Ding();
        if (made[(int)job] >= goal[(int)job])
            foreach (var s in spots)
                if (s.job == job && s.station) s.SetActive(false);
        if (done < total) return;
        RefreshHud();
        Finish();
    }

    void Undo(Job job)
    {
        made[(int)job]--;
        done--;
    }

    void RefreshHud()
    {
        int seconds = Mathf.Max(0, Mathf.CeilToInt(timeLeft));
        ui.Clock.text = $"{seconds / 60}:{seconds % 60:00}";
        bool late = seconds <= 10;
        ui.Clock.color = late ? Color.Lerp(Ui.Alert, Ui.Paper, Mathf.PingPong(Time.time * 3f, 0.6f)) : Ui.Paper;
        ui.ClockFrame.color = late ? Ui.Alert : Ui.Cyan;
        bool floor = state == State.Floor;
        for (int i = 0; i < Shift.JobCount; i++)
        {
            bool active = floor ? near && (int)near.job == i : state == State.Sink ? i == (int)Job.Dishes : state == State.Griddle && i == (int)Job.Cook;
            ui.Tickets[i].Show(made[i], goal[i], active);
        }
        ui.CarryNote.SetActive(floor && crumbs.HasTrash);
        ui.SinkHint.SetActive(state == State.Sink);
        ui.CookHint.SetActive(state == State.Griddle);
        if (state == State.Griddle) ui.SetHeat(griddle.Needle, griddle.Level);

        bool prompt = floor && near;
        ui.Prompt.gameObject.SetActive(prompt);
        if (!prompt) return;
        ui.PromptText.text = near.job switch
        {
            Job.Collect => "Hold: tie up bag",
            Job.TakeOut => "Hold: throw it in",
            Job.Tidy => "Hold: clear table",
            Job.Dishes => "Wash dishes",
            _ => "Cook pancakes"
        };
        ui.Ring.fillAmount = near.station ? 0f : near.Held / Shift.HoldTime(near.job, Level(near.job));
        Vector3 screen = Camera.main.WorldToScreenPoint(near.transform.position + Vector3.up * 2.9f);
        ui.Prompt.position = new Vector3(screen.x, screen.y, 0f);
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
