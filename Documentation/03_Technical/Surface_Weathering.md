# Surface weathering — November 27, 2026

## Asphalt and concrete paving — November 28, 2026

Modern road materials now select separate `SurfaceWeathering/Asphalt` and
`SurfaceWeathering/Concrete` profiles before explicit library/session overrides.
Asphalt covers `weathered-charcoal-asphalt` and the legacy `blacktop` road;
concrete covers `weathered-concrete-pavement` and `concrete`. Road save IDs and
base texture/PBR maps are unchanged. Explicit session road profiles and existing
last-matching material/era overrides still take priority. Sidewalk binding remains
separate; masonry defaults keep their previous treatment.

Both modern profiles use neutral gray variation instead of the warm broad tint,
with sediment reduced from .60 to .045. Following the user’s leaf review, organic
debris is 1 with the same dry-leaf tint (1.7,1.5,1.1) as cobblestone; the narrower
modern gutter band keeps it along the curb.
Asphalt has stronger charcoal irregularities and darker repair patches. Concrete
has gentler gray mottling and narrow construction joints following the native
road ribbon. Joints stop at junction overlays, which lack ribbon coordinates.

`SurfaceWeatheringPaving.hlsl` draws one original 70cm round copper cover design,
sparse branching cracks, and variably sized/rotated repair patches directly into
the existing surface pass. Cover candidates use stable 12m world cells with a
.55 probability before road exclusions; repair/crack candidates use a separate
9m field. This is deliberately sparse, not a fixed interval along every road.
Covers use the native signed road footprint to reject whole candidates near
curbs. All fine details fade with pixel footprint. Broad gray fields are also
distance filtered. No additional texture artwork, objects, meshes, colliders,
draw passes or save schema are introduced. Covers have material response only;
they are not interactive objects or modeled relief.

Junctions carry their four paving-family identities alongside the existing
material weights. Gray wear follows modern coverage; detail stamps are suppressed
on mixed-family junction overlays to avoid cutting a cover across a material seam.
Homogeneous asphalt/concrete junctions retain the same world-space stamp layout
as their road ribbons. Mixed modern families use the shared neutral profile
settings and the locally dominant family for paving wear. Masonry-only junctions
retain the existing treatment.

Inspector controls on each modern profile: Paving Kind (0 legacy / 1 asphalt /
2 concrete), Paving Wear, Crack Strength, Repair Strength, Cover Strength and
Cover Density. Existing intensity and seed controls remain authoritative. Setting
intensity to zero bypasses all paving wear/details. Changing a profile propagates
through the existing revision mechanism.

Validation: targeted native checks passed, including visible independent wear,
covers/cracks/repairs; profile routing/overrides; repeated-frame equality; seed
redistribution; distance fade; whole-cover curb exclusion; native homogeneous and
mixed junction rendering; legacy junction bypass; and both shader compilations.
The existing surface-weathering regression suite also passes, including exact
master-zero pixels, curve/X/T boundaries, JSON/rebuild/camera stability, live
Inspector controls and SRP batcher compatibility code 0 for both shaders. Matched
native curved-road isometric/detail/driving previews were reviewed. These are
isolated native Unity checks, not a full saved-city acceptance or GPU benchmark.
The extra procedural work and candidate footprint lookups have not been profiled
in a populated district.

Evidence and reproducible private QA harness:
`/Users/joelinstrum/Documents/Codex/2026-11-28/includes-the-approved-restored-facade-retained/outputs/Road-Paving/`.
See `Road-Paving-Review.html`, `Checks.txt`, `Regression/checks.txt`,
`Installed-Files.json` and `Main-Install-Checks.txt`. Player saves, lighting,
private building artwork and unrelated pending source edits are preserved.

Surface weathering extends the existing LotPathBlend and StreetJunction surface passes. Road meshes, cross sections, UV0, base PBR textures, physical heights and draw counts are unchanged. Natural soft dirt sidewalks retain their previous treatment; paved/wood sidewalks have a separate profile. No decals or overlay meshes are created.

## Inspector controls

