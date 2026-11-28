using UnityEngine;

namespace CityForge.World
{
    // Shared fitted gardens are additive to the approved architectural prefabs.
    // Native coordinates and tier origins match each building's authored lot reservation (compact Bay is 8x16m).
    internal static class UrbanFrontGardens
    {
        internal static void Attach(Transform model, string assetId, bool reduced)
        {
            if (!model || model.Find("Urban front garden")) return;
            string variant = assetId switch
            {
                "cf-building-artdeco-livedin-bay-001" => "Bay",
                "cf-building-artdeco-bluegray-002" => "F02",
                "cf-building-artdeco-vertical-015" => "F15",
                _ => null
            };
            if (variant == null) return;
            var prefab = Resources.Load<GameObject>("Lots/UrbanFrontGardens/" + variant + (reduced ? "-Medium" : "-Near"));
            if (!prefab) return;
            var garden = Object.Instantiate(prefab, model, false);
            garden.name = "Urban front garden";
        }
    }
}
