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


### F06 living room baseline

F06 v027 replaces only its first-floor front bay interior with reusable `cf-component-living-room-001/v002`: physical couch,hutch/books,floor lamp and open-front shell (1188 triangles,14 shell triangles,one renderer). Baked1024px day/night maps use the existing `AuthoredBuildingLighting.InteriorSurface` profile; no new room realtime lights or runtime manager. Previous two ground-room light pools are removed. Native Near139572/Medium98792 triangles,111 renderers each; retained native geometry/material/UV/normal/transform signatures match v026 outside the targeted old interior.48 checks and actual Lot Editor day/evening/night,oblique/both-tier review pass; private lot roundtrip preserves assignment and footprint.

The sealed private prefab payload includes retained filtered mesh assets and the separate room FBX; original native whole-building FBXs are historical imports and must not be used alone to rebuild the revised prefabs. `stage_package.py` verifies the full payload and shared garden dependency and reports zero changed files against installation. Actors,independent room visibility and district scalability profiling remain future work.


F06 v028 extends the warm physical interior baseline to all five main front rooms: two new bay living rooms and two narrow reading nooks,while preserving the approved ground room. New component `cf-component-f06-warm-room-variants-001/v001` adds4052 native triangles; all five rooms total5240 triangles with zero room realtime lights. Native total Near121100/Medium96031tri,53 renderers per tier. Existing clock profiles handle five deterministic map/brightness assignments.136 native checks and8 portable export reimports pass; retained geometry/material/UV/normal/transform signatures and920 source mesh objects match v027. New room FBX position welding is disabled and zero-area source triangles are removed. Final isolated actual LotEditorViewport day/evening/night and both-tier captures preserve the live Unity session. Historical whole-building native FBXs remain import inputs,not standalone regeneration sources; use the sealed prefabs,filtered meshes and room payloads.


F06 v029 is an F02-guided amber lighting pilot (`cf-component-warm-interior-lighting-001/v001`): warmer UV-matched night bakes and local warm-cream curtain emission,with unchanged day maps,geometry and exterior materials. Five room profiles retain relative brightness around night gain1.1; a sixth curtain profile uses RGB(1,.62,.2),night.45/day0. Room lamps are baked; no realtime room lights are introduced. HDR float baking and hue-preserving highlight normalization prevent white-clipped lamp shades. Preserve the curtain `_EMISSION` variant with a non-black material default and emissive flag; its runtime emission is controlled through the existing profile.118 native checks pass; all non-lighting prefab fields and F02 reference files match. This is a visual pilot for user review before wider rollout. Night maps are UV-specific even though the lighting recipe is reusable.


## F06 room lighting approved as gold standard — 2026-11-28

Joel approved the installed F06 v029 amber room lighting: “Let's make that the gold standard for room lighting”. This supersedes earlier pilot/pending-review notes. Future warm residential interiors should match its amber-brown baked glow, golden lamps, warm cream curtains and readable darker corners, using no per-room realtime lights by default. Preserve neutral daylight, clear glazing and distinct room layouts. Recipe and visual criteria: `/Users/joelinstrum/.codex/skills/cityforge-buildings/references/room-lighting-standard.md`.

Private shared lighting kit `cf-component-warm-interior-lighting-001/v002` records approval; its lighting payload is identical to v001. F06 remains v029, with its sealed v001 dependencies unchanged. No assets, geometry or live Unity session changed for this approval; existing 118 checks and unchanged 5,240 interior triangles remain the evidence. Other buildings have not been retrofitted.


## F06 facade-preserving shell optimization — November 28, 2026

Installed private `v030-Optimized-Shell` for `cf-building-artdeco-chicago-bay-006`. Near 121,100 → 87,120 triangles, Medium 96,031 → 84,343; 43 renderers per tier instead of 53. Close with unchanged 1,260-triangle actor: 88,380. Foundation is one 40-triangle cinder plinth (was 148), basement recess retained. Joined side/rear wall slabs retain all 24 openings; unnecessary side/rear sash/sill and roof/foundation bevels reduced. Connected curtains 2,688 Near / 1,632 Medium, full folds/coverage and approved amber maps retained. All protected facade triangle position/normal/UV/tangent/color streams and materials match baseline. Five furnished room sets remain 5,240 triangles; actor and curtains counted separately.

Latest shared planting v001 was already present (F06 1,182/440 triangles), retained unchanged; structural garden provenance remains locally fitted v004, current shared garden kit v005. No duplicate garden. Prefab GUIDs, doors/stairs, footprint, placement and runtime Near 0–2 / Medium 3–5 routing unchanged. No runtime Far added. Facade exclusion keeps the building above the proposed 30k close target; no district FPS/overdraw claim. Lossless vertex/index compaction preserves per-triangle streams.

