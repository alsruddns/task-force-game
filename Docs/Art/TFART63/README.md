# TF-ART-63 - Original civilian industrial warehouse exterior module

Standalone TFART63_Preview.unity, for a possible Map01 industry/logistics region visual study. It is an independently authored **civilian warehouse exterior**, not the ART31 harbor shed or the ART38 schematic district block. All dimensions, location, lot, walkway decoration, and proportions are arbitrary study art units, not approved map placements, actual building dimensions, real facility plans, routes or game navigation. No production scene, Map01 data, collision, physics, building operation, tools, weapons, real military facility or gameplay change. There is no interior, operable door, true glazing system or functionality.

## Original exterior artwork

A long rectangular warehouse with a low sloped roof and two distinctive raised opaque skylight ribbons; slate-colored roof and aged neutral plaster/cladding; four front shutter-door visual panels, continuous narrow awning, high horizontal window bands and side windows; an offset entrance with its own canopy, a generic original `WAREHOUSE / LOGISTICS / RECEIVING / 03` sign, two decorative side downpipes and static lamp housings. Small packaging crates and pallets at the margins, concrete aprons and one color strip representing a printed civilian pedestrian walkway (not a route, map, or navigation surface). Near geometry adds slim roof seams and skylight mullions, shutter ribs, window dividers, downpipe clamps, pallet slats and crate corner battens. Reduced geometry retains the major roof/skylight and building silhouette, sign, large closed door/window planes, lamp fixture shapes, apron and simplified crate/pallet forms. Both variants use the same lighting and renderer count; no automatic distance threshold yet.

Seven new shared materials (six tinted reuses and one sign material), a single original 512x256 generic opaque sign texture generated locally with existing Segoe UI lettering. Reuses previously approved ART52 roof/plaster, ART53 glass/wood, ART59 road/paving/concrete and older original/licensed trim/ground materials; no new external textures, real brand or asset acquisition. Initial draft was revised to reduce tight texture repetition on the large roof/plaster, and to attach small decorative lamp housings with a more understated night glow. First-draft source and captures preserved under local `TestResults/TFART63FirstDraft`.

## Actual geometric budget

| Module | Standard triangles | Reduced triangles |
|---|---:|---:|
| Lot / printed surface | 128 | 68 |
| Shell / entrance | 374 | 62 |
| Roof / skylights | 1,096 | 88 |
| Frontage / downpipes / signs | 1,702 | 586 |
| Packaging props | 984 | 120 |
| **Total** | **4,284** | **924** |

78.43% triangle reduction; both variants have 5 static mesh renderers (five material-batched modules). Standard/reduced submeshes 26/22 and distinct shared materials 15/14. No colliders, rigidbodies, characters, additional per-detail renderer or dynamic architecture. All meshes and per-module near/far material arrays saved separately; test verifies reversible selection of the exact asset and that every reduced material is shared with its matching standard module. These are art-fixture geometry measurements, not full-map performance, GPU memory or actual FPS.

## Actual FHD verification

Eight genuine Unity 6000.3.31f1 URP D3D11 Radeon RX 570 offscreen FHD captures (1920x1080), high RTS and closer elevated view, matched day/night and standard/reduced geometry. Both geometry variants use identical camera, lighting and standard art render pipeline, so this is a geometry/detail comparison rather than a different shader or quality-level comparison. Comparison sheets `RTS_Comparison.jpg` and `Close_Comparison.jpg` are labeled reduced presentations of the actual render source images, all reviewed. The distinct long roof with paired skylights and shipment-door rhythm remains clearly readable in reduced high view; closer view reveals omitted slats, seams and mullions. The surroundings intentionally remain a small isolated art lot, and opaque windows, stylized roof, simple static packaging and lighting are not final production art.

Capture wall-clock includes two render submissions, readback, PNG encode/write; first warm-up standard RTS day 517.16ms, remaining standard captures 107.26-136.19ms and reduced captures 107.53-125.86ms. Single offscreen captures are not a reliable runtime performance comparison. `geometry_metrics.json` and `capture_metrics.json` record full measured details.

Full art PlayMode regression **64 passed, 0 failed, 1 skipped** (65.2430244s), ART63 dedicated reversible module/material, count and no-collider test passed (0.235372s). The separate GPU-only diagnostic is intentionally skipped under nographics. Hidden BelowNormal Unity, two job workers. Reproduce: `py -3.13 ArtPipeline/TF-ART-63/sign.py`; Unity executeMethod `TaskForce.Art.SurfacePolish.TfArt63Build.Build`; hidden D3D11 `TaskForce.Art.SurfacePolish.TfArt63Capture.Capture`; `py -3.13 ArtPipeline/TF-ART-63/compare.py`. Local logs: art63-build-final.log, art63-render-final.log, art63-tests.log and TestResults/TFART63.xml. Prior ART31 / ART38 source and existing QualitySettings serialization diff preserved and excluded. No active desktop, OS, engine or package changes.
