using System.Linq;
using Mop.Core;
using UnityEngine;

/// What the game needs from a place. One per scene.
public class Venue : MonoBehaviour
{
    [SerializeField] VenueCard card;
    [SerializeField] Light moon;
    [SerializeField] Traffic traffic;
    [SerializeField] Transform[] spawns;
    [SerializeField] Transform post;

    public VenueCard Card => card;
    public Traffic Traffic => traffic;
    public Spot[] Spots { get; private set; }
    public Critter[] Mice { get; private set; }
    public Vector3 Spawn(int i) => spawns[i].position;
    public Vector3 Post => post.position;

    void Awake()
    {
        Spots = GetComponentsInChildren<Spot>(true);
        Mice = GetComponentsInChildren<Critter>(true);
    }

    public void Light()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (card.sky, card.equator, card.ground);
        moon.color = card.moon;
        moon.intensity = card.moonPower;
        RenderSettings.sun = moon;
        Camera.main.backgroundColor = card.backdrop;
    }

#if UNITY_EDITOR
    void OnValidate() { if (card && moon) (moon.color, moon.intensity) = (card.moon, card.moonPower); }
#endif

    /// Puts tonight's mess in some of the places that can have it.
    public void Dress(Plan p, bool stations)
    {
        foreach (var s in Spots) s.SetActive(false);
        for (int i = 0; i < p.jobs.Length; i++)
        {
            var pool = Spots.Where(s => s.job == p.jobs[i] && !s.source).OrderBy(_ => Random.value).ToArray();
            if (p.jobs[i] == Job.TakeOut) continue;
            int n = p.jobs[i] is Job.Dishes or Job.Cook ? 1 : p.counts[i];
            for (int k = 0; k < pool.Length && k < n; k++) pool[k].SetActive(true);
        }
        traffic.Open(p.hazards);
    }
}
