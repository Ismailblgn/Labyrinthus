using UnityEditor;
using UnityEngine;

namespace Labyrinthus.Editor
{
    /// <summary>
    /// Assets/Resources/Art altındaki pixel art'ı doğru ayarlarla içe aktarır: Sprite, 32 piksel = 1 kare,
    /// Point filtre (bulanıklaşmasın), sıkıştırma yok, mipmap yok. Böylece 30'dan fazla dosyayı tek tek ayarlamak gerekmiyor.
    /// </summary>
    public sealed class ArtImporter : AssetPostprocessor
    {
        public const string ArtFolder = "Assets/Resources/Art/";
        public const int PixelsPerUnit = 32;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtFolder)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
