using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CityForge.Lots
{
    internal static class BuildingPalettes
    {
        internal static bool ValidId(string id) => string.IsNullOrEmpty(id) ||
            id.Length <= 96 && id.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_');
        static BuildingPaletteProfile Profile(GameObject root)
        {
            if (!root) return null;
            var all = root.GetComponentsInChildren<BuildingPaletteProfile>(true);
            return all.Length == 1 ? all[0] : null;
        }
        static bool Valid(BuildingPaletteProfile p)
        {
            if (!p || p.options == null || p.options.Length == 0 || p.bindings == null || p.bindings.Length == 0) return false;
            var ids = p.options.Where(o => o != null).Select(o => o.id).ToArray();
            if (ids.Length != p.options.Length || ids.Any(id => string.IsNullOrEmpty(id) || !ValidId(id)) ||
                ids.Distinct(StringComparer.Ordinal).Count() != ids.Length || !ids.Contains(p.defaultId)) return false;
            var used = p.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).ToArray();
            return p.bindings.All(b => b != null && b.material && used.Contains(b.material) &&
                b.material.HasProperty("_BaseMap") && b.material.HasProperty("_BaseColor") &&
                b.finishes != null && b.finishes.Length == ids.Length &&
                ids.All(id => b.finishes.Count(f => f != null && f.id == id && f.albedo) == 1)) &&
                p.bindings.Select(b => b.material).Distinct().Count() == p.bindings.Length;
        }
        internal static bool Supports(LotAssetCatalogEntry asset)
        {
            if (asset?.category != "Buildings") return false;
            var near = Profile(asset.prefab); var medium = Profile(asset.distantPrefab);
            return Valid(near) && Valid(medium) && near.defaultId == medium.defaultId &&
                near.options.Select(o => o.id).SequenceEqual(medium.options.Select(o => o.id));
        }
        internal static BuildingPaletteProfile For(LotAssetCatalogEntry asset) => Supports(asset) ? Profile(asset.prefab) : null;
        internal static string Selected(LotAssetCatalogEntry asset, BuildingAppearanceSettings state) =>
            string.IsNullOrEmpty(state.paletteId) ? For(asset)?.defaultId : state.paletteId;
        internal static void ValidateChange(LotAssetCatalogEntry asset, BuildingAppearanceSettings before, BuildingAppearanceSettings after)
        {
            if ((before.paletteId ?? "") == (after.paletteId ?? "") || string.IsNullOrEmpty(after.paletteId)) return;
            var profile = For(asset);
            if (!profile || !profile.options.Any(o => o.id == after.paletteId))
                throw new InvalidDataException("This finish palette is not available for the selected building.");
        }
        internal static void Attach(GameObject root, LotAssetCatalogEntry asset, BuildingAppearanceSettings state)
        {
            if (!Supports(asset)) return;
            var paint = root.AddComponent<BuildingPalettePaint>();
            paint.Initialize(root); paint.Set(state);
        }
    }
}
