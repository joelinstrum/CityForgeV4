# Prepared building imports

Building creation owns portable materials, LOD exports and reviewed native prefab preparation. Installation of a reviewed package should copy files and register metadata; it should not re-bake the building.

The reconstructed-building adapter lives in RebuiltOfficeCatalog and AuthoredBuildingLighting. Its private assets live under Assets/CityForge/Resources/Lots/RebuiltBuildings/<stable-folder>/. UnityCatalog.json supplies the stable ID, full label, era, category/subcategory, density/wealth enums and authored metre footprint. The original three tuples remain a compatibility fallback. Further compatible buildings use JSON records; no new hard-coded tuple is required.

Example private catalog record:

```json
{
  "folder": "ExampleOffice",
  "id": "cf-building-example-office-001",
  "label": "Art Deco · Example Office",
  "eraId": "modern",
  "additionalEraIds": ["postwar", "contemporary"],
  "group": "commercial",
  "subcategory": "office",
  "zone": "Commercial2",
  "wealth": "Medium",
  "width": 20,
  "depth": 20,
  "height": 24
}
```

The adapter expects Near.prefab and Medium.prefab with their own material mappings and clock component. Keep authored metres, stable GUIDs and IDs. Native policy remains Near Zoom0–2 / reduced Medium Zoom3–5. Do not replace a true authoring Far export with the native Medium alternate.

During authorized preparation, the private RebuiltOfficeImport harness can build/check one JSON-defined building from its portable FBXs/maps: put its stable ID in Library/RebuiltOfficeImport.request while out of Play. An empty request intentionally checks the whole set. Do not trigger it for unchanged prepared-package installation. This harness is private local tooling, not shipped public art or a player runtime dependency.

The cityforge-buildings skill contains the maintained package contract and unity_package.py helper. It seals reviewed runtime outputs against explicit authoring inputs, verifies stale/missing dependencies, previews staging changes and copies only changed files. It does not create portable materials or native prefabs, inspect Play mode, control Unity, or edit saved games. Installation still requires an authorized task and safe editor session. After changed assets import, use CityForge > Lots > Prepare local catalog when registration needs refreshing.

Metadata-driven registrations update their source catalog defaults; LotBuildingPropertiesStore applies saved user overrides separately. Invalid manifests log errors rather than inventing classification or silently resizing a building.

Verify affected material/geometry changes with native bounds, LOD switching, representative day/night views and lot roundtrip. Reuse valid previous evidence for unchanged assets. Runtime-adapter changes require broader checks; a routine new compatible asset does not justify re-baking/re-rendering every existing building.

Measured November24: repeat Python verification/staging for the three reconstructed offices took 0.05–0.12 seconds each, copied zero files and ran zero bakes. This measures staging only; it is not an end-to-end Unity import timing guarantee.


Residential prepared records can opt into measured row-house placement with `rowHouse: true`,
`leftWall`, `rightWall`, and `frontStep` in metres after the native frontage rotation.
The adapter validates finite markers and a plausible party-wall span. Omitted/false
`rowHouse` keeps the previous non-row behavior. Optional `toYear` preserves an existing
availability end year; zero/omitted remains open-ended. The twelve reconstructed Art Deco
residential IDs keep their original 1921–1945 availability, R2 zoning and Medium wealth.
Their reserved grid footprint is separate from the measured party-wall span.

Placement frontage default (November 26): new Lot Editor building placements use
`LotGrowableBuildings.SouthFacingYaw`, honoring saved entrance-facing metadata
before the native import correction. Stepped Brick Townhouse, Brick Townhouse 2 and Sandstone Townhouse
are authored facing +Z, so their correction is 180 degrees to south (-Z).
Do not rotate sealed meshes or rewrite saved object yaw to correct a placement
default. Check the entrance facade at yaw zero and its south-facing correction
for each new import, including its reduced tier.


