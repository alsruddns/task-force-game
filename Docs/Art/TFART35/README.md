# TF-ART-35 — Nine representative character wardrobe prototypes

Original, non-functional character clothing variation. Victor and Logan use the approved male base, Raven the approved female base. Each uses the exact native 53-bone rig, original ordinary CMU locomotion clips and ART32 presentation-only visual transitions. No body proportion, movement, combat, weapon or functional equipment development.

- Victor: subdued earth/umber palette, diagonal jacket yoke and low folded decorative fabric cowl.
- Logan: charcoal/slate jacket with opposing diagonal cuts, lighter lower sleeve and asymmetric woven shoulder drape. Existing outer shell remains removable.
- Raven: subdued cool slate/plum fitted jacket, tapered asymmetrical scarf and original hood cosmetic. Claire's previously authored medical pouch/diamond topology is removed only from Raven's derived base and optional outer-shell meshes; original vertices, weights, UVs and bind matrices remain. Arm bands are neutral decorative colors, not medical insignia.
- Tailored surface cuts use real split triangles, with interpolation of original skin/normal/tangent/UV data. Surface drape geometry follows the existing jacket and shares local skin weights. No additional rig, renderer, external models/textures, or paid assets. Existing garment/hood/boot textures are reused.
- Dedicated cloned TFART35 roster scene contains all nine representative class appearance prototypes. The earlier ART34 environment/creature scene and other art remain untouched. Static landscape geometry is unchanged; the nine-character scene is a visual proof, not production Map01.

## Actual rendered images and verification

`Nine_Quarter.png`, `Nine_RTS.png`: left to right Ethan, Claire, Noah, Alex, Marcus, Owen, Victor, Logan, Raven. `Trio_Detail.png`, `Trio_Jog.png`: Victor, Logan, Raven. Unity URP RenderTexture on RX570, background batch only. The images are actual game-engine art renders, not generated concepts or production gameplay footage.

Visible near/far triangle counts are in `wardrobe_metrics.txt`. The new three stay near 19–22k near, 8.6–10.2k far, with 2–3 visible skinned renderers and 53 bones. Full regression confirms original body/UV/weight/bind data and existing ordinary locomotion references; no live FPS inference. At extreme RTS zoom, identity UI remains important. This is a first cohesive nine-character visual roster prototype; full independent final clothing, faces and per-class visual review remain subsequent art tasks.

Rebuild with `TaskForce.Art.CompareBodies.BuildWardrobes34.BuildLineup35`; capture with `TaskForce.Art.CompareBodies.Capture17.CaptureLineup35`; original procedural source in `BuildWardrobes34.cs`. Existing approved production code and develop branch are unchanged.
