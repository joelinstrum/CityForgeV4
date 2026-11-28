# Growable First Era and concrete block streets

Growable inspector order begins Lot Name, Growable Layout, First Era. Existing inspector fields move down for growable lots; the single-building/player layouts retain their ordering. First Era is also editable within Growable Lot Layout and is saved (ID and first year) before opening Eligible Buildings, allowing building choices on a newly configured lot without leaving that modal.

Saved-lot Open browser has an exact First Era dropdown (All plus timeline eras) for regular lots, growable lots and templates. It combines with search and existing growable wealth/use filters. Legacy firstEraYear metadata resolves through LotClassification.Era. It does not use later-era availability as a substitute for first era.

New zoned block street rings use weathered-concrete-street from the Art Deco era onward, independent of zoning wealth/use. TownZonedBlocks and TownDiagonalBlocks pass the district year to ZonedBlockPlan.Street. Existing roads/saves are not rewritten; Founders/Industrial and legacy calls retain their dirt/cobblestone selection. Manual street palette selection is unchanged.
