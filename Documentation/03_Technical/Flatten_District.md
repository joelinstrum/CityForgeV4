# Flatten District

Connected river regrading: the preserveWater field now means preserving the waterway route while reshaping its grade. Interior water = flat land target minus1m. Bed and wet banks translate by water-level delta relative to original source terrain, keeping channel depth/profile. Dry bank blends to flat ground over64m. Original river elevation is retained for16m at exterior boundaries; monotonic smooth transition reaches the interior grade at256m. Per-stroke flattened member IDs persist so combined internal seams are not treated as exterior boundaries and later regrouping does not change the saved transition.

Same level evaluator feeds Crest texture initialization and refresh, fallback mesh/depth initialization, native stream appearance placement, wildlife wet/level queries and lot waterfront placement. Native regional heightfields/water routes remain unchanged; neighbors retain their current native connection altitude. Existing exact full-district stamps migrate as before. Player-authored water and ocean/lake beds remain on their existing path. Native stream objects affected by regrading clear through the normal destructive earthwork pipeline.

No source saves overwritten. Native tests use read-only Providence County copy.

Native validation on Providence County copy: legacy full-member migration, actual bed below lowered water, exterior water continuity, combined internal seam, adjusted repeat, Crest texture update, binary save and terrain replay passed. Native rendered image inspected. Original saved region untouched.

## Previous implementation history (superseded)

# Flatten District

Nature → Terrain → = Level Land includes Flatten District. It flattens land within every original member square of the selected district at SeaLevel + 1 metre + the modal height adjustment (−12 to +12 metres, clamped above zero). Combined districts follow their actual union, including L-shaped gaps.

DistrictFlatten splits member squares into bounded 256-metre stamps and yields between commits. It reuses CommitLeveler, existing object/tree clearing, original-district removal masks, grading and serialized ZoneGroundPlane records. This is destructive earthwork, consistent with the existing Nature level brush; the modal states that trees and objects are cleared. The additive preserveWater flag now persists the river-preserving policy; ordinary brush edits remain unchanged.

TerraformPainting remains true for the bulk operation, deferring coastline refresh until completion. Completion flushes shoreline work and issues event-driven growth/immigration invalidation. Changing tools requests cancellation; a replacement bulk job cannot overlap cancellation cleanup. Loading, saving and district changes stop further stamps. Completed stamps remain valid persistent edits.

Validation: isolated Unity 6000.1.12f1 native terrain, three-member L union; all member sample heights flatten uniformly, excluded quadrant unchanged; binary save/reload and terrain replay retain the edits; repeat height adjustment and cancellation/reentry guards pass. UI screenshot checked for the three footer buttons. No user map was flattened during installation.

## River and combined-district correction, November 23

The initial release flattened river beds and banks while the original river remained at its native elevation. Flatten District now preserves the original source height within the wet footprint and 12 metres of bank, then uses a monotonic smooth transition through 60 metres to the flat target. Stream-object clearing and coast paint masks honor the preserved area. Water elevations remain authoritative.

Full-member, exact 256-metre tiling patterns from the initial release migrate in memory before terrain replay. Partial/cancelled strokes and ordinary brush records are not migrated. Reopening the existing save applies the bed/bank repair; saving retains the flag. This does not restore previously cleared trees/objects.

CrestDistrictRiverPreview now requires landscape membership in both wet-point queries and the entire mask path. The continuous-channel fallback previously admitted water outside a rectangular or L-shaped union but inside its enclosing square.

Native verification on a read-only copy of Providence County (members28/36,32 legacy stamps) passed: migration, original bed/bank and smooth land blend (maximum sample error0.035m), adjusted repeat0.036m, unchanged river elevation texture, binary metadata persistence and full terrain replay. Render inspected: no river extension outside district. Original save untouched.
