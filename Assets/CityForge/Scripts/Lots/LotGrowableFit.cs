using System;
using System.Linq;
using UnityEngine;

namespace CityForge.Lots
{
    // Works on a clone: failed fitting never changes an authored lot. Model scales and
    // existing object coordinates stay fixed; only the footprint and land grow.
    internal static class LotGrowableFit
    {
        internal static bool TryExpand(LotDefinition source, LotAssetCatalogEntry[] buildings,
            LotAssetCatalog catalog, out LotDefinition result, out string problem)
        {
            result = null;
            problem = "No buildings match this era, zoning and wealth.";
            if (buildings == null || buildings.Length == 0) return false;
            var draft = LotDefinition.Parse(JsonUtility.ToJson(source));
            var layout = draft.zoningLayout;
            Rect required = default;
            bool hasBounds = false;
            void Include(Rect bounds)
            {
                required = hasBounds ? Union(required, bounds) : bounds;
                hasBounds = true;
            }
            Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
                Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
            if (layout.buildingRow)
            {
                var front = LotRowBuildings.FrontBounds(draft);
                float line = LotRowBuildings.FrontLine(draft);
                float width = 0, narrowest = float.PositiveInfinity, left = 0, right = 0;
                foreach (var asset in buildings)
                {
                    problem = LotGrowableBuildings.PlacementProblem(draft, asset, catalog, out var item, ignoreFit: true);
                    if (problem != null) return false;
                    var geometry = LotRowBuildings.Geometry(asset);
                    var bounds = LotGroundOverlay.QuarterTurn(LotRuntimeLoader.Footprint(item, asset), -(int)layout.frontage);
                    width = Mathf.Max(width, geometry.rightWall - geometry.leftWall);
                    narrowest = Mathf.Min(narrowest, geometry.rightWall - geometry.leftWall);
                    left = Mathf.Max(left, front.center.x - (geometry.rightWall - geometry.leftWall) * .5f - bounds.xMin);
                    right = Mathf.Max(right, bounds.xMax - front.center.x - (geometry.rightWall - geometry.leftWall) * .5f);
                    var minimum = bounds;
                    if (!draft.IsWaterfront) minimum.yMax -= LotDefinition.TileMeters * LotRowBuildings.RearOverhangLimit;
                    Include(LotGroundOverlay.QuarterTurn(minimum, (int)layout.frontage));
                }
                // Each choice needs room for a neighbour, not a second copy of
                // the widest choice. A one-building pool still gets two copies.
                float pairWidth = width + narrowest + layout.rowGap + left + right + .1f;
                var rowBounds = LotGroundOverlay.QuarterTurn(required, -(int)layout.frontage);
                rowBounds.xMin = Mathf.Min(rowBounds.xMin, front.center.x - pairWidth * .5f);
                rowBounds.xMax = Mathf.Max(rowBounds.xMax, front.center.x + pairWidth * .5f);
                required = LotGroundOverlay.QuarterTurn(rowBounds, (int)layout.frontage);
                // Preserve the front-step line when the expanded slot includes steps
                // projecting in front of it; otherwise its yMin would move the row.
                if (!layout.hasEntrance)
                {
                    layout.hasEntrance = true;
                    layout.entrance = LotGroundOverlay.QuarterTurn(new Vector2(front.center.x, line), (int)layout.frontage);
                }
            }
            else
            {
                foreach (var asset in buildings)
                {
                    problem = LotGrowableBuildings.PlacementProblem(draft, asset, catalog, out var item, ignoreFit: true);
                    if (problem != null) return false;
                    var info = LotBuildingInfo.Load(asset.id);
                    var size = info != null && info.HasDimensions ? Vector2.Max(asset.footprint,
                        new Vector2(info.dimensions.x, info.dimensions.z)) : asset.footprint;
                    Include(LotRuntimeLoader.Footprint(item, asset, size));
                }
            }
            if (layout.hasEntrance) Include(new Rect(layout.entrance, Vector2.zero));
            // Recompute the guide from the requested pool, including on repeated fits.
            // Keep the existing outer land size and object coordinates unchanged.
            // Round outward, leaving model coordinates and the entrance anchor alone.
            required = Rect.MinMaxRect(Mathf.Floor(required.xMin * 20) / 20, Mathf.Floor(required.yMin * 20) / 20,
                Mathf.Ceil(required.xMax * 20) / 20, Mathf.Ceil(required.yMax * 20) / 20);
            layout.buildingCenter = required.center;
            layout.buildingSize = required.size;
            layout.overrideBuildingFit = false;
            layout.restrictGrowthBuildings = true;
            layout.growthBuildingIds = buildings.Select(a => a.id).Distinct().ToArray();
            draft.zoningLayout = layout;
            if (!layout.Valid) { problem = "These buildings exceed the maximum lot dimensions."; return false; }

            bool found = false;
            // Preserve existing size and the water strip, searching only larger tile
            // counts. LandBounds is authoritative for every waterfront orientation.
            int bestArea = int.MaxValue, bestWidth = 0, bestLength = 0;
            for (int w = source.width; w <= LotDefinition.MaxTiles; w++)
            for (int d = source.length; d <= LotDefinition.MaxTiles; d++)
            {
                draft.width = w; draft.length = d;
                var land = draft.LandBounds;
                if (w * d >= bestArea || !Contains(land, required)) continue;
                found = true; bestArea = w * d; bestWidth = w; bestLength = d;
            }
            if (!found) { problem = "These buildings cannot fit on dry land within the maximum lot size."; return false; }
            draft.width = bestWidth; draft.length = bestLength;
            if (layout.hasDriveway)
            {
                var land = LotGroundOverlay.QuarterTurn(draft.LandBounds, -(int)layout.frontage);
                var drive = LotGroundOverlay.QuarterTurn(layout.driveway, -(int)layout.frontage);
                layout.driveway = LotGroundOverlay.QuarterTurn(new Vector2(Mathf.Clamp(drive.x, land.xMin, land.xMax), land.yMin), (int)layout.frontage);
                draft.zoningLayout = layout;
            }
            problem = layout.FitProblem(draft);
            if (problem != null) return false;
            foreach (var asset in buildings)
            {
                problem = LotGrowableBuildings.PlacementProblem(draft, asset, catalog, out _, enforceFit: true);
                if (problem != null) { problem = asset.label + ": " + problem; return false; }
            }
            if (layout.buildingRow && !LotRowBuildings.TryPack(draft, catalog, draft.id, out _, out problem)) return false;
            result = draft;
            problem = null;
            return true;
        }

        private static bool Contains(Rect outer, Rect inner) => inner.xMin >= outer.xMin - .001f &&
            inner.yMin >= outer.yMin - .001f && inner.xMax <= outer.xMax + .001f && inner.yMax <= outer.yMax + .001f;
    }
}
