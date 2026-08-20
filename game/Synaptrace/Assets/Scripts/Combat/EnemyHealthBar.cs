using UnityEngine;

namespace Synaptrace.Combat
{
    public sealed class EnemyHealthBar : MonoBehaviour
    {
        private const float BarHeight = 0.075f;
        private static Sprite solidSprite;

        private EnemyHealth health;
        private Transform barRoot;
        private Transform delayedFill;
        private Transform liveFill;
        private float width = 1f;
        private float displayedRatio = 1f;

        public float DisplayedRatio => displayedRatio;
        public Transform BarRoot => barRoot;

        public void Configure(EnemyHealth source, float requestedWidth, float localHeight)
        {
            health = source;
            width = Mathf.Max(0.4f, requestedWidth);
            EnsureVisuals();
            barRoot.localPosition = new Vector3(0f, localHeight, 0f);
            displayedRatio = health != null ? health.HealthNormalized : 1f;
            RefreshImmediate();
        }

        private void LateUpdate()
        {
            if (health == null || barRoot == null)
            {
                return;
            }

            float target = health.HealthNormalized;
            displayedRatio = Mathf.MoveTowards(displayedRatio, target, Time.deltaTime * 0.65f);
            SetFill(delayedFill, displayedRatio);
            SetFill(liveFill, target);
            barRoot.gameObject.SetActive(!health.IsDead);
        }

        public void RefreshImmediate()
        {
            if (health == null)
            {
                return;
            }

            displayedRatio = health.HealthNormalized;
            SetFill(delayedFill, displayedRatio);
            SetFill(liveFill, displayedRatio);
        }

        private void EnsureVisuals()
        {
            if (barRoot != null)
            {
                AssignSolidSprites();
                return;
            }

            Transform existingRoot = transform.Find("Enemy HP Bar");

            if (existingRoot != null)
            {
                barRoot = existingRoot;
                delayedFill = barRoot.Find("HP Damage Memory");
                liveFill = barRoot.Find("HP Live");
                AssignSolidSprites();
                return;
            }

            GameObject root = new GameObject("Enemy HP Bar");
            root.transform.SetParent(transform, false);
            barRoot = root.transform;

            CreateBarLayer("HP Backplate", barRoot, width + 0.08f, BarHeight + 0.07f, new Color(0.015f, 0.02f, 0.03f, 0.96f), 38);
            delayedFill = CreateBarLayer("HP Damage Memory", barRoot, width, BarHeight, new Color(1f, 0.55f, 0.08f, 1f), 39);
            liveFill = CreateBarLayer("HP Live", barRoot, width, BarHeight, new Color(1f, 0.05f, 0.32f, 1f), 40);
        }

        private void AssignSolidSprites()
        {
            SpriteRenderer[] layers = barRoot.GetComponentsInChildren<SpriteRenderer>(true);

            for (int i = 0; i < layers.Length; i++)
            {
                layers[i].sprite = SolidSprite;
            }
        }

        private static Transform CreateBarLayer(
            string layerName,
            Transform parent,
            float layerWidth,
            float layerHeight,
            Color color,
            int sortingOrder)
        {
            GameObject layer = new GameObject(layerName);
            layer.transform.SetParent(parent, false);
            SpriteRenderer renderer = layer.AddComponent<SpriteRenderer>();
            renderer.sprite = SolidSprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            layer.transform.localScale = new Vector3(layerWidth, layerHeight, 1f);
            return layer.transform;
        }

        private void SetFill(Transform fill, float ratio)
        {
            if (fill == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(ratio);
            fill.localScale = new Vector3(width * clamped, BarHeight, 1f);
            fill.localPosition = new Vector3(-width * 0.5f + width * clamped * 0.5f, 0f, 0f);
        }

        private static Sprite SolidSprite
        {
            get
            {
                if (solidSprite != null)
                {
                    return solidSprite;
                }

                Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    name = "Enemy HP Solid Pixel",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                texture.SetPixel(0, 0, Color.white);
                texture.Apply(false, true);
                solidSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
                solidSprite.name = "Enemy HP Solid Pixel";
                solidSprite.hideFlags = HideFlags.HideAndDontSave;
                return solidSprite;
            }
        }
    }
}
