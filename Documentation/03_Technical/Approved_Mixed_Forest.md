# Zoom-based shadow coverage — November 28, 2026

The user approved a zoom-based replacement for the temporary all-off trial. MixedDistrictForest enables castTreeShadows and zoomBasedShadows. Targets: zoom0–2 full original shadow coverage; zoom3 half; zoom4–5 none. ShadowCoverage moves at2units/sec using unscaled time. Individual shadow opacity is unchanged: stable per-tree position ranks progressively enable/disable whole casters, making aggregate coverage change over the transition. A full-range change takes0.5seconds; half steps0.25seconds.

Tree records own renderer-index ranges and original modes. Only crossed membership thresholds write renderer shadow flags; instanced shadow passes use the same membership. Once settled, coverage does not cause repeated selection rebuilds. Appended trees use the same rank rule. Renderer disable/destroy restores original modes; enabling reapplies current zoom immediately. castTreeShadows=false remains a master override. Other SpatialForestRenderer users retain their prior behavior unless zoomBasedShadows is enabled.

Exact8,000-tree checks in both zoom directions:8000close,3901middle,0far; stable middle membership and zero settled policy rebuilds. Append/removal, lifecycle and placement/count preservation pass. Isolated native preview verifies full/partial/off at fixed framing. Game-view screenshots caught a startup overlay; excluded from clean visual/performance claims. A109ms Editor transition hitch occurred after coverage was settled with no selection rebuild, so do not promise hitch-free rendering. Standalone CPU/GPU profiling remains necessary. All79 save files unchanged.

No geometry, materials, textures, density, global shadow resolution/cascades or building changes in this policy update. Keep the installed5720-triangle Chestnut04 far LOD and128-matrix upload buffers. Native fall/winter/tropical backends remain outside this mixed-summer policy. Evidence: Documents/Codex/2026-11-28/su/outputs/Tree-Zoom-Shadow-Policy/Review.html.

# Temporary shadow-off trial and enabled Chestnut04 LOD — November 28, 2026

User explicitly approved the four-triangle distant Chestnut04 and requested temporarily disabling forest shadows. Canonical Chestnut04 now uses the5720-triangle final LOD (formerly11336); all1404 cards remain, and only the final leaf MeshFilter reference changed. Near/medium, bark, materials, LOD thresholds and bounds remain. The original shadow mapping is retained for the new mesh. Private component revision v002-Native-Enabled preserves v001 and the user approval receipt.

MixedDistrictForest sets SpatialForestRenderer.castTreeShadows=false before capture. The renderer applies this to both native LOD renderers and instanced color/shadow groups. Original shadow modes are retained; appended roots inherit the policy, and disable/destroy restore owned renderer modes. OnEnable reapplies the trial. Runtime flag changes update the cached state before the native-backend early return, avoiding repeated full hierarchy work at close zooms. Other users of SpatialForestRenderer default to shadows enabled. Native fall/winter/tropical backends and global pipeline shadows are outside this trial.

Restore by setting that initializer true and re-entering the district, or toggle the active SpatialForestRenderer.castTreeShadows property. No global shadow resolution, cascade, light, material or building changes. This explicit user request supersedes earlier instructions to leave the mixed-forest candidate disabled and always retain its shadow casting.

Actual8000-tree/four-camera-route checks confirm zero native and instanced tree shadow casters. Median/p95 Editor frame intervals: wide idle9.35/10.75ms, wide pan/orbit7.41/22.63, close pan4.34/4.70, zoom travel4.46/8.29. Counts, lifecycle, append/removal and7 near-toggle/cache checks pass; no native errors or player-save changes. Editor-only; no standalone FPS guarantee. Review and evidence: Documents/Codex/2026-11-28/su/outputs/Tree-Shadow-Off-and-LOD/Review.html.

# Player tree review — November 21, 2026

User's exported inventory decisions remove56 entries and retain49 (29 Keep plus20
Undecided). Inventory IDs T01–T105 remain stable in the review artifact; source-only
runtime policy is in LotAssetCatalog.IsRetiredTree and MixedForestLibrary.

Summer mixed forest retains four chestnuts (01/02/04/05) and two larches. Chestnut03
(slot2) and Locust(slot5) have zero weight and retained-prefab aliases. Other weights
are normalized from the accepted proportions: four chestnuts each15.3846%, tall
larch28.8462%, medium larch9.6154%. ResolveVariant remaps removed planted choices;
Mixed/Chestnut/Larch planting cannot select rejected shapes. Rendering, shadows,
positions and coverage planning retain their previous behavior.

ReviewedNativeTrees filters native indices0–2 and11–15: juvenile poplars, maple bushes,
small willows and the retired evergreen pilot. It runs on cached/generated district
load and seasonal presentation. Mature poplars3–10 remain. All optional experimental
broadleaf species are retired, and their toggle panel is hidden. Native mountain
Fraser/Cilician slots use the kept reduced seasonal prefabs; undecided original
Balsam remains. Prototype indices and library references stay valid.

