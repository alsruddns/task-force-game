# TF-ART-24 — original abandoned civilian props & vegetation

Source: TfArt24Build.Build, ArtPipeline/TF-ART-24/make_paint.py, Capture17.CaptureVehicles24. Isolated TFART24_Preview.unity cloned from ART23; prior scene, production Map01/gameplay, all actor rigs, equipment, gait and LOD untouched.

* Replaced two earlier box-like scenery vans with original civilian silhouettes, lower compact and taller cargo van. New shaped body lofts, visible wheel openings, closed tire rings, decorative hubs, opaque front/rear/side glazing, bumper and light shape, cosmetic only (no vehicle controls or functional design). Original 1024px faded paint albedo, normal and roughness/smoothness mask; CC0 scanned steel source from verified ART06 ledger, transformed locally without gate pattern. Matte tire surface and separate glass/trim contrast.
* Three distinctive trees at the kiosk, variable trunk/branch proportions and canopy density/height/colour, cutout leaf cards using existing licensed CC0 foliage material, local leaf-litter and ground vegetation transitions. Other trees remain prior models. Original local geometry; no third-party model or purchased assets.
* Both original body prop silhouettes visible in the matched high-quarter street view. One closer vehicle and one closer vegetation matched comparison. Vehicle still obviously low-poly at close distance; foliage is card-based with visible leaves at close inspection. No claim of final reference-quality style or real FPS.
* The builder trims only targeted existing material triangles inside scenic spatial regions; combines additions in existing batches and rejects budget regressions. Empty source material submeshes skipped before combining, avoiding material index mismatch found and corrected in earlier render. Fixed face normals, opaque windshield placement and original paint; final actual render inspected.
* Actual Unity URP 1920x1080 offscreen D3D11 on the local Radeon RX570. Hidden BelowNormal only, no user desktop or game window access. No gameplay/nav/production integration.

Measured static environment: 44 -> 44 renderers, 64,396 -> 67,506 triangles (+4.83%), 152 -> 167 submeshes, 34 -> 39 materials, 11 existing actors. Removed 5,954 old triangles; created 3,640 vehicle and 5,424 vegetation triangles. Separate feature/graphics only.

Actual complete Unity art PlayMode regression: 27/27 passed, test verifies nonempty mesh submesh mapping, new texture/map bindings, foliage cutout, lighting/equipment and LOD.
