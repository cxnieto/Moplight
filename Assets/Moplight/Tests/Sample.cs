using UnityEditor;

/// The tests run on the same cards as the game.
static class Sample
{
    public static void Use() => AssetDatabase.LoadAssetAtPath<Catalog>("Assets/Moplight/Data/Catalog.asset").Use();
}
