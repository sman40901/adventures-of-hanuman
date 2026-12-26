using UnityEditor;
using UnityEngine;

namespace Hanuman.EditorTools
{
    /// <summary>Gives every picture dropped into the content folders the right import settings for pixel art, so nobody has to set them by hand.</summary>
    public sealed class ImportRules : AssetPostprocessor
    {
        public override uint GetVersion() => 2;
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ContentFolder.Root + "/") || !assetPath.Contains("/Sheets/") && !assetPath.Contains("/Backdrops/")) return;
            var t = (TextureImporter)assetImporter; bool normal = System.IO.Path.GetFileNameWithoutExtension(assetPath).EndsWith("_n");
            t.textureType = TextureImporterType.Default; t.npotScale = TextureImporterNPOTScale.None; t.mipmapEnabled = false; t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp; t.sRGBTexture = !normal;
            t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.textureCompression = TextureImporterCompression.Uncompressed; t.maxTextureSize = 8192; t.isReadable = assetPath.Contains("@");
        }
    }
}
