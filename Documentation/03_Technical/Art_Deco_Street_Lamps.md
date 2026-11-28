# Art Deco street lamps

Imported November 23, 2026 from the five ZIPs in the user-supplied Downloads/art-deco-street-lamps folder. Private artwork remains ignored; catalog registration and runtime lighting are source-only.

| ID | Label | Original / distant triangles | Source ZIP prefix |
| --- | --- | --- | --- |
| v3-art-deco-lamppost-01 | Art Deco · Curved Shade | 1800 / 864 | 58dd35e6 |
| v3-art-deco-lamppost-02 | Art Deco · Triple Globe | 1824 / 874 | 8239c1d4 |
| v3-art-deco-lamppost-03 | Art Deco · Fluted Lantern | 1649 / 790 | 82d16442 |
| v3-art-deco-lamppost-04 | Art Deco · Tiered Lantern | 1822 / 874 | f22b5083 |
| v3-art-deco-lamppost-05 | Art Deco · Twin Lantern | 1708 / 818 | f4b420a3 |

Catalog: Street Furniture / Lighting, 5 m fitted height, modern and later era IDs. The existing TownConstructionMenu Streetscape lighting list consumes these same entries. Private near assets live in Resources/Lots/V3StreetFurniture/art-deco-lamppost-NN; reduced alternatives in Resources/Lots/PropLOD/v3-art-deco-lamppost-NN.fbx. Keep their import metas and glass emission UVs.

LamppostLight fits one downward spot per glass fixture (1/3/1/1/2). Authored centers are normalized to the 5 m fit and converted through Unity FBX handedness. The fixture pools total 39.6 night / 28.8 evening intensity, split per bulb, with 20 m range, 135° outer and 90° inner angles, warm cream color, and no extra realtime shadow maps. Placement scale/yaw transform the authored light positions. Day turns pools and emission off. DistrictBuildingDetail keeps originals at Zoom 0–2 and reduced meshes at Zoom 3–5.

Emission masks are generated only over light-colored upper glass/shade pixels using the original UVs and model-space height bounds. Runtime-owned emission materials clear the imported EmissiveIsBlack flag and update uniform emission plus renderer property blocks at each time change. This prevents URP validation from silently dropping the glow. Existing lamppost intensity values and scene pipeline settings remain unchanged.

Native isolated QA: 70 checks, including reduced index counts and original restoration, actual bright-glass pixel output, actual pavement contribution beyond emission, all bulb counts, era/category registration, saved IDs and day/night toggling. Evidence: /Users/joelinstrum/Documents/Codex/2026-11-23/b/outputs/ArtDeco-Street-Lamps. Main editor import/compile verification follows in HANDOFF.md.
