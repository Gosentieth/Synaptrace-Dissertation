using UnityEditor;
using UnityEngine;

namespace Synaptrace.EditorTools
{
    public sealed class PixelArtImportProcessor : AssetPostprocessor
    {
        private const string PixelResourceFolder = "Assets/Resources/Synaptrace/Pixel/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(PixelResourceFolder, System.StringComparison.Ordinal))
            {
                return;
            }

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = UnityEngine.FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            importer.isReadable = assetPath.Contains("-animation-sheet", System.StringComparison.Ordinal);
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

            if (!isGeneratedCharacterSheet && !isGeneratedEnemySheet)
            {
                return;
            }

            Color32[] pixels = texture.GetPixels32();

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
    }
}
