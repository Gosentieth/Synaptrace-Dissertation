using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

namespace Synaptrace.EditorTools
{
    public sealed class PixelArtImportProcessor : AssetPostprocessor
    {
        private const string PixelResourceFolder = "Assets/Resources/Synaptrace/Pixel/";
        private const string WorldTileSheetMarker = "synaptrace-world-tiles-";
        private const string JumpPadMarker = "synaptrace-jump-pad";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(PixelResourceFolder, System.StringComparison.Ordinal))
            {
                return;
            }

            TextureImporter importer = (TextureImporter)assetImporter;
            bool isWorldTileSheet = assetPath.Contains(WorldTileSheetMarker, System.StringComparison.Ordinal);
            bool isJumpPad = assetPath.Contains(JumpPadMarker, System.StringComparison.Ordinal);
            bool isGeneratedEnemySheet = assetPath.Contains(
                "synaptrace-enemy-",
                System.StringComparison.Ordinal)
                && assetPath.Contains("-animation-sheet", System.StringComparison.Ordinal);
            bool requiresSyntheticAlpha = isWorldTileSheet || isGeneratedEnemySheet;
            importer.textureType = isWorldTileSheet || isJumpPad
                ? TextureImporterType.Sprite
                : TextureImporterType.Default;
            importer.spriteImportMode = isWorldTileSheet || isJumpPad
                ? SpriteImportMode.Multiple
                : SpriteImportMode.Single;
            importer.spritePixelsPerUnit = isJumpPad
                ? SynaptraceTileAssetBuilder.JumpPadPixelsPerUnit
                : isWorldTileSheet
                    ? SynaptraceTileAssetBuilder.PixelsPerUnit
                    : 100f;
            importer.alphaSource = requiresSyntheticAlpha
                ? TextureImporterAlphaSource.FromGrayScale
                : TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            if (assetPath.StartsWith(PixelResourceFolder + "City/", System.StringComparison.Ordinal))
                importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.filterMode = UnityEngine.FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = isJumpPad ? 4096 : 2048;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            importer.isReadable = isWorldTileSheet
                || assetPath.Contains("-animation-sheet", System.StringComparison.Ordinal);
        }

        private void OnPostprocessTexture(Texture2D texture)
        {
            bool isGeneratedCharacterSheet = assetPath.Contains(
                "synaptrace-signal-android-",
                System.StringComparison.Ordinal);
            bool isGeneratedEnemySheet = assetPath.Contains(
                "synaptrace-enemy-",
                System.StringComparison.Ordinal)
                && assetPath.Contains("-animation-sheet", System.StringComparison.Ordinal);
            bool isWorldTileSheet = assetPath.Contains(
                WorldTileSheetMarker,
                System.StringComparison.Ordinal);

            if (!isGeneratedCharacterSheet && !isGeneratedEnemySheet && !isWorldTileSheet)
            {
                return;
            }

            Color32[] pixels = texture.GetPixels32();

            if (isGeneratedEnemySheet || isWorldTileSheet)
            {
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 pixel = pixels[i];
                    pixel.a = 255;
                    pixels[i] = pixel;
                }

                RemoveNeutralPreviewBackground(pixels, texture.width, texture.height);
                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                return;
            }

            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 pixel = pixels[i];

                if (pixel.a < 176)
                {
                    pixels[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                pixel.a = 255;
                pixels[i] = pixel;
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
        }

        private static void RemoveNeutralPreviewBackground(Color32[] pixels, int width, int height)
        {
            if (pixels == null || pixels.Length != width * height || width <= 0 || height <= 0)
            {
                return;
            }

            bool[] visited = new bool[pixels.Length];
            Queue<int> frontier = new Queue<int>();

            for (int x = 0; x < width; x++)
            {
                TryEnqueue(x, pixels, visited, frontier);
                TryEnqueue((height - 1) * width + x, pixels, visited, frontier);
            }

            for (int y = 0; y < height; y++)
            {
                TryEnqueue(y * width, pixels, visited, frontier);
                TryEnqueue(y * width + width - 1, pixels, visited, frontier);
            }

            while (frontier.Count > 0)
            {
                int index = frontier.Dequeue();
                int x = index % width;
                int y = index / width;
                pixels[index] = new Color32(0, 0, 0, 0);

                if (x > 0)
                {
                    TryEnqueue(index - 1, pixels, visited, frontier);
                }

                if (x + 1 < width)
                {
                    TryEnqueue(index + 1, pixels, visited, frontier);
                }

                if (y > 0)
                {
                    TryEnqueue(index - width, pixels, visited, frontier);
                }

                if (y + 1 < height)
                {
                    TryEnqueue(index + width, pixels, visited, frontier);
                }
            }
        }

        private static void TryEnqueue(
            int index,
            Color32[] pixels,
            bool[] visited,
            Queue<int> frontier)
        {
            if (index < 0 || index >= pixels.Length || visited[index])
            {
                return;
            }

            visited[index] = true;

            if (IsNeutralPreviewPixel(pixels[index]))
            {
                frontier.Enqueue(index);
            }
        }

        private static bool IsNeutralPreviewPixel(Color32 pixel)
        {
            int minimum = Mathf.Min(pixel.r, Mathf.Min(pixel.g, pixel.b));
            int maximum = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b));
            return pixel.a > 0 && minimum >= 220 && maximum - minimum <= 18;
        }
    }
}
