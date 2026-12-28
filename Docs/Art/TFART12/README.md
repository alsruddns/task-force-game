# TF-ART-12 — original industrial surface / detail polish

An isolated copy of ART11 art preview. Fixed high-quarter camera, original 11 clothed GNM-derived actors, original street and architectural layout, ART10 day/dusk/low-spec profiles, ART08 batching, ART09 LOD, and repaired ART11 roofs/road/paint remain. No gameplay or production Map01, navigation, collision, vision, engine, package or project settings changes.

## Surface improvement

Five new deterministic 1024x1024 local color maps derived from already verified Poly Haven CC0 photographs in ART06. A wider 3x3 tiled base, periodic macro-noise, mottling, restrained rain streaks, stains, varied paver regions and dry grass/earth color create more natural variation across the RTS view instead of uniformly gray surfaces. Material texture scale 1/3 with mipmaps and compressed 1024 maps, existing normal/roughness source textures retained. Five JPEGs total 1,436,725 bytes on disk, not GPU memory. Separate six replacement materials (wall and dark wall share variant), one repair surface clone; no new external assets. Source-to-output relationships and official prior CC0 provenance in weathering_provenance.json and Docs/Art/TFART06/cc0_provenance.json. Generator: ArtPipeline/TF-ART-12/generate_weathering.py.

Targeted original environment details: existing warehouse exterior window/lintel/sill trim and rooftop maintenance cover/vent located on existing roof, preserving original broken opening; irregular plaza repair patches, broken kerb fragments with dirt encroachment and two abandoned timber pallets. These are scenic visual geometry only. Added to four existing spatial cell batches, no new renderer.

## Measured structure

| Metric | ART11 | ART12 |
|---|---:|---:|
| Static mesh renderers | 44 | 44 |
| Static triangles | 62,184 | 62,800 |
| Static material submeshes | 137 | 144 |
| Distinct static materials | 30 | 31 |

Geometry +616 triangles (+0.99%); submeshes +7, distinct materials +1, unchanged renderer count. Same existing character art/LOD and light options. These are structural metrics, not hardware draw calls or FPS.

## Actual proof

Real Unity URP Radeon RX570 D3D11 1920x1080 offscreen captures, matched camera/pose/lighting and shader warm-up. Reviewed visually:
- ART11_Day.png / ART12_Day.png and ART11_Dusk.png / ART12_Dusk.png, matched normal RTS high-angle
- ART11_Warehouse.png / ART12_Warehouse.png, same translated camera showing complete facade and rooftop details.

Revised larger-scale pavement/ground variation visibly separates walkways and yard, asphalt surface grain is particularly visible at dusk, existing roof/facade surfaces and opening retain dark industrial tones with a few more detailed silhouette elements. Final original art direction remains prototype, not the target full-map finished reference quality. Detailed building and landscape modules for an entire real production map are not created here.

## Use and verification

Open Assets/TaskForce/Art/TFART12/TFART12_Preview.unity inside graphics checkout, enter Play. Task Force/Art/Build TF-ART-12 surface polish rebuilds; Capture12.Capture generates matching output. All 14 art PlayMode tests passed (27.059s). Actual targeted regression verifies material textures (1024 mipmapped, normal map still bound), exact static counts, alpha foliage, prior ART11 shelter paint/roof, four batched meshes, lighting/gear/hood/LOD independence. Existing source assets and licenses remain. No gameplay or develop branch modifications. No new desktop GPU timing attempted; prior hidden player fixtures returned zero GPU timing samples, and visible desktop permission/state not established. No actual FPS, VRAM or 2,500-enemy extrapolation.
