# Prop organization and shared browser

`Lots/PropCatalog.cs` and source-only `Resources/Config/PropCatalog.json` classify props independently of the saved catalog category/asset ID. The initial manifest contains 72 current Street Furniture, Fences, Walls and Landscaping props. No artwork or generated catalog is published. No saved lot, actor or region schema changed.

`UI/PropBrowserModal.cs` is shared by Lot Editor Props (the former Street Furniture toolbar button) and district Streetscape. It uses a plain dark/gold header with no hero artwork, era dropdown, setting tabs, left type navigation, search, Recent filter and twelve-card pages. Thumbnail rendering is delayed past the initial URP frame, bounded to three requests per frame, cached per modal and disposed on teardown. Tight framing and visible UV cropping preserve legible previews. The modal fits its parent viewport uniformly. All filters intersect; search and recents do not bypass era/setting/type restrictions. Browse state persists between visits to a lot and resets on OpenLot.

Settings: residential, commercial, agrarian, civic. Multiple values reference the same asset. Types: lighting, fences, signs, traffic, amenities, service, farm, planting, gardens, walls; vehicles is additionally available in Streetscape. Existing fence drawing, fence gallery, landscaping gallery, tree, character, building and transport tools remain accessible.

## Adding a prop

Register the actual model in the normal placement catalog and add a metadata record under `props` in `PropCatalog.json`, for example:

```json
{
  "assetId": "your-existing-catalog-id",
  "settings": ["residential", "commercial", "civic"],
  "type": "lighting",
  "firstEra": "modern"
}
```

Use the game's era IDs. Missing `lastEra` retains a prop through later eras; `lastEra` sets a retirement era (inclusive). Optional `eras` explicitly lists available eras and takes precedence over the range, supporting discontinuous historical use. These fields control browsing/availability, not the appearance of saved authored objects. The shared fallback uses placement category, group and name for unclassified future assets, but new imports should receive explicit metadata. Existing vehicle profiles retain authority over vehicle era availability; Streetscape only lists vehicles with a profile, matching its prior behavior.

Residential/commercial lighting, ornate fences, public amenities and gardens are shared. Crops are agrarian; rustic/picket fences also appear in Agrarian. Signs, traffic controls, fuel/service and farm equipment have ready navigation even before those models are imported.

## Placement and compatibility

Lot cards call the existing `ArmAsset` flow, preserving placement variation, selection and recent-item behavior. The Lot Editor can explicitly browse other eras while authoring. Streetscape defaults to the district appearance era; it can browse other eras, but its callbacks disable items unavailable in the actual district era and respect existing appearance exclusions. `DistrictStreetscape.StreetscapePlacementProblem` independently checks new prop placement availability. Moving an existing saved prop is exempt from the new taxonomy guard, preserving legacy authored placements. Existing vehicle guards remain authoritative.

The browser does not change simulation, ecology, grading, collisions, existing asset IDs, fence dimensions or illumination. It reuses native catalog entries instead of cloning models for each setting.

## Validation

Native isolated Play checks exercise all current taxonomy entries, overlapping setting membership, Art Deco-and-later lamps, retirement and discontinuous era metadata, combined search filters, actual lot card callbacks, saved IDs, era defaults/reset, recent filters, pagination, small viewport fitting and thumbnail availability. The shared Streetscape modal is exercised with its placement predicate, including blocked future-prop callbacks and retained vehicle browsing. The existing fence gallery still opens. Main editor compilation and guarded installation hashes are checked separately; evidence is in the current chat outputs/Prop-Browser directory.
