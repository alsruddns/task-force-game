# TF-ART-59 - Original urban road and concrete surface visual study

Standalone clone of ART53, preserving ART50/52/53 and the original 44 static environment batches, road/sidewalk/dock geometry, street markings, cracks, prop placement, lighting, water, actors, and prior materials. This stage replaces **only standard/revised material references** for four existing surface roles; their original/cheap references are unchanged. It does not edit a production scene, game map, collision, navigation, gameplay rules or simulation. Original low-cost textures are opt-in to this art fixture, not a new global material standard.

## Visual direction

- Road: cooler muted charcoal-gray asphalt, softly varied aggregate and matte low-frequency surface, keeping existing painted dashes, cracks, patches and props distinct.
- Sidewalk/hospital plaza/port paving: warm neutral concrete slabs, 12x12 staggered seamless lattice with narrow restrained joints and quiet slab color variation. The initial draft was rejected as too bright, clean, and oversized; the final darkened, warmed color and smaller slabs better integrate with the existing architecture.
- Road patches reuse the road texture pair with darker tone; prior pavement repairs receive a separate lightly mottled solid concrete treatment. No new geometry or renderer. Six original deterministic procedural 512x512 maps (three albedo+normal pairs), made from numerical fields and local random seeds, no external source images. Trilinear mipmapped, compressed HQ, repeat, anisotropy 4; existing URP/Lit shader. No additional packages.

## Actual budget (Unity batch measurement)

| Metric | ART53 | ART59 |
|---|---:|---:|
| Static renderers | 44 | 44 |
| Static triangles | 72,483 | 72,483 |
| Submeshes | 196 | 196 |
| Unique shared standard materials | 53 | 53 |
| Unique shared cheap materials | 53 | 53 |
| Unique textures referenced by standard material set, Profiler runtime bytes | 95,714,919 | 62,854,055 |
| Unique textures referenced by cheap material set, Profiler runtime bytes | 95,014,023 | 95,014,023 |

Four replacement materials, 11 replaced slots across 9 renderers and 746 existing triangles (road 6, paving 642, road patch 66, concrete repair 32). The 6 new shared textures contribute 2,102,688 Profiler runtime bytes in the hidden nographics build. These numbers count the distinct textures reachable from each selected material set, not total asset residency or actual GPU VRAM savings: both look arrays can retain references. Original/cheap slots are the exact same assets. No new renderer/triangle/submesh budget, runtime performance or live FPS claim. Geometry and collider invariants are checked against the prior scene in PlayMode.

## Actual FHD comparisons

Eight genuine Unity 6000.3.31f1 URP D3D11 Radeon RX 570 offscreen 1920x1080 render captures, same camera, time, actors and ART36 lighting for each before/after pair. Urban/clinic high view (orthographic size 15.5) and harbor high view (size 13) each day/night. `Urban_Comparison.jpg` and `Harbor_Comparison.jpg` are reduced labelled sheets from those actual FHD images, not conceptual mockups. All eight source images and both sheets reviewed. The original was moody but muddy; the restrained cool-gray street and lighter warm neutral slabs provide clearer paths and actor silhouette background while night still reads distinctly. Existing distant objects, buildings, faded markings and terrain remain unchanged; closer texture/detail and full Map01 scale need later review.

Two illustrative matched clear urban surface patches (not scene-wide visibility or gameplay) are sampled in `sample_luma.json` on 0-255 image luma. Road mean day/night 69.50/44.76 -> 92.00/62.27; paving 91.71/53.58 -> 113.68/70.15. Road variation std dev 2.33/1.79 -> 1.09/1.30; paving 5.92/3.58 -> 2.59/1.78. The selected patches are brighter with less micro-noise; the road/paving luminance difference remains approximately similar, not an increase in measured separation. Existing day/night luminance contrast remains visibly distinct. Review is of a fixed art prototype, not a clinical user test or visibility-system assessment.

Reproduce from repository root: `py -3.13 ArtPipeline/TF-ART-59/build_surfaces.py` (existing NumPy/Pillow); hidden Unity executeMethod `TaskForce.Art.SurfacePolish.TfArt59Build.Build`; hidden actual D3D11 capture `TaskForce.Art.SlicePreview.CaptureSurfaces59.Capture`; `py -3.13 ArtPipeline/TF-ART-59/compare.py` builds sheets and sample report. Initial rejected draft render and source are preserved locally under `TestResults/TFART59FirstDraft`. QualitySettings automatic serialization diff from separate earlier art work is excluded and intentionally untouched. No OS or Unity package changes, no live desktop work.

Final full art PlayMode regression: **60 passed, 0 failed, 1 skipped** (62.0384939 s); ART59 exact shared mesh/transform/collider, original/cheap material references, revised slot count and day/night switching test passed (0.550579 s). The separate GPU-only diagnostic is skipped in nographics. Evidence: TestResults/TFART59-final.xml, art59-tests-final.log, art59-build-final.log and art59-render-final.log (local test artifacts).
