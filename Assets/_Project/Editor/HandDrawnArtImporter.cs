using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ShatteredAge.EditorTools
{
    /// <summary>
    /// Import rules for hand-drawn art (the move to ChatGPT art, 2026-11-29): every texture in a <c>HandDrawn</c>
    /// folder under <c>Assets/_Project/Art/</c> becomes a smooth sprite, its pixels kept as drawn (no compression, no
    /// resizing). Bilinear filtering with mipmaps, because the game shows it much smaller than it was drawn. The pivot
    /// is the bottom centre, where the art pipeline puts the feet. Pixel art keeps <see cref="PixelArtImporter"/>.
    ///
    /// A clip drawn at a different size from the rest of the character gets its own pixels per unit from an
    /// <c>import.json</c> next to its frames (<c>{"pixelsPerUnit": 190}</c>, written by tools/art), so it shows at
    /// the same size without being resampled. It can also move the pivot up from the bottom ({"pivotY": 0.35}, a share of
    /// the height), for a clip drawn with something below her feet (the down slash's crescent).
    /// </summary>
    sealed class HandDrawnArtImporter : AssetPostprocessor
    {
        /// <summary>
        /// Pixels per unit for hand-drawn art. Her clips are animated from one drawing scaled to 222 px from crown to
        /// soles (tools/art/hero.json), and the hero is 2 units tall (D17), so 111.
        /// </summary>
        public const float PixelsPerUnit = 111f;

        [Serializable]
        sealed class ImportOptions
        {
            public float pixelsPerUnit;
            public float pivotY = -1f;
        }

        public static bool IsHandDrawn(string path) =>
            path.StartsWith("Assets/_Project/Art/") && path.Contains("/HandDrawn/");

        public override uint GetVersion() => 5;

        void OnPreprocessTexture()
        {
            if (!IsHandDrawn(assetPath)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            ImportOptions options = ClipOptions();
            importer.spritePixelsPerUnit = options != null && options.pixelsPerUnit > 0f ? options.pixelsPerUnit : PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (options != null && options.pivotY >= 0f)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, options.pivotY);
            }
            else
            {
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            }
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }

        /// <summary>The clip's import.json next to its frames, or null.</summary>
        ImportOptions ClipOptions()
        {
            string sidecar = Path.GetDirectoryName(assetPath)?.Replace('\\', '/') + "/import.json";
            if (!File.Exists(sidecar)) return null;
            context.DependsOnSourceAsset(sidecar); // a changed scale or pivot reimports the frames
            return JsonUtility.FromJson<ImportOptions>(File.ReadAllText(sidecar));
        }
    }
}
