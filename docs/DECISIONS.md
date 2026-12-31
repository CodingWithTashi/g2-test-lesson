# Decisions

| # | Date | Decision | Why |
|---|---|---|---|
| 1 | 2026-12-31 | Engine stays Unity until the owner chooses otherwise. | Unity's sites are blocked on the cloud machine. The brief forbids a silent switch. |
| 2 | 2026-12-31 | Simulation, observation and scoring are plain C# in `Assets/G2/Core`, with no engine reference. | Testable in seconds without a licence, deterministic, and identical on Android and iOS. |
| 3 | 2026-12-31 | Fixed 50 Hz step for the core. | Same input gives the same score every time, whatever the phone's frame rate. |
| 4 | 2026-12-31 | A short tap on a shoulder target looks to the side (about 60 degrees). A hold turns to the shoulder (about 100 degrees). | The brief has five look targets, but at a stop sign the player must also look left and right along the cross street. This needs no extra buttons. |
| 5 | 2026-12-31 | Data lives in `Assets/G2/Resources/Data/`, not `/Data/`. | Unity can load it the same way on Android and iOS. |
| 6 | 2026-12-31 | Confidence has four levels. Handbook numbers written for the full G test are marked `official_g_test`. | MTO publishes no G2 rubric, so the game should not imply one. |
| 7 | 2026-12-31 | Missing signal and stopping past the line are scored as major. Missed mirror and missed look are minor. | The brief's lists do not cover them. All are game estimates. |
| 8 | 2026-12-31 | Local streets off Eringate Dr use 30 km/h. | City of Toronto By-law 1405-2025. The older guides pre-date it. Still to be confirmed on the street. |
| 9 | 2026-12-31 | Parallel parking teaches "60 cm at least, about 1 m is comfortable". | Two handbook chapters give different numbers. |
| 10 | 2026-12-31 | Owner chose "Unity in a cloud environment". The environment is "G2 Ready (Unity)". | Decision card. Godot stays the fallback and needs the owner's yes. |
| 11 | 2026-12-31 | Prove the Unity licence before writing any Unity code. | Unity's manual says Personal can only be activated in Unity Hub. If it fails here, the Unity work moves to the owner's computer. |
| 12 | 2026-12-31 | The project lives in the public repository `g2-test-lesson`. | Owner's choice on a decision card. |
| 13 | 2026-12-31 | The street, screens and sounds are built in code from the map data. Only cars, cabin, houses and trees come from Blender. | What the player sees is exactly what the scoring judges, and everything rebuilds from text files. |
| 14 | 2026-12-31 | Mirrors are real 3D mirrors. The touch targets sit at the thumbs, not on the mirrors. | From the driver's seat the right mirror is about 60 degrees to the side, so it is off screen until the head turns. |
| 15 | 2026-12-31 | Releasing a pedal coasts at once. Only a look within 0.3 s brings the pedal back, for up to 1 s. | A plain hold would delay every brake release. |
| 16 | 2026-12-31 | Prompts come from `Coach` in the core, separate from scoring. | They can be tested, and prompts can never change a score. |
