> Saved from the owner's message of 2026-12-31. This is the source of truth. Do not edit it; record changes in DECISIONS.md.
>
> Owner's opening line: "I might need ios for later, so make sure it is cross platform while focus on android apk for now"

# Build "G2 Ready": an Ontario G2 road test trainer for Android

You are the lead developer, 3D artist, UX designer and driving-instruction designer on this project. Build a realistic first-person driving trainer that teaches the Ontario G2 road test, then examines the player on it. The test centre is Toronto Etobicoke DriveTest, 5555 Eglinton Ave W, Unit E120-124 (Centennial Park Plaza).

**Final deliverable:** an installable, tested Android APK, plus the full Unity project.

## 1. The goal, and what the game can honestly do

The player is a G1 driver. After finishing the game they should:

1. know every step of test day, so nothing surprises them;
2. run the right observation routine automatically (mirror, signal, shoulder check, act);
3. understand each manoeuvre well enough to do it in a real car after a few practice sessions;
4. know which mistakes fail a test and which only cost marks.

A phone can teach procedures, scanning, timing, rules and decisions. It cannot teach real pedal feel, steering effort or the size of a real car. Design around that:

- Put the most effort into observation, decisions and sequence. Do not claim to teach pedal feel.
- Never show "you will pass" or a pass probability. The top status is **"Ready for in-car practice"**.
- Include the Real Car Plan (section 9), because the last part of learning happens in a car.

When two features compete, choose the one that changes what the player does in a real car.

## 2. How to work

1. **Save this prompt first** as `docs/SPEC.md`. Create a short `CLAUDE.md` that points to it, and a `docs/PROGRESS.md` listing done, next and known issues. Update PROGRESS at the end of every phase so a new session can continue.
2. **Check the environment** before writing code: Unity, Android module, Unity licence, Blender, Git, adb, free disk space. Install what you can. Give me one single list of anything only I can do, such as signing in to Unity.
3. **Work in the phases in section 13.** Each phase ends with an APK I can install. Do not leave the first APK until the end.
4. **Make normal decisions yourself** and record them in `docs/DECISIONS.md`. Ask me only when blocked, or when a choice costs money.
5. **Look at your own work.** Capture screenshots from the running game at phone resolution, inspect them, and fix what looks wrong before calling anything done.
6. **Report honestly.** Say what you tested, how, and what you could not test. Never say a feature works if you have not run it.
7. Commit to Git after each working step. Never put passwords or signing keys in the repo or in chat.

## 3. Tools

| Job | Use |
|---|---|
| Game engine | **Unity 6.3 LTS or the newest installed Unity 6 LTS**, URP, C#, IL2CPP, ARM64 |
| Engine control | Official Unity CLI and Unity's Claude Code plugin; batch mode for builds |
| 3D models | **Blender**, driven by Python scripts (`blender -b -P script.py`) so every asset can be rebuilt. Blender MCP is optional |
| Input | Unity Input System, multi-touch, gamepad supported |
| Tests | Unity Test Framework, plus scripted drivers (section 14) |

Do not use Unreal Engine: its builds are heavier on mid-range phones, and Blueprint assets are binary and hard for you to edit. If Unity licensing cannot be solved on this machine, stop, tell me, and offer Godot 4 as the fallback. Do not switch silently.

Setup commands to try. Check current official docs if one fails:

```bash
curl -fsSL https://unity.com/install.sh | bash      # macOS/Linux
unity auth login                                    # I complete this in the browser
unity license activate
unity install <LTS version> -m android --child-modules
unity pipeline install
# inside Claude Code:
/plugin marketplace add Unity-Technologies/unity-agent-plugin
/plugin install unity@unity-agent-plugin
```

Build with a static `Builder.BuildAndroid` method, called through `unity build . --target Android --execute-method Builder.BuildAndroid`.

**Assets:** make them in Blender, or use CC0 sources such as Poly Haven, Kenney and Quaternius. Record each source and licence in `CREDITS.md`. Use no real car brands, no DriveTest or Ontario government logos, and no store logos.

## 4. Facts to build from

Store all rules and numbers in data files (`/Data/rules.json`, `/Data/route.json`), each with `value`, `source`, `checked_on` and `confidence`. Never hard-code them. Re-check official pages at the start if you have web access.

### 4a. Official (DriveTest and MTO Driver's Handbook, checked December 2026)

