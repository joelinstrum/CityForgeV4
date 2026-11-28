using System.Collections.Generic;
using System.Linq;
using CityForge.Lots;
using CityForge.Props;
using CityForge.UI;
using UnityEditor;
using UnityEngine;

namespace CityForge.EditorTools
{
    internal static class ArtDecoTrafficSignalPreparation
    {
        private const string Root = "Assets/CityForge/Resources/Lots/";
        private const string Folder = Root + "V3StreetFurniture/ArtDecoTrafficSignal/";

        internal static IEnumerable<LotAssetCatalogEntry> CatalogEntries()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Model.fbx");
            if (!model) yield break;
            var housing = Surface("Housing", false);
            var lenses = Surface("Lens", true);
            Remap(Folder + "Model.fbx", housing, lenses);
            Remap(Root + "PropLOD/" + TrafficSignalVisual.AssetId + ".fbx", housing, lenses);
            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            const float height = 4.5f;
            float fit = height / Mathf.Max(.001f, bounds.size.y);
            yield return new LotAssetCatalogEntry
            {
                id = TrafficSignalVisual.AssetId, label = "Art Deco · Traffic Signal",
                category = LotAssetCatalog.StreetFurniture, group = "Traffic Controls", prefab = model,
                // Deliberately retain separate imported housing/lens material slots.
                fitModel = true, playerPlaceable = true,
                footprint = new Vector2(bounds.size.x, bounds.size.z) * fit,
                eraId = "modern",
                additionalEraIds = CityForgeTimeline.Eras.SkipWhile(e => e.id != "modern").Skip(1).Select(e => e.id).ToArray(),
                fromYear = CityForgeTimeline.Find("modern").FirstYear,
                toYear = CityForgeTimeline.Eras.Last().LastYear
            };
        }

        private static Material Surface(string name, bool lens)
        {
            string path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
            {
                if (lens && (material.globalIlluminationFlags != MaterialGlobalIlluminationFlags.RealtimeEmissive || !material.IsKeywordEnabled("_EMISSION")))
                {
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    material.EnableKeyword("_EMISSION");
                    EditorUtility.SetDirty(material);
                    AssetDatabase.SaveAssetIfDirty(material);
                }
                return material;
            }
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Textures/tripo_image_ab3d69bd_0.jpg");
            var normal = Texture(Folder + "Textures/NormalGL_1826d18c-553d-469c-bee8-4511138cdd5d.jpg", true);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", .35f);
            if (lens)
            {
                material.SetColor("_BaseColor", new Color(.08f, .08f, .08f, 1f));
                material.SetTexture("_EmissionMap", albedo);
                material.SetColor("_EmissionColor", Color.black);
                // URP validation derives _EMISSION from AnyEmissive. Keep the
                // variant available even though the default emission color is black.
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                material.EnableKeyword("_EMISSION");
            }
            else
            {
                material.SetTexture("_MetallicGlossMap", Texture(Folder + "MetallicSmoothness.png", false));
                material.SetFloat("_Metallic", 1f);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Texture2D Texture(string path, bool normal)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer &&
                (importer.sRGBTexture || normal && importer.textureType != TextureImporterType.NormalMap))
            {
                importer.sRGBTexture = false;
                if (normal) { importer.textureType = TextureImporterType.NormalMap; importer.convertToNormalmap = false; }
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void Remap(string path, Material housing, Material lenses)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer) return;
            var map = importer.GetExternalObjectMap();
            bool changed = false;
            foreach (string name in new[] { "Housing material", "Lens_Red material", "Lens_Amber material", "Lens_Green material" })
            {
                var target = name.StartsWith("Lens_", System.StringComparison.Ordinal) ? lenses : housing;
                var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
                if (!map.TryGetValue(key, out var current) || current != target)
                { importer.AddRemap(key, target); changed = true; }
            }
            if (changed) importer.SaveAndReimport();
        }
    }
}
