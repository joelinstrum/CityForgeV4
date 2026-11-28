# Buildable land and river districts — November23,2026

Buildable land generation, recipe14

New version14 maps reserve broad lowlands in the canonical513×513 heightfield before biome/resource/camp composition. Target28% dry land suitable for a128m square footprint with at most2.5m total height variation. Water-facing original districts are first-priority candidates, with a separate35% usability target inside those districts. This is an aim rather than an area cap: naturally flat/mountain-border layouts retain their existing greater usable area.

Candidate centers are seeded across the region. Low-relief, low-elevation candidates rank first within the water preference. Core radius is48% of one district width and transition width42%; all overlapping plains share one lowland datum. Fifth-order smoothstep and product-union weights keep the transition smooth rather than adding terraces/ridges at overlapping edits. Coastal plains stay within3m of sea level and meet the existing1m dry shoreline datum through a smooth64m rise; ocean footprints and sea-floor samples remain unchanged. New rivers derive their level/bed from this same shared heightfield.

Version14 separated major-river corridors favor original district centerlines where route-separation clearance permits; seeded meanders and monotonic along-axis direction remain. No river is added when the user chooses none; custom River & Bay mouths retain their authored route. Route/height planning is global so crossing neighboring districts does not create separate river elevations.

Recipes1–13, imported terrain and opening saved heightfields retain their existing paths. MapMagic graph, native biome materials, oceans, forests and physical terrain height range remain authoritative. Changes apply to new generation, when regenerating a version14 recipe, not ordinary load. Existing lot grading/brush reconciliation remains a separate follow-up.

## Validation

Twenty actual MapMagic generation cases passed: hills and mountains at two seeds across Land, Mountain Border, Coast and nine-small-island layouts; additional Peninsula, OneIsland/Pangea, four-island Archipelago and River & Bay. All measured at least25% usable dry land with the128m footprint/2.5m-relief criterion. Standard hilly inland/coastal maps finish around28–29%; water districts around40–46%. Existing gentle Mountain Border lowlands remain roughly61% usable. Tiny-island cases32–38%. Major routes pass through the interiors of eight original districts in the tested inland and Mountain Border recipes. Seven of eight major-river districts in the representative mountain map exceed25% usable dry land, with several around60%.

Normal worker-backed GenerateStages matches direct Generate heights exactly. Binary save/load retains recipe14 and samples. Native regional and river-district rendering inspected after Crest/forest warmup; center wet query passes. Existing v13 determinism checked. Original user saves untouched. Source changes: new RegionalBuildableLand, RegionCreationSettings, RegionalRiverNetwork and the existing default-version assertion in RegionTerrainShapeChecks.
