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
    /// the same size without being resampled.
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
        }

        public static bool IsHandDrawn(string path) =>
            path.StartsWith("Assets/_Project/Art/") && path.Contains("/HandDrawn/");

        public override uint GetVersion() => 4;

        void OnPreprocessTexture()
        {
            if (!IsHandDrawn(assetPath)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ClipPixelsPerUnit();
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }

        float ClipPixelsPerUnit()
        {
            string sidecar = Path.GetDirectoryName(assetPath)?.Replace('\\', '/') + "/import.json";
            if (!File.Exists(sidecar)) return PixelsPerUnit;
            context.DependsOnSourceAsset(sidecar); // a changed scale reimports the frames
            var options = JsonUtility.FromJson<ImportOptions>(File.ReadAllText(sidecar));
            return options != null && options.pixelsPerUnit > 0f ? options.pixelsPerUnit : PixelsPerUnit;
        }
    }
}
