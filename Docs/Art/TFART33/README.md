# TF-ART-33 — Class wardrobe readability

Original, art-only Noah and Alex appearance candidates; not game class abilities, equipment stats or production integration. Ethan (ART20/26) and Claire (ART19/25/26) remain unchanged.

- Noah: a muted khaki/olive textile and hood-only compact silhouette in the default art preview. The existing removable outer shell modules remain available as visual choices; their absence is not a gameplay armor decision.
- Alex: slate/charcoal textile, subdued rust-toned decorative cloth panels, existing cap and hood, fuller removable outer layer.
- Reuse existing artist-authored ART21/22/26 textures, baked jacket normal/material, meshes, existing cosmetic groups and exact 53-bone male rig. Eight original tint material variants for each class; no duplicate meshes or textures, no external asset acquisition. Existing material surfaces provide the color/panel identity; there is no new standalone insignia artwork or real communications gear.
- Two generic actors are replaced only in a cloned ART32 preview; original Ethan/Claire plus prior creatures and environment are preserved. Both new actors use the exact existing CMU clips and ART32 presentation transition component. No changes to movement simulation or approved character bodies.

## Actual Unity RX570 offscreen results

`Squad_Quarter.png`, `Squad_RTS_Comparison.png`, `Squad_Walk.png`: left to right Ethan, Noah, Alex, Claire. `Squad_RTS_World.png` shows the existing environment with all 11 actors. Rendered on the local Radeon RX 570 via URP RenderTexture in batch mode; no visible game/player window. Actual class readability is apparent in matched near/high-camera views, but this is a wardrobe variant prototype rather than finished individually sculpted characters. At extreme zoom or low-light, separate UI identity cues will still be needed. The still walking frame and exact clip reuse are not a new locomotion quality proof.

See `wardrobe_metrics.txt` for measured visible mesh counts. Noah 18,202 near / 8,189 far triangles, 2 visible skinned renderers, 21 materials; Alex 20,426 near / 9,733 far, 3 skinned renderers, 24 materials. Both 53 bones; all near/far mesh references are shared with approved Ethan. Static environment 44 renderers, 67,775 triangles, 11 actors; no FPS or GPU time inference from offscreen rendering.

Rebuild using `TaskForce.Art.CompareBodies.BuildWardrobes33.Build`; capture `TaskForce.Art.CompareBodies.Capture17.CaptureWardrobes33`; run existing TaskForce.Art PlayMode tests including Art33. No changes to engine, gameplay, Map01 production or other branches.
