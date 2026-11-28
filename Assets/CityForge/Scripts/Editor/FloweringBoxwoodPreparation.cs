using System.Collections.Generic;
using CityForge.Lots;
using UnityEditor;
using UnityEngine;
namespace CityForge.EditorTools
{
    // Shared planted hedge: preserve the existing plain boxwood entries.
    internal static class FloweringBoxwoodPreparation
    {
        internal static IEnumerable<LotAssetCatalogEntry> CatalogEntries()
        {
            const string root = "Assets/CityForge/Resources/Lots/UrbanFrontGardens/";
            var near = AssetDatabase.LoadAssetAtPath<GameObject>(root + "Hedge-Near.prefab");
            if (!near) yield break;
            yield return new LotAssetCatalogEntry {
                id = "flowering-boxwood-hedge", label = "Boxwood hedge · White flowers",
                description = "Full-height clipped boxwood with white flowers emerging through the crown.",
                category = "Landscaping", group = "Hedges", playerPlaceable = true,
                prefab = near,
                distantPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityForge/Resources/Lots/PropLOD/flowering-boxwood-hedge.fbx"),
                footprint = new Vector2(1.5f,.74f), buildingDimensionsMeters = new Vector3(1.5f,1.05f,.74f),
                fromYear = 0, toYear = 9999, fitModel = false
            };
        }
    }
}
