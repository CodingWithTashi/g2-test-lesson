# Progress

Last updated 2026-12-31.

## Done
- Spec saved. Rules and route data written, with sources read on 2026-12-31. `docs/RULES.md` and `docs/ROUTE_SIGN_CHECKLIST.md` are generated from them.
- UX plan written and reviewed on paper.
- C# core: car, traffic, observation engine, turn, stop and lane-change judging, scoring, replay clips, 19 kinds of scripted mistake.
- `dotnet test core-tests` passes on .NET 8, on Linux.

## Waiting for the owner
- Where to build. Unity's download and licence sites are blocked on the cloud machine.
- Whether to create a private GitHub repository.

## Next
1. Phase 0: Unity project, `Builder.BuildAndroid`, empty APK on a phone.
2. Phase 1: draw the practice block from `maps/block.json`, touch controls, three mirrors, debrief with replay.
3. Measure mirror cost on the phone before any large map.
4. Compare control layouts A and B.

## Known issues
- No Unity code exists yet. No APK exists. Nothing has run on a phone or inside Unity.
- The core covers one stop sign, one right turn and one lane change. Signals, left turns, all-way stops, pedestrians and parking are not written.
- Every scoring threshold marked `game_estimate` in RULES.md needs tuning with real players.
- The core has no crash physics: a wheel past the curb is recorded, but the car is not pushed back.
- Official pages were read through a text extractor that summarises. Compare the wording with the live pages before release.
