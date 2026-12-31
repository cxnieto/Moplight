using Mop.Core;
using UnityEngine;

/// What one player is doing on the floor: finds the closest job and does it the way that job is done.
public class Worker
{
    const float Reach = 1.75f;

    readonly ShiftGame game;
    public readonly Crumbs Body;
    Vector3 last, turn;
    float busy;

    public Spot Near { get; private set; }
    public Spot Bag { get; private set; }

    public Worker(ShiftGame game, Crumbs body) { this.game = game; Body = body; }

    public void Reset() { Near = Bag = null; busy = 0f; last = Body.transform.position; }

    int Level(Job j) => Jobs.Level(j, Save.Card[j], Body.Hands == Hands.Bag);
    public float Need(Spot s) => Jobs.HoldTime(s.job, Level(s.job)) * Save.Me.Hold * (s.source ? 0.35f : 1f);

    public bool Open(Spot s)
    {
        var h = Body.Hands;
        if (s.source) return h == Hands.None && game.Waiting(s.job) > 0;
        return s.job switch
        {
            Job.TakeOut => h == Hands.Bag,
            Job.Restock => s.Active && h == Hands.Crate,
            Job.Serve => s.Active && h == Hands.Plate,
            Job.Collect => s.Active && h == Hands.None,
            _ => s.Active && h is Hands.None or Hands.Bag && s.Active
        };
    }

    public void Tick(float dt)
    {
        var at = Body.transform.position;
        Vector3 step = at - last;
        last = at;
        step.y = 0f;
        Body.Slow = Body.Hands switch { Hands.Bag => Save.Me.Load(0.5f), Hands.Crate => Save.Me.Load(0.72f), _ => 1f };

        if (game.Venue.Traffic.Hits(at)) { Hit(); return; }
        if (Body.Slipping) return;

        var before = Near;
        Near = Find(at);
        if (before && before != Near && Jobs.Way(before.job, game.Together) is not (How.Tap or How.Rub)) before.Held = 0f;
        Puddles(at);
        Body.CanMove = true;
        if (!Near) return;

        int p = Body.Player;
        bool held = Controls.Held(p), pressed = Controls.Pressed(p);
        switch (Near.source ? How.Hold : Jobs.Way(Near.job, game.Together))
        {
            case How.Sink: case How.Griddle: if (pressed) game.Enter(Near.job, Level(Near.job)); return;
            case How.Chase: Finish(Near); return;
            case How.Hold:
                Body.CanMove = !held;
                if (!held) { Near.Held = 0f; return; }
                if (Near.Held <= 0f) Fx.Dust(Near.transform.position + Vector3.up * 0.5f, 5);
                Near.Held += dt / Need(Near);
                if (Near.Held >= 1f) Finish(Near);
                return;
            case How.Tap:
                if (!pressed) return;
                Near.Held += 1f / Jobs.Taps(Level(Near.job));
                Sfx.Squeak();
                Fx.Suds(Near.transform.position + Vector3.up * 1.3f, 3);
                if (Near.Held >= 0.999f) Finish(Near);
                return;
            case How.Rub:
                Body.Slow *= held ? 0.62f : 1f;
                if (!held || step.magnitude > 1f) return;
                Near.Held += step.magnitude / Jobs.Metres(Level(Near.job));
                if ((busy -= step.magnitude) <= 0f && step.magnitude > 0f) { busy = 0.7f; Sfx.Squeak(); Fx.Suds(at + Body.Facing * 0.5f, 4); }
                if (Near.Held >= 1f) Finish(Near);
                return;
            case How.Fill:
                Body.CanMove = !held;
                if (held)
                {
                    Near.Held += dt / Jobs.FillTime;
                    if ((busy -= dt) <= 0f) { busy = 0.12f; Fx.Suds(Near.transform.position + Vector3.up * 0.7f, 2); }
                    if (Near.Held < 1f) return;
                }
                if (Near.Held <= 0f) return;
                if (Jobs.Filled(Near.Held, Level(Near.job))) { Finish(Near); return; }
                game.Say(Near.job == Job.Cook ? Near.Held > Jobs.FillCenter ? "Burnt!" : "Still raw" : Near.Held > Jobs.FillCenter ? "Too much!" : "More water");
                Sfx.Buzzer();
                Near.Held = 0f;
                return;
            case How.Arrows:
                Body.CanMove = Near.Arrows == null;
                if (Near.Arrows == null)
                {
                    if (!pressed) return;
                    Near.Arrows = new int[Jobs.Arrows(Level(Near.job))];
                    for (int i = 0; i < Near.Arrows.Length; i++) Near.Arrows[i] = Random.Range(0, 4);
                    Near.Step = 0;
                    turn = Controls.Move(p);
                    Sfx.Click();
                    return;
                }
                Vector3 m = Controls.Move(p);
                bool fresh = turn.magnitude < 0.4f && m.magnitude > 0.6f || turn.magnitude > 0.4f && m.magnitude > 0.6f && Dir(turn) != Dir(m);
                turn = m;
                if (pressed) { Near.Arrows = null; return; }
                if (!fresh) return;
                if (Dir(m) != Near.Arrows[Near.Step]) { Near.Step = 0; Sfx.Buzzer(); return; }
                Near.Step++;
                Sfx.Tick();
                if (Near.Step >= Near.Arrows.Length) { Fx.Sparkle(Near.transform.position + Vector3.up * 1.4f, 14); Finish(Near); }
                return;
        }
    }

