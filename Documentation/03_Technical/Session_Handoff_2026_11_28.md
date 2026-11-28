# Combined session handoff — November 28, 2026

## Scope and repository

User approved the complete pending source snapshot from the main architecture chat and both parallel chats, including roads, bridges, water, terrain, vehicles and related gameplay. Branch: `feature/session-checkpoint-2026-11-28`, based on the shared workspace and reconciled with `origin/main` at `dc22b1e`. Main's newer architectural weathering editor, shader sources and transport checks are retained. Temporary background-execution and platform-quality preview defaults were restored; approved rendering configuration remains.

The GitHub repository is source-only. Native meshes, textures, materials, generated catalogs, private integration harnesses, saves and builds remain local and ignored. A checkout alone cannot reproduce the installed art. Do not force-add private art. Preserve stable library IDs, native folder identities and Unity GUIDs; reuse sealed packages instead of rebaking unchanged assets.

## Approved installed architecture

Private library root: `/Users/joelinstrum/Documents/CityForgeAssets/Buildings/Era - Art Deco/`. Native building folders are under `Assets/CityForge/Resources/Lots/RebuiltBuildings/` in `/Users/joelinstrum/dev/CityForge - V4`.

| Building / stable ID | Current library version | Footprint | Near / Medium triangles | Continuation notes |
| --- | --- | --- | --- | --- |
| Lived-in Bay / `cf-building-artdeco-livedin-bay-001` | Art Deco Lived-in Bay Townhouse/v004-Compact-2x4 | 2×4 / 8×16m | 62,414 / 29,426 including gardens | Foundation/entrance halved to .91m; six risers, 1.790m stair projection; six recessed windows per side; south-facing new placements. |
| F13 / `cf-building-artdeco-lightblue-013` | F13 Light Blue Townhouse/v004-Unity-Integrated | 2×5 / 8×20m | 32,080 / 16,147 architecture | Built from scratch using sampled source blue-gray brick; nine windows per side, aged granular roof, embedded flowering garden. No runtime door controller added. |
| F03 / `cf-building-artdeco-three-column-green-003` | F03 Three-Column Green Tile Townhouse/v007-Solid-Wall-LOD-Fix | 2×5 | 211,893 / 97,446 | Full structural facade protected; repaired collapsed-wall reduction; embedded garden and outward door. |
| F04 / `cf-building-artdeco-egyptian-004` | F04 The Egyptian Townhouse/v006-Hedge-Normals-Fix | 2×5 | 210,937 / 104,037 | Buff/ivory/blue/bronze facade, continuous original foundation, embedded garden; mirrored hedge normals repaired. |
| F06 / `cf-building-artdeco-chicago-bay-006` | F06 Chicago Gothic Deco Bay Townhouse/v025-Restored-Full-Facade | 2×4 | 148,448 / 99,959 | Approved full facade restored after user rejected aggressive reduction; yellow-cream limestone intentional. Simple gray cinder foundation is 148 triangles; gray stairs. Embedded garden. |

Native folders respectively: `ArtDecoLivedInBayTownhouse`, `F13LightBlueTownhouse`, `F03ThreeColumnTownhouse`, `F04EgyptianTownhouse`, `F06ChicagoDecoTownhouse`.

F02 is installed but rejected by the user as too dark, droopy and inconsistent. Remake is pending; do not use it as the visual standard. F15 remains installed. Sixteen older residential Art Deco assets and their using lots were physically retired; do not restore their installers or registrations. Earlier handoff entries about those buildings are historical.

## Placement, gardens and reusable construction

New F03/F04/Bay placements default south through source frontage metadata. Existing saved rotations are preserved. Body-front anchors are separate from stair projection; do not add invisible empty model length to account for stairs. Bay's new catalog reservation is 2×4; older authored 2×5 lots retain their saved lot dimensions. Door transforms and original facade proportions must remain intact.

Shared garden component `cf-component-urban-front-gardens-001/v004` automatically fits Bay, F02 and F15 through `UrbanFrontGardens`. Bay fit is compact 8×16m; other fits remain 8×20m. Do not attach duplicate gardens to F03/F04/F06/F13, which already contain them. Standalone `flowering-boxwood-hedge` uses `cf-component-flowering-boxwood-hedge-001/v002`: fuller closed foliage with white flowers above the crown. Preserve closed end caps, correct normals and tier materials. Plain boxwood props remain separate.

Construction defaults include weathered roofs with granular surface detail, simple side/rear shells, and most architectural quality concentrated on the front. Use continuous assemblies and protect structural walls/openings during LOD preparation. Never weld unrelated intersecting source objects before reduction. Private architecture skills were updated; an external skill snapshot accompanies the delivered handoff.

## Complete source snapshot

The checkpoint also includes prepared building/prop/vehicle catalog support, office/gas/street amenity preparation, tree/prop browsing, clock/night lighting, lot-editor footprint/orbit interaction, motor fleet/drivers/following/rolling corners, street walker pairs, buildable-lowland generation, district flattening and terrain feedback, river/road/path changes and bridge integration. Consult the feature-specific files in `Documentation/03_Technical/` and the chronological `HANDOFF.md` for implementation details. Main's previously merged road-shape/bridge QA and architectural weathering controls were preserved during reconciliation.

## Validation and limits

Fresh combined-source validation: Unity 6000.1.12f1 compilation passed with zero errors and zero warnings. Changed JSON configuration parsed successfully. Source boundary audit found no binary artwork or saved-lot payloads. Rendered surface-weathering checks also passed, including shader compilation, independent controls, junction seams, zero-intensity equality and JSON/rebuild consistency. The stale lighting-test noon assertion was updated to include the approved NoonSunScale. Git whitespace/conflict checks passed.

Prior per-chat asset checks remain the visual/integration evidence: Bay actual Lot Editor/gallery/day/night/both sides, both routed tiers, door movement, private lot roundtrip, four frontage rotations and recessed window/wall checks; F13 native texture bindings and installed-payload consistency; F03 488 affected-building assertions and 3,072 structural wall rays per tier with zero mismatches; F04 362 initial assertions, 3,072 wall rays per tier and repaired hedge normals; F06 approved full-facade restoration, gallery/day/night/door/footprint/LOD review. These were performed during asset preparation, not all replayed during Git packaging. No player city was rewritten by the architectural checks.

Current runtime routes Near/Medium. F03/F04/F06 remain far above city-scale budgets, with district performance unprofiled. Their Far meshes are offline prototypes or pending, not optimized runtime tiers. Do not reapply the rejected F06 aggressive reduction. Neighbor-aware hidden sidewall removal is a future proposal, not implemented; user will lead further optimization choices.

## Evidence and next work

Main-chat Bay evidence: `/Users/joelinstrum/Documents/Codex/2026-11-27/main/outputs/Bay-Revision/`. F13 evidence: sibling `F13-In-Game/`. Delivered parallel handoffs: `Parallel-F03-F04-Handoff.md` and `Parallel-F06-Handoff.md`; these contain exact source/tool/evidence paths. Skill backup: `Architecture-Skills-Snapshot.zip`.

Next architectural work is the F02 remake or the user's next chosen facade. Profile a populated district before setting performance expectations. Preserve approved installed packages, original material hues, current garden fits and stable IDs.
