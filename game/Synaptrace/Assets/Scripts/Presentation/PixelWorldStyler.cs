using UnityEngine;

namespace Synaptrace.Presentation
{
    [DefaultExecutionOrder(900)]
    public sealed class PixelWorldStyler : MonoBehaviour
    {
        private const string SurfaceName = "Pixel Surface Skin";
        private const string EdgeName = "Pixel Signal Edge";

        [SerializeField] private int surfaceTileIndex = 2;
        [SerializeField] private int edgeTileIndex = 67;

        private void Start()
        {
            QualitySettings.antiAliasing = 0;
            ApplyToScene();
        }

        public void ApplyToScene()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            BoxCollider2D[] colliders = FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None);

            for (int i = 0; i < colliders.Length; i++)
            {
                BoxCollider2D collider = colliders[i];

                if (collider == null || collider.isTrigger || collider.gameObject.layer != groundLayer)
                {
                    continue;
                }

                CreateTiledSkin(collider.transform, SurfaceName, surfaceTileIndex, collider.size, collider.offset, 4);
                Vector2 edgeSize = new Vector2(collider.size.x, Mathf.Min(0.18f, collider.size.y));
                Vector2 edgeOffset = collider.offset + new Vector2(0f, collider.size.y * 0.5f - edgeSize.y * 0.5f);
                CreateTiledSkin(collider.transform, EdgeName, edgeTileIndex, edgeSize, edgeOffset, 5);
            }
        }

        private static void CreateTiledSkin(
            Transform parent,
            string objectName,
            int tileIndex,
            Vector2 size,
            Vector2 offset,
            int sortingOrder)
        {
            Transform existing = parent.Find(objectName);
            GameObject skin = existing != null ? existing.gameObject : new GameObject(objectName);
            skin.transform.SetParent(parent, false);
            skin.transform.localPosition = offset;
            SpriteRenderer renderer = skin.GetComponent<SpriteRenderer>();

            if (renderer == null)
            {
                renderer = skin.AddComponent<SpriteRenderer>();
            }

            renderer.sprite = PixelArtLibrary.GetIndustrialTile(tileIndex);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(Mathf.Max(0.05f, size.x), Mathf.Max(0.05f, size.y));
            renderer.sortingOrder = sortingOrder;
            renderer.color = Color.white;
        }
    }
}