Select `Assets/CityForge/Resources/SurfaceWeathering/Road.asset` or `Sidewalk.asset` in Unity's Project panel. These shared ScriptableObjects expose master intensity, gutter width **in metres**, gutter darkness, grime strength/repeat in metres, sediment strength/tint/repeat, sparse organic debris strength/repeat, camber, moisture variation, contact shading and sidewalk edge weathering. Edit while playing; changes propagate on the next LateUpdate without rebuilding roads or restarting Play.

Updated reference-tuned defaults: road master 0.90 / grime 0.06; sidewalk master 0.70 / grime 0.07714286, both giving effective broad grime 0.054. Road gutter width 0.70m, darkness 0.25, sediment 0.60; sidewalk width 0.45m, darkness 0.25, sediment 0.28. Debris strength road 1.0 / sidewalk 0.85 with 9.5m source repeat, tint (1.7,1.5,1.1), offset scatter 0.70. Edge breakup 0.95 with 12m patch repeat. Contact 0.26, sidewalk edge shading 0.25, moisture 0.08; camber remains OFF. All strengths are additionally multiplied by master intensity. Optional camber is a world-normal perturbation; it never raises or moves vertices and preserves the authored tangent normal map.

`Resources/SurfaceWeathering/Library.asset` stores persistent default profiles and material/era overrides. Edit this asset for assignments that must survive between sessions; changes propagate live through the same revision mechanism. The component overrides below apply after the shared library.

`SurfaceWeatheringSettings` is attached to the active PrototypeRegionView when roads are presented. Its Road Profile and Sidewalk Profile fields are independent. The Overrides list matches LotPathMaterial IDs and EraAppearance IDs; blank ID fields match all. Last matching entry wins. An override with a null profile disables weathering for that match. Create additional profiles through Assets → Create → CityForge → Surface Weathering Profile, and assign the shared texture references. Profile choices are presentation configuration, not new road/save metadata. Runtime-only changes to the settings component are session scoped; shared profile asset settings persist in the Editor.

Master zero disables the weathering keyword, texture samples and all weathering math. Existing road/junction shading remains. A sidewalk that originally used URP Lit switches back to its original shader at zero, then back to the weathering shader when re-enabled. Existing base texture mapping and normal/metallic/specular/occlusion/emission properties are retained.

## Coordinates and connections

Existing UV1 contains distance across the ribbon in metres (x), width (y), distance along (z), and signed open/closed length (w). Normalized cross-road coordinate is x/y; no new mesh attribute is written. Ordinary standalone ribbons use min(x,y-x). District roads and sidewalks reuse the native signed RoadRecess field built from StreetSurfaceMask.BoundaryEdges of the combined road footprint. Internal connected edges are absent, so gutter/contact accumulation follows exterior boundaries through curves, X/T junctions and rounded connections. Sidewalk shading uses absolute distance on the outside of the same field rather than shading its arbitrary clipped triangle edges.

The existing recess field is capped at 1024², has a 2m distance range and bilinear sampling. Gutter width is limited to 0.05–1.5m. The field remains the existing system: on very large or widely separated road footprints its texels may become wider than a narrow gutter. This is a pre-existing field resolution limit, not an exact analytic boundary representation. A tiled higher-resolution boundary field would be a separate future optimization; no road-generation rewrite is included here.

World XZ sampling shares texture phase across segments. Grime uses two samples (one rotated and at a broader scale) to break the obvious repeat. Sediment and RGBA debris use one sample each. Sparse supplied debris alpha controls coverage. Sediment and darkening accumulate in irregular gutter pockets; leaves use a slightly wider falloff for scattered strays. Native paved sidewalks also receive a subtle outer dirt/shading band at their physical 1m grass-facing edge, derived from the same road boundary rather than clipped mesh triangles. Moisture makes only a small change to the original smoothness. Road shading reuses the boundary distance already evaluated by the recess pass; sidewalks need one field lookup. Parameter-disabled effect groups skip their texture samples. No parallax or simulation was added; pre-existing material displacement remains as authored.

## Assets and batching

The three 1024² supplied PNGs are installed once in `Resources/SurfaceWeathering/Textures`. All PNG bytes are unchanged. Grime is linear; sediment/debris are sRGB; debris input alpha is retained; all use Repeat, mipmaps and trilinear filtering. PNGs remain Git-ignored/private. Source-controlled import metadata preserves their GUIDs and settings; the profiles refer to those GUIDs. A source-only checkout still needs the supplied PNGs copied into that folder. Missing color textures suppress the corresponding blend rather than painting placeholder colors.

