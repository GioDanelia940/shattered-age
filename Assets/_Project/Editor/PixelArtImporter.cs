using UnityEditor;
using UnityEngine;

namespace ShatteredAge.EditorTools
{
    /// <summary>
    /// Import rules for pixel art (D17): every texture under <c>Assets/_Project/Art/</c> (except the generated
    /// placeholders and <c>HandDrawn</c> folders, see <see cref="HandDrawnArtImporter"/>) becomes a crisp sprite at 48
    /// pixels per unit, with its pivot at the bottom centre. The art
    /// pipeline (<c>tools/art/</c>) puts a character's feet there, so the pivot is the feet.
    /// </summary>
    sealed class PixelArtImporter : AssetPostprocessor
    {
        /// <summary>Pixels per unit for all game art (D17): the 96 px hero is 2 units tall.</summary>
        public const int PixelsPerUnit = 48;

        const string ArtRoot = "Assets/_Project/Art/";
        const string PlaceholderRoot = "Assets/_Project/Art/Placeholder/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot) || assetPath.StartsWith(PlaceholderRoot)) return;
            if (HandDrawnArtImporter.IsHandDrawn(assetPath)) return; // its own rules

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
