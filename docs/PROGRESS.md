# Progress

Last updated 2027-01-01.

## Done
- Spec saved. Rules and route data written, with sources read on 2026-12-31. `docs/RULES.md` and `docs/ROUTE_SIGN_CHECKLIST.md` are generated from them.
- UX plan written and reviewed on paper.
- C# core: car, traffic, observation engine, turn, stop and lane-change judging, scoring, replay clips, 19 kinds of scripted mistake.
- `dotnet test core-tests` passes on .NET 8, on Linux.

- Unity Personal licence is active on the cloud machine (owner accepted the terms and signed in on 2026-12-31). A new machine needs both again.
- **Phase 0 done:** one command builds the APK. Not opened on a device yet.
- **Phase 1 built, waiting for the owner's feedback on the controls.** `G2Ready-v0.1.0.apk`, 37 MB, ARM64, API 26 to 36, no device permissions. One block: stop sign, right turn, lane change, debrief with replay. Controls A and B, voice, large text, watch, guided and alone modes.
- **v0.2.0: look and feel rebuilt**, after the owner called v0.1 very bad. New cars, cabin, houses, trees, textures, sky, reflections, colour grading, icon controls, engine and traffic sound, body movement, home screen with the car, automatic picture detail, frame rate display.
- **v0.3.0: easy driving**, after the owner said v0.2 was playable but not smooth or easy, and that touching things did nothing. The car steers itself by default, speed holds, brake stops at the line, lane change is one button. Solid obstacles and a crash ending. Three camera views. Lighter picture settings on phones.
- Owner installed v0.1.0 on an Android phone, so it opens and runs there. No details yet.

## Tested, and how
- 42 core tests (`dotnet test core-tests`), including easy driving and hitting an object.
- Desktop copy of the same game on Linux: a scripted driver ran from start to debrief at 20:9 (`-g2shots=<dir> -g2dpi=280`) and the pictures were inspected, last for v0.3.0 (`-g2level=2` shows a phone's lower detail step; `-g2views=<dir>` shows the other views and a crash). The first seconds were also checked at 4:3 with large text and Controls B (`-g2b`).
- Thumb controls with synthetic fingers (`-g2touch`): easy and manual driving, both look layouts, and one whole easy drive by touch (stop at the line, turn, lane change).
- **Not tested:** v0.3.0 on any phone. Frame rate, the automatic detail steps, heat, real thumbs, phone voice, touch feedback, notches, calls and app switching, sound (this machine has no audio device).

## Waiting for the owner
- Try v0.3.0, switch "Frame rate" on, and report the numbers, the phone model and what still feels wrong.

## Next
1. Fix what the feedback shows. Choose Controls A or B.
2. Measure lane-keeping error and missed looks for A and B, as the brief asks. Not done yet.
3. Then Phase 2, starting with lessons 0 to 4.

## Building on the cloud machine
- `Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod Builder.BuildAndroid` under `xvfb-run`. Output is `Builds/G2Ready.apk`. `-buildTarget Linux64 -executeMethod Builder.BuildLinux` makes the desktop copy. After every Android build, check the permissions with `aapt2 dump badging`.
- The first native compile takes about 10 minutes. Later ones take 1 to 2.
- `unity license` needs `<editor>/Data/Resources/Licensing/Client` on PATH, because the CLI cannot download its own copy.
- Gradle needs the proxy and trust store in `~/.gradle/gradle.properties`, and Maven Central swapped for `https://maven-central.storage-download.googleapis.com/maven2` in `~/.gradle/init.d/`, because Central answers 429 here.
- The APK is signed with this machine's debug key. An APK from another machine will not install over it, so uninstall first. A fixed release key is a Phase 6 job and needs the owner.

## Known issues
- The street map is still one block. Driveways cross the curb without a lowered edge.
- Joined meshes and textures need more memory than v0.1. Not measured on a phone.
- The core covers one stop sign, one right turn and one lane change. Signals, left turns, all-way stops, pedestrians and parking are not written.
- Every scoring threshold marked `game_estimate` in RULES.md needs tuning with real players.
- The core has no crash physics: a wheel past the curb is recorded, but the car is not pushed back.
- Official pages were read through a text extractor that summarises. Compare the wording with the live pages before release.
