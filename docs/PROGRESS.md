# Progress

Last updated 2026-12-31.

## Done
- Spec saved. Rules and route data written, with sources read on 2026-12-31. `docs/RULES.md` and `docs/ROUTE_SIGN_CHECKLIST.md` are generated from them.
- UX plan written and reviewed on paper.
- C# core: car, traffic, observation engine, turn, stop and lane-change judging, scoring, replay clips, 19 kinds of scripted mistake.
- `dotnet test core-tests` passes on .NET 8, on Linux.

## Waiting for the owner
- Select "G2 Ready (Unity)" in Project settings. New threads then run in it.
- Whether to create a private GitHub repository `g2-ready`. Not answered yet. Do not create it without a yes.

## Next: start here in the new environment
1. Restore: `git clone /mnt/project-files/g2ready/g2ready.bundle g2ready`, then `dotnet test core-tests` (34 tests).
2. Install the Unity CLI and check that sign-in and the licence work **before anything else**.
   - The browser sign-in may return to `localhost`, which the owner's browser cannot reach on a cloud machine. Not tested.
   - Service accounts have no Personal licence, according to the unity-cli-actions README.
   - Never ask for the Unity password in chat. If the licence cannot be activated, stop and offer the owner's computer, then Godot 4.
3. Install the newest Unity 6.3 LTS with Android support (SDK, NDK r27c, JDK 17).
4. Phase 0: Unity project at the repo root, `Builder.BuildAndroid`, empty APK. No emulator can run without `/dev/kvm`, so the owner's phone is the first real test. Say so.
5. Phase 1: draw the practice block from `maps/block.json`, touch controls, three mirrors, debrief with replay. Inspect screenshots from a Linux player or the editor under Xvfb.
6. Measure mirror cost on the phone before any large map. Compare control layouts A and B.
7. After each step, commit and refresh the bundle in `/mnt/project-files/g2ready/`.

## Known issues
- No Unity code exists yet. No APK exists. Nothing has run on a phone or inside Unity.
- The core covers one stop sign, one right turn and one lane change. Signals, left turns, all-way stops, pedestrians and parking are not written.
- Every scoring threshold marked `game_estimate` in RULES.md needs tuning with real players.
- The core has no crash physics: a wheel past the curb is recorded, but the car is not pushed back.
- Official pages were read through a text extractor that summarises. Compare the wording with the live pages before release.
