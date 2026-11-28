# R2 Art Deco townhome LOD reduction

All twelve medium-wealth Art Deco townhomes now target30% fewer triangles than their original models. Original total264,356; new distant total185,992 (29.64% reduction). The previous distant set totaled233,238; the new set cuts another20.26% from the previously rendered distant geometry. This is a geometry budget measurement, not an FPS benchmark.

The original Model.fbx files, source color/normal artwork,2048px BC7 materials, lighting masks, catalog IDs, physical bounds, fixture anchors and player saves are preserved. A bounded short-edge collapse pass works from original geometry, pins all UV-seam/boundary vertices and exact footprint/roof extrema, conservatively pins every face whose UV bounds intersect a lit window/fixture mask, and rejects nonmanifold and inverted/large-normal-change collapses. Each reduced mesh retains original transforms and matching bounds.

Existing DistrictBuildingDetail behavior already selects Distant.fbx at Zoom3–5 and during camera movement at every zoom while ReduceAuthoredDetailDuringNavigation is enabled. CameraMotionQuality restores normal tier selection after its existing0.2-second settle interval. No runtime source, global shadow/render-scale policy or update scan was changed. Full detail remains at stationary Zoom0–2.

Native QA checks each model's target, matching size/ground pivot, actual enabled triangle totals, Zoom0/2/3/5/2 switches, motion and settling at Zoom0/1/2/3/5, daytime/evening/night emission on both tiers and night-pan lighting. Four distant day corners, one near daytime comparison and near/far night-front images are captured for each model. Installed while the primary editor was outside Play. Private ImportInfo count metadata updated; FBX importer GUIDs preserved. Exact per-model counts are in Counts.csv.

Native verification:373 checks passed. Model07 retains26.16% reduction to protect its dense façade/UV structure; model09 achieves29.69%; others are30% within rounding. Four-corner and night near/far previews visually reviewed. Exact coincident vertices on07 were merged at1e-6m tolerance, retaining UV seams. No FPS claim.