The catalogue's rejected IDs are unavailable to planting/lot editors and do not render
inside lots. Regenerating the catalogue respects the same retirement policy. Dormant
source prefabs and shared art dependencies stay private; deleting them would break
kept variants and authoring tools. This is gameplay curation, not a filesystem purge.

Actual district verification covers the reviewed six-tree canopy, removed native
plants, valid seasonal prototypes, summer/fall/winter/summer transitions and zoom
changes. No player region data needs migration. Earlier palette proportions below
are historical and superseded by this explicit player selection.

# Matrix-buffer allocation and distant-leaf pilot — November 28, 2026

SpatialForestRenderer now starts each CPU upload chunk at128 matrices, growing to256
then511 as needed. Keep511 as the submission boundary; pass the actual instance
count, not array capacity. Culling groups, bounds, LODs, matrices and shadow settings
are unchanged. The8,000-tree scene uses16.375MiB of matrix element storage instead
of63.875MiB (47.5MiB saved, about74%). This excludes array headers and is not GPU or
whole-process memory accounting. Eighteen original plus three128-boundary checks
verify ordered matrices through2,048 instances. The21 final checks pass.

An aggressive16-matrix start saved more storage but showed higher wide-idle tails
in a same-scene control, so it was not selected. The conservative128→511→128 trial
had wide-idle median/p95=20.33/21.13,20.42/21.28,20.32/21.01ms; wide-pan p95=
24.50/23.86/23.19ms. All use the same live scene and focus state; full controls confirm
511-sized arrays throughout. Final actual128-code validation retains exact static
geometry/submission counts,8,000 trees and zero buildings. Editor timings are not a
standalone30fps guarantee; focus and background caps materially affect these tests.

Chestnut04 far-card pilot: all1,404 cards retained,8→4 triangles per card; full final
LOD11,336→5,720tri. Near/medium, bark, materials, thresholds, bounds and original
shadow meshes pass45 native checks. The two-triangle variant lost6–9% coverage and
was rejected. The four-triangle pilot reduced mixed-scene triangle work~8%, but did
not establish a frame-time benefit, so the production tree prefab/library stay
unchanged. Prepared private component cf-tree-approved-chestnut04-far-001 is a
candidate, not a default replacement; its Blender materials are geometry placeholders.

Disabling instanced forest shadows diagnostically reduced typical wide-idle frame
interval~23→11.7ms and pan~14.5→8.1ms, but tails were not uniformly better. Normal
shadows were restored. Preserve approved4096/four-cascade policy and existing tree
shapes; investigate shadow-specific geometry/representations and standalone GPU
profiling before claiming30fps solved. The earlier per-entry texture-retention
signal is not fixed by smaller managed upload arrays.

Evidence: Documents/Codex/2026-11-28/su/outputs/Tree-LOD-Pilot/Review.html.
Private QA lives under PreparedBuildings/PerformanceStressQA/Editor. No buildings,
source textures, shared materials or density settings changed. All79 tracked region
files retain identical bytes/mtimes; no commit/push.

# Larch foliage tint — November 3, 2026

User requested a slight lift to evergreen brightness. Both private prepared larch
branch foliage LOD materials now use RGB(.32,.36,.30), previously(.27,.30,.25).
Source textures, bark, broadleaf palette and global lighting retain their settings.
Runtime library/source larch prefabs share these saved materials.

# Per-district tree coverage — November 3, 2026

New wizard/default-menu recipes now opt into `treeCoverageVersion=1`, with a 50%
default and optional `districtTreeCoverage` array indexed by original district ID.
Each entry is 25, 50 or 75. In Create Region / Terrain, Set All Districts changes the
whole grid; clicking an individual cell cycles its percentage. North is at the top.
The old global Vegetation control is replaced by this explicit coverage selection.
Empty/missing arrays use the default percentage. Missing/zero coverage versions keep
existing ecology/planting. Existing saved regions are not migrated or rewritten.

`DistrictTreeCoverage` adapts the approved 70% forest fixture's broad/fine noise
ranking (.82/.18) and approximately 9.48m jittered spacing. Each original district
ranks eligible planting cells and selects the requested fraction, giving contiguous
woodland patches and meadow clearings rather than uniformly thinning trees. This is
plantable-ground occupancy, not a measured canopy-area percentage. Water (9m buffer),
steep slopes (>25 degrees), below-sea ground and camp clearings are excluded before
ranking. Species, private art, lighting and rendering are retained. Native seasonal
positions use this same plan; the mixed summer presentation no longer applies its
legacy 10m thinning or ecology rejection to coverage-version-one trees.

Combined districts concatenate their original member-cell plans and retain individual
coverage percentages; L-shaped padding remains empty. Recipe copies and normal region
saves persist all entries. Cached planting remains authoritative. The overview and
ground ecology use the same seeded noise with sampled per-cell percentile thresholds;
these are approximate previews while detailed planting uses exact eligible-cell ranks.
The temperate summer palette remains five chestnuts, locust and two larches. Tropical
presentation keeps its existing palm/native family, and native Fall/Winter remains.