**Test day**
- Arrive 30 minutes early. Park, check in inside (usually at a self-serve kiosk), return to the car and wait.
- If the examiner has not reached the car 30 minutes after the appointment time, go back in to Counter A.
- Bring the current licence, the printed confirmation email, and glasses or contacts if needed.
- Phone, dash and action cameras must be disabled. If a built-in camera cannot be turned off, the driver must confirm verbally that it is not recording the cabin or examiner.
- No passengers or pets. The examiner cannot coach; questions are asked before starting.
- The G2 test is a city test of about 20 minutes. It includes parallel parking, a roadside stop, a three-point turn and residential driving.
- After a fail, wait at least 10 days before retaking it.

**Vehicle check**
- The examiner may ask the driver to operate signals, brake lights and similar items.
- These make the test out-of-order, with half the fee lost: faulty signals, brake lights, headlights or tail lights; faulty horn, speedometer, foot brake, doors or seat belts; missing mirror; badly cracked windshield; flat, temporary or defective tire; loose or missing plate; wipers, washer fluid or defroster not working when weather needs them.

**Driving criteria**

These come from the handbook's Level Two road test chapter, which is written for the full G test. Use them as the technique standard. MTO does not publish a detailed G2 marking rubric.

| Skill | Standard |
|---|---|
| Following distance | 2-3 seconds, more in bad conditions |
| Look ahead / mirrors | 12-15 seconds ahead; mirrors every 5-10 seconds |
| Any slowing or turn | Mirrors and blind spot, then signal, then slow |
| Stops | Full stop, no rolling. Behind the stop line; if none, the crosswalk; if none, the sidewalk edge; if none, the intersection edge |
| Waiting to turn left | Front wheels straight |
| Starting off | Look left, ahead, right; go within 4-5 seconds once safe |
| Turns | Finish in the matching lane; both hands on the wheel; no curb contact |
| Intersections | No lane change inside them |
| Lane change | Mirrors, signal, blind spot, match speed, move smoothly, centre, cancel signal |
| Curves | Brake before the curve, not in it |
| Roadside stop | Legal spot, about 150 m of clear view both ways, within about 30 cm of the curb, hazards on, Park, parking brake. To leave: mirrors, signal left, left blind spot |
| Parallel park | Stop at least 60 cm beside the parked car, look all around, reverse in, no curb or car contact, Park and parking brake |
| Three-point turn | Pull over within about 30 cm, observe, signal left, full left across, reverse once with full right, forward. No curb or shoulder contact |
| Hill parking | Uphill with curb: wheels left. Downhill with curb: wheels right. No curb: wheels right both ways |

Also verify and include Ontario rules for right turn on red, all-way stops, pedestrian crossovers and school crossings, school buses, emergency vehicles, school zones and cyclist passing distance.

### 4b. Not official: label it that way in the game

- **Pass mark:** no official point threshold is published. The game's scoring is its own estimate.
- **Route:** the examiner decides it, and it can change. Unofficial guides commonly describe this loop: plaza, Eglinton Ave W, Renforth Dr (school zone), Eringate Dr area for manoeuvres, Renforth, Eglinton, plaza. Another guide also mentions Rathburn Rd, Mill Rd and Markland Wood.
- **Speed limits conflict between sources.** Eglinton is reported as 50, 60 and 70 km/h; Renforth as 40 or 50. Set `confidence: unverified` and give me a one-page checklist of signs to confirm by driving the area with my accompanying driver. My answers go into `route.json` with no code change.
- **Commonly reported trouble spots:** speed drop into the school zone, left turns across fast traffic on Eglinton, rolling stops, missed shoulder checks, all-way stop order, lane closures.

Do not present a memorized route as the key to passing. Teach the skills, then vary the route.

## 5. World

- Build a stylized-realistic area inspired by the roads above: a multi-lane arterial, a school-zone collector, residential crescents, a plaza with a test centre, plus signals, all-way stops and driveways.
- Take road layout from OpenStreetMap, with "© OpenStreetMap contributors" in the credits. Do not scrape or trace Google Maps or Street View. If you cannot download the extract, tell me exactly which area to export and where to put the file.
- Roads must be dimensionally right: about 3.3-3.7 m lanes, real sign sizes and positions, correct Ontario signs, line colours and signal timing with amber and all-red phases. The player's car is a compact sedan, about 4.6 m by 1.8 m.
- Traffic obeys rules, leaves realistic gaps, and sometimes makes ordinary human mistakes. Include pedestrians, cyclists, a school bus, transit buses and an emergency vehicle.
- Conditions: clear day, rain, light snow, low sun, dusk. Clear day first.

