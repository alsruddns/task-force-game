# TF-ART-46 — original woodland edge district candidate

Separate ART38 district study clone, `Game/Assets/TaskForce/Art/TFART46/TFART46_Preview.unity`. No production Map01 layout, game camera, path, colliders, terrain/vision, navigation or gameplay changed. The curved dirt trail, understory and landscape color are unapproved aesthetic candidates. Original ART38 geographic layer (including already schematic street ribbons), other district modules, cabin and outside groves preserved. No new real-world purpose or simulation. The surrounding square composition is still visibly schematic at district scale, and the forest is an open wooded edge rather than a final dense forest biome.

## Original geometry and material
Three original ART24 tree models were extracted from the existing baked environment mesh (1,735 / 1,719 / 1,691 source triangles); their original leaf textures, original shape data and materials were retained. 32 varied scale/yaw scenic trees in the isolated forest lot; six retain full source foliage/branches, other repetitions selectively retain source leaf cards and use simplified original trunks/branches. Low uses selective original leaf cards plus simplified stems, not enlarged texture cards. The reduced canopy is intentionally sparse; review LOD transition before eventual integration.
Original generated 1024×1024 moss/soil landscape texture includes an irregular dirt trail, color variation and illustrative dark contact patches under trees (not an actual shadow simulation). Small leaf-card understory/dry logs/angular rocks with original geometry; shared existing bark/leaf materials and original material tints. Original cabin geometry copied from baseline near/far. Visual clearance from inherited scene street ribbon avoids most tree trunks/props crossing the roads; some canopy edges naturally overlap seen from above. No gameplay route or approved path inferred.

The first 48,577-triangle standard attempt was rejected as too expensive and overly bright with props crossing visible streets, and 983-triangle low attempt had oversized unnatural leaf cards. Final changes reduced standard geometry 46.2%, improved foliage shape, darker ground, roadside placement and retained lower-detail leaf silhouettes.

| Forest-only mesh | Near tris | Lower tris | Material slots near/lower |
| --- | ---: | ---: | ---: |
| ART38 old | 2,440 | 2,028 | 8/6 |
| ART46 revised | 26,155 | 4,854 | 11/8 |

Standard revised is much heavier than schematic original; lower is 81.4% fewer triangles than revised standard but still 2.39× the old lower. Exactly one forest renderer replaced; entire art composition 17 static renderer objects unchanged. Other regions' fixed/reduced materials and meshes unaffected. This is not a frame-time, GPU-memory or FPS result; actual alpha-overdraw and final world streaming/LOD are not assessed. No additional external material, model or package.

## Proof
Actual Radeon RX570 D3D11 Unity offscreen matched-camera 1920×1080 RTS/near before and after, and revised lower/dusk. `Forest_Comparison.jpg` composes those exact screenshots. Native scene controller allows reversible original/revised/lower and reuses original district panel; original overview remains available. New forest is an isolated representative art candidate, not a change to actual Map01 or production layout. All work background and hidden.

Full art PlayMode 49/49 passed (TestResults/TFART46.xml), new test verifies one reversible forest renderer, exact existing near/far counts and revised budgets, unchanged other district mesh refs and 17 renderer count, no colliders.
