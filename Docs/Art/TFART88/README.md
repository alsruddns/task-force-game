# ART88 — Ambient field-support visual candidate

Cloned ART87 (commit 88fcb106, SHA-256 aa7b4b9c883f1db890b9cad3b2b560107a96771fba094fb5fb3f9050a3554343). The original lamp and campfire meshes retain their vertex/polygon hashes; the field-aid mesh remains present but hidden. No changes to ART87.

Optional visual-only decorations are two flat soft color gradients (not physical lights) and five tiny animated decorative motes, 104 added triangles and three added overlay materials; total displayed mesh triangles 754, compared with the 650-triangle original pair. Three source material graphs are copied for animated emissive accents. No image dependencies or additional scene lights. The 2-second 24 fps authored cycle uses 3/6/6 lamp/outer/inner emissive keyframes and 13 sampled transform keys per mote property (not simulated particles or functional fire/electricity). Static fallback is the unchanged ART87 pair and no overlays or animation, shown in a matched night comparison.

Four final 720×440 high-view renders: day standard, night static, night subtle and brighter phases, all matched camera. First draft corrected to a UV soft gradient and slightly brighter night studio; only final renders delivered. Cloud Blender 4.3.2 Cycles CPU two threads, 16 samples. Source reopen checks test base mesh hashes, optional object count, light count, dependency absence and sample changes/loop endpoints. No video: small ambient changes are better compared through the matched cuts and source keys, not presented as verified continuous motion.

Visual-only independent candidate. No real-world device, fire model, construction or clinical operation; no actual Unity effects, frame rate, game lighting, placement or runtime compatibility claim. User PC not used for rendering.
