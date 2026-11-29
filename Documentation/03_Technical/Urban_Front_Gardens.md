# Urban front gardens

The three current residential Art Deco models acquire fitted reusable garden geometry through `UrbanFrontGardens.Attach`: Lived-in Bay, F02 Blue Gray and F15 Vertical. The exact stable IDs are in that source file. `LotRuntimeLoader.InstantiateObject` adds Near after the existing model fit/material handling; `DistrictBuildingDetail.Attach` adds Medium before collecting distant renderers. The garden is parented to the authored model, uses matching native metre axes/origin and is deduplicated by its named child. This also covers Lot Editor and gallery previews through the existing loader. Existing architectural prefabs, body-front anchors, full reservations and saved city records stay unchanged.

Private payload: `Assets/CityForge/Resources/Lots/UrbanFrontGardens/`. Shared source kit: `SharedArchitecture/Gardens/cf-component-urban-front-gardens-001/v001` in the private CityForgeAssets library. Reuse the ironwork, warm-gray curbs, existing boxwood foliage and cream-white flowering shrubs. Source component IDs, material maps, packed editable master and each fit recipe are recorded there. Match new fits to actual facade/stair bounds; do not widen lots or close a stair approach to copy a large garden onto a shallow frontage. F15 intentionally uses two corner pockets.

Near/Medium added triangles: Bay7157/3921, F025130/2604, F153070/1634. All garden bounds fit the existing 8x20m reservations. Native checks covered all three IDs, room clock compatibility, UV/material resolution and LOD0/2/3/5 switches in both directions. Actual Lot Editor noon/night captures were reviewed. Far garden geometry is stored separately, but no third building runtime LOD route was added. No full-district performance result is claimed.

There is no standalone garden catalog card or click-to-open garden gate controller in this revision. The reusable component is automatically built into the three supported homes. Future approved residential Art Deco models need a measured fit/profile and an additive ID mapping, rather than a guessed generic frontage. Keep the old Art Deco residential retirement policy intact.

## Fuller flowering boxwood — November 28, 2026

User requested less compressed boxwood and white flowers emerging through the crown. Shared garden kit v002 restores .78m foliage height (.60m compact F15); flower bases raised into foliage. Existing horizontal beds/fences and stair corridors retained on Bay/F02/F15. Added reusable `flowering-boxwood-hedge` under Landscaping/Hedges and PropCatalog gardens; existing plain boxwood entries retained. Near2123 / Medium1067 triangles, separate offlineFar371. PropLOD alternate has per-material importer remaps. FloweringBoxwoodPreparation participates in catalog setup; DistrictBuildingDetail retains this prop's tier-specific materials and switches at Zoom3. Native import/UV/ground/lot-roundtrip/both-direction LOD checks and isolated previews pass. Updated actual gallery UI and populated-district performance were not captured. No player save changes.

F13 prepared building v002 uses matching fuller boxwood and raised flowers; it remains outside the game catalog. Package/source and proof: `2026-11-27/main/outputs/Flowering-Boxwood-Hedge` and `outputs/F13-Fuller-Gardens`. Shared immutable library revisions: Gardens/cf-component-urban-front-gardens-001/v002 and Planting/cf-component-flowering-boxwood-hedge-001/v001.

Closed-end correction, November28: user caught an open cut face in the reused half-hedge. Garden v003 / flowering hedge v002 close the cut end with matched-scale leaf UVs; collapsed non-manifold Far strips use individual closed hulls. All27 receiving hedge meshes checked manifold with positive volume. Native near2144 / medium1088tri, offlineFar376. Existing IDs/GUIDs retained, all three fitted gardens refreshed, native both-end proofs and LOD/persistence tests pass. F13 prepared v003 has matching fix, remains uninstalled. Evidence: 2026-11-27/main/outputs/Hedge-Closure.

November28 compact Bay revision: shared kitv004 fits the new8×16m Bay, with shallower beds/returns behind its1.79m stair line; front garden minY stays behind the physical stair front. Bay Near5184 /Medium2744 /offlineFar1326tri. F02/F15/standalone hedge runtime files byte-identical to v003; same caps/materials/flower heights. Body+garden runtime totals62414/29426. Other garden profiles remain8×20m. Actual Bay viewport and native bounds/LOD/UV/clock checked.

## Supplied low-poly planting replacement — November 28, 2026

Shared garden kit `v005-Optimized-Planting` replaces outdoor planting on Bay/F02/F15. F03/F04/F06/F13 receive matching separate planting assemblies in their existing native prefabs. The new private dependency is `cf-component-optimized-garden-planting-001/v001`, installed at `Resources/Lots/OptimizedGardenPlanting`. It uses the supplied Hedge Pack and a cream-petal derivative of the supplied single-daisy model. Leaf textures and opacity remain source based; Near/Medium use opaque alpha clipping with depth writes, two-sided leaves and shared 1024px maps. At most two planting material groups are added per building tier.

| Outdoor planting only | Previous Near / Medium triangles | Replacement Near / Medium triangles |
| --- | ---: | ---: |
| Bay | 3,072 / 1,664 | 2,130 / 752 |
| F02 | 3,616 / 1,856 | 1,539 / 532 |
| F15 | 1,600 / 896 | 1,182 / 440 |
| F03 | 1,605 / 1,605 | 1,404 / 768 |
| F04 | 1,284 / 1,284 | 936 / 512 |
| F06 | 3,614 / 452 | 1,182 / 440 |
| F13 | 1,488 / 841 | 1,182 / 440 |

One of each profile totals 16,279→9,555 Near and 8,598→3,884 Medium planting triangles (41.3% / 54.8% reductions). These are geometry measurements, not an FPS or overdraw benchmark. Architectural geometry, foundations, soil, fences, curbs, interior/window plants, doors, lighting, stable IDs and prefab GUIDs remain protected. F03 retains its newer 8×18m placement footprint. The standalone flowering-boxwood prop is unchanged.

Original native building FBXs remain architecture inputs. Updated prefabs remove only their original garden mesh references; F13's mixed garden/window meshes retain exact upper faces in filtered mesh assets. New portable authoring exports and masters contain the revised planting. Do not rerun older whole-building converters over these reviewed prefabs. Use each new package's `stage_garden_package.py` and `GardenRevisionSeal.json`, which verify the shared dependency and preserve GUIDs.

Shared garden raw FBXs are now named `Bay-Near-Source.fbx` and similarly for Bay/F02/F15 Near/Medium/Far, with unchanged mesh bytes and GUIDs. Their former names collided with prefab Resources paths: `Resources.Load` could return a raw FBX instead of the intended prefab. The sealed staging helper removes only byte-matching obsolete source paths. Keep the prefab names and runtime load paths unchanged.

Runtime still routes Near/Medium. New planting Far assemblies remain offline in the private library; they do not create a third runtime building tier. Evidence and current package paths: `/Users/joelinstrum/Documents/Codex/2026-11-28/p/outputs/Garden-Optimization/`.
