using System.Linq;
using Mop.Core;
using UnityEngine;

/// Everything the game can be filled with.
[CreateAssetMenu(menuName = "Moplight/Catalog")]
public class Catalog : ScriptableObject
{
    public VenueCard[] venues;
    public Hero[] heroes;
    [Tooltip("Same order as the heroes")] public Texture2D[] sheets;
    public Texture2D inspector;
    public Gear[] gear;
    public AudioClip menuSong;

    public void Use()
    {
        Nights.Use(venues.SelectMany(v => v.nights.Select(n => n.jobs)).ToArray());
        Heroes.Use(heroes);
        Locker.Use(gear);
    }

    public Texture2D Sheet(string hero) => sheets[System.Array.FindIndex(heroes, h => h.Key == hero)];
}