## 6. Driving and controls: the hardest UX problem

Landscape, first person from the driver's seat, with a real dashboard, moving wheel, working speedometer, signal lights and three mirrors.

**Default touch layout**
- **Left thumb:** steering wheel arc with progressive response and gentle self-centring. Signal stalk directly above it.
- **Right thumb:** brake and gas pedals, analogue by vertical position. Brake is larger. Releasing gas makes the car coast; releasing the brake in Drive makes it creep, like a real automatic.
- **Observation controls:** five targets placed where the head would turn: left shoulder, left mirror, centre mirror, right mirror, right shoulder. Tap a mirror to glance. Hold a shoulder target to turn the head about 100 degrees, then release to return. The view really turns, so the player loses the forward view for a moment, as in real life.
- **Two-thumb conflict:** when a thumb leaves the wheel to look, the wheel holds its angle for up to 1 second before self-centring. Speed holds briefly in the same way. Tune this until a lane change with a proper shoulder check feels natural.
- **Low-speed manoeuvres:** gear selector (P R N D), fine steering, free look around the car.
- **Less-used controls:** hazards, horn, lights, wipers, defrost and parking brake sit in one slide-out panel, reachable in one tap.
- **Options:** tilt steering, left-handed mirror layout, sensitivity, Bluetooth gamepad.

**Rules**
- Primary controls at least 64 dp, everything else at least 48 dp. Respect notches and gesture areas. Nothing covers the road centre or the mirrors.
- Input-to-response latency should feel immediate. No drift, no arcade grip, no speed blur, no rewards for speed.
- Prototype this layout first, with one alternative. Compare them on lane-keeping error and missed observations, using scripted drivers and my own testing. Keep the better one.

**Observation engine (the core of the game).** Log every glance with target, start time and duration. For each manoeuvre, check that the right glances happened, in the right order, inside the right time window before the action, and long enough to see something (start at 0.4 s and tune). A tap with no time to look does not count. Sometimes put a real cyclist or car in the blind spot, so checking matters and is not a ritual.

## 7. Learning design

Every lesson follows the same five-step loop and takes 4-8 minutes:

1. **See it:** a 30-60 second demonstration in the 3D world, switching between driver view and overhead view, with the few cues that matter.
2. **Guided:** the player drives with prompts, ghost path and highlighted mirrors.
3. **Faded:** prompts disappear one by one as the player succeeds. Constant on-screen guidance creates dependence, so removing it is a requirement.
4. **Alone:** no help, in a new location with different traffic.
5. **Debrief:** what happened, why it matters, one thing to fix.

**Hazard lessons use an error-based loop:**
- Drive A: a hidden hazard is possible but does not appear. Ask "What were you worried about here?"
- Drive B: the same place, and the hazard appears.
- Explanation: a short overhead replay showing where it was hidden and where to look.
- Drive C: retry with a milder version.
- Mix in scenes with no hazard, so players do not learn to brake at everything.

**Mastery**
- A skill is learned after 3 clean unassisted attempts in at least 2 different places, on at least 2 different days.
- Weak skills return in later sessions, mixed with others. A 5-minute "Today's drive" is built from the player's weakest skills.
- Feedback during driving is short and only for safety. Detail waits for the debrief.

## 8. Lessons

| # | Lesson | Must be able to |
|---|---|---|
| 0 | Your cockpit | Adjust seat and mirrors, find every control within 3 seconds when asked |
| 1 | Start, stop, creep | Smooth starts and stops, stop within 1 m of a target |
| 2 | Seeing | Mirror rhythm, shoulder checks, looking far ahead |
| 3 | Speed and lane position | Hold the limit through zone changes; slow before a lower limit begins |
| 4 | Stop signs and all-way stops | Full stops, correct position, correct order |
| 5 | Right turns | Set-up, pedestrians, right on red, correct lane |
| 6 | Left turns | Gap judgment, wheels straight, amber decisions, no hesitation at a safe gap |
| 7 | Lane changes | Full routine at 50-60 km/h, including cancelling when unsafe |
| 8 | Hazards | School zone, crossovers, driveways, cyclists, buses, emergency vehicles, lane closures |
| 9 | Roadside stop and hill parking | Full procedure, wheel direction, safe re-entry |
| 10 | Parallel parking | Three reference points, corrections, both wide and tight spaces |
| 11 | Three-point turn | Observation at all three points, no curb contact |
| 12 | Reversing and stall parking | Rear-window observation, 360-degree check, forward and reverse stalls |
| 13 | Weather and nerves | Rain, light snow, recovering calmly after a mistake |
| 14 | Test day | The full rehearsal in section 10 |
| 15 | Mock tests | Section 11 |

