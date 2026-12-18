using System.IO;
using UnityEditor;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>Every texture under Assets/UI/Sprites is imported as a crisp, uncompressed UI sprite.</summary>
    public sealed class SpriteImportSettings : AssetPostprocessor
    {
        public const string SpriteRoot = "Assets/UI/Sprites/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(SpriteRoot)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.spriteBorder = BorderFor(Path.GetFileNameWithoutExtension(assetPath));
        }

        /// <summary>9-slice borders (left, bottom, right, top) for panels that get stretched.</summary>
        private static Vector4 BorderFor(string fileName)
        {
            switch (fileName)
            {
                case "popup_panel": return new Vector4(140f, 120f, 140f, 125f);
                default: return Vector4.zero;
            }
        }
    }
}
