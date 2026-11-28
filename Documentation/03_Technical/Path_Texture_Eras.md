# Path texture registration and era availability

New private textures are registered through `Resources/Config/LotPropStyles.json` under `paths`. A record can supply:

```json
{
  "materialId": "artdeco-concrete-sidewalk-tiles",
  "label": "Concrete Sidewalk Tiles",
  "textureResource": "Lots/PathMaterials/artdeco-concrete-sidewalk-tiles",
  "tileSizeMeters": 3,
  "firstEra": "modern",
  "era": "modern",
  "family": "Concrete",
  "wealth": 2,
  "wealths": [1, 2, 3]
}
```

`firstEra` is the earliest selectable era. `modern` is the configured Art Deco era (1921–1945). Omit optional `lastEra` for availability in every later configured era, including future timeline additions. A lastEra, if supplied, is inclusive. Unknown eras fail closed for restricted materials. Records without either boundary preserve unrestricted legacy availability; old `era` values describe variation pools and are not retroactively treated as exclusive visibility rules. Brick therefore remains selectable in later eras.

`textureResource` registers a material without another C# catalog row. Built-in material IDs remain authoritative on duplicate IDs. Stable materialId references persist in paths and paint data; private source PNGs are installed once under Resources/Lots/PathMaterials. Import settings retain unchanged source bytes, repeat wrapping, sRGB, mipmaps and anisotropic filtering. Tiled sidewalk artwork uses a3m repeat (three approximately1m panels); the other five surfaces repeat at4m. These are supplied albedo images; no normal maps or geometry are fabricated.

## Shared rule

LotPathMaterial.IsAvailableInEra delegates to the metadata boundary. It is used by the lot path material picker, the shared pedestrian-path appearance modal, texture-paint palettes, recent-material/Enter completion, custom era-paving choices, district path creation and material changes, and runtime era-paving substitutions. The modal displays the actual effective era rather than a fixed Founder label. Lot authoring uses appearance overrides/preview era, otherwise its first era; district tools use the district's effective appearance era.

Variation retains existing legacy pool behavior and allows the new concrete family in Art Deco and later, respecting wealth membership and era bounds. Material locks do not permit new future-era material selection in older eras. Existing saved data continues to deserialize and render as authored; this is a content-selection rule, not an automatic destructive conversion of saved paving. Draft edits may choose an allowed replacement without changing the original until accepted.

Six supplied textures are registered: Light Gray Concrete, Weathered Gray Concrete, Warm Tan-Gray Concrete, Concrete Sidewalk Tiles, Cracked Concrete and Vintage Gray Concrete. All carry firstEra modern and shared wealths1/2/3. The previously added weathered-concrete-pavement and weathered-charcoal-asphalt also receive their Art Deco boundary for path use. Existing road menu era gating is preserved.

The data-driven material registry is warmed on the main thread before scene loading and during local editor texture preparation so saved-data validation can use the stable ID registry in background work.

## Verification

Isolated Play checks cover all six resources across all seven eras, legacy brick availability, unknown-era exclusion, background registry lookup, modern/Postwar/Contemporary variation at all three wealth levels, old-era variation exclusion, native Founder/Art Deco modal contents, texture-paint filtering, direct lot/district mutation rejection, Enter/recent-material filtering, material ID serialization and era-profile substitution. Existing lenient-path and Enter-completion regressions also pass. No normal player save is used for these checks.

## Base and overlay ground textures

Path metadata may opt into the lot ground pickers with `baseTexture: true` and/or
`overlayTexture: true`. The six Art Deco concrete surfaces enable both. Labels,
resource paths, first/last eras and allowed wealth levels are inherited from the
same path record; no duplicated artwork or separate hard-coded sidewalk list is
needed. Legacy explicit ground entries remain authoritative and keep their rules.

The Lot Editor Textures popup lists these materials under both Base Textures and
Overlay Textures, across all three wealth filters from Art Deco onward. A future-era
retained brush cannot stamp new overlays into an earlier-era lot. Existing authored
texture IDs still deserialize/render regardless of the current authoring era.
Ground keeps its existing 8 m / 16 m repeat controls, rotation, anchors and clipping;
the separate path-material repeat dimensions are unchanged. The ground registry is
warmed on the main thread before scene load for background lot validation.

Native isolated checks cover both actual picker tabs, selection/painting, source-image
identity, wealth/era rules, background parsing, native lot save/reload, district
surface material resolution and legacy ground classifications. Evidence:
/Users/joelinstrum/Documents/Codex/2026-11-23/b/outputs/ArtDeco-Ground.
