# District asset readiness and paving budget

November 28, 2026. User requested district assets to finish loading before gameplay and lower paving cost. The installed path is:

`EnterDistrictStages → staged presentation → completed sidewalks/grid → DistrictAssetReadiness.Prepare → Ready → input restored`.

The immediate `EnterDistrict` editor/authoring entry point still completes the presentation synchronously. It intentionally bypasses frame-dependent GPU waits. Normal player navigation uses the staged path behind RegionLoadingOverlay. Progress remains monotonic; an intermediate presentation completion is labeled as layout finalization, not Ready.

## Preparation scope

DistrictAssetReadiness scans the presented root's active scene branches, including disabled renderer LODs. It collects materials/textures, both room lighting maps and unique mesh/shader-variant/submesh combinations. Repeated buildings share preparation work. Particle/line/sprite materials contribute textures without a MeshFilter assumption. Inactive scene branches and the entire asset catalog are not eagerly instantiated or warmed.

Renderer scanning checks an approximately 8 ms CPU budget every 64 components and yields only after that budget is spent. Restart the timer after resuming, so rendering/wait time does not consume the next CPU slice. Do not restore unconditional per-64-renderer waits: dense repeated forests otherwise add hundreds of unnecessary frame waits even though unique mesh/material preparation is deduplicated. Report.scanYields exposes this pacing; array collection and one expensive component can still exceed the budget.

The final framed camera gets two updates to establish streaming requests. Temporary requests use Texture2D.loadingMipmapLevel, the engine's currently budget-adjusted loading target, with loaded/coarse fallback for untracked hidden assets. They do not convert desiredMip=-1 to full resolution. Existing external requests remain owned by their original systems; temporary requests clear in finally.

Texture blits and renderer draws are submitted in batches of 16 with GPU readbacks draining the batches. A final URP camera render and completion readback precede Ready. Texture/GPU failures have bounded waits and throw into the existing overlay failure/overview recovery path. Temporary targets/cameras are released. On platforms without async GPU readback, the report explicitly leaves GPU completion unconfirmed and uses frame yields; the verified M1 Max/Metal path confirms completion.

This prepares assets appropriate to district entry and its selected mips; streaming may refine textures when the camera approaches. It does not make every asset and every possible future shader state permanently full-resolution resident.

## Staged construction

Initial district roads and lot presentation use iterators that yield between records after an approximately 8 ms CPU budget. Lot grading and final ground batches retain their existing ordering. Initial sidewalks use the paced builder. The asset barrier also waits for queued sidewalk work. Existing interactive placement/repave/deletion paths retain their immediate or local-update behavior; save records, IDs, grading rules and physical geometry are unchanged. One individually expensive object can still exceed the budget; this is not a hard frame-time guarantee.

## Paving textures

All six quality presets enable mip streaming with the existing 512 MiB budget. Editor Play streaming is enabled. PavingTexturePolicy scopes imports to Resources/Lots/PathMaterials and Resources/SurfaceWeathering, excluding sprites. It enables streaming/mips, resamples NPOT sources at import, retains efficient existing BC1/BC3 formats, uses BC5 normals and BC7 height data, and preserves source files, GUIDs, color-space roles, anisotropy and authored maximum size. Non-power-of-two images previously fell back to uncompressed RGB/RGBA on the tested platform. New paving imports are queued for the same idempotent policy outside the import callback; unrelated textures are excluded. The menu is CityForge → Performance → Apply Paving Texture Budget.

55 textures: nominal full-mip format data decreases from 227.52 MiB to 102.08 MiB. This is calculated from imported dimensions, texture formats and mip counts with block rounding, excluding driver padding/format fallback; it is not a process/GPU peak-memory measurement. Editor texture-object memory measured by Profiler.GetRuntimeMemorySizeLong decreases from 228.24 MiB to 204.22 MiB and includes additional streaming data. A mip-2 tail for the whole set is nominally 6.38 MiB, illustrative rather than a measured city allocation.

