using UnityEngine;

namespace Synaptrace.World
{
    /// <summary>Stable authored coordinates shared by the map, save game, progression and route validator.</summary>
    public sealed class OpenWorldRegion
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly Rect Bounds;
        public readonly Vector2 Spawn;
        public readonly Vector2 Relay;
        public readonly Vector2 Shortcut;
        public readonly Vector2 Sigil;
        public readonly Color Accent;

        public OpenWorldRegion(string id, string name, float left, Color accent, bool spire = false)
        {
            Id = id;
            DisplayName = name;
            Bounds = new Rect(left, -8f, 80f, 30f);
            Spawn = new Vector2(left + 6f, 0.75f);
            Shortcut = new Vector2(left + 10f, 0.75f);
            Relay = spire ? new Vector2(397f, 8.75f) : new Vector2(left + 44f, 9.75f);
            Sigil = spire ? new Vector2(350f, 6.75f) : new Vector2(left + 44f, -5.25f);
            Accent = accent;
        }
    }

    /// <summary>Collision and rendering use the same rectangle, preventing invisible platform edges.</summary>
    public readonly struct OpenWorldPlatform
    {
        public readonly string Name;
        public readonly int Region;
        public readonly Rect Bounds;
        public readonly bool Optional;

        public OpenWorldPlatform(string name, int region, float left, float top, float width, float height = 0.5f, bool optional = false)
        {
            Name = name;
            Region = region;
            Bounds = new Rect(left, top - height, width, height);
            Optional = optional;
        }
    }
}
