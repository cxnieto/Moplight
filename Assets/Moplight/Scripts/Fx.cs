using UnityEngine;

public static class Fx
{
    static ParticleSystem dust, sparkle, suds, steam, burnt;

    static ParticleSystem Make(string name, Color a, Color b, float size, float speed, float life, float gravity, string material)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = gravity;
        main.maxParticles = 300;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.25f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        var size01 = ps.sizeOverLifetime;
        size01.enabled = true;
        size01.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
        ps.Play();
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("FX/" + material);
        return ps;
    }

    static void Ensure()
    {
        if (dust) return;
        dust = Make("FX Dust", new Color(0.9f, 0.88f, 1f, 0.7f), new Color(0.75f, 0.72f, 0.85f, 0.5f), 0.4f, 1.8f, 0.5f, -0.05f, "M_Soft");
        sparkle = Make("FX Sparkle", new Color(1f, 0.95f, 0.6f), new Color(0.7f, 1f, 1f), 0.32f, 4f, 0.8f, -0.15f, "M_Star");
        suds = Make("FX Suds", new Color(0.9f, 0.98f, 1f, 0.9f), new Color(0.7f, 0.95f, 1f, 0.8f), 0.28f, 1.8f, 0.7f, 0.1f, "M_Soft");
        steam = Make("FX Steam", new Color(1f, 1f, 1f, 0.22f), new Color(0.9f, 0.9f, 1f, 0.12f), 0.5f, 0.7f, 1f, -0.12f, "M_Soft");
        burnt = Make("FX Burnt", new Color(0.35f, 0.28f, 0.3f, 0.8f), new Color(0.6f, 0.5f, 0.5f, 0.6f), 0.9f, 2.2f, 1f, -0.1f, "M_Soft");
    }

    static void Emit(ParticleSystem ps, Vector3 at, int count)
    {
        ps.transform.position = at;
        ps.Emit(count);
    }

    public static void Dust(Vector3 at, int count = 8) { Ensure(); Emit(dust, at, count); }
    public static void Sparkle(Vector3 at, int count = 18) { Ensure(); Emit(sparkle, at, count); }
    public static void Suds(Vector3 at, int count) { Ensure(); Emit(suds, at, count); }
    public static void Steam(Vector3 at, int count) { Ensure(); Emit(steam, at, count); }
    public static void Burnt(Vector3 at) { Ensure(); Emit(burnt, at, 26); }
}