    /// 0 up, 1 right, 2 down, 3 left.
    static int Dir(Vector2 v) => Mathf.Abs(v.x) > Mathf.Abs(v.y) ? v.x > 0f ? 1 : 3 : v.y > 0f ? 0 : 2;

    Spot Find(Vector3 at)
    {
        // a fuse box half copied keeps you there
        if (Near && Near.Active && Near.Arrows != null) return Near;
        Spot found = null;
        float nearest = float.MaxValue;
        foreach (var s in game.Venue.Spots)
        {
            if (!Open(s)) continue;
            Vector3 d = s.transform.position - at;
            d.y = 0f;
            if (d.magnitude >= (s.job == Job.Critters ? 0.85f : s.job == Job.Mop ? 1.3f : Reach)) continue;
            float score = d.magnitude - Vector3.Dot(d.normalized, Body.Facing) * 0.7f;
            if (score < nearest) { nearest = score; found = s; }
        }
        return found;
    }

    void Puddles(Vector3 at)
    {
        if (Controls.Held(Body.Player) || Body.Speed < 3.5f || Save.Me.Slip <= 0f) return;
        foreach (var s in game.Venue.Spots)
        {
            if (s.job != Job.Mop || !s.Active || s.Held > 0.05f) continue;
            var d = s.transform.position - at;
            d.y = 0f;
            if (d.sqrMagnitude > 0.22f) continue;
            Body.Slip(0.85f * Save.Me.Slip);
            Controls.Buzz(0.2f, 0.5f, 0.25f);
            Save.Me.slips++;
            s.Held = 0.06f;
            Sfx.Slip();
            if (Body.Hands == Hands.Plate) { Body.Take(Hands.None); Sfx.Dishes(); game.Say("There goes the plate!"); }
            return;
        }
    }

    void Hit()
    {
        Save.Me.hits++;
        Sfx.Horn();
        Sfx.Thud();
        game.Shake();
        Controls.Buzz(0.9f, 0.6f, 0.4f);
        Fx.Dust(Body.transform.position + Vector3.up, 24);
        if (Body.Hands == Hands.Bag)
        {
            Bag.SetActive(true);
            game.Undo(Job.Collect);
            game.Say("Hit! The bag is back inside");
        }
        else game.Say(game.Venue.Card.hit);
        Body.Take(Hands.None);
        Body.Place(game.Venue.Spawn(Body.Player));
        last = Body.transform.position;
        Near = null;
    }

#if UNITY_EDITOR
    public void Force(Spot s)
    {
        if (!s.source && Jobs.Way(s.job, game.Together) is How.Sink or How.Griddle) game.Enter(s.job, Level(s.job)); else Finish(s);
    }
#endif

    void Finish(Spot s)
    {
        Near = null;
        Body.CanMove = true;
        s.Held = 0f;
        if (s.source) { Body.Take(s.job == Job.Restock ? Hands.Crate : Hands.Plate); Sfx.Pickup(); return; }
        if (s.job is Job.Cook or Job.Dishes) { game.Complete(s.job, s.transform.position + Vector3.up); return; }
        switch (s.job)
        {
            case Job.TakeOut: Body.Take(Hands.None); Sfx.Thud(); break;
            case Job.Restock: case Job.Serve: Body.Take(Hands.None); s.SetActive(false); Sfx.Thud(); break;
            case Job.Collect: Bag = s; s.SetActive(false); Body.Take(Hands.Bag); Sfx.Pickup(); break;
            case Job.Critters: s.SetActive(false); Sfx.Eek(); break;
            default: s.SetActive(false); break;
        }
        game.Complete(s.job, s.transform.position + Vector3.up);
    }
}
