using UnityEngine;

namespace Synaptrace.Player
{
    /// <summary>Original adult elf-inspired signal runner, animated on the existing 2D gameplay plane.</summary>
    public sealed class DimensionalHeroVisual : MonoBehaviour
    {
        private PlayerController player;
        private SpriteRenderer visual;
        private Transform mount;
        private Sprite[] frames;
        private Vector2[] gripOffsets;
        private float cycle;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private int reviewPose = -1;
#endif
        private static readonly int[] RunFrames = { 1, 3, 2, 3 };
        private static readonly Vector2[] LegacyGripOffsets =
        {
            new Vector2(.21f,.34f), new Vector2(.43f,.43f), new Vector2(.43f,.43f), new Vector2(.22f,.35f),
            new Vector2(.32f,.31f), new Vector2(.37f,.37f), new Vector2(.36f,.41f), new Vector2(.28f,.09f)
        };
        // Pelvis anchors ignore the long hair and outstretched limbs when aligning the new poses.
        // Hand coordinates are normalized inside each authored cell, measured from its top-left.
        private static readonly float[] SilverPelvisX = { .438f, .466f, .495f, .584f, .511f, .505f, .492f, .599f };
        private static readonly Vector2[] SilverHandPositions =
        {
            new Vector2(.608f,.384f), new Vector2(.741f,.350f), new Vector2(.775f,.350f), new Vector2(.790f,.393f),
            new Vector2(.736f,.252f), new Vector2(.717f,.330f), new Vector2(.672f,.237f), new Vector2(.903f,.447f)
        };
        public static GameObject Create(PlayerController player)
        {
            var atlas = Resources.Load<Texture2D>("Synaptrace/Characters/aria-silver-atlas");
            bool usesSilverArtwork = atlas != null && atlas.isReadable;
            if (!usesSilverArtwork) atlas = Resources.Load<Texture2D>("Synaptrace/Characters/aria-android-atlas");
            if (atlas == null || !atlas.isReadable) return PlayerVisualFactory.Create(player.transform, player);
            GameObject root = new GameObject(PlayerVisualFactory.VisualRootName);
            root.transform.SetParent(player.transform, false);
            var animator = root.AddComponent<DimensionalHeroVisual>();
            animator.player = player;
            animator.frames = Slice(atlas, usesSilverArtwork, out animator.gripOffsets);
            var image = new GameObject(PlayerVisualFactory.SpriteObjectName);
            image.transform.SetParent(root.transform, false);
            animator.visual = image.AddComponent<SpriteRenderer>();
            animator.visual.sprite = animator.frames[0];
            animator.visual.sortingOrder = PlayerVisualFactory.PlayerSortingOrder;
            var grip = new GameObject(PlayerVisualFactory.WeaponMountName);
            grip.transform.SetParent(root.transform, false);
            animator.mount = grip.transform;
            animator.mount.localPosition = animator.gripOffsets[0];
            return root;
        }

        private void LateUpdate()
        {
            if (player == null || frames == null) return;
            float speed = Mathf.Abs(player.CurrentVelocity.x);
            if (player.ControlsEnabled) cycle += Time.deltaTime * Mathf.Lerp(5f, 12f, speed / 9f);
            int frame = !player.ControlsEnabled ? 0 : player.IsPhasing ? 7 : player.IsWallSliding ? 6
                : !player.IsGrounded ? (player.CurrentVelocity.y > 0.4f ? 4 : 5)
                : speed > .35f ? RunFrames[(int)cycle % 4] : 0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (reviewPose >= 0) frame = reviewPose;
#endif
            ApplyPose(frame);
        }

        private void ApplyPose(int frame)
        {
            if (player == null || visual == null || frames == null || mount == null) return;
            visual.sprite = frames[frame];
            visual.flipX = player.FacingDirection < 0f;
            visual.color = frame == 7 ? new Color(.5f, 1f, 1f, .66f) : Color.white;
            float breath = frame == 0 ? Mathf.Sin(Time.time * 2.8f) * .008f : 0f;
            visual.transform.localScale = new Vector3(1f, 1f + breath, 1f);
            mount.localPosition = new Vector3(player.FacingDirection * gripOffsets[frame].x, gripOffsets[frame].y, 0f);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void ShowPoseForReview(int frame)
        {
            reviewPose = Mathf.Clamp(frame, -1, 7);
            if (reviewPose >= 0) ApplyPose(reviewPose);
        }
#endif

        private static Sprite[] Slice(Texture2D atlas, bool silverArtwork, out Vector2[] grips)
        {
            atlas.filterMode = FilterMode.Bilinear;
            atlas.wrapMode = TextureWrapMode.Clamp;
            int width = atlas.width / 4, height = atlas.height / 2;
            var pixels = atlas.GetPixels32();
            var result = new Sprite[8];
            grips = new Vector2[8];
            float ppu = height * .95f / 1.48f;
            for (int i = 0; i < 8; i++)
            {
                int x0 = i % 4 * width, y0 = atlas.height - (i / 4 + 1) * height;
                int minX = width, maxX = 0, minY = height;
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                        if (pixels[(y0 + y) * atlas.width + x0 + x].a > 128)
                        { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); }
                if (minX > maxX) { minX = 0; maxX = width - 1; minY = 0; }
                float horizontalPivot = silverArtwork ? SilverPelvisX[i] : (minX + maxX) * .5f / width;
                Vector2 pivot = new Vector2(horizontalPivot, (minY + ppu * .59f) / height);
                result[i] = Sprite.Create(atlas, new Rect(x0, y0, width, height), pivot, ppu, 0, SpriteMeshType.FullRect);
                result[i].name = "ARIA / pose " + i;
                result[i].hideFlags = HideFlags.DontSave;
                grips[i] = silverArtwork
                    ? new Vector2((SilverHandPositions[i].x - pivot.x) * width / ppu,
                        (1f - SilverHandPositions[i].y - pivot.y) * height / ppu)
                    : LegacyGripOffsets[i];
            }
            return result;
        }

        private void OnDestroy()
        {
            if (frames == null) return;
            foreach (Sprite sprite in frames) if (sprite != null) Destroy(sprite);
            frames = null;
        }
    }
}