Both modified shaders use a single invariant UnityPerMaterial buffer and have GPU instancing variants. Native ShaderUtil checks report SRP-batcher compatibility code 0 for both. Existing material property blocks (e.g. dirt-junction arrays) retain their previous batching constraints. Shared runtime materials remain shared; no per-road weathering material clones or property blocks are created.

`PathMaterialInput.hlsl` loads URP LitInput dependencies before extending its single material buffer at CBUFFER_END. It reuses the installed URP implementation without copying or editing package source. The macro is immediately restored. This is validated against the project's pinned Unity 6000.1.12f1 / URP 17 layout; recheck the buffer extension and compatibility checks when upgrading URP.

## Validation and limits

Native disposable preview-scene checks compare the saved original shader against intensity zero, validate each effect separately on the native curved PBR road mesh, exercise Inspector propagation/material-era overrides, restore/re-enable the original sidewalk shader, render the shared X-junction boundary and the actual junction shader, and verify X/T union seam suppression. Shader compilation is synchronous during checks to avoid capturing Unity's temporary async compilation placeholder. The user's main scene, Play state and saved regions are not changed.

Evidence is under this chat's `outputs/Surface-Weathering/Final-Checks`; supplied-file hashes and the isolated performance report are beside it. `SurfaceWeatheringChecks` runs only when `Library/SurfaceWeathering.request` contains an absolute output directory. Its frozen original shader snapshot is local at `Assets/CityForge/SurfaceWeatheringQA/OriginalLotPath.shader`, retained only for comparison. `SurfaceWeatheringPerformance` similarly accepts `Library/SurfaceWeatheringPerformance.request` and restores its temporary profiler settings.

Performance comparison uses one 1024×768 preview surface, 20 warmup frames and 80 measured Editor updates per condition. It is not a city-scale gameplay benchmark. The M1 Max/Metal Editor GPU recorder returns no GPU timing samples. The report therefore records GPU **unavailable** and reports CPU render-submission timings separately; they must not be interpreted as GPU cost. A supported player/GPU profiling session and visual review in a representative full city remain outstanding acceptance checks.

## Reference iteration — November 27 follow-up

Compared four passes against `Clean Weathered Isometric City Builder (1).png` using a disposable native 4m curved closed road and actual 1m bluestone sidewalk shoulders. Production signed-distance resolution (2 texels/m), camera, lighting, mesh and original base PBR maps were held fixed. Kept broad grime near the approved 5%, increased readability of dry leaf scatter, broke sediment into variable-width pockets, toned down yellow/orange experiments, and added faint soil to grass-facing sidewalk edges.

New Inspector controls: Edge Breakup, Edge Patch Scale, Debris Scatter and HDR Debris Tint. Breakup zero restores uniform accumulation width/coverage. Scatter zero disables the extra offset leaf sample. Outer sidewalk width comes from the native ResidentialSidewalkWidth constant; standalone paths do not receive a fictitious outer road boundary. Leaf tint changes blending only; supplied art bytes remain unchanged. No new meshes, passes, UVs, persistent road/save fields, camera changes or terrain/forest appearance edits.

With Remove Repetition disabled, enabled breakup adds one world-space grime-mask lookup and enabled scatter adds one extra debris lookup per surface pixel. With Remove Repetition enabled, procedural world-space pocket noise replaces that mask lookup and stochastic texture sampling changes the default weathering count from 6 to 10 samples. Master zero skips weathering. Existing SRP batcher/instancing layout remains shared by both surface shaders. GPU/city-scale performance remains unmeasured. Existing boundary-field cap remains unchanged.

Validation: native exact-pixel zero/original equality after render warmup; independent breakup/scatter deltas; all prior effect deltas; X/T seam suppression; actual junction shader compilation; Inspector/material/era overrides; original sidewalk shader restoration; both SRP batcher compatibility codes 0. Final isometric/detail/driving previews are isolated native fixtures, not screenshots of a player's loaded city. Main user scenes and saves were not edited. Evidence: 2026-11-26/ple/outputs/Street-Reference-Iteration. No commit made.

## Stable anti-repetition — November 27 follow-up

