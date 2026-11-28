# Art Deco vehicle fleet and seated drivers

The supplied fleet is now integrated in the primary CityForge V4 project. Eleven supplied vehicle archives were prepared in the isolated Modal Windows project. The existing burgundy sedan also receives the new driver variants. All models are placeable Transport assets in the Art Deco (`modern`, 1921–1945) era.

| Vehicle | Private folder | Length (m) | Near / far triangles |
| --- | --- | --- | --- |
| 1920s Model T | DecoModelT | 3.4 | 9,108 / 6,472 |
| 1920s Green Stake Truck | DecoGreenTruck | 5.3 | 8,626 / 6,517 |
| 1930s Green and Cream Bus | DecoBus | 7.5 | 8,481 / 6,348 |
| 1930s Blue Mid-level Sedan | DecoBlueSedan | 4.8 | 8,972 / 6,740 |
| 1930s Delivery Truck | DecoDeliveryTruck | 5.1 | 8,810 / 6,382 |
| 1930s Black Luxury Sedan | DecoBlackLuxury | 5.2 | 8,854 / 6,663 |
| 1930s Ivory Luxury Sedan | DecoIvoryLuxury | 5.2 | 9,009 / 6,828 |
| 1930s Silver Sedan | DecoSilverSedan | 4.8 | 8,892 / 6,355 |
| 1930s Green Streamlined Sedan | DecoStreamlinedSedan | 4.7 | 9,326 / 6,881 |
| 1930s Taxi | DecoTaxi | 4.9 | 8,732 / 6,399 |
| 1930s Two-tone Coupe | DecoTwoTone | 4.7 | 9,313 / 6,925 |

The new fleet totals 98,123 near and 72,510 distant triangles, excluding occupants. Dimensions are uniform proportional estimates; source artwork and UVs remain intact. Every source face is retained. The two-tone coupe's missing headlight is reconstructed by mirroring its intact fixture (83 added source-derived faces). Its canonical ZIP remains unchanged. The blue sedan's source vent-pane mesh is separated as transparent glass, retaining its geometry while allowing a view of the driver.

## Vehicle presentation

`VehicleProfile.rigidWheels` opts prepared models into the existing `RigidVehiclePresentation` path. Four independent wheels roll from signed travel and individual radii; two front pivots steer from yaw/distance curvature. Idle wheels stop and placement teleports reset the baseline. Source spare tires stay on the body. Model.fbx serves Zoom0–2 and Distant.fbx Zoom3–5, with the same wheel pivots, footprint, materials and emission UVs. Reduction applies to the body, preserving wheel geometry. Authored partition limits and source-component measurements prevent fender/trim fragments from rotating with tires.

Headlight lenses use a linear RGB emission atlas on the existing URP Lit material. They turn on at evening/night and off by day on both mesh tiers. One pair of forward-facing, unshadowed spotlights provides nearby road illumination within35m of the view camera. Distant cars retain emissive lenses without active road beams. Optional `glassMaterialResource` supplies the shared transparent vent material only where authored. Existing horse teams and non-opted-in vehicles retain their previous behavior.

Initial primary-project driving speed is 2 m/s (7.2 km/h), with ±8% variation. Motor routes are normalized to a single direction per alignment, and motor vehicles skip carriage-avoidance/passing offsets. At the end of an open trip they restart forward after the existing gap. The installed prepared fleet replaces the older generic ambient motor-car choices; the older assets stay placeable and provide a fallback when the prepared fleet is unavailable.

Profiles reuse existing ambient traffic: cars share the motor-car pool at one per six eligible opportunities, stake/delivery trucks share a service pool at one per12, and the bus uses one per24. Eligibility is Art Deco, medium/high wealth R2/R3/C2/C3. These are presentation assets and ambient vehicles; transit passengers, freight jobs and crashes were not introduced. A parked Lot Editor placement remains stationary until an existing movement controller moves it.

## Driver variants

