# Art Deco wrought-iron fences and gates

Private import from Downloads/wrought-iron-fences on November 23, 2026. Original artwork, prepared models/textures/materials and generated catalog stay ignored by Git.

| ID | Label | Source ZIP |
| --- | --- | --- |
| v3-art-deco-iron-fence-01 | Art Deco · Spearhead Fence | wrought-iron-fence-1.zip |
| v3-art-deco-iron-fence-03 | Art Deco · Scrollwork Fence | wrought-iron-fence-3.zip |
| v3-art-deco-iron-gate-01 | Art Deco · Scrollwork Gate | wrought-iron-gate-1.zip |
| v3-art-deco-iron-gate-02 | Art Deco · Spiked Double Gate | wrought-iron-gate-2.zip |
| v3-art-deco-iron-gate-03 | Art Deco · Sunburst Gate | wrought-iron-gate-3.zip |
| v3-art-deco-iron-gate-lamps | Art Deco · Sunburst Gate with Lamps | wrought-iron-gate-with-lamps.zip |
| v3-art-deco-iron-fence-02 | Art Deco · Oval Fence | wrougth-iron-fence-2.zip |

LotCatalogSetup.ArtDecoIronFence registers all seven as Fences, from modern through later era IDs. LotPropStyles.json classifies them as high wealth in the Art Deco wrought iron family, using distinct part labels to preserve authored designs during growable variation. Panels have a native 4 m fenceSpan and can fill LotFenceLayout runs. Gates have zero fenceSpan and remain individual static pieces. Default width is 4 m; source proportions and UVs are preserved.

Private near models: Resources/Lots/V3Fences/<id>/Model.fbx. Reduced alternatives: Resources/Lots/PropLOD/<id>.fbx, approximately 65% of original triangles; Unity can sanitize a few degenerate triangles on reimport. Both tiers have the same front facing local −Z, ground seat and material UVs. Existing DistrictBuildingDetail fence handling keeps originals through Zoom2 and reduced meshes from Zoom3, including stretched span alignment.

The lantern gate alone owns LanternGlow.png, fitted to the two front lamp panes by mesh/UV/color bounds. LamppostLight accepts this fence ID explicitly and creates two authored-position spots at about 2.09 m, 7 m range, warm cream, 135° cone, without shadow maps. Each source uses .65 intensity scale (7.15 night /5.2 evening), glow scale1.5. Day disables pools and glass emission. Existing street-lamp parameters are unchanged. Preserve the corrected front orientation and both anchors when regenerating.

Native isolated QA passed 75 checks. Actual renders verify glass and pavement light; checks cover category/era/wealth registration, original mesh restoration, reduced meshes, 12 m panel runs, 6 m stretched endpoints/ground seating, saved IDs, authored design preservation and day/evening/night. Evidence: /Users/joelinstrum/Documents/Codex/2026-11-23/b/outputs/ArtDeco-Wrought-Iron.
