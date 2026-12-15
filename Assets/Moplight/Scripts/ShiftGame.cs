using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class ShiftGame : MonoBehaviour
{
    enum State { Menu, Countdown, Working, Paused, Results }

    public Janitor janitor;
    public CamFollow cameraRig;
    public Chore[] chores;
    public Dropoff[] dropoffs;
    public Transform spawn;

    static readonly ChoreKind[] Kinds = { ChoreKind.Wipe, ChoreKind.Mop, ChoreKind.Dishes, ChoreKind.Trash, ChoreKind.Chair };
    const float Reach = 1.9f;

    State state;
    int night = 1, unlocked, best, done, total;
    float timeLeft, countdown, lastTick, workSound;
    readonly Dictionary<ChoreKind, int> goal = new(), left = new();
    Component target;
    Chore working;

    Ui ui;
    RectTransform menu, hud, pause, results, prompt;
    Text timerLabel, nightLabel, count, promptLabel, menuNight, volumeLabel, bestLabel, resultTitle, resultLine, resultScore, resultBest;
    Text[] checklist;
    Image ring;
    Image[] stars;
    GameObject nextButton;
    RectTransform retryRect, menuRect;

    void Awake()
    {
        Time.timeScale = 1f;
        Sfx.Init();
        unlocked = Mathf.Clamp(PlayerPrefs.GetInt("Moplight.Night", 1), 1, Shift.MaxNight);
        best = PlayerPrefs.GetInt("Moplight.Best", 0);
        night = unlocked;
        BuildUi();
        ShowMenu();
    }

    void BuildUi()
    {
        if (!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ui = new Ui("UI", 10);
        var dimColor = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.88f);
        var grey = new Color(0.45f, 0.4f, 0.6f);

        menu = ui.Group(ui.Root);
        var logoTex = Resources.Load<Texture2D>("UI/logo");
        var logo = new GameObject("Logo", typeof(RectTransform), typeof(RawImage));
        Ui.Place(logo, menu, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(900f, 900f * logoTex.height / logoTex.width));
        logo.GetComponent<RawImage>().texture = logoTex;
        logo.GetComponent<RawImage>().raycastTarget = false;
        logo.AddComponent<Bob>();
        var card = ui.Panel(menu, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(500f, 520f), dimColor);
        var play = ui.MakeButton(card, "START SHIFT", new Vector2(0.5f, 1f), new Vector2(0f, -40f), Ui.Coral, StartShift, 420f);
        menuNight = ui.MakeButton(card, "", new Vector2(0.5f, 1f), new Vector2(0f, -140f), Ui.Teal, CycleNight, 420f).GetComponentInChildren<Text>();
        volumeLabel = ui.MakeButton(card, "", new Vector2(0.5f, 1f), new Vector2(0f, -240f), Ui.Teal, CycleVolume, 420f).GetComponentInChildren<Text>();
        ui.MakeButton(card, "QUIT", new Vector2(0.5f, 1f), new Vector2(0f, -340f), grey, Quit, 420f);
        bestLabel = ui.Label(card, "", 34, new Vector2(0.5f, 0f), new Vector2(0f, 40f), Ui.Sun, true);
        ui.Label(menu, "WASD or left stick to move     E, SPACE or A to clean (hold to wipe and mop)     ESC to pause", 24,
            new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Color(1f, 1f, 1f, 0.8f));
        menu.gameObject.AddComponent<MenuFocus>().first = play.gameObject;

        hud = ui.Group(ui.Root);
        var timerPanel = ui.Panel(hud, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(240f, 120f), dimColor);
        timerLabel = ui.Label(timerPanel, "90", 80, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Color.white, true);
        var nightPanel = ui.Panel(hud, new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(260f, 90f), dimColor);
        nightPanel.pivot = new Vector2(0f, 1f);
        nightLabel = ui.Label(nightPanel, "", 48, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Ui.Sun, true);
        var list = ui.Panel(hud, new Vector2(1f, 1f), new Vector2(-30f, -24f), new Vector2(380f, 300f), dimColor);
        list.pivot = new Vector2(1f, 1f);
        ui.Label(list, "CLOSING LIST", 32, new Vector2(0f, 1f), new Vector2(28f, -18f), Ui.Coral, true, TextAnchor.UpperLeft).rectTransform.pivot = new Vector2(0f, 1f);
        checklist = new Text[Kinds.Length];
        for (int i = 0; i < Kinds.Length; i++)
        {
            checklist[i] = ui.Label(list, "", 28, new Vector2(0f, 1f), new Vector2(28f, -70f - i * 44f), Color.white, false, TextAnchor.UpperLeft);
            checklist[i].rectTransform.pivot = new Vector2(0f, 1f);
        }
        count = ui.Label(hud, "", 200, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), Color.white, true);

        prompt = ui.Group(hud);
        prompt.anchorMin = prompt.anchorMax = prompt.pivot = Vector2.zero;
        prompt.sizeDelta = Vector2.zero;
        var ringGo = new GameObject("Ring", typeof(RectTransform), typeof(Image));
        Ui.Place(ringGo, prompt, new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(84f, 84f));
        ring = ringGo.GetComponent<Image>();
        var ringTex = Resources.Load<Texture2D>("UI/ring");
        ring.sprite = Sprite.Create(ringTex, new Rect(0, 0, ringTex.width, ringTex.height), new Vector2(0.5f, 0.5f));
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.color = Ui.Sun;
        ring.raycastTarget = false;
        var bubble = ui.Panel(prompt, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(320f, 56f), dimColor);
        promptLabel = ui.Label(bubble, "", 30, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Color.white, true);

        pause = ui.Group(ui.Root);
        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        Ui.Place(dim, pause, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f)).SetAsFirstSibling();
        dim.GetComponent<Image>().color = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.6f);
        ui.Label(pause, "ON BREAK", 120, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), Color.white, true);
        var resume = ui.MakeButton(pause, "BACK TO WORK", new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), Ui.Coral, Resume, 440f);
        ui.MakeButton(pause, "RESTART", new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), Ui.Teal, StartShift, 440f);
        ui.MakeButton(pause, "MENU", new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), grey, ShowMenu, 440f);
        pause.gameObject.AddComponent<MenuFocus>().first = resume.gameObject;

        results = ui.Group(ui.Root);
        var rc = ui.Panel(results, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 660f), dimColor);
        resultTitle = ui.Label(rc, "", 80, new Vector2(0.5f, 1f), new Vector2(0f, -36f), Ui.Sun, true);
        var starTex = Resources.Load<Texture2D>("FX/star");
        var starSprite = Sprite.Create(starTex, new Rect(0, 0, starTex.width, starTex.height), new Vector2(0.5f, 0.5f));
        stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var s = new GameObject("Star", typeof(RectTransform), typeof(Image));
            Ui.Place(s, rc, new Vector2(0.5f, 1f), new Vector2((i - 1) * 120f, -150f), new Vector2(i == 1 ? 120f : 100f, i == 1 ? 120f : 100f));
            stars[i] = s.GetComponent<Image>();
            stars[i].sprite = starSprite;
            stars[i].raycastTarget = false;
        }
        resultLine = ui.Label(rc, "", 32, new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Color(1f, 1f, 1f, 0.85f));
        resultScore = ui.Label(rc, "", 70, new Vector2(0.5f, 1f), new Vector2(0f, -350f), Color.white, true);
        resultBest = ui.Label(rc, "", 30, new Vector2(0.5f, 1f), new Vector2(0f, -440f), Ui.Sun, true);
        nextButton = ui.MakeButton(rc, "NEXT NIGHT", new Vector2(0.5f, 0f), new Vector2(-220f, 50f), Ui.Coral, NextNight, 250f).gameObject;
        var retry = ui.MakeButton(rc, "RETRY", new Vector2(0.5f, 0f), new Vector2(40f, 50f), Ui.Teal, StartShift, 230f);
        retryRect = (RectTransform)retry.transform;
        menuRect = (RectTransform)ui.MakeButton(rc, "MENU", new Vector2(0.5f, 0f), new Vector2(270f, 50f), grey, ShowMenu, 190f).transform;
        results.gameObject.AddComponent<MenuFocus>().first = retry.gameObject;
    }

    void Show(RectTransform panel)
    {
        menu.gameObject.SetActive(panel == menu);
        hud.gameObject.SetActive(panel == hud || panel == pause);
        pause.gameObject.SetActive(panel == pause);
        results.gameObject.SetActive(panel == results);
        cameraRig.follow = panel != menu;
        Cursor.visible = panel != hud;
    }

    void ShowMenu()
    {
        Time.timeScale = 1f;
        state = State.Menu;
        janitor.CanMove = false;
        SetupRound(Mathf.Max(3, night));
        janitor.Place(spawn.position, spawn.eulerAngles.y);
        RefreshMenu();
        Show(menu);
    }

    void RefreshMenu()
    {
        menuNight.text = $"NIGHT {night}";
        volumeLabel.text = $"VOLUME  {Mathf.RoundToInt(Sfx.Volume * 100f)}%";
        bestLabel.text = best > 0 ? $"BEST SCORE  {best}" : "FIRST SHIFT TONIGHT";
    }

    void CycleNight()
    {
        night = night >= unlocked ? 1 : night + 1;
        RefreshMenu();
    }

    void CycleVolume()
    {
        float next = Sfx.Volume + 0.2f;
        Sfx.Volume = next > 1.01f ? 0f : next;
        RefreshMenu();
    }

    void SetupRound(int forNight)
    {
        goal.Clear();
        left.Clear();
        total = 0;
        foreach (var kind in Kinds)
        {
            var pool = new List<Chore>();
            foreach (var c in chores) if (c.kind == kind) pool.Add(c);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            int n = Mathf.Min(Shift.Count(kind, forNight), pool.Count);
            for (int i = 0; i < pool.Count; i++)
                if (i < n) pool[i].Arm();
                else pool[i].Disarm();
            goal[kind] = left[kind] = n;
            total += n;
        }
    }

    void StartShift()
    {
        Time.timeScale = 1f;
        SetupRound(night);
        janitor.Place(spawn.position, spawn.eulerAngles.y);
        janitor.Drop();
        janitor.CanMove = false;
        done = 0;
        timeLeft = Shift.RoundTime;
        countdown = 3.999f;
        lastTick = 11f;
        working = null;
        nightLabel.text = $"NIGHT {night}";
        timerLabel.color = Color.white;
        timerLabel.text = Mathf.CeilToInt(timeLeft).ToString();
        state = State.Countdown;
        Sfx.Beep();
        RefreshChecklist();
        Show(hud);
    }

    void NextNight()
    {
        night = Mathf.Min(night + 1, Shift.MaxNight);
        StartShift();
    }

    void Resume()
    {
        Time.timeScale = 1f;
        state = State.Working;
        janitor.CanMove = true;
        Show(hud);
    }

    void EndShift()
    {
        state = State.Results;
        janitor.CanMove = false;
        janitor.Freeze();
        prompt.gameObject.SetActive(false);
        bool allDone = done >= total;
        int starCount = Shift.Stars(done, total);
        int score = Shift.Score(done, timeLeft, allDone);
        bool record = score > best;
        if (record)
        {
            best = score;
            PlayerPrefs.SetInt("Moplight.Best", best);
        }
        if (allDone && night == unlocked && unlocked < Shift.MaxNight)
        {
            unlocked++;
            PlayerPrefs.SetInt("Moplight.Night", unlocked);
        }
        PlayerPrefs.Save();

        if (allDone) Sfx.Fanfare();
        else Sfx.Buzzer();
        resultTitle.text = allDone ? "SPOTLESS!" : "THE BOSS IS HERE!";
        for (int i = 0; i < 3; i++) stars[i].color = i < starCount ? Ui.Sun : new Color(1f, 1f, 1f, 0.15f);
        resultLine.text = allDone ? $"night {night}   ·   all {total} jobs   ·   {Mathf.CeilToInt(timeLeft)}s to spare" : $"night {night}   ·   {done} of {total} jobs done";
        resultScore.text = score.ToString();
        resultBest.text = record ? "NEW BEST SCORE!" : $"BEST  {best}";
        bool next = allDone && night < Shift.MaxNight;
        nextButton.SetActive(next);
        retryRect.anchoredPosition = new Vector2(next ? 40f : -110f, 50f);
        menuRect.anchoredPosition = new Vector2(next ? 270f : 130f, 50f);
        Show(results);
    }

    void RefreshChecklist()
    {
        for (int i = 0; i < Kinds.Length; i++)
        {
            int g = goal[Kinds[i]], l = left[Kinds[i]];
            checklist[i].gameObject.SetActive(g > 0);
            bool complete = l == 0;
            checklist[i].text = complete ? $"<color=#ffffff77>{Shift.Label(Kinds[i])}</color>  <color=#7CF0B0>DONE</color>" : $"{Shift.Label(Kinds[i])}  <color=#FFD14D>{g - l}/{g}</color>";
        }
    }

    void Finish(ChoreKind kind, Vector3 at)
    {
        done++;
        left[kind]--;
        Fx.Sparkle(at + Vector3.up * 0.8f);
        Sfx.Ding();
        RefreshChecklist();
        if (done >= total) EndShift();
    }

    static bool Pressed()
    {
        var k = Keyboard.current;
        var pad = Gamepad.current;
        return (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
    }

    static bool Held()
    {
        var k = Keyboard.current;
        var pad = Gamepad.current;
        return (k != null && (k.eKey.isPressed || k.spaceKey.isPressed)) || (pad != null && pad.buttonSouth.isPressed);
    }

    Component FindTarget()
    {
        Vector3 me = janitor.transform.position;
        Vector3 facing = janitor.transform.forward;
        Component bestTarget = null;
        float bestScore = float.MaxValue;
        if (janitor.Carrying)
        {
            foreach (var d in dropoffs)
            {
                if (d.accepts != janitor.Carried) continue;
                float dist = Flat(d.transform.position - me).magnitude;
                if (dist < Reach + 0.6f && dist < bestScore)
                {
                    bestScore = dist;
                    bestTarget = d;
                }
            }
            return bestTarget;
        }
        foreach (var c in chores)
        {
            if (!c.Active) continue;
            Vector3 to = Flat(c.transform.position - me);
            float dist = to.magnitude;
            if (dist > Reach) continue;
            float score = dist - Vector3.Dot(facing, to.normalized) * 0.6f;
            if (score < bestScore)
            {
                bestScore = score;
                bestTarget = c;
            }
        }
        return bestTarget;
    }

    static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

    void Work()
    {
        target = FindTarget();
        bool pressed = Pressed(), held = Held();

        if (working && (target != working || !held))
        {
            working = null;
        }

        if (target is Dropoff drop && pressed)
        {
            var kind = janitor.Carried.Value;
            janitor.Drop();
            if (kind == ChoreKind.Dishes)
            {
                Sfx.Dishes();
                Fx.Bubbles(drop.transform.position + Vector3.up * 1.1f);
            }
            else
            {
                Sfx.Thud();
                Fx.Dust(drop.transform.position + Vector3.up * 1.2f, 12);
            }
            Finish(kind, drop.transform.position);
            target = null;
        }
        else if (target is Chore chore)
        {
            if (Shift.Carried(chore.kind) && pressed)
            {
                chore.Complete();
                janitor.PickUp(chore.kind);
                Sfx.Pickup();
                Fx.Dust(chore.transform.position + Vector3.up * 0.8f, 6);
                target = null;
            }
            else if (chore.kind == ChoreKind.Chair && pressed)
            {
                chore.Complete();
                Sfx.Chair();
                Finish(ChoreKind.Chair, chore.transform.position);
                target = null;
            }
            else if (Shift.HoldTime(chore.kind) > 0f && held)
            {
                working = chore;
                workSound -= Time.deltaTime;
                if (workSound <= 0f)
                {
                    workSound = chore.kind == ChoreKind.Mop ? 0.32f : 0.16f;
                    if (chore.kind == ChoreKind.Mop) Sfx.Slosh();
                    else Sfx.Squeak();
                    Fx.Dust(chore.transform.position + Vector3.up * (chore.kind == ChoreKind.Mop ? 0.1f : 0.85f), 2);
                }
                if (chore.Work(Time.deltaTime))
                {
                    chore.Complete();
                    working = null;
                    Finish(chore.kind, chore.transform.position);
                    target = null;
                }
            }
        }
        janitor.CanMove = working == null && state == State.Working;
        UpdatePrompt();
    }

    void UpdatePrompt()
    {
        bool show = target && state == State.Working;
        prompt.gameObject.SetActive(show);
        if (!show) return;
        string key = Gamepad.current != null && Keyboard.current == null ? "A" : "E";
        if (target is Dropoff d) promptLabel.text = $"{key}   {d.verb}";
        else
        {
            var c = (Chore)target;
            promptLabel.text = Shift.HoldTime(c.kind) > 0f ? $"HOLD {key}   {Shift.Verb(c.kind)}" : $"{key}   {Shift.Verb(c.kind)}";
            ring.gameObject.SetActive(Shift.HoldTime(c.kind) > 0f);
            ring.fillAmount = c.Progress;
        }
        if (target is Dropoff) ring.gameObject.SetActive(false);
        Vector3 screen = Camera.main.WorldToScreenPoint(target.transform.position + Vector3.up * 1.6f);
        prompt.anchoredPosition = new Vector2(screen.x / Screen.width * ui.Root.rect.width, screen.y / Screen.height * ui.Root.rect.height);
    }

    void Update()
    {
        var k = Keyboard.current;
        var pad = Gamepad.current;
        bool pausePressed = (k != null && k.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);

        switch (state)
        {
            case State.Countdown:
                int before = Mathf.CeilToInt(countdown - 1f);
                countdown -= Time.deltaTime;
                int now = Mathf.CeilToInt(countdown - 1f);
                count.text = now > 0 ? now.ToString() : "CLEAN!";
                if (now != before) count.rectTransform.localScale = Vector3.one * 1.4f;
                if (now != before && now > 0) Sfx.Beep();
                prompt.gameObject.SetActive(false);
                if (now <= 0)
                {
                    state = State.Working;
                    janitor.CanMove = true;
                    Sfx.Go();
                }
                break;
            case State.Working:
                timeLeft -= Time.deltaTime;
                int shown = Mathf.CeilToInt(Mathf.Max(0f, timeLeft));
                timerLabel.text = shown.ToString();
                timerLabel.color = timeLeft <= 10f ? Ui.Coral : Color.white;
                if (timeLeft <= 10f && shown < lastTick && shown > 0)
                {
                    lastTick = shown;
                    Sfx.Tick();
                    timerLabel.rectTransform.localScale = Vector3.one * 1.25f;
                }
                if (timeLeft <= 0f)
                {
                    timeLeft = 0f;
                    EndShift();
                    break;
                }
                Work();
                if (state == State.Working && pausePressed)
                {
                    state = State.Paused;
                    Time.timeScale = 0f;
                    janitor.CanMove = false;
                    Show(pause);
                }
                break;
            case State.Paused:
                if (pausePressed) Resume();
                break;
        }

        if (state == State.Working && countdown > -0.6f)
        {
            countdown -= Time.deltaTime;
            if (countdown <= -0.6f) count.text = "";
        }
        count.rectTransform.localScale = Vector3.Lerp(count.rectTransform.localScale, Vector3.one, Time.unscaledDeltaTime * 8f);
        timerLabel.rectTransform.localScale = Vector3.Lerp(timerLabel.rectTransform.localScale, Vector3.one, Time.unscaledDeltaTime * 8f);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