F02 Blue Gray Art Deco Townhouse (`cf-building-artdeco-bluegray-002`) was natively installed November27,2026 in private `RebuiltBuildings/F02BlueGrayTownhouse`. It reserves 8×20 m (2×5 tiles), uses authored source UVs and separate per-tier URP materials (24,315 Near / 19,754 Medium triangles; 22 renderer groups per tier). Its true authoring Far remains offline. Stable front and side interiors use eight material clock profiles and two entrance light pools. Native clear glass uses alpha .005 with standard alpha blending; avoid opaque/preserved-specular glazing over the recessed side rooms. Row alignment uses south-facing yaw180 and body-front marker -7.95 m, independent of the 2.05 m stair projection. Actual Lot Editor day/night, gallery card, save/reload, four frontage rotations and both LOD directions were checked. The sealed private library kit is F02 Blue Gray Townhouse/v002; no runtime door controller or populated-district performance claim.

F03 Three-Column Garden Townhouse (`cf-building-artdeco-three-column-green-003`) was installed November27,2026 in private `RebuiltBuildings/F03ThreeColumnTownhouse`. Approved source is the full-right garden v005; sealed explicit-material native package is F03 Three-Column Green Tile Townhouse/v006-Unity-Integrated. Near58,922 /Medium27,907 triangles,141 renderer groups and31 materials per tier. Uses original sampled Tripo brick UVs, clear alpha.005 glazing, real shallow furnished rooms, clocked point pools/lamp emission and outward88° AuthoredBuildingDoor. Body-front native anchor(0,0,7.75), threshold(2.3,.66,7.65), default south yaw180; 8×20m reservation preserved. Garden is included in geometry and must not receive an automatic duplicate UrbanFrontGardens fit. The additive kept roster ID makes the actual gallery card visible; old retired IDs remain retired.

F03 native preparation preserves the roof mesh rather than reducing its membrane surface, keeps broad masonry normals flat after reduction, and bounds/closes invalid coincident decorative polygon loops before final FBX export.479 native assertions passed, plus exact reimport counts and actual Lot Editor day/night/open-door/gallery review. The8,277-triangle Far prototype is offline only and above the city-scale target; native routes Near0–2 /Medium3–5. No populated-district performance result or saved-city mutation. Explicit `UnityImport.json` supports per-material payloads; the stock atlas-only helper cannot stage this variant. Reuse sealed outputs and GUIDs; do not create placeholder atlas maps or rerun conversion for unchanged installs.

F03 correction, November27: v007-Solid-Wall-LOD-Fix supersedes the defective v006 reduction. Previous bounds/count-only validation missed collapsed walls (1121/3072 structural ray mismatches). Never position-weld separate intersecting source objects before simplification; keep source-object boundaries. v007 retains the approved original211,893-triangle Near and a97,446-triangle Medium that reduces decorative furnishings only; walls, openings, trim, room shells, roof and door are protected. Each repaired mesh matches all3072 wall-ray samples; native four-corner day/night plus actual Lot Editor Near/Medium reviewed. Both tiers still exceed city-scale budgets; performance remains unprofiled. Far87,907 is an offline prototype, not an optimized city tier.

Native F03 fixes also restore brick/roof nonmetallic authored roughness in true RGBA CHANNEL_PACKED metallic/smoothness maps (prior image saving lost alpha). Model prefab instances must be unpacked before moving door meshes to their hinge. F03 now checks actual parenting, mesh movement and return to closed pose, not just the existence of a hinge component.488 affected-building checks pass. Use v007 sealed native files and its final NativeF03WallFixPrepare tool; earlier v006 prep code is superseded. Existing stable folder, ID, GUIDs,2×5 reservation and catalog identity remain.


F04 Egyptian Townhouse (`cf-building-artdeco-egyptian-004`) installed November28,2026 in private `RebuiltBuildings/F04EgyptianTownhouse`; library v005-Unity-Integrated preserves approved v004. Continuous original rough-cut stone wraps exposed foundations; clean buff/blue/bronze Egyptian facade, clear furnished rooms, included garden and outward88° AuthoredBuildingDoor. Native Near210937 triangles/97 renderer groups, Medium104037/90 groups;31 explicit URP materials. NearZoom0–2/MediumZoom3–5; brick relief is removed at distance while the mapped masonry core, openings and silhouette remain. RGBA CHANNEL_PACKED PBR maps preserve authored roughness; source UV atlas retained for stone.362 native assertions,3072 masonry ray comparisons per tier with zero mismatches, actual Lot Editor day/night/Near/Medium and active Art Deco Residential gallery reviewed; cflot save/load checked in private output directory. Native body-front(0,0,7.7), threshold(-1.96,1.5,7.64), default south yaw180;8×20m reservation. Other catalog entries preserved, kept roster adds this ID, no duplicate garden mapping. Explicit material payload sealed with UnityImport.json; stock atlas-only staging helper does not support it. Reuse GUIDs and prepared files. Near/Medium exceed starting budgets; city-scale performance unprofiled. Far103164 is an offline prototype, not a city-scale tier. No player city saved/modified. Evidence:2026-11-27/main-chat-architectural-work-in-this/outputs/F04-In-Game/F04-Unity-Review.html.

