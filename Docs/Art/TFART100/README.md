# ART100 — Support action visual-phase handoff (candidate only)

CORE40E supplies the conceptual start / approach / progress / cancel / completion-once event contract. These labels are semantic, not verified API signatures; this art document has no C# changes, event listeners or game rules. The confirmed in-game support-action durations LV1–4 are 4 / 3 / 2 / 1.5 seconds. The existing ART84/85 two-avatar clip is an independent art sequence (1–141 at 30fps = 4.667 seconds from first to last frame). Read-only Blender evaluation of every frame confirms source pose timing, three existing gold strokes and no accent above visual scale 0.01 until frames 120–135 (3.967–4.467s). ART85 changed materials, not poses. Existing ART84 actual renders reused in review sheet; no new renders/video or claims of clinical procedure.

| Source segment | Frames | Elapsed source interval | Reuse concept |
|---|---:|---|---|
| Approach | 1–25 | 0–0.80s | Ordinary pre-action approach reference; duration dictated by actual gameplay approach, not this staged translation |
| Claire lower | 25–59 | 0.80–1.93s | Ordinary body lowering; frame 51–53 is a candidate cut before ally begins rising; no authored loop yet |
| Ethan rise | 55–113 | 1.80–3.73s | Completion-only cosmetic transition reference |
| Claire recovery | 90–126 | 2.97–4.17s | Exit pose reference |
| Gold success accent | 120–135 | 3.97–4.47s | Only on one confirmed success, and after visible rise; hidden on cancel or while pending |

Important: the source phases overlap. Replaying or uniformly speeding the whole sequence would show the ally rising while the actual game action is still pending, so **do not bind the entire source clip**. Separate neutral prep/hold and completion/exit clips must be authored or validated, using original source poses; the current clip does not contain a seamless stationary hold before ally rise. Actual approach movement stays independent (no baked actor translation applied to real gameplay).

## Conceptual staging by authoritative action event

- Start / approach: ordinary movement visual; no success accent. Approach duration excluded from the proposed progress composition; actual event boundaries must be checked against the implemented contract.
- Progress: only Claire lowering toward an ordinary resting pose; ally remains in its correct current game state. A neutral held or subtle idle pose candidate (frame 51–53 reference) requires loop/transition validation. The closed stylized pouch is optional visual dressing, not a real procedure or prerequisite.
- Completion once: only after confirmed success, permit ally's ordinary rising visual and Claire recovery; the existing restrained gold accent can play once after the visible rise, as requested by director. This is a cosmetic tail; never delay gameplay completion/state. If actual game state changes again, visuals must yield to authoritative state. No gameplay timing changes.
- Cancel: release the held visual into ordinary idle/appropriate actual state, no ally rise and no gold. A separate cancellation transition and compatibility are pending. The art does not decide which gameplay result occurred.

## Duration fit (arithmetic only; not validated animation timing)

A source preparation excerpt 25–53 spans 28 frames / 0.933 seconds. For planning only, under the assumption that preparation begins with progress, nominal remaining interval before authoritative completion would be 3.067 / 2.067 / 1.067 / 0.567s. Hold is variable, not a stretched full clip. The body recovery / ally rise / success accent may be a cosmetic tail only if they do not conflict with new gameplay state or inputs.

| LV | Game-confirmed duration | Example remaining after prep | Status |
|---|---:|---:|---|
| 1 | 4s | 3.067s | Candidate composition; separate hold/exit pending |
| 2 | 3s | 2.067s | Candidate composition; separate hold/exit pending |
| 3 | 2s | 1.067s | Candidate composition; separate hold/exit pending |
| 4 | 1.5s | 0.567s | Pending natural-fit verification; do not speed full motion |

The ART82 rig-only Claire clip already has matching offline transfer data but Unity binding is still blocked. Later disposable verification must observe actual event ordering, no false success on cancel/repeated events, source and candidate bone path identity, neutral root motion, stable hold and transition seams, actual animation state blend, and no stale visual across subsequent state changes. Results not yet measured. No production merge, no actual in-game level timing, and no Unity renderer used. Source and original frames remain unchanged.