Validation: 26,124 scope/geometry, 5,169 actor, 66 LOD checks; installed private viewport day/night/front/side/rear/close reviewed. Unity session/active scene preserved; no player saves changed. Exact native-editable tiers: `Portable/Near-Optimized.blend` and `Medium-Optimized.blend`; portable FBX import drops 74 tiny/degenerate faces, explicitly documented. Composition master retains provenance. Legacy native Model.fbx/Distant.fbx must not be used to regenerate whole prefabs. v029 remains immutable. Review: `/Users/joelinstrum/Documents/Codex/2026-11-28/su/outputs/F06-Shell-Optimization/Review.html`. Package seals verify building + unchanged planting dependency, dry staging 0 changes. No commit/push.


## F06 selective facade optimization — November 28, 2026

User authorized facade work after the shell pass. Installed `v031-Facade-Optimization`, stable asset `cf-building-artdeco-chicago-bay-006`, for visual review; full-detail v030 remains immutable and verified as fallback. Near 87,120 → 36,978 triangles; with unchanged actor 88,380 → 38,238. Medium 84,343 → 26,678; actor hidden. 43 renderers per tier retained. Selectively removed tiny glass/bronze/scored-joint bevels, reduced Near dressed stone/entry/coping bevels to one segment, and omitted sub-8mm bevels in Medium. Actual bay profiles, crown, recessed windows and modeled terracotta relief remain. No blanket decimation or new material maps. Side/rear shell, foundation40, garden planting1182/440, five furnished sets5240, curtains2688/1632 and actor1260 remain unchanged.

Corrected tiny-triangle UV transfer using stable compatible planar triangles; source UV scale and material refs retained. Removed 27 zero-area Near faces and repaired 27 generated weak-normal corners. Geometry/scope322640, actor5169 and LOD66 checks passed. Nonselected streams/materials match baseline; full sampled profile comparison in both directions max8.084mm (bevel scale). Actual installed native viewport day/night/front/corners/entry/crown/side/rear and Medium reviewed; session and active scene preserved, no player cities changed. Routing remains Near0–2/Medium3–5; no runtime Far, district FPS/overdraw/draw-call claim. Both tiers remain above starting budgets30k/15k.

Exact editable native tiers: Portable/Near-Optimized.blend and Medium-Optimized.blend, with packed maps and explicit recipe. Both FBX editing exports reimport at exact counts with finite geometry/no missing images. Separate Near/Medium-Facade-Composition.blend retain source provenance. Native prefabs plus FacadeOptimizationV6 Mesh assets are authoritative; do not regenerate whole prefabs from legacy Model.fbx/Distant.fbx. Rejected own temporary V1–V5 native meshes removed after dependency checks. Prefab GUIDs unchanged. Seals verify building + planting dependency, dry stage0changes. No commit/push. Review: `/Users/joelinstrum/Documents/Codex/2026-11-28/su/outputs/F06-Facade-Optimization/Review.html`. User visual acceptance pending; do not call the new tessellation user-approved yet.


### F06 v031 accepted and game-ready — November 28, 2026

User approved the optimized facade (“38k nice! I think we nailed it”) and requested game integration. Actual Resources Lots/LocalCatalog now verified: stable F06 ID, Art Deco · F06 Chicago Deco Townhouse, residential/townhouse, canonical Near36,978/Medium26,678, close with actor38,238. Startup scene, outside Play, zero existing F06 scene instances; no refresh/restart necessary and session preserved. The v031 immutable preparation metadata's pending-review wording is superseded by `Approvals/v031-User-Approval-2026-11-28.json` beside the private building versions. Approved art bytes remain unchanged. Game-Ready.json and Approval-Receipt.json accompany the F06-Facade-Optimization review. v030 fallback retained; no player saves or commits changed.


### F08 coordinated palettes — November 28, 2026

F08 Bow Front Right has five coordinated choices: Sage Teal (default), Oxblood, Midnight, Woodland and Graphite. In Lot Editor, place/select the F08 Facade Shell and use Edit Building → Appearance → Building Palette. Preview, Apply Changes, then save the lot. Ceramic accents/cores and every current brick wall/return change together; limestone, lanterns and surface relief remain authored. Future full-body side/rear walls must join the same explicit wall binding when authored.

`BuildingPaletteProfile` opts in explicit material references on both native tiers. `BuildingPalettePaint` applies prepared albedos through per-material property blocks, preserving existing probe/emission properties and shared materials. The additive `buildingAppearance.paletteId` field persists through lot JSON, .cflot save/load, undo/redo and district appearance application. Empty restores the original; an unavailable saved ID renders the original without deleting its saved identity. New unavailable choices are rejected atomically. Existing buildings retain their prior appearance UI.

