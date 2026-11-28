# Open river ends at district cuts

River-mouth presentation repair

The native river bed already crosses the district edge below water. Crest’s wet footprint had an explicit half-metre inset, and the earth slab raised submerged cut edges to sea level, leaving a visible lip across sea-level rivers. The mask now has a bounded1m raster padding around each real member square, preserving combined gaps and avoiding a false bilinear shoreline at river portals. The slab top follows the actual terrain height instead of clamping to sea level. Terrain grading/restore refreshes the owned slab vertices so old edge heights cannot remain as walls after edits.

Three source files: CrestDistrictRiverPreview, DistrictSlab and DistrictLotGrading. No saved terrain/water route/elevation metadata changes. Existing maps receive the repair when their district is reopened. Negative-selection native preview keeps its original enclosing-square domain.

Native QA: sea-level fixture, both river crossings, exact boundary bed below water, slab below water, GPU-read mask open at both edges; later grading updates slab top and restore restores it. Native screenshot inspected. Original elevated fixture also showed bed continuity; primary user saves untouched. Installation requires safe script reload outside Play mode.

Installed after user saved/exited Play mode, verified natively outside Play. No source save modified.
