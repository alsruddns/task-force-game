# TF-ART-43 — original noncombat UI icon system

Art fixture: `Game/Assets/TaskForce/Art/TFART43/TFART43_Preview.unity`. No integration with production HUD, inventory, values, pointer input or game systems. Inherits the existing ART36 city look as the actual 3D background; values/labels are illustrative static English placeholders. Camera-rendered standard UGUI Native Canvas; all icon RawImages share one texture and non-interactive raycast-disabled graphics.

## Original visual vocabulary
16 independent silhouettes: health (heart), energy (bolt), stamina (boot), clock, clear (sun), fog, snow, rain, inventory, campfire, recovery bottle, settings (closed gear), save, map, journal, sound. No protected medical symbol, brand or external icon. Color is an accent only; shape, text and numeric labels are independently distinguishable. Revised snow from first confusing triangle-shape to a branching six-arm snowflake; closed gear from radial spokes to prevent sun/gear confusion. Full grayscale catalog checks at 24/32/48px. Dark palette preferred for actual RTS; light palette is optional visual contrast proof, with darkened status accents. No formal disability-specific usability assessment.

## Reuse and budget
- `ArtPipeline/TF-ART-43/build_icons.py`: self-contained original path/primitive source; Pillow antialiases 4×, downsamples 256×256, original RGBA.
- `IconAtlas.png`: 4×4 grid of 64px padded cells, common white-alpha artwork, tint at Unity UI.
- `Art43HudPreview.IconIds` gives stable names and `Uv(id)` maps to normalized bottom-left UV rect; unknown returns null.
- Bilinear / clamp, no mipmaps, uncompressed default platform. 256×256×4 = 262,144 bytes = 256 KiB raw RGBA32 allocation estimate (no mip chain; excludes Unity object overhead); no individual textures or duplicated palette art. Catalog: 48 textured glyph elements referencing same atlas. HUD: 13 glyph elements. Draw calls and end-to-end performance are not claimed.
- Shared preview layout leaves actual RTS field clear. 1920×1080 and 960×720 validated; smaller unsupported screen sizes and localized fonts/labels need eventual production checks. This is a visual proposal, not an accepted change to the existing production UI.

## Actual captures
Unity D3D11 / Radeon RX 570 offscreen 1920×1080 HUD and 960×720 both palettes, with actual 960×720 dark/light catalog of all three native sizes. `Icon_Comparison.jpg` and `HUD_Comparison.jpg` are composed from those exact captures. FHD actual `HUD_FHD.png`. No game window or desktop interaction, no FPS claim.

Full art PlayMode regression 46/46 passed (TestResults/TFART43.xml): 16 unique normalized UV cells, 48 native-size catalog examples, single shared atlas, 13 HUD glyphs, both palettes and reference sizes verified.
