using System;using System.Linq;using System.Collections.Generic;using CityForge.UI;using CityForge.World;using UnityEngine;
namespace CityForge.Lots
{
    // Browsing metadata is separate from placement categories and saved asset identity.
    internal static class PropCatalog
    {
        [Serializable] internal sealed class Prop
        {
            public string assetId, type, firstEra, lastEra;
            public string[] settings, eras;
        }
        [Serializable] private sealed class Config { public int schema; public Prop[] props; }
        internal static readonly string[] Settings = { "", "residential", "commercial", "agrarian", "civic" };
        internal static readonly string[] SettingLabels = { "All settings", "Residential", "Commercial", "Agrarian", "Civic & Streets" };
        internal static readonly string[] Types = { "", "lighting", "fences", "signs", "traffic", "amenities", "service", "farm", "planting", "gardens", "walls", "vehicles" };
        internal static readonly string[] TypeLabels = { "All types", "Lighting", "Fences & Gates", "Signs & Billboards", "Traffic Controls", "Street Amenities", "Fuel & Service", "Farm Equipment", "Crops & Planting", "Gardens & Landscaping", "Walls", "Vehicles" };
        private static Dictionary<string, Prop> configured;
        private static readonly Dictionary<string, Prop> inferred = new();
        private static Dictionary<string, Prop> Configured
        {
            get
            {
                if (configured != null) return configured;
                var text = Resources.Load<TextAsset>("Config/PropCatalog");
                var records = text ? JsonUtility.FromJson<Config>(text.text)?.props : null;
                return configured = (records ?? Array.Empty<Prop>()).Where(p => !string.IsNullOrEmpty(p.assetId))
                    .GroupBy(p => p.assetId).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            }
        }
        internal static bool IsProp(LotAssetCatalogEntry asset) => asset != null &&
            (Configured.ContainsKey(asset.id) || asset.category is LotAssetCatalog.StreetFurniture or "Fences" or "Walls" or "Landscaping" or "Props" or "Signs" or "Traffic Controls");
        internal static Prop Describe(LotAssetCatalogEntry asset)
        {
            if (Configured.TryGetValue(asset.id, out var prop) || inferred.TryGetValue(asset.id, out prop)) return prop;
            var words = (asset.id + " " + asset.label + " " + asset.group).ToLowerInvariant();
            string type = asset.category == LotAssetCatalog.Transport ? "vehicles" : asset.category == "Fences" ? "fences" : asset.category == "Walls" ? "walls" :
                words.Contains("traffic") || words.Contains("signal") ? "traffic" : words.Contains("billboard") || words.Contains("sign") ? "signs" :
                words.Contains("lamp") || words.Contains("lighting") ? "lighting" : words.Contains("gas pump") || words.Contains("fuel") ? "service" :
                words.Contains("tractor") || words.Contains("farm equipment") ? "farm" : asset.group is "Vegetables" or "Agriculture" ? "planting" :
                asset.category == "Landscaping" && asset.group is not ("Benches" or "Fountains") ? "gardens" : "amenities";
            var settings = type is "farm" or "planting" ? new[] { "agrarian" } : type is "traffic" or "service" or "signs" ? new[] { "commercial", "civic" } : new[] { "residential", "commercial", "civic" };
            return inferred[asset.id] = new Prop { assetId = asset.id, type = type, settings = settings,
                firstEra = string.IsNullOrEmpty(asset.eraId) ? type is "traffic" or "service" ? "modern" : "founders" : asset.eraId };
        }
        internal static bool Available(LotAssetCatalogEntry asset, string era)
        {
            if (string.IsNullOrEmpty(era)) return true;
            if (asset.category == LotAssetCatalog.Transport && VehicleProfile.Find(asset.id) is { } vehicle) return vehicle.AvailableIn(era);
            var prop = Describe(asset);
            if (prop.eras?.Length > 0) return prop.eras.Contains(era);
            int current = Array.FindIndex(CityForgeTimeline.Eras, e => e.id == era);
            int first = string.IsNullOrEmpty(prop.firstEra) ? 0 : Array.FindIndex(CityForgeTimeline.Eras, e => e.id == prop.firstEra);
            int last = string.IsNullOrEmpty(prop.lastEra) ? CityForgeTimeline.Eras.Length - 1 : Array.FindIndex(CityForgeTimeline.Eras, e => e.id == prop.lastEra);
            return current >= 0 && first >= 0 && last >= first && current >= first && current <= last;
        }
        internal static bool Matches(LotAssetCatalogEntry asset, string era, string setting, string type, string query)
        {
            if (!Available(asset, era)) return false;
            var prop = Describe(asset);
            if (!string.IsNullOrEmpty(setting) && prop.settings?.Contains(setting) != true) return false;
            if (!string.IsNullOrEmpty(type) && prop.type != type) return false;
            string words = asset.label + " " + asset.id + " " + TypeLabel(prop.type) + " " + string.Join(" ", prop.settings ?? Array.Empty<string>());
            return string.IsNullOrWhiteSpace(query) || query.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .All(word => words.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
        }
        internal static string TypeLabel(string type) { int i = Array.IndexOf(Types, type); return i >= 0 ? TypeLabels[i] : "Other Props"; }
    }
}