Remove Repetition now defaults ON in both profiles. Variation Scale defaults to 24m and Variation Seed to 137. World-position value noise selects and smoothly blends hashed texture offsets and quarter-turns for grime, sediment and debris. Correct explicit gradients avoid artificial mip seams; alpha-aware blending keeps leaves clean without warping their shape. Pocket breakup uses nonperiodic world noise in this mode. Original base PBR maps/UVs remain authoritative. Keep road/sidewalk seeds matched for coordinated layouts. Turning Remove Repetition off restores prior periodic weathering samples; master zero still bypasses weathering completely.

Dedicated GPU-rendered probe checks demonstrate loss of source-period correlation for leaf/sediment masks, pixel-identical repeated rendering with a fixed seed, and changed layouts with another seed. Native curved-road/X/T/zero/original/Inspector/SRP checks pass. Source and private art bytes installed in main match the validated QA project. Matched long-road previews and reports: 2026-11-26/ple/outputs/Street-Anti-Repetition. No user scenes or saves changed; no commit made.

## Independent micro/medium/macro and gutter fields — November 27

The existing implementation is now extended with optional Multi Scale Weathering (default ON), three physical feature-size/intensity/offset/rotation controls, material brightness/tint/roughness modulation and four independently varying gutter properties. Road defaults: micro0.17m/0.055, medium2.37m/0.12, macro18.7m/0.65. Sidewalk defaults: micro0.11m/0.045, medium1.93m/0.14, macro12.7m/0.65, with independent phases/seed offset. Defaults avoid harmonic frequencies. Macro brightness amplitude0.24, tint strength0.25 and roughness0.10 are further multiplied by master/level intensity. Base masonry maps, normals and UV alignment stay intact; brightness/tint/smoothness modulation does not blend misaligned masonry copies.

Gutter width/darkness/sediment/debris each use distinct smooth2D fields sampled at the physical edges, with respective scales3.10/2.13/1.73/3.77m. Existing Edge Breakup controls their variation amplitude. Width is physically clamped0.05–1.5m. No segment IDs, side flags or periodic waves are used. The current production road-boundary field and its1024² cap remain unchanged; wide-network boundary softness is still a practical limit.

Debug View provides None/Micro/Medium/Macro/GutterMask/SedimentAccumulation/CombinedWeathering. Debug views are unlit and preserve surface coverage. Raw layer views remain useful independently of their application intensity; Micro includes subpixel fade. Combined is resulting albedo. None is the installed gameplay default. Master zero still bypasses all weathering; disabling Multi Scale Weathering returns to the previous stochastic mode. Micro is smoothly suppressed before its features become subpixel. All new fields are world-fixed procedural calculations, adding no texture samples beyond the previous enabled-group10, no geometry/decals/draws or save schema.

Native120m straight, actual bluestone shoulders, curved/closed roads and X/T junctions checked. Individual intensity deltas and six debug modes pass. Rebuilt/road-JSON-restored/repeated-frame macro-debug pixels are identical; projected camera translation MAD0; distant Micro becomes exactly seed-independent after fade. Independent gutter probe over120m reports abs(left/right correlation)<0.324 and normalized adjacent deltas<0.041 at5.86cm spacing. All previous zero/original, material/era/live Inspector, shader and SRP code0 checks pass. Save/load validation is a road-definition JSON roundtrip with unchanged profile assets, not a mutation of a user save.

Standalone Metal GPU measurement is now available: Apple M1Max,1440×900 one full-screen PBR quad, MSAA1,2 rounds of60warmup+180sampling,120fps pacing and deduplicated four-frame timing history. GPU medians disabled0.6889ms, previous mode2.7607ms, new3.5957ms (366 positive unique timestamps each), observed delta0.8350ms. Rendered screenshots verify the real supported shader. These are full-GPU-frame microbenchmark readings, not shader-only or city-scale timings; CPU readings include frame pacing. No additional texture samples, meshes or passes; additional procedural ALU has a measurable cost. Benchmark-only shader variant filtering is confined to the disposable project and is not installed in the game.

Evidence, full report, debug atlas, long-road/curve captures and exact source:2026-11-26/ple/outputs/Street-Multiscale. Native profile edits propagate live through the existing revision mechanism. No player scenes/saves or terrain/forest settings modified; no commit.

