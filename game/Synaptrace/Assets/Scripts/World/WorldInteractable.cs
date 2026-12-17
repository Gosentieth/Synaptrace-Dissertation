using Synaptrace.Presentation;
using UnityEngine;

namespace Synaptrace.World
{
    public enum WorldInteractionKind { Checkpoint, Relay, Fragment, Conduit, Exit }

    public sealed class WorldInteractable : MonoBehaviour
    {
        public string RegionId { get; private set; }
        public WorldInteractionKind Kind { get; private set; }
        private string label;
        private OpenWorldProgression owner;
        private SpriteRenderer core;
        private SpriteRenderer camp;
        private Sprite[] campFrames;
        private Transform halo;
        private Color accent;
        public string InteractionPrompt => Kind == WorldInteractionKind.Relay && owner.IsRelayActive(RegionId) ? "RELAY ONLINE"
            : Kind == WorldInteractionKind.Fragment && owner.IsFragmentCollected(RegionId) ? "MEMORY RECOVERED"
            : "E  /  " + (Kind == WorldInteractionKind.Conduit ? "Return to Transit Hub · M for discovered checkpoints" : label);

        public void Configure(OpenWorldProgression progression, string regionId, string displayLabel, WorldInteractionKind kind, Color color)
        {
            owner = progression; RegionId = regionId; label = displayLabel; Kind = kind; accent = color;
            if (kind == WorldInteractionKind.Checkpoint)
            {
                // The arena ledge starts just west of the beacon. Face the tent inland there.
                bool faceEast = regionId == "spire-arena";
                campFrames = CitySprites.Load("camp", 4, 32f, 2f / 84f);
                camp = MakePart("Checkpoint camp", new Vector2(faceEast ? 1.56f : -1.56f, -.75f), Vector2.one, Color.white, -2);
                camp.flipX = faceEast;
                camp.sprite = campFrames[0];
                core = MakePart("Save beacon", new Vector2(0f, -.17f), new Vector2(.10f, .24f), accent, -1);
                return;
            }
            bool fragment = kind == WorldInteractionKind.Fragment;
            MakePart("Foot", new Vector2(0,-.63f), new Vector2(fragment ? .6f : 1.2f,.22f), new Color(.10f,.16f,.19f), 18);
            MakePart("Housing", new Vector2(0,-.10f), new Vector2(fragment ? .32f : .48f, fragment ? .32f : 1.02f), new Color(.19f,.28f,.30f), 18);
            core = MakePart("Signal", new Vector2(0,.12f), new Vector2(fragment ? .3f : .22f,fragment ? .3f : .48f), color, 20);
            if (fragment) core.transform.rotation = Quaternion.Euler(0,0,45);
            halo = MakePart("Signal field", new Vector2(0,.1f), new Vector2(1.05f,1.35f), new Color(color.r,color.g,color.b,.16f), 17).transform;
            halo.GetComponent<SpriteRenderer>().sprite = WorldShapeLibrary.SoftGlow;
            MakePart("Conduit", new Vector2(0,-.72f), new Vector2(2f,.04f), color * .7f, 17);
        }

        private SpriteRenderer MakePart(string label, Vector2 position, Vector2 size, Color color, int order)
        {
            var go = new GameObject(label); go.transform.SetParent(transform, false);
            go.transform.localPosition = position; go.transform.localScale = size;
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = WorldShapeLibrary.Square;
            renderer.color = color; renderer.sortingOrder = order; return renderer;
        }

        private void Update()
        {
            if (owner == null || core == null) return;
            bool active = Kind == WorldInteractionKind.Relay ? owner.IsRelayActive(RegionId)
                : Kind == WorldInteractionKind.Fragment ? owner.IsFragmentCollected(RegionId)
                : Kind == WorldInteractionKind.Checkpoint && owner.IsCheckpointUnlocked(RegionId);
            core.color = active ? new Color(.5f,1f,.66f) : accent;
            if (camp != null)
            {
                camp.sprite = campFrames[active ? Mathf.FloorToInt(Time.time * 7f) % campFrames.Length : 0];
                camp.color = active ? Color.white : new Color(.68f, .72f, .8f);
                return;
            }
            float pulse = .94f + Mathf.Sin(Time.time * 2.5f + transform.position.x) * .06f;
            halo.localScale = new Vector3(pulse * 1.05f, pulse * 1.35f,1);
            if (Kind == WorldInteractionKind.Fragment) core.enabled = !active;
        }
    }

    public static class WorldShapeLibrary
    {
        private static Sprite square;
        private static Sprite softGlow;

        /// <summary>A smooth alpha-only light field shared by interactive objects and pickups.</summary>
        public static Sprite SoftGlow
        {
            get
            {
                if (softGlow != null) return softGlow;
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "Synaptrace soft radial glow",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = ((x + .5f) / size - .5f) * 2f;
                    float dy = ((y + .5f) / size - .5f) * 2f;
                    float radius = Mathf.Sqrt(dx * dx + dy * dy);
                    float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, 1f, radius));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(fade * fade) * 255f));
                }
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                softGlow = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
                softGlow.name = "Synaptrace soft radial glow";
                return softGlow;
            }
        }

        public static Sprite Square
        {
            get
            {
                if (square != null) return square;
                var texture = new Texture2D(2,2,TextureFormat.RGBA32,false);
                texture.SetPixels(new[] {Color.white,Color.white,Color.white,Color.white}); texture.Apply();
                square = Sprite.Create(texture,new Rect(0,0,2,2),new Vector2(.5f,.5f),2);
                return square;
            }
        }
    }
}