`DistrictTreeCoverageChecks.Planner()` covers exact ranks/exclusions, repeatability,
nested footprints, independent cells, recipe round trip, invalid choices and legacy
opt-out. `BeginLive()` explicitly creates a disposable region and verifies all three
coverages, mixed/native populations, grounding, an L-shaped union, cached reopening,
private disk round trip and season stability. All files are ignored Library content.

The earlier integration notes below describe coverage-version-zero planting, which
remains authoritative for pre-existing regions.

# Approved mixed woodland — November 3, 2026

New temperate regions created through the wizard or default main-menu creation use
`forestAppearanceVersion=1`. Missing/zero retains the previous forest on existing
saves. Geography remains version12. The recipe flag survives the normal region
save/cache format; no player maps are migrated or rewritten.

## Appearance and placement

The private version-one library contains five approved chestnut shapes, one locust,
and tall/medium larches. The seeded mix is56% chestnut,16% locust,28% larch. Prefabs
retain the accepted darker foliage, fuller distant crowns, original leaf shading,
axis conversions and model scale. Distant shadows use the cheaper approved meshes.

`MixedDistrictForest` selects canonical mature woodland positions deterministically,
keeping one candidate per10m world cell. It uses the region's existing ecology,
not the fixed70% stress layout. Water, road, steep-slope, camp-clearing and active
combined-district exclusions remain authoritative. Canonical native positions,
prototype IDs and rotations remain stored for painting, saves and seasonal display.
The displayed mixed trees are reseated on the current district terrain.

The mixed family is the summer presentation. Existing native fall/winter trees
remain authoritative. Tropical palms and existing mountain fir slots are unchanged.
The Trees toggle hides both terrain and mixed trees; understory remains independent.
Regional relief and distant silhouettes are unchanged. Older regions keep their
previous approved authored/native forest family.

## Rendering

`SpatialForestRenderer` groups matching meshes/materials in128m spatial cells,
with at most511 matrices per draw. It selects each tree's existing LOD and leaves
per-camera bounds culling to Unity, including shadow/reflection submissions.
It reuses selections while a top-down camera pans; perspective distance changes
still rebuild them. Distant views use instancing; close views retain individual
LODGroups. The accepted cutoff is view-size200. Disabling the renderer restores
its source renderers and LODGroups. Captured forests are static; moved/edited trees
require rebuilding their capture.

Cheap distant shadow meshes are submitted separately from the unchanged visible
crowns. This reduced long-frame spikes in the8,165-tree fixture without thinning
the main foliage. Reflections retain all-camera submissions, but water-reflection
visual QA was not part of that waterless stress fixture.

`PerspectiveMeadowBatches` batches existing selected grass matrices across nearby
runtime tiles. Despite its historical name, it supports both camera projections.
It changes submissions, not density or placement, and retains navigation throttling.
Showcase renderers that do not opt into `combineCompatibleBatches` remain unchanged.

## Private asset setup

The repository is public and source-only. Purchased models, textures, prefabs,
material variants and the library asset are ignored local content.

1. Restore the privately preserved approved art under
   `Assets/CityForge/Art/Trees/ForestTrees1Trial/` (fuller library, original optimized
   shadow library, accepted480-tree source prefab, and larch assets).
2. Run **CityForge / Forest / Build approved mixed forest library**.
3. The builder writes compact canonical prefabs and the asset at
   `Assets/CityForge/Resources/Trees/ApprovedMixedForest/V1/Library.asset`.

A private `.unitypackage` exported from that library with dependencies is another
way to restore the runtime art. Do not add that package or its art to public Git.
The creation flow checks for the library before generating a new temperate region;
missing art gives an explicit error rather than silently replacing the approved trees.
Future appearance revisions should use a new versioned library and recipe flag.

## Verification

`MixedForestIntegrationChecks.Begin()` explicitly creates a disposable small region
through the normal main-menu loading flow. It checks all eight library entries,
new/missing/unsupported recipe versions, grounded and footprint-contained placement,
road/water/camp clearance, visibility and seasons, unchanged canonical planar ecology,
neighboring/cached districts, disk round trip, legacy behavior and an L-shaped union.
Reports and snapshots are written only under ignored `Library/`; player saves are
not modified. Unity may re-seat native tree Y coordinates against quantized terrain
on cache reopening, so ecology comparisons preserve planar positions, species,
rotations and scales while separately verifying displayed tree grounding.

November3 acceptance run passed. Overview creation8.82s; first512m district5.01s
with2,260 mixed trees; deterministic placement signature788453d361dc1471.
These are local editor observations, not performance guarantees for every recipe.

The larger private fixture remains separate:8,165 trees occupying70% of sampled
woodland planting cells in a1024m district. Spatial instancing improved distant
median submission performance but did not help close views. Cheap distant shadows
reduced repeated L5 panning p95 from92.95ms to42.63ms while median remained~39ms.
Preserve the accepted appearance during subsequent profiling; do not compare
absolute frame times across editor sessions, resolutions or different camera paths.