Final distance-filter pass: micro, medium and macro fields blend to their averages when their physical features become subpixel. Each independent gutter field has the same footprint-based filtering and skips its noise calculation when fully unresolved. This adds no texture reads. Raw gutter diagnostic probes pass footprint0 to inspect true fields; a separate far-footprint check verifies every channel settles to exactly0.5 on both profiles. Normal near-view previews remain representative because those features are fully resolved there.

## Muted soil and shuffled bluestone faces — November 27

Road sediment tint is now(0.55,0.52,0.47) for darker desaturated brown; leaves retain their separate dry color. The underlying bluestone photo's recognizable2m slab group is optionally replaced by deterministic world-space face selection from that same image, preserving its stone grain while using a varied staggered joint grid. Width/height/joint and tone/tint controls are exposed on the profile. This intentionally changes the bluestone joint pattern; it is not a UV-preserving tone-only operation. No masonry images are blended over one another.

SurfaceWeatheringPavers.hlsl is included only in LotPathBlend. The branch is guarded by weathering master/keyword and Paver Face Variation. Runtime binding additionally requires material ID weathered-bluestone, while the RGB-only path rejects active normal/metallic/parallax/occlusion/emission maps. Other sidewalk styles and roads retain original base sampling. The approved image's face-region coordinates are specific to this artwork; if replacing the artwork, disable or recalibrate this sampler. Master zero restores original sampling/shader. The existing source PNG remains unchanged.

One explicit-gradient RGB lookup replaces the original base lookup. No new textures, geometry or passes. Face selection, crop/flips/tone and row layout use stable world/slab hashes. Subpixel layouts settle to averaged mips with tone and joint filtering, verified to be exactly seed-independent in the far probe. No fresh GPU timing is claimed for this sampler; earlier multi-scale figures predate it.

Native checks: original2m repeat MAD0 versus shuffled23.22; same-seed exact stability and changed-seed layout; other-style/PBR guards; master-zero shader/texture restoration; far average equality. Existing curved/X/T/zero/Inspector/JSON/rebuild/camera/debug/SRP regressions pass. Matching curved, detail and driving native previews:2026-11-26/ple/outputs/Street-Brown-Pavers. No user scenes/saves changed, no commit.

Copper cover follow-up (November 28): user requested warmer contrast against asphalt.
The shared cover face/rim now use worn copper albedo (.28,.125,.06)/(.38,.19,.095),
retaining .65 metallic and .22 smoothness response. Matched native asphalt/concrete
close-ups confirm changes are confined to the cover pixels. Evidence: current road
chat outputs/Road-Paving-Copper; its one-file receipt supersedes the initial shader
hash. No profile, road, leaf or placement changes accompany this color adjustment.

Worn-cover revision (November 28; supersedes the clean copper treatment above):
user rejected its uniform bright disk appearance. Current cover has muted gray-brown
copper, spatial tarnish/pitting with physical distance filtering, subtle oxidation,
a fine crosshatched cast face, dark lifting holes and a narrow dark seating joint.
Metallic response varies .30–.55; smoothness .09–.17. Broad bright rim is removed.
Native asphalt/concrete close-ups reviewed; all image changes are confined to cover
pixels. Source receipt and evidence: current road chat outputs/Road-Paving-Worn-Copper.


Balanced copper follow-up (November 28; current): user requested a midpoint after the worn cover became too subdued. Face/rim albedo is now (.20,.13,.085)/(.255,.18,.12), retaining all tarnish/pitting/crosshatch, narrow dark seating joint and spatial roughness/metallic variation. Native asphalt/concrete renders reviewed; changes confined to cover pixels; installed shader matches tested QA. Current road chat outputs/Road-Paving-Balanced-Copper contains the latest close-ups, checks and superseding one-file hash receipt. No player saves or commits changed.


## Approved modern road appearance — November 28, 2026

User explicitly approved the balanced worn copper cover: “Perfect. Lock it in.” This is the appearance baseline. Preserve the balanced copper face/rim (.20,.13,.085)/(.255,.18,.12), tarnish/pitting, crosshatch, dark lifting holes and narrow seating joint, together with neutral gray asphalt/concrete wear and cobblestone-style curbside leaves. Do not restore the earlier clean bright copper or the overly subdued cover. Installed shader and both paving profiles match their reviewed receipts. Approval and reference: current road chat outputs/Road-Paving-Balanced-Copper/APPROVED.json and Asphalt-After/Manhole-and-Leaves.png; concrete reference alongside. No commit or push performed; existing shared source work retained.


