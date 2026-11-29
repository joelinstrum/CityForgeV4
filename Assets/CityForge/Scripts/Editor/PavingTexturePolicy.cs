#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CityForge.EditorTools
{
    /// <summary>Narrow import policy for the runtime paving library; never changes source images.</summary>
    public static class PavingTexturePolicy
    {
        public static readonly string[] Roots = { "Assets/CityForge/Resources/Lots/PathMaterials", "Assets/CityForge/Resources/SurfaceWeathering" };
        public static bool IsPavingTexture(string path) => Array.Exists(Roots, root => path.StartsWith(root+"/", StringComparison.Ordinal));
        public static bool Configure(TextureImporter importer)
        {
            if (!importer || !IsPavingTexture(importer.assetPath) || importer.textureType == TextureImporterType.Sprite) return false;
            bool changed = false;
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; changed = true; }
            if (!importer.streamingMipmaps) { importer.streamingMipmaps = true; changed = true; }
            // Non-power-of-two 1254px sources fell back to full RGBA on Metal. Resample only at import.
            if (importer.npotScale != TextureImporterNPOTScale.ToNearest) { importer.npotScale = TextureImporterNPOTScale.ToNearest; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.CompressedHQ) { importer.textureCompression = TextureImporterCompression.CompressedHQ; changed = true; }
            var platform = importer.GetPlatformTextureSettings("Standalone");
            // Retain an efficient existing block format; do not upgrade opaque BC1 maps to BC7.
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(importer.assetPath);
            var format=texture ? texture.format switch
            {
                TextureFormat.DXT1=>TextureImporterFormat.DXT1,
                TextureFormat.DXT5=>TextureImporterFormat.DXT5,
                TextureFormat.BC5=>TextureImporterFormat.BC5,
                TextureFormat.BC7=>TextureImporterFormat.BC7,
                _=>TextureImporterFormat.Automatic
            } : TextureImporterFormat.Automatic;
            if(platform.overridden && platform.format is TextureImporterFormat.Automatic or TextureImporterFormat.DXT1 or TextureImporterFormat.DXT5 or TextureImporterFormat.BC5 or TextureImporterFormat.BC7)format=platform.format;
            if(importer.textureType==TextureImporterType.NormalMap)format=TextureImporterFormat.BC5;
            // Keep extra precision in height data while replacing full RGB storage.
            if(importer.assetPath.EndsWith("/Height.png",StringComparison.Ordinal))format=TextureImporterFormat.BC7;
            if (!platform.overridden || platform.format != format || platform.maxTextureSize != importer.maxTextureSize)
            {
                platform.name = "Standalone"; platform.overridden = true; platform.format = format;
                platform.maxTextureSize = importer.maxTextureSize; platform.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SetPlatformTextureSettings(platform); changed = true;
            }
            return changed;
        }
        [MenuItem("CityForge/Performance/Apply Paving Texture Budget")]
        public static void Apply()
        {
            foreach (var path in Paths())
                if (AssetImporter.GetAtPath(path) is TextureImporter importer && Configure(importer)) importer.SaveAndReimport();
        }
        public static IEnumerable<string> Paths()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", Roots)) yield return AssetDatabase.GUIDToAssetPath(guid);
        }
    }
    // Enforce the same budget for future paving imports, outside the import callback itself.
    internal sealed class PavingTextureBudgetPostprocessor : AssetPostprocessor
    {
        static readonly HashSet<string> pending = new(StringComparer.Ordinal);
        static bool queued;
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var path in imported)
                if (PavingTexturePolicy.IsPavingTexture(path) && AssetImporter.GetAtPath(path) is TextureImporter) pending.Add(path);
            foreach (var path in moved)
                if (PavingTexturePolicy.IsPavingTexture(path) && AssetImporter.GetAtPath(path) is TextureImporter) pending.Add(path);
            if (pending.Count == 0 || queued) return;
            queued = true;
            EditorApplication.delayCall += ApplyPending;
        }
        static void ApplyPending()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += ApplyPending; return; }
            queued = false;
            var paths = new List<string>(pending); pending.Clear();
            foreach (var path in paths)
                if (AssetImporter.GetAtPath(path) is TextureImporter importer && PavingTexturePolicy.Configure(importer)) importer.SaveAndReimport();
        }
    }

}
#endif