Near remains 9,344 triangles; the new Medium is 6,632 (all submeshes counted). Current native routing uses Near zoom0–2 / Medium3–5. The asset is a manual-only facade shell (zone None), with an 8×8m study placement envelope; body, roof, windows, doors, Far and final whole-building footprint remain unfinished. It does not auto-grow. No player city saves were edited.

Native checks include five palette/35 LOD-switch combinations, independent same-asset copies, shared-material preservation, original/missing-ID fallback, actual .cflot roundtrip/undo/redo, all five real chooser buttons/Apply, and actual LotEditorViewport noon/rear/night captures. Repeating palette albedos and normal/PBR maps must use Repeat wrap mode and correct sRGB/data import. Private art and native payloads remain ignored by git. Evidence: November28 main chat outputs/F08-Palettes.


### F08 completed and installed — November 28, 2026

F08 Bow Front Right (`cf-building-artdeco-bow-front-right-008`) now uses the complete private `v012-Game-Ready` package in the stable `RebuiltBuildings/F08Shell` folder. This supersedes the facade-only v004 pilot described above. Actual Art Deco → Residential gallery and LotEditorViewport verified: exact 8×20m / 2×5 footprint, default Sage Teal, Near 33,329 / Medium 30,057 triangles and 35 renderer groups per tier. Eighteen static furnished rooms serve 24 windows. Both entrance lamps use the existing clock and local pools, with only the visible LOD's two pools active; zero room realtime lights or NPCs. Reused double doors have measured native vertical pivots and open outward 75 degrees on both tiers. Stable model/prefab GUIDs preserved.

`Building.json`, `Variations.json`, and private `UnityCatalog.json` record five variation IDs and `sage-teal` as the Lot Editor default. Automatic growable variation choice and the proposed special editor variations section remain deferred by explicit user direction. Existing per-lot palette support is retained. The completed building is manual-placeable (`zone: None`) until deliberately added to growable lots.

365 native checks cover material-slot triangle assignments, 18 room maps/gains, texture spaces, fixture clock/LOD suppression, palette independence, doors, footprint and private `.cflot` roundtrip. Six portable exports pass exact reimport counts; actual native day/night/reduced/gallery views supplied. Clean Startup scene restored and all 79 player-region files retain original sizes/timestamps. Native grouping retains source material indices and transforms authored corner normals; do not replace it with a join that loses these streams. The reviewed explicit-material kit uses `Authoring/Integration/native_package.py` rather than placeholder atlas requirements; verification passes and repeat dry staging changes zero files, with zero bakes/rebuilds. No public art, commits, or player-save edits. Current native routing is Near 0–2 / Medium 3–5; Far and populated-district profiling are optional future work, with no FPS claim. Evidence: `Documents/Codex/2026-11-28/p/outputs/F08-Game-Ready`.


## Painted Lady installed — November 28, 2026

User-approved Victorian Painted Lady is native-integrated as `cf-building-victorian-painted-lady-townhouse-001`, in the Victorian residential/townhouse gallery. Default Sage & Claret; five coordinated palettes are available through existing Edit Building → Building Palette controls and persist per lot. It remains manual-placeable (zone None); automatic growable palette assignment is deferred. Exact8×20m/2×5 envelope and correct South-facing new placement are verified.

Private native root: `Resources/Lots/RebuiltBuildings/PaintedLadyRoomStudy`. Near32,115 static/34,176 including the approved2,061-triangle Victorian woman; Medium24,463. Both have41 renderer groups,12 furnished rooms,32 curtain panels,13 clock profiles and zero room realtime lights. Native routing is Near0–2/Medium3–5; the existing close/street-view rules gate actors. The source Near is unchanged; Medium preserves room receivers and small furnishings while reducing larger furniture and ornament. Two separately hinged entrance leaves reuse the existing outward-door controller at±80°,with exact open/closed footprint checks.

`InteriorActorBinding` selects this house's measured female library without globally replacing male actors. Records and pooled visuals retain library identity under one scheduler/global budget. Real mixed female/male Play-mode assignment,reuse/cap and LOD tests pass. Five real palette controls,35 LOD/palette combinations,clock/material checks,private .cflot roundtrip/undo/redo,16 portable geometry reimports and actual gallery/viewport captures pass.79 existing player-region files retain sizes/mtimes. Unity returned to clean Startup outside Play. No art or player saves belong in this public repository.

Private library revision: `Buildings/Era - Victorian/Painted Lady Townhouse/v013-Game-Ready`. The sealed composite prefab/mesh/material/map/activity-library payload verifies367 native files,11 authoring inputs and36 external dependencies; repeat staging reports zero changes and no bakes/rebuilds. Use that package instead of regenerating from a legacy whole-building FBX. Actor/furniture/facade/room source packages and earlier approved revisions remain preserved. Review/evidence: November28 main chat `outputs/Victorian-Game-Ready`. Dedicated Far/profiling remain optional future work.
