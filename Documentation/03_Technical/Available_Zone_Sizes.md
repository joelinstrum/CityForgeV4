# Available zone sizes

The zone modal lists nonstandard dimensions from eligible saved Zoning Lots as compact text buttons, for example `8×3 (2 lots)`. Counts describe saved layouts, not the number of parcels placed. The list follows zone type, density, wealth and the district appearance era. Clicking a size selects it, updates width/depth and highlights it; Select & Place uses the existing rectangular block tool. The standard Auto/2×2/3×3/4×4 choices and manual controls remain. More than ten choices scroll vertically.

TownZoneModal adds the list between manual dimensions and density; TownConstructionMenu reserves its extra height. TownLotGrowth's historically named FoundersGrowthLayouts now reads the current district appearance era instead of hardcoding Founders. Exact First Era and building availability checks apply to both discovery and actual placement/growth. Legacy blank-era layouts remain compatible; Plymouth Founders fallback stays Founders-only. No periodic growth scans or simulation pause changes.

Native QA used a separate product profile containing a copy of the saved lot library. Founders R2 $$ exposes 4×3, 5×3 and 8×3 (two saved layouts); clicking 8×3 sets both dimensions and the gold state. Native rendered modal reviewed. Original library and region saves unchanged.
