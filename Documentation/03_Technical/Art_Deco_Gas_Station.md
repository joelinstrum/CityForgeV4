# Riverside Art Deco gas station

## Catalog and private sources

| Asset | ID | Classification | Default scale |
| --- | --- | --- | --- |
| Station | v3-building-c1-art-deco-gas-station | Buildings / Commercial1 / Medium | 8 × 6.44 m footprint, 5.37 m high |
| Pump pair | v3-art-deco-gas-pumps | Street Furniture / Fuel & Service; Commercial and Agrarian | 2.25 m high |
| Corrected sign | v3-art-deco-riverside-gas-sign | Street Furniture / Signs & Billboards; Commercial and Civic | 5 m high |

All begin in modern (Art Deco) and continue into later eras. The PropCatalog manifest now has 74 entries. No prefab asset IDs or saved schema fields were repurposed. The station is a building, not an automatically generated playable lot; the pumps remain one assembled pair.

Building source: user-provided Downloads/Art Deco Gas.zip. Private normalized models live under Resources/Lots/V3Buildings/ArtDecoGasStation, with their material, original albedo/normal, metallic-smoothness map and generated window/fixture emission mask. Near17,026 / distant7,661 triangles. Front faces local−Z. LotCatalogSetup.ArtDecoGasStation sets commercial C1 medium wealth and configures normal building-window clock binding. LamppostLight has four fitted exterior-light anchors.

Pump source: the prepared Pumps directory from the November22 Gas-Station-Cleanup handoff. The original FBXs and texture files are copied byte-identically. Private assets are under V3StreetFurniture/ArtDecoGasPumps; the original reduced FBX is staged in PropLOD/v3-art-deco-gas-pumps.fbx. ArtDecoGasPreparation remaps body, two globe and collar materials locally. The body retains normal/metallic detail; globe materials intentionally have no old faceted normal map. Near7,169 / distant3,937 triangles.

Unity visual QA exposed mirrored GAS lettering and a blank opposite face when using the prepared FBX UVs directly. ArtDecoGasPreparation therefore generates private Near.prefab and Distant.prefab equivalents with UV-only globe mesh copies. The atlas's left GAS disk is projected onto both lens faces, with handedness corrected for the imported model. Vertices and smooth normals are unchanged, checked against both original FBXs in native Unity. No globe replacement or source texture modification was performed. Versioned dependency-hash stamps regenerate these private prefabs when inputs change; mesh and prefab GUIDs remain stable. Only these two original pump FBXs are set readable for this editor preparation; no global model postprocessor is introduced. LotCatalogSetup preserves the pump's generated distant prefab rather than overwriting it with the raw FBX.

Sign source: the corrected Riverside-GAS-Corrected-Sign.zip and its replacement handoff, not the superseded Cleanup sign. Near19,261 / distant9,630 triangles. Private source is V3StreetFurniture/RiversideGasSign; reduced input is PropLOD/v3-art-deco-riverside-gas-sign.fbx. Model and all three maps were checked byte-for-byte against the corrected ZIP. Both FBXs use the same revised albedo/normal/RGB emission UV atlas. Do not reuse old sign maps.

## Night lighting

LamppostLight now accepts emissive Street Furniture when preserveEmissionColors is set and its material override has an emission map. The same owned-material/URP keyword protection as existing lanterns is reused, with no added point/spot lights for signs. Neutral white scales are .45 evening, .9 night, black during day. The sign atlas itself isolates the upper assembly, leaving pole/base black; RGB is preserved without orange tint. Both tiers and reloaded instances follow the existing district/Lot Editor phase update paths.

Station windows and modeled fixture undersides use a restrained warm emission mask through ResidentialWindowLights. Four existing-style local wall lights follow evening/night. Pumps intentionally do not emit. Existing street-lamp, vehicle and other building lighting values are unchanged. Existing camera navigation quality throttling remains authoritative; only the static QA camera disables motion throttling while checking stationary Zoom2/3 mesh boundaries.

## Validation

Native isolated Play checks cover distinct building/prop IDs and classifications, eras, modern props filters, texture/material locality, body versus globe normals, globe vertices/normals preserved in both prepared tiers, plausible grounded scales, original/reduced/original switching, neutral sign phase values, actual visible sign emission, four station lights, and actual LotLibrary save/reload of IDs, position, yaw and scale. Front/back pump lettering and the corrected sign's reverse face were inspected in native renders. The station exhibit includes an existing Art Deco car and person as scale references, not new permanent assets or saved gameplay lots.

Evidence: current chat outputs/ArtDeco-Gas-Station. Artwork, prepared meshes/materials, derived private prefabs/mesh assets, generated catalog and QA fixture saves remain ignored. Raw user archives and handoff files remain unchanged.
