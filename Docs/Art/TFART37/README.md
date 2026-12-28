# ART37 — North Clinic interior cutaway

Original standalone visual annex, cloned from the ART36 look fixture. A two-storey civic clinic interior includes reception, waiting benches, exam furniture, desks, stair flight, rail and a true rectangular opening through the upper deck. Exterior, upper-floor cutaway and lower-floor cutaway are manually selectable visual groups, with optional night lighting and a reduced geometric preset. No room navigation, physics colliders, structural simulation, visibility or gameplay rules are implemented. This is not production Map01.

The camera looks from the northeast so the older clinic roof does not obscure the annex. ART36 color, materials and low-spec lighting remain unchanged. The two human figures positioned in the lobby and entrance demonstrate scale, not movement between floors.

| Mode | Static annex renderers | Near triangles | Reduced triangles |
|---|---:|---:|---:|
| Exterior | 6 | 8844 | 5952 |
| Upper cutaway | 4 | 7092 | 4752 |
| Lower cutaway | 2 | 2976 | 2024 |

Existing environment: 44 static renderers / 67,775 triangles, 11 character/creature previews. One optional unshadowed warm light can illuminate the currently displayed floor at night; neither extra light runs in exterior/day mode. Reduced annex geometry is 32.7% smaller. These are structural counts, not measured frame-rate figures.

All additional architecture, signs, and vinyl material are original procedural artwork. Prior ART30/36 materials are reused under their existing recorded provenance. Build with `TaskForce.Art.SurfacePolish.TfArt37Build.Build` in the separate feature/graphics project. See `geometry_metrics.txt` and the actual D3D11 Unity offscreen images. The cutaway is an art visualization, not an automatic roof or visibility mechanic. Close furniture remains a modular prototype, not final production interiors.