F13 Light Blue Art Deco Townhouse installed November28,2026. Stable ID `cf-building-artdeco-lightblue-013`, native private folder `F13LightBlueTownhouse`, approved sealed library `F13 Light Blue Townhouse/v004-Unity-Integrated`. Reuses prepared v003 geometry/materials/GUIDs: Near32,080 /Medium16,147tri,29 renderer groups/eight interior profiles per tier; offlineFar2,778. Includes full-height flowering boxwood with closed leaf-textured end caps and iron gardens; do not add a duplicate UrbanFrontGardens profile. Additive kept-roster ID and south-facing yaw180 preserve body-front-7.75m alignment.8×20m reservation; 2.25m stair projection. Actual Lot Editor Near/Medium day/night and real gallery card reviewed;40 texture bindings/import spaces, private .cflot roundtrip and Zoom2/3 both-direction/nativefourfrontage tests pass. No user city save changes. Authoring outward hinge retained, runtime door controller not added; populated-district performance and third native Far route remain unmeasured/unimplemented. Native import receipt176files byte-matches installed assets; repeat staging copies0. Orphan UnityImport.json.meta excluded from receipt (private sealing manifest is not staged). Evidence `2026-11-27/main/outputs/F13-In-Game`.

F04 correction, November28: v006-Hedge-Normals-Fix reverses inward hedge winding/normals introduced by mirrored source-coordinate conversion. Original albedo/material/UVs preserved; all twelve shrubs corrected in master and native Near/Medium (offline Far also corrected). Native upward normals mean0.68124 across692 upper vertices per tier; fresh actual Lot Editor day/night and Medium reviewed. Counts/footprint unchanged,3072 structural rays per tier still match. v005 preserved; native FBX GUIDs and prefabs retained. Check winding when converting handedness; do not brighten the texture to hide inverted normals. Evidence:outputs/F04-Hedge-Fix/F04-Hedge-Fix-Review.html.

November28 compact Bay correction: `cf-building-artdeco-livedin-bay-001` now uses library `Art Deco Lived-in Bay Townhouse/v004-Compact-2x4`.8×16m /2×4 reservation, body-front-6.10m; entrance1.82→.91m,6risers, stair projection3.68→1.79m. Body13.915m long; original upper facade geometry/UVs rigidly translated, lower foundation trimmed without stone squash. Twelve new side apertures, six per side, clear glazing and five clocked room states. Rear basement doorway infilled with matched stone UV phase. Native architecture57230/26682tri; compact shared gardens5184/2744; runtime totals62414/29426. Far14737 remains unoptimized offline prototype. Medium reuses the approved old reduced front with matching cut/lowering, avoiding another facade reduction. Actual Lot Editor gallery/2x4/Near-Medium day-night checked; viewport preview tier swap retains Near garden while real district Medium garden routing is independently verified. Source opening/solid-wall rays, upper-facade vertex preservation, native door movement, four-frontage placement, private cflot roundtrip and both LOD directions pass. Stable asset/GUIDs kept.

South-facing correction: F03 (`cf-building-artdeco-three-column-green-003`), F04 (`cf-building-artdeco-egyptian-004`) and Bay lacked FrontageOffset entries;0→180 fixes their new manual/row/growable defaults. Actual LotEditorPanel.ArmAsset checked180 for all3. Existing saved yaw/lot dimensions were not rewritten; already authored2x5 lots retain their own size. Source code consumers retain saved entrance overrides. User rejected F02's dark/drooping facade and plans a remake; it is unchanged by this task. Evidence `2026-11-27/main/outputs/Bay-Revision`.
