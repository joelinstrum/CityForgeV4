# Residential roster cleanup — November27,2026

User direction: physically remove residential Art Deco models added before today, including saved lots using them. Do not retain their native assets for compatibility.

Removed: original townhomes01–12 (`v3-building-r2-art-deco-townhome-*`), Sandstone Townhouse, Limestone Townhouse, Brick Townhouse2 and Stepped Brick Townhouse. Their installed catalogs predated November27. Both RebuiltBuildings payloads and the older V3Buildings source payloads were deleted, along with the standalone prepared Limestone building and obsolete window-frame review variants. Dedicated installers/review menus were removed so automatic catalog refresh cannot restore these assets.

Kept: today’s Lived-in Bay Townhouse and Italianate; commercial/civic Art Deco content; housing from other eras; independent reusable architectural kits. Six textures referenced by shared window-frame templates were moved out of the deleted Brick Townhouse folder with their original GUIDs.

Seven matching local .cflot files were deleted. Twelve matching placed-lot records were removed from Burlington County, including its .bak copy. Region terrain payloads were copied verbatim and verified by SHA256; all other region metadata fields and unrelated saved lots remain. No whole region was deleted.

LocalCatalog is pruned explicitly and the old hard-coded registrations are gone. BuildingRoster retains eligibility rules for other existing housing; it is not the removal mechanism. Deleted IDs no longer resolve. The private authoring library remains outside the Unity project as history.

Evidence: November27 main chat outputs/Art-Deco-Residential-Cleanup.
