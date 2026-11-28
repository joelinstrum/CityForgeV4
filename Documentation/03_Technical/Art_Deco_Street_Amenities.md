# Art Deco street amenities

Four placeable Street Furniture assets, available from modern (Art Deco) through contemporary. All use Props / Street Amenities. Telephone booth and hydrants overlap Residential, Commercial and Civic & Streets; newspaper stand is Commercial and Civic & Streets.

| Asset | Stable ID | Physical height | Near / distant triangles |
|---|---|---|---|
| Telephone booth | v3-art-deco-phone-booth | 2.8 m | 6,609 / 4,286 |
| Red fire hydrant | v3-art-deco-fire-hydrant-01 | 1.05 m | 1,964 / 1,275 |
| Yellow fire hydrant | v3-art-deco-fire-hydrant-02 | 1.05 m | 1,917 / 1,245 |
| Newspaper stand | v3-art-deco-newspaper-stand | 2.6 m | 3,911 / 3,323 |

The corrected phone booth comes from Phone-Booth-Header-Fix/Prepared-Phone-Booth-Header-Fix.zip. Both supplied FBXs and all three matching maps are copied unchanged; the older cleanup atlas is not used. It remains a static closed prop with opaque frosted panes. Its straight housing and exact mesh TELEPHONE lettering are retained. Runtime-owned emission materials use the existing emissive-prop clock adapter: neutral multiplier zero by day, .45 evening and .9 night. RGB atlas preserves warm panes and ivory panels; black letters/structure stay dark. One shadowless point light at local (0,1.8,0), range3.5m, intensity .72 evening/.99 night, provides bounded spill without changing global lighting. Both tiers respond and new/reloaded instances initialize to current phase.

Hydrants and newspaper stand come from the three user-supplied Downloads ZIPs. No earlier catalog entry was found for any of these four assets. Raw source albedo/normal maps are retained; metallic red + inverse roughness alpha is packed into a private URP metallic/smoothness texture. Raw meshes are grounded, centered, physically normalized, rotated so frontage faces local−Z, and reduced for district distance. No added night emission on these three props.

Private models/maps/materials live in Resources/Lots/V3StreetFurniture/{ArtDecoPhoneBooth,ArtDecoHydrantRed,ArtDecoHydrantYellow,ArtDecoNewspaperStand}; alternates live in PropLOD/<stable-id>.fbx. Originals at Zoom0–2, reduced at Zoom3–5, same placement/materials/shadows. ArtDecoStreetPropsPreparation registers material overrides and physical footprints; PropCatalog.json supplies overlapping browser classifications. No saved data schema changes.
