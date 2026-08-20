using Synaptrace.Presentation;
using UnityEngine;

namespace Synaptrace.Enemies
{
    public static class EnemyVisualFactory
    {
        public const string VisualObjectSuffix = " Animated Pixel Visual";

        public static Transform Create(Transform parent, EnemyArchetype archetype)
        {
            GameObject visual = new GameObject(archetype + VisualObjectSuffix);
            visual.transform.SetParent(parent, false);
            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = PixelArtLibrary.GetEnemyFrame(archetype, 0);
            renderer.sortingOrder = 14;
            renderer.color = Color.white;
            float scale = GetVisualScale(archetype);
            visual.transform.localScale = new Vector3(scale, scale, 1f);
            visual.transform.localPosition = Vector3.zero;

            return visual.transform;
        }

        public static void ConfigureCollider(BoxCollider2D collider, EnemyArchetype archetype)
        {
            if (collider == null)
            {
                return;
            }

            collider.size = archetype switch
            {
                EnemyArchetype.Skitter => new Vector2(0.9f, 0.68f),
                EnemyArchetype.SignalOrb => new Vector2(0.9f, 0.9f),
                EnemyArchetype.Brute => new Vector2(1.5f, 1.7f),
                _ => new Vector2(0.95f, 1.35f)
            };
            collider.offset = Vector2.zero;
            collider.isTrigger = true;
        }

        public static float GetVisualScale(EnemyArchetype archetype)
        {
            return archetype switch
            {
                EnemyArchetype.Skitter => 1.18f,
                EnemyArchetype.SignalOrb => 1.08f,
                EnemyArchetype.Brute => 1.58f,
                _ => 1.38f
            };
        }

        public static float GetHealthBarWidth(EnemyArchetype archetype)
        {
            return archetype switch
            {
                EnemyArchetype.Skitter => 0.88f,
                EnemyArchetype.SignalOrb => 0.98f,
                EnemyArchetype.Brute => 1.55f,
                _ => 1.12f
            };
        }
    }
}