## Road Repave texture picker — November 28, 2026

Right-click → Repave now always opens a texture-only version of the existing
pedestrian-path surface browser, with real thumbnails, search, current selection,
Cancel and explicit Repave. It no longer silently repeats lastRepaveSurface or
uses road construction types as texture choices. Draft selection does not mutate
the road. Escape/close follows the existing transport-modal cleanup.

DistrictRoadRecord.materialId is an optional paving override. Missing/empty uses
the original road treatment, preserving older saves. surfaceId retains road type,
width, sidewalks, commercial frontage and boulevard median/traffic semantics.
The selected road's mesh is refreshed for correct texture metre scale and its
material changes in place; vertex positions, route flags, tree style and other
road renderers remain intact. Appearance-specific material cache keys and junction
layers keep same-type roads with different paving independent. Special dirt/wagon/
blacktop sampling/tint applies only to original paving. Extension/clipping and
partial-demolition copies retain the override. No terrain grading, full district
road rebuild or lot regeneration is used by Repave. Texture availability follows
the district era; retaining the current texture is a no-op.

62 native Play-mode checks pass: actual context-menu button with a remembered
choice, thumbnail search/selection, Cancel/Apply/current preselection, road/street/
avenue/boulevard widths and exact physical vertices, native JSON/validation and
legacy defaults, independent cached materials/junction textures, invalid choices,
legacy blacktop tint replacement, demolition preservation and ordinary path modal
controls. The modal was rendered and visually reviewed at 1600×900. This is
disposable native QA, not a mutation of a player city. Approved paving shader,
profiles, copper cover and leaves are unchanged.

Evidence: current road chat outputs/Road-Repave (Checks.txt, Repave-Modal.png,
Installed-Files.json, Main-Install-Checks.txt and private Validation sources).


## Repeat repaving — November 28, 2026

The road context menu now offers both Repave (the full picker) and
Repave (last texture), which applies immediately. Repeat is disabled until a
texture has been successfully applied, and when that material is unavailable
in the current district era. The footer names the remembered texture and shows
the R + click hint. Normal Repave continues to open the picker every time.

Holding R and left-clicking a road repeats the same texture when idle. Only
mouse-down commits; drag/release cannot spray-repave. The IMGUI adapter consumes
successful road clicks before normal road/lot selection. Native terrain picking
and UI raycasts determine the target. Reserved Ctrl/Cmd/Alt/Shift combinations,
UI hits, text fields, drawing, road-path editing, zoning, bridges, nature/paint,
path/tree/prop/actor/lot tools, modals, loading and saving block the shortcut.
The road-drawing R roundabout binding is unchanged.

The last successful material is region-view session state, separate from the
legacy construction-surface preference. It survives closing menus and changing
districts in that view; it is not added to player saves or persisted between
region-view instances. Cancelled/failed choices do not replace it. Applying an
already-matching valid texture still remembers it. Both repeat actions reuse
RepaveRoadTexture, preserving existing width/route/median/tree and save behavior.

95 native Play-mode checks pass: the complete existing picker/persistence/junction
regression plus actual context-button repeat, disabled/remembered/cancel/failure
semantics, native screen-to-terrain repeat command, plain/drag/release/modifier
filtering, UI/text/tool/loading/saving guards and roundabout reservation. The
keyboard-state/IMGUI wrapper is wired in OnGUI; hardware key presses were not
synthesized. Context layout was rendered and reviewed. Evidence and private QA:
current road chat outputs/Road-Repave-Repeat (Checks.txt, Repeat-Context-Menu.png,
Installed-Files.json, Main-Install-Checks.txt and Validation/). Only three runtime
sources changed; approved road artwork/shaders/profiles and player saves remain.


## Paving texture streaming and detail cost — November 28, 2026

Installed streamed paving imports and pixel-footprint detail culling, preserving approved close appearance and source maps. See [District asset readiness](District_Asset_Readiness.md) for the exact thresholds, import scope, native load checks, memory accounting and limitations. No global weathering intensity, copper-cover palette, physical tiling, authored road geometry or player-save schema changed.
