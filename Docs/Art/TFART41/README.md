# ART41 — Standalone textile appearance swap

Art-only selection demo, based on the approved nine-actor ART35 roster. Existing character body proportions, 53-bone rigs, native CMU locomotion, original outfits and other art assets remain unchanged. No item database, inventory logic, gameplay statistics, equipment function or production integration.

| Appearance ID | Pure visual meaning |
|---|---|
| appearance.basic | Restore exact original class mesh/materials and previously selected decorative wardrobe layer |
| appearance.light-jacket | Replace the original upper cloth surface with a slim light textile jacket |
| appearance.padded-jacket | Replace the original upper cloth surface with a longer, softly expanded padded textile jacket |
| head.default | Keep the original class headwear configuration |
| head.hood | Existing opaque hood visual |
| head.cloth-cap | Existing approved cap surface independent of the selected textile jacket; hood stays visible |
| satchel true/false | Original decorative canvas bag independently shown/hidden (avoid duplicate original Owen bag) |

Unknown style/head ID returns false and selects original appearance/default head. The scene is a future visual binding proof, not an actual item-to-appearance integration. Approved character-specific material palettes remain distinct. Clothing-specific drapes, satchel pieces, sleeve/yoke panels are excluded from alternative layers where the original geometry is replaced; original basic mode restores the exact previous visual. Basic may already include its original decorative cap and does not duplicate it.

Two body templates share jacket-only geometry across the nine actors: male and female light/padded near/far meshes, two cap and two satchel near/far sets. The compact noncoat meshes retain all included original coordinates, UVs, weights and bind matrices; only replaced upper cloth triangles/coat-specific decorative pieces are excluded. Fourteen unique compact noncoat mesh assets: compatible actors share base mesh assets rather than duplicating full body per garment. Base, coat, cap and satchel use the existing bone transforms and same 53-index bind table. The former source meshes remain unchanged. Light/outer cloth deformation is coordinate-consistent at UV seams, padded volume and subtle front seams are original decorative geometry. All textures and bag/cap source geometry reuse previously recorded original art.

Existing ART35 environment: 44 renderers / 67,775 static triangles. Geometry metrics per actor and appearance in geometry_metrics.txt. Actual Unity RX570 offscreen images show the same actors in original/light/padded appearance plus hood and cap/satchel toggle; the silent 6s, 20fps walk clip samples the same original CMU animation without a new rig. The external comparison-route display is not gameplay movement. No live FPS claims; visible cloth fit remains a prototype, no exhaustive continuous garment collision guarantee.

Reproduce: Unity BuildWardrobes41.Build and Capture17.CaptureWardrobe41; PlayMode filter TaskForce.Art.
