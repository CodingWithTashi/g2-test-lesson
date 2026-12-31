# Progress

Last updated 2026-12-31.

## Done
- Spec saved. Rules and route data written, with sources read on 2026-12-31. `docs/RULES.md` and `docs/ROUTE_SIGN_CHECKLIST.md` are generated from them.
- UX plan written and reviewed on paper.
- C# core: car, traffic, observation engine, turn, stop and lane-change judging, scoring, replay clips, 19 kinds of scripted mistake.
- `dotnet test core-tests` passes on .NET 8, on Linux.

- Unity side written: street, cabin, three mirrors, touch controls A and B, prompts, sound, voice, debrief with replay, builder. **It compiles against Unity's libraries but has never run.**
- Unity 6.3 LTS (6000.3.31f1) installs on the cloud machine with the Unity CLI. Android support is not installed yet.

## Waiting for the owner
- Accept the Unity Personal, Unity Editor and Android SDK terms (decision card).
- Sign in to Unity. `unity auth login --insecure-storage` prints a link that works from any device for about 10 minutes, so send it only when the owner is ready.

## Next
1. After the owner accepts: put `<editor>/Data/Resources/Licensing/Client` on PATH (the CLI cannot download its own copy, that host is blocked), then `unity license activate --personal --accept-eula`, `unity terms accept 6000.3.31f1 --yes`, `unity install-modules` for Android with child modules.
2. Run `Builder.BuildLinux`, then the player under Xvfb with `-g2shots=<dir> -g2dpi=420`. Inspect every picture and fix what looks wrong.
3. Run `Builder.BuildAndroid`. No emulator can run without `/dev/kvm`, so the owner's phone is the first real test. Say so.
4. Send the APK and wait for feedback on the controls. Compare layouts A and B, and measure mirror cost on the phone.

## Known issues
- No APK exists. Nothing has run on a phone or inside Unity.
- The core covers one stop sign, one right turn and one lane change. Signals, left turns, all-way stops, pedestrians and parking are not written.
- Every scoring threshold marked `game_estimate` in RULES.md needs tuning with real players.
- The core has no crash physics: a wheel past the curb is recorded, but the car is not pushed back.
- Official pages were read through a text extractor that summarises. Compare the wording with the live pages before release.
