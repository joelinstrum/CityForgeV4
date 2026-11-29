using CityForge.World;

namespace CityForge.Lots
{
    // Eligibility for retained content. Pre-November27 Art Deco homes were physically removed.
    public static class BuildingRoster
    {
        public static bool IsRetired(LotAssetCatalogEntry asset)
        {
            if (asset == null || asset.category != "Buildings" || asset.id == "cf-building-victorian-italianate-townhouse-001" || asset.id == "cf-building-artdeco-livedin-bay-001" || asset.id == "cf-building-italianate-brick-townhouse-001" || asset.id == "cf-building-artdeco-vertical-015" || asset.id == "cf-building-artdeco-bluegray-002" || asset.id == "cf-building-artdeco-three-column-green-003" || asset.id == "cf-building-artdeco-egyptian-004" || asset.id == "cf-building-artdeco-lightblue-013" || asset.id == "cf-building-artdeco-chicago-bay-006" || asset.id == "cf-building-artdeco-bow-front-right-008") return false;
            // The R2 $$ replacement roster applies across eras; the kept model retains its own era.
            return asset.growableZone == TownZone.Residential2 && asset.growableWealth == LotWealth.Medium ||
                asset.group == "residential" && asset.eraId == "modern";
        }
    }
}