All eight supplied Art Deco characters have seated driving variants: four men and four women. Twelve model-specific fits per character produce96 runtime prefabs, including the burgundy sedan. Each fit has its own seat, steering-wheel contact and foot targets. Source bone names, hierarchy, skin weights, faces and textures are retained in eight reusable rigged authoring prefabs with a looping Driving pose. Seated-rest bone matrices and mesh vertices are normalized to metres; Unity's baked-skinned geometry is checked against the corresponding static fit.

Runtime vehicles use one baked static occupant, approximately1,900–2,000 triangles and one renderer, with no character Animator, skin deformation or per-frame IK. Hands hold the source steering wheel in a seated pose; the runtime front-wheel steering system does not add steering-wheel/hand animation. Character choice uses a deterministic hash of the saved object ID and asset ID; moving or reopening a saved lot preserves that choice. Ambient vehicles remain transient. Materials/textures are shared with the original character pack. The original walking models, prefabs, controllers and pedestrian activity rules are unchanged;72 original data files were hash-checked.

`VehicleDrivers` reads the existing Config/ArtDecoCharacters metadata. `driverPoseFolder` on each vehicle profile selects the appropriate fitted prefabs. Paths are Lots/ArtDecoDrivers/Poses/<vehicle>/<character>/Driver.prefab and Lots/ArtDecoDrivers/Rigs/<character>/DriverRig.prefab. CityForge > Import > Prepare Art Deco Vehicle Drivers republishes the private prefabs from authored FBXs and original materials. Walking-character preparation is separate and is not run by this helper.

## Validation and transfer

Targeted Unity checks pass all12 registrations, metric grounding, reduced meshes, actual zoom0/2/3/5/2 transitions, forward/reverse/idle/teleport motion, front steering, both-tier noon/evening/night lenses, one light pair, distance gating and preview light-mask preservation. All96 occupants fit within vehicle bounds and use the original shared materials; eight editable rigged poses match their static equivalents. An isolated native lot roundtrip preserves model IDs and driver selection seeds. A disposable Play-mode probe confirms the actual LateUpdate motion path across all12 vehicles and verifies no runtime occupant Animator/skinning. This is functional QA, not a dense-district GPU/FPS benchmark. No player saves or normal scenes are written.

See Verification.txt, Play-Verification.txt, Driver-Fit-Report.json, Dimensions.csv, near/far day/night fleet sheets, both-side wheel rotation sheets and per-model eight-driver fit sheets. Close-up driver sheets use a neutral inspection fill light to reveal cabin fit, not additional in-game lights. The maximum solved wrist target error is below1mm in the final authoring report. Original supplied mesh/texture irregularities outside this focused preparation remain source art.

Private assets and generated LocalCatalog remain outside the public source-only repository. Extract the private pack at the receiving Unity project root, retaining .meta files, and review/apply Source-Changes.patch against concurrent edits. The patch includes preceding uncommitted R2/C2/City Center/Burgundy work. Existing identical ArtDecoCharacters metadata should be retained with its current meta file. The pack carries required shared character materials/textures with their original GUIDs; preserve any newer canonical character edits on the receiving project. Let LotCatalogSetup regenerate LocalCatalog. Source changes alone do not transfer private art.

Final recipes are in this chat's work/artdeco-fleet: authored.json, prepare.py, bake.py/bake_all.py and pose_drivers.py. Pose authoring masters retain the original IK fit targets. The primary project and original ZIPs are read-only inputs. The original preparation remains in feature/art-deco-r2-townhomes. Primary integration remains local and uncommitted on feature/era-content-profiles, alongside the bridge prototype. No normal player saves or original ZIPs were changed.

## Primary integration verification

Native isolated Play checks cover all twelve registrations and both mesh tiers, all
96 fitted driver prefabs, stable driver IDs through native lot persistence, actual
rolling and front steering on a curved road, stopped wheels, consistent route direction,
night emission/headlight attachment, glass, opportunity-based spawning, legacy route
regressions and elevated bridge travel. The main catalog is regenerated after import.
Evidence and current verification: /Users/joelinstrum/Documents/Codex/2026-11-23/b/outputs/ArtDeco-Vehicles.
Source/configuration changes preserve the bridge prototype and 20% approach setting.
