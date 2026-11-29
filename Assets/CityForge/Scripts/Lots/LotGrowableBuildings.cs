using System.Linq;
using UnityEngine;

namespace CityForge.Lots
{
    internal static class LotGrowableBuildings
    {
        // These imports face +Z at yaw zero. LotFrontage.South faces -Z.
        internal static float FrontageOffset(string assetId) => assetId switch
        {
            LotAssetCatalog.ArtDecoCityCenter => 180f,
            "cf-building-victorian-italianate-townhouse-001" or "cf-building-italianate-brick-townhouse-001" or "cf-building-artdeco-vertical-015" or "cf-building-artdeco-bluegray-002" or "cf-building-artdeco-lightblue-013" or "cf-building-artdeco-three-column-green-003" or "cf-building-artdeco-egyptian-004" or "cf-building-artdeco-livedin-bay-001" or "cf-building-artdeco-chicago-bay-006" or "cf-building-victorian-painted-lady-townhouse-001" => 180f,
            // The vertical-siding model's gabled entrance is on its +X wall.
            "v3-building-low-wealth-vertical-siding-front-gable" or "v3-building-low-wealth-front-gable-cottage" => 90f,
            "v3-building-medium-wealth-old-yeller" or "v3-building-medium-wealth-stone-house" => 90f,
            "v3-building-frontier-log-cabin" or "v3-building-small-colonial-cabin" => 180f,
            "v3-building-plymouth-store" or "v3-building-founders-bakery" or "v3-building-founders-blacksmith"
                or "v3-building-founders-cooperage" or "v3-building-founders-tavern" => 180f,
            "v3-building-new-england-church" or "v3-building-founders-academy" or "v3-building-founders-courthouse" or
                "v3-building-founders-infirmary" or "v3-building-founders-schoolhouse" or
                "v3-building-founders-college" => 180f,
            string id when id.StartsWith("v3-building-r2-", System.StringComparison.Ordinal) ||
                id.StartsWith("v3-building-r3-", System.StringComparison.Ordinal) ||
                id.StartsWith("v3-building-c2-", System.StringComparison.Ordinal) ||
                id.StartsWith("v3-building-low-wealth-", System.StringComparison.Ordinal) ||
                id.StartsWith("v3-building-medium-wealth-", System.StringComparison.Ordinal) ||
                id.StartsWith("v3-building-founders-shop-", System.StringComparison.Ordinal) => 180f,
            _ => 0f
        };

        // Align a new placement to south, honoring a saved entrance-facing marker first.
        // This changes placement defaults only; persisted object yaw remains authoritative.
        internal static float SouthFacingYaw(string assetId)
        {
            var entry = LotBuildingInfo.LoadEntry(assetId);
            return entry == null ? FrontageOffset(assetId) : Mathf.Repeat(-90f * (int)entry.facing, 360f);
        }

        internal static void CorrectLegacyCabinFacing(LotDefinition lot)
        {
            var layout = lot.zoningLayout;
            // Growth appends its chosen building after the authored objects.
            if (lot.type != LotType.Zoning || !layout.Configured || layout.hasEntrance || layout.faceAwayFromRoad || lot.objects.Count == 0) return;
            var building = lot.objects[lot.objects.Count - 1];
            if (building.assetId is not ("v3-building-frontier-log-cabin" or "v3-building-small-colonial-cabin")) return;
            float offset = FrontageOffset(building.assetId);
            float oldYaw = 90f * (int)layout.frontage;
            if (offset != 0f && building.position == layout.buildingCenter &&
                Mathf.Abs(Mathf.DeltaAngle(building.yaw, oldYaw)) < .01f)
                building.yaw = Mathf.Repeat(oldYaw + offset, 360f);
        }

        internal static LotObjectDefinition[] Candidates(LotDefinition lot, LotAssetCatalog catalog)
        {
            if (!catalog || !lot.zoningLayout.Configured) return System.Array.Empty<LotObjectDefinition>();
            if(lot.zoningLayout.buildingRow)return LotRowBuildings.Candidates(lot,catalog);
            var layout = lot.zoningLayout;
            string era = ResidentialGround.LotEra(lot);
            return catalog.entries
                .Where(asset => asset != null && layout.AllowsGrowthBuilding(asset.id) && asset.CanPreviewGrowable(layout.zone, layout.wealth, era))
                .Select(asset => PlacementProblem(lot, asset, catalog, out var building) == null ? building : null)
                .Where(building => building != null)
                .ToArray();
        }

        internal static string PlacementProblem(LotDefinition lot, LotAssetCatalogEntry asset, LotAssetCatalog catalog,
            out LotObjectDefinition building, bool enforceFit = false, bool ignoreFit = false)
        {
            if(lot.zoningLayout.buildingRow)return LotRowBuildings.PlacementProblem(lot,asset,catalog,out building,enforceFit,ignoreFit);
            var layout = lot.zoningLayout;
            var info = LotBuildingInfo.Load(asset.id);
            var entry = info != null && !info.dimensionsOnly ? info : null;
            building = null;

            float offset = entry == null ? FrontageOffset(asset.id) : -90f * (int)entry.facing;
            float yaw = Mathf.Repeat(90f * (int)layout.frontage + offset + 90f * layout.buildingQuarterTurns + (layout.faceAwayFromRoad ? 180f : 0f), 360f);
            var footprint = info != null && info.HasDimensions
                ? new Vector2(info.dimensions.x, info.dimensions.z) : asset.footprint;
            // The lot marker is a placement guide, not a requirement for authored door metadata.
            // Infer the front-edge midpoint in model space when no precise door was saved.
            var front = LotGroundOverlay.QuarterTurn(Vector2.down, -Mathf.RoundToInt(offset / 90f));
            var entrance = entry != null ? entry.entrance : Vector2.Scale(front, Vector2.Max(asset.footprint, footprint)) * .5f;
            var anchor = layout.hasEntrance
                ? LotGroundOverlay.QuarterTurn(entrance * asset.DefaultPlacementScale, Mathf.RoundToInt(yaw / 90f)) : Vector2.zero;
            var placement = new LotObjectDefinition
            {
                assetId = asset.id,
                scale = asset.DefaultPlacementScale,
                yaw = yaw,
                position = layout.hasEntrance ? layout.entrance - anchor : layout.buildingCenter
            };
            if (!ignoreFit && (!layout.overrideBuildingFit || enforceFit))
            {
                var bounds = LotRuntimeLoader.Footprint(placement, asset, Vector2.Max(asset.footprint, footprint));
                var problem = layout.BuildingFitProblem(lot, bounds, catalog);
                if (problem != null) return problem;
            }
            building = placement;
            return null;
        }

        internal static LotDefinition Materialize(LotDefinition layout, LotObjectDefinition building, string seed = null)
        {
            if(layout.zoningLayout.buildingRow)return LotRowBuildings.Materialize(layout,LotAssetCatalog.Load(),seed??building.assetId);
            var grown = LotDefinition.Parse(JsonUtility.ToJson(layout));
            grown.objects.Add(new LotObjectDefinition
            {
                assetId = building.assetId, position = building.position, yaw = building.yaw, scale = building.scale
            });
            return grown;
        }
    }
}