Parking lessons start with an overhead helper view, then remove it. The learned reference points must be visible from the driver's seat, with a note that they differ in every real car and must be found again in the player's own.

## 9. Real Car Plan

- After each lesson group, unlock a one-page card for a real practice session: where to practise, what to repeat, how many times, and what the accompanying driver should watch for.
- Plan about 6 sessions: empty lot, quiet streets, stops and turns, busy roads and lane changes, manoeuvres, full mock drive.
- Cards are read while parked. State clearly that the phone is never used while driving, and that G1 conditions apply, including a qualified accompanying driver.
- Afterwards the accompanying driver fills in a 1-minute checklist. Weak items change what the game practises next.

## 10. Test-day rehearsal

A playable first-person sequence, matching the real order:

1. **Night before:** pack the licence, printed confirmation and glasses. Check the vehicle: lights, signals, horn, tires, plate, washer fluid. One fault is hidden and must be found.
2. **Arrive** 30 minutes early at Centennial Park Plaza, find the road-test parking area, park.
3. **Walk in**, find the self-service kiosk; if there is a problem, go to the counter.
4. **Check in:** choose road test, enter a fictional licence number, confirm details. Never ask for or store the player's real licence number.
5. **Return to the car:** seat, mirrors, seat belt, disable the dash camera, passengers out, wait. Branch: the examiner is late, so what do you do? (After 30 minutes past the appointment, Counter A.)
6. **Examiner arrives,** introduces themselves and confirms identity.
7. **Vehicle check:** examiner walks around and asks for left signal, right signal, brake lights, horn and others. The player operates them.
8. **Briefing:** how directions are given, ask now if unclear, no coaching.
9. **Leave the parking space:** full observation, signal, move.
10. **The drive:** about 20 minutes, with a 10-minute short version.
11. **Return and park** where instructed, secure the car.
12. **Result:** examiner explains performance, pass or fail, and what to improve. Then show the real next steps for each outcome.

The examiner is neutral, professional and brief. Directions come early enough to act on, by voice and caption: "At the next intersection, turn right." Add an optional stricter examiner for practising under pressure. Never make the examiner a joke or a villain.

## 11. Mock test and scoring

- At least 6 route variants with different traffic, directions and manoeuvre locations. No hints, no pause menu except for real interruptions, no retries.
- **Critical (ends in a fail):** collision, running a red light or stop sign, examiner intervention, forcing others to brake or swerve, failing to yield to a pedestrian, dangerous speeding, mounting the curb, wrong side of the road.
- **Major:** rolling stop, missed blind-spot check on a lane change, wrong lane on a turn, clearly over the limit, blocking a crosswalk, long hesitation at a safe gap.
- **Minor:** late signal, light curb touch, wide turn, uneven braking, weak mirror rhythm, signal left on.
- Thresholds live in config. Show this line on the score sheet: *"This is the game's own scoring. DriveTest does not publish its pass mark."*
- One event is never counted twice. A missed observation that causes a collision is one critical error with the cause explained.

**Debrief screen, in this order**
1. The result, and one sentence saying why.
2. The top 3 fixes, each with a 10-second replay from driver view and overhead view, marking where the player looked and where they should have looked.
3. "Practise this now", which opens that exact skill.
4. The full score sheet by category, collapsed.

**Ready for in-car practice** requires all lessons mastered, plus 3 mock passes in a row on different routes with no critical errors, over at least 2 days.

## 12. Interface and visual design

