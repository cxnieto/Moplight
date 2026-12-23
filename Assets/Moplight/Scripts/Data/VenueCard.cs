using System;
using Mop.Core;
using UnityEngine;

/// A place to clean: how it is called, how it is lit, what crosses its street and which jobs each of its nights brings.
[CreateAssetMenu(menuName = "Moplight/Venue")]
public class VenueCard : ScriptableObject
{
    [Serializable] public class Night { public Job[] jobs = new Job[5]; }

    public string scene, title, text, hit;
    public Texture2D picture;
    public AudioClip song;
    public Color sky, equator, ground, backdrop, moon;
    public float moonPower = 0.75f;
    public Night[] nights = new Night[Nights.PerVenue];
}
