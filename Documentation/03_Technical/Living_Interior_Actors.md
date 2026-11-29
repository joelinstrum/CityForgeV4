# Living interior actors

## Current per-building variants — November 28, 2026

The approved Painted Lady uses `InteriorActorBinding` to select its Victorian female room library. Buildings without this data retain the existing manager library, including F06's male actor. Each registered record keeps its own clips, appearance maps, tint and visibility thresholds. `InteriorActorVisual.sourceLibrary` prevents a pooled skin from crossing libraries; inactive mismatched visuals can be replaced within the shared global pool budget. Per-library active caps also apply. Scheduling, deterministic seeds, pause and LOD visibility remain centralized; the binding has no Update.

The real Play-mode loader/Attach path was checked with one Painted Lady and one F06: correct female/male assignment, cap reduction/restoration, variant-safe reuse and hidden-Near actor culling pass. The approved female v003 model and clips remain private and unchanged. Near Painted Lady has 32,115 static triangles,34,176 with the resident; Medium24,463 hides the actor under the existing wide-view rules. Native scene/lot/day/night/palette checks and79 unchanged player-region files are recorded in the private `Victorian-Game-Ready` handoff. This is not city-scale actor performance evidence or an automatic mixed-era population system.

The sections below retain the original F06 pilot's asset and validation history; its one-actor and pending-review descriptions are historical, rather than limits or approval claims for the completed Painted Lady integration.

## Original F06 pilot

The opt-in F06 first-floor living room supports one animated male visual prop. Other rooms and buildings remain unpopulated. The approved F06 v029 facade, furniture and amber lighting package is unchanged. Actor artwork and native assets are private and ignored by Git; source-only checkouts without the optional library simply omit actors.

## Runtime integration

`InteriorActorManager` is the central scheduler on the district camera. `DistrictLots` registers building instances with saved lot-record ID plus lot-object ID; FNV-1a hashes determine occupancy, compatible room selection, initial phase and ±6% timing variation. Duplicate keys and duplicate wrappers are rejected. The assignment remains fixed as the camera and detail tier change. The F06 pilot uses occupancy 1 so its actor is visible for review; the shared library exposes occupancy probability and a global active-actor budget. The installed proof of concept caps this at one active actor; raise it only for the post-approval population tests.

`InteriorActorTimeline` reconstructs pose directly from shared elapsed seconds and a deterministic offset. Default seated hold is 40 seconds, rise 2.8 seconds, outward stroll 8 seconds, window hold 10 seconds, return stroll 8 seconds, turn 2.267 seconds and sit 2.8 seconds. Holds and travel durations are configurable; no hidden actor requires simulation to catch up. The clock honors region pause, zoning pause, loading, saving and overview. The backend is separate from the timeline so future VAT/GPU presentation can replace skeletal rendering after profiling.

`InteriorActorVisual` samples six shared Humanoid clips using a manually evaluated Playables graph, at up to 30 Hz. No per-person Update, Animator controller, NavMesh, NPC brain, rigidbody, collider, facial animation or changing finger tracks is added. The stand-up clip blends the supplied seated pose into the supplied rise to reconcile their seat heights; sitting down reverses the corrected rise. Walking uses a steady extracted gait cycle, scaled to the authored route speed. Root planar drift is removed; predefined room-local anchors own movement. Visible roots live independently of the moving camera and building hierarchy; the owning manager disposes them.

Visibility refreshes at 10 Hz. Actors require a visible Near room renderer, open curtains, front-facing window, frustum intersection, minimum projected window width and height, and proximity in perspective. Orthographic framing uses screen size and native zoom rather than the artificial camera setback. Closest zoom0 and driving can animate; zoom1–5 and region overview hide actors. Other registered building bounds provide conservative ray/AABB occlusion without physics; this can over-cull around irregular buildings. Candidates are ranked by projected window area. Hidden actors disable both Animator and renderer; pooled instances are bounded by the active view budget. No actor realtime shadows or room lights are added.

Lot Editor previews use the same manager, room presets and native ambient probe, plus their existing clock and animation-pause control. Refresh releases old registrations and retains pooled visuals. Only explicitly compatible room presets receive actors; the F06 pilot supplies couch seat/approach, standing/window anchors and a furniture-cleared waypoint route. Future room authors must measure anchors and review deformed poses through their actual windows.

## Assets and variation

Private component: `/Users/joelinstrum/Documents/CityForgeAssets/SharedArchitecture/Interiors/cf-component-interior-actor-male-001/v001`. Native resource: `Interiors/ActorMale001/Library`. Six original FBXs in Downloads/character are retained unchanged and archived in the private package. The optimized character is 1,260 triangles versus 54,938 original, one shared material, one 512×512 atlas. Its humanoid skeleton remains compatible with the supplied and future compatible Humanoid clips. Optional shared appearance atlases can vary clothing, hair and skin through property blocks without per-person materials, meshes or controllers; no alternate appearance set is authored in this pilot.

## Validation and remaining review

See the current review under `/Users/joelinstrum/Documents/Codex/2026-11-28/su/outputs/F06-Interior-Actor`. It includes day/night poses, street perspective, oblique views, whole-building framing and a motion video. Preview captures bake the evaluated skinned pose into a temporary QA mesh to avoid Unity reusing a skinning buffer across multiple renders in one Editor frame; the runtime actor remains skeletal. The video shortens only the idle holds for review and is rendered at 10 fps; it is not a frame-rate benchmark.

Native checks cover deterministic cycles, all activities, reverse-clip curves, room containment, strict one-actor assignment, global view budget, visibility, no hidden evaluation, pool reuse, camera independence, ownership teardown and all zoom levels. F06 sealed payload verification reports zero changed files. No player saves or live Unity Play state are changed by isolated validation.

Visual approval is pending. Actual first-person driving in a populated city, district occlusion edge cases and 10/50/100/500-building CPU/GPU/frame/draw-call profiling remain after approval, as requested. The reported single-actor manual Editor evaluation timing and texture runtime bytes are diagnostics, not district performance or player FPS claims. No blanket room/building population or custom GPU animation pipeline is implemented.