Fine weathering/gutter sediment/debris/contact effects fade over .08–.32 metres per pixel and skip their work once invisible. Broad weathering stays. Paving stamps avoid hashes and boundary reads beyond their existing 1.3 m/pixel fade. Parallax height work fades over .015–.08 m/pixel. Physical pixel footprint supports both orthographic and perspective views; original PBR maps, UV scale, approved copper covers and close appearance remain. Debug views retain detail.

## Validation and limits

- 94 targeted checks: Near + disabled Medium, alternate maps, repeat-instance reuse, actual Metal GPU completion, source material preservation, temporary resources, external mip ownership and cancellation.
- Two disposable native Play entries: 12 F06 homes, three road styles, 1,074 renderers, 47 textures (11 streamed), 108 unique preparation draws in 10 GPU batches. 1,068 gameplay assertions: overlay/input lock through GPU completion, monotonic stages, ignored duplicate requests, return to overview/re-entry, no native load/render errors.
- Observed first entry 37.41 s including landscape construction, repeat 13.41 s restoring terrain/tree caches. Asset preparation 5.80/5.10 s. These Editor runs are not a controlled before/after speed or GPU frame-time benchmark. First landscape construction remains expensive.
- Four matched close shader comparisons are pixel-identical at identical import settings. Original-versus-budgeted import captures reviewed. Main paving/junction shaders compile without errors.
- 225 final checks: 55 streamable textures, idempotent import policy, original GUIDs, no CPU pixel copies, quality flags, shader compilation and returned Startup/outside Play. All 55 source image hashes match. Neither existing region-save file was modified during the task.

The old Editor became unresponsive with an approximately 28 GB physical footprint. User authorized restart; recovery files were preserved first. The original reported crash was not reproduced or attributed conclusively to paving. A populated player-city trace is still needed for that claim. No commit/push, city migration or saved-region rewrite.

Evidence: `/Users/joelinstrum/Documents/Codex/2026-11-28/su/outputs/District-Loading-Optimization/Review.html`. Validation harness and original-import references are private under PreparedBuildings/DistrictLoadingQA, outside Resources and excluded from public source control/player artwork delivery. The trial's upload-stage wording was subsequently simplified; functional loading gates are unchanged.

## Stress follow-up — November 28, 2026

Disposable native 1,024m district matrix: 0/1,000/4,000/8,000 actual approved mixed trees; 8×8, 16×16 and 32×32 road grids (16/32/64 records, up to 1,024 crossings); combined 4,000 trees +96 F06 homes +16 roads. Baseline measured before the scan-budget change. Initial background-throttled empty cases are excluded from comparisons; paced post-change empty control 8.61s first /2.48s cached. These are Editor district-entry measurements, not cold app loads or standalone FPS.

The scan budget reduced 8,000-tree first entry 29.81→12.27s and readiness 18.88→0.617s; combined first entry 35.78→16.42s, repeat 26.90→8.19s. Matched renderer, unique draw, texture, streamed texture and GPU-batch counts remain equal, with GPU completion confirmed. No native errors/crashes occurred. Six post-change combined entries finished; repeat loads 8.19–9.14s. All79 tracked region files retained identical bytes and mtimes; no player city was used.

Unresolved: the64-road grid produced a15.112s single main-thread road-build step despite per-record pacing; isolate finishing passes before claiming responsiveness. Combined ready-state allocated memory rose259MiB and texture counters253MiB over6entries; full teardown lowered counters, but loaded-state retention needs heap snapshots. Do not call this a memory-leak pass or the original crash a reproduced/fixed case. Forest batch granularity and waterless terrain painting are additional candidates.

Private repeatable harness: Assets/CityForge/PreparedBuildings/PerformanceStressQA/Editor/PerformanceStressQA.cs; request Library/PerformanceStress.request with the exported JSON config. Start only from a disposable MainMenu Play session, bring Unity and Game view forward before writing the request, and preserve player-save hashes. Harness exits Play when complete. Local review/evidence: Documents/Codex/2026-11-28/su/outputs/Performance-Stress-Test/Review.html. Licensed source assets remain private; no commit/push.