- **Feel:** calm, clear and confident, like a good instructor. Not a racing game, not a government form, not a children's app.
- **Look:** realistic light and scale, simple clean geometry, restrained colour. In the interface, use one accent colour, with red reserved for safety. Take the palette from Ontario roads: asphalt, lane-paint yellow, guide-sign green, overcast sky. Avoid neon, glass panels and generic gradients.
- **Type:** one highly legible family, minimum 16 sp body text, large numerals for speed.
- **Home screen:** one large button, "Continue", naming the next activity. Below it: progress by skill, mock tests, Real Car Plan. Three taps at most to anything.
- **First launch:** driving within 60 seconds. No account, no long tutorial, no wall of text. Controls are taught by using them.
- **In the drive:** only speed, posted-limit reminder (lessons only), current instruction and captions. No points popping up and no score counter.
- **Feedback language:** specific and kind. "You signalled after braking. Signal first, so the driver behind knows why you're slowing." Never "Wrong!"
- **Motivation:** visible skill growth and short sessions. No coins, loot, lives, ads or streak guilt.
- **Sound:** engine, tires, signal click, rain, traffic with direction, examiner voice. Sound must help the player judge speed. Use on-device text-to-speech first; recorded voices can replace it later.
- **Haptics:** light signal click, firm curb contact.
- **Accessibility:** captions on by default, text scaling, colour-blind-safe cues that never rely on colour alone, reduced camera motion, adjustable field of view, one-handed menus. Write in plain English for people whose first language is not English, and keep all text in a localization file.
- **Comfort:** stable horizon, no head bob, steady frame rate. Offer a break after 20 minutes.
- **Privacy:** fully offline, all data on the device, no analytics, no unneeded permissions.
- **Notice in About and on first launch:** "Unofficial study aid. Not affiliated with DriveTest or the Government of Ontario. Always follow the MTO Driver's Handbook and real road signs."

Before building screens, write `docs/UX.md` with the screen map, control layout, colour and type tokens, and wireframes of Home, Drive, Debrief and Mock Result. Review it against this section, fix it, then build.

## 13. Phases

| Phase | Build | Done when |
|---|---|---|
| 0. Foundation | Environment, repo, data files, UX.md, empty app | An empty APK builds from one command and opens on a device or emulator |
| 1. **Vertical slice** | One block, final controls, mirrors, observation engine, one stop sign, one right turn, one lane change, debrief with replay | It is playable from start to finish, and a missed shoulder check is caught and explained. **Send me the APK and wait for my feedback on controls** |
| 2. Skills | Lessons 0-12 in simple geometry, fading help, mastery saved | Every lesson can be passed and failed for the right reasons |
| 3. World | Etobicoke-inspired map, traffic, pedestrians, signals | A 20-minute drive has no stuck traffic and no wrong signs |
| 4. Test | Examiner, test-day rehearsal, 6 mock routes, scoring, Real Car Plan | A full mock test runs from check-in to result |
| 5. Finish | Final art, audio, weather, accessibility, performance | It meets section 14 |
| 6. Release | Bug fixing, final APK, documents | Everything in section 15 is delivered |

If time or budget runs short, cut in this order: weather variety, map size, character detail, number of mock routes. Never cut the observation engine, the debrief, the controls or the scoring tests.

## 14. Quality checks

**Scoring tests.** Write scripted drivers and run them automatically:
- A perfect driver passes every lesson and mock route with no errors.
- One bad driver per mistake (rolls stops, skips the left shoulder check, signals late, speeds in the school zone, turns into the wrong lane, touches the curb, hesitates) is caught for exactly that mistake and nothing else.
- Same input, same score, every time.

**Performance.** Aim for 60 fps on a mid-range phone and never below 30. Render mirrors at reduced resolution and rate, but keep them clear enough to spot a cyclist. Target cold start under 8 seconds and an APK under 300 MB.

**Android.** Minimum API 26, target API 36, ARM64, landscape, correct on tall phones and tablets, survives calls and app switching without losing progress.

**Rules review.** Print every rule used in scoring with its source. Any rule without an official source is marked unverified in the game data.

**Playtest script.** Give me a 15-minute script for 3-5 learner drivers, with what to watch and which numbers to record.

## 15. Final delivery

1. `G2Ready-v1.0.apk`, signed for direct install, with simple install steps.
2. The full Unity project, Blender sources and scripts, and the one-command build.
3. `docs/`: UX, decisions, rules with sources, route sign checklist, playtest script, credits.
4. A short report: what works, what was tested and on which device, what is unverified, and the 5 best next improvements.

## Start now

Save the spec, check the environment, and send me one message with: what is ready, the single list of what you need from me, and any problem you see in this plan. If nothing blocks you, continue straight into Phase 0 and then Phase 1.
