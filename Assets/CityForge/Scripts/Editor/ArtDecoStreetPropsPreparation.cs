using System.Collections.Generic;
using System.Linq;
using CityForge.Lots;
using CityForge.UI;
using UnityEditor;
using UnityEngine;

namespace CityForge.EditorTools
{
    internal static class ArtDecoStreetPropsPreparation
    {
        private const string Root = "Assets/CityForge/Resources/Lots/V3StreetFurniture/";

        internal static IEnumerable<LotAssetCatalogEntry> CatalogEntries()
        {
            yield return Entry("v3-art-deco-phone-booth", "Art Deco · Telephone Booth", "ArtDecoPhoneBooth", 2.8f, true);
            yield return Entry("v3-art-deco-fire-hydrant-01", "Art Deco · Fire Hydrant · Red", "ArtDecoHydrantRed", 1.05f);
            yield return Entry("v3-art-deco-fire-hydrant-02", "Art Deco · Fire Hydrant · Yellow", "ArtDecoHydrantYellow", 1.05f);
            yield return Entry("v3-art-deco-newspaper-stand", "Art Deco · Newspaper Stand", "ArtDecoNewspaperStand", 2.6f);
        }

        private static LotAssetCatalogEntry Entry(string id, string label, string folder, float height, bool emissive = false)
        {
            string path = Root + folder + "/";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path + "Model.fbx");
            if (!model) return new LotAssetCatalogEntry();
            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            float fit = height / Mathf.Max(.001f, bounds.size.y);
            var material = Surface(path, emissive);
            return new LotAssetCatalogEntry
            {
                id = id, label = label, category = LotAssetCatalog.StreetFurniture,
                group = "Street Amenities", prefab = model, materialOverride = material,
                preserveEmissionColors = emissive, fitModel = true, playerPlaceable = true,
                footprint = new Vector2(bounds.size.x, bounds.size.z) * fit,
                eraId = "modern",
                additionalEraIds = CityForgeTimeline.Eras.SkipWhile(e => e.id != "modern").Skip(1).Select(e => e.id).ToArray(),
                fromYear = CityForgeTimeline.Find("modern").FirstYear,
                toYear = CityForgeTimeline.Eras.Last().LastYear
            };
        }

        private static Material Surface(string path, bool emissive)
        {
            string materialPath = path + "Surface.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material) return material;
            string textures = emissive ? path + "Textures/" : path;
            string extension = emissive ? ".png" : ".jpg";
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "Albedo" + extension);
            var normal = Texture(textures + "Normal" + extension, true);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Surface" };
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", .35f);
            if (emissive)
            {
                material.SetTexture("_EmissionMap", Texture(textures + "Emission.png", false));
                material.SetColor("_EmissionColor", Color.black);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                material.EnableKeyword("_EMISSION");
            }
            else
            {
                material.SetTexture("_MetallicGlossMap", Texture(path + "MetallicSmoothness.png", false));
                material.SetFloat("_Metallic", 1f);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            AssetDatabase.CreateAsset(material, materialPath);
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
    }
}
