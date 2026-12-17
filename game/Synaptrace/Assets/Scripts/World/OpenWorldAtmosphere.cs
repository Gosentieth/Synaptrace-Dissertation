using System;
using System.Collections.Generic;
using UnityEngine;

namespace Synaptrace.World
{
    // Each horizontal strip has one frame size and pivot. Shared frames keep per-tick
    // updates to a sprite swap, including when the campaign is restarted.
    internal static class CitySprites
    {
        private static readonly Dictionary<string, Sprite[]> strips = new Dictionary<string, Sprite[]>();

        public static Sprite[] Load(string name, int count = 1, float ppu = 1f, float pivotY = .5f)
        {
            if (strips.TryGetValue(name, out Sprite[] frames) && frames[0] != null) return frames;
            Texture2D texture = Resources.Load<Texture2D>("Synaptrace/Pixel/City/" + name);
            if (texture == null || texture.width % count != 0)
                throw new InvalidOperationException("Missing or malformed city texture: " + name);
            int width = texture.width / count;
            frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = Sprite.Create(texture, new Rect(i * width, 0, width, texture.height),
                    new Vector2(.5f, pivotY), ppu, 0, SpriteMeshType.FullRect);
                frames[i].name = name + "-" + i;
            }
            return strips[name] = frames;
        }
    }

    [DefaultExecutionOrder(100)]
    public sealed class OpenWorldAtmosphere : MonoBehaviour
    {
        private Camera target;
        private OpenWorldRegion[] regions;
        private Transform root;
        private SpriteRenderer[] vistas, arches;
        private SpriteRenderer train;

        public void Initialize(Camera camera, OpenWorldRegion[] worldRegions)
        {
            target = camera;
            regions = worldRegions;
            root = new GameObject("Pixel city").transform;
            root.SetParent(transform, false);
            vistas = new SpriteRenderer[regions.Length];
            arches = new SpriteRenderer[regions.Length];
            for (int i = 0; i < regions.Length; i++)
            {
                // All three layers of the incoming district fade over the previous one.
                vistas[i] = Layer(regions[i].Id + "-vista", -60 + 3 * i);
                arches[i] = Layer(regions[i].Id + "-arch", -58 + 3 * i);
            }
            train = Layer("train", -59);
            LateUpdate();
        }

        private SpriteRenderer Layer(string id, int order)
        {
            var layer = new GameObject(id).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(root, false);
            layer.sprite = CitySprites.Load(id)[0];
            layer.sortingOrder = order;
            return layer;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 camera = target.transform.position;
            root.position = new Vector3(camera.x, camera.y, 1f);
            float scale = 2f * target.orthographicSize / 270f;
            // At wider aspect ratios the additional sky bleeds beyond the 480px safe area.
            root.localScale = new Vector3(scale * Mathf.Max(1f, target.aspect * 9f / 16f), scale, 1f);
            for (int i = 0; i < regions.Length; i++)
            {
                Rect bounds = regions[i].Bounds;
                bool visible = camera.x >= bounds.xMin - 4f && camera.x < bounds.xMax + 4f;
                vistas[i].enabled = arches[i].enabled = visible;
                if (!visible) continue;
                float fade = Mathf.InverseLerp(bounds.xMin - 4f, bounds.xMin + 4f, camera.x);
                vistas[i].color = arches[i].color = new Color(1f, 1f, 1f, fade);
                float progress = Mathf.Clamp((camera.x - bounds.center.x) / 40f, -1f, 1f);
                vistas[i].transform.localPosition = Vector3.left * Mathf.Round(progress * 15f);
                arches[i].transform.localPosition = Vector3.left * Mathf.Round(progress * 39f);
            }
            train.enabled = vistas[0].enabled;
            // The train and skyline use the same top edge, but have different heights.
            float railOffset = (vistas[0].sprite.rect.height - train.sprite.rect.height) * .5f;
            train.transform.localPosition = vistas[0].transform.localPosition +
                new Vector3(Mathf.Round(Mathf.Repeat(Time.time * 34f, 760f)) - 380f, railOffset, 0f);
        }
    }
}
