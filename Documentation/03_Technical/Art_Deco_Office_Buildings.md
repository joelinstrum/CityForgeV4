# Art Deco office buildings

Metropolitan Office and Mansfield Tower are registered as Buildings / Commercial 2 / $$, First Era Art Deco (`modern`), continuing into Postwar and Contemporary. Stable IDs are `v3-building-c2-art-deco-metropolitan-office` and `v3-building-c2-art-deco-mansfield-tower`.

Private supplied Clean-Edge-Office-Buildings artwork lives in Resources/Lots/V3Buildings/MetropolitanOffice and MansfieldTower. Public ArtDecoOfficePreparation reconciles explicit URP materials/catalog metadata. No NightGlazing overlay is used. Original UVs, models, brick/stone albedo and normal maps are preserved. Roughness is inverted into metallic-map alpha. Corrected grayscale emission stays uncompressed 4096px with trilinear mipmaps, using the normal warm ResidentialWindowLights clock and daytime-off behavior on both tiers.

Height fitting gives Metropolitan 24m (17.53×14.57m footprint), Mansfield36m (18.61×23.84m). Native original/reduced triangles are24881/18659 and22248/16686. DistrictBuildingDetail's existing C2 integration switches original at Zoom0–2 and reduced at3–5. Metropolitan has two measured fixture anchors at native fitted coordinates (3.179900,4.459039,6.467576) and(-3.190154,4.459040,6.469955), with6.5m local night light pools. Anchors were mapped from actual lamp UVs through imported mesh triangles. Mansfield has no modeled lamps and receives no invented point lights.

Native isolated Play QA passed catalog/classification, both material tiers, warm night/day clock, 4096px masks, ground contact/height, entry lights, zoom switch both ways and a saved-lot roundtrip. Four day and four night corners plus two storefront close views inspected. Source warped frames/blinds, seams and garbled lettering remain as described by the supplied handoff. No source art remodeling or lighting overlay is implied.

The main local catalog is regenerated in place, never copied from QA. Imported art and catalog remain Git-ignored. No player saves or existing lot definitions are changed.
