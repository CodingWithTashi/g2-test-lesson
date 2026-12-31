# UX plan

## 1. Screen map

```
First launch: notice + "Start driving" ── 1 tap ──> Lesson 0 (driving within 60 s)

Home ─┬─ Continue (next activity) ───────> Brief card ──> Drive ──> Debrief ─┬─> Practise this now ──> Drive
      ├─ Skills ──> one skill ───────────> Drive                             └─> Home
      ├─ Mock test ──> pick length ──────> Test-day rehearsal or Drive ──> Mock Result ──> Debrief
      ├─ Real Car Plan ──> one card ──> Accompanying driver's checklist
      └─ Settings ──> Controls, Captions and text, Comfort, About
```

Everything is at most three taps from Home. Back always returns one level.

## 2. Tokens

| Token | Value | Use |
|---|---|---|
| `asphalt-900` | #1E2225 | Main background |
| `asphalt-700` | #33393D | Panels |
| `asphalt-500` | #5C656B | Dividers, idle controls |
| `overcast-100` | #EEF1F2 | Text on dark, light background |
| `overcast-300` | #C3CACE | Secondary text on dark |
| `paint-yellow` | #F2B705 | **The one accent**: main action, active control, current step |
| `sign-green` | #0B6B3A | Learned and passed only, always with a tick shape |
| `safety-red` | #C8281E | Critical safety only, always with an octagon shape |

Text pairs were chosen for at least 4.5:1 contrast: overcast-100 on asphalt-900, asphalt-900 on paint-yellow, overcast-100 on sign-green, overcast-100 on safety-red. `tools/check_contrast.py` measures them.

Meaning never depends on colour alone: critical is an octagon, major a triangle, minor a circle, learned a tick.

**Type:** Atkinson Hyperlegible (SIL Open Font License), one family. Body 16 sp, instruction 22 sp bold, title 28 sp bold, speed 44 sp bold with fixed-width digits. Text scale 100-160 %.

**Shape and motion:** 8 dp grid, 8 dp corner radius, flat panels, no blur, no gradients. Transitions 150 ms. With reduced motion on, they cut.

## 3. Drive screen

Sizes in dp for an 800 x 360 dp phone, inside the safe area. Taller screens add width in the middle, not under the thumbs.

```
┌──────────────────────────────────────────────────────────────────────────┐
│ [Panel]        "At the stop sign, turn right."                    [ II ] │
│                                                                          │
│  (L mirror)              (centre mirror)                   (R mirror)    │
│                                                                          │
│ [L shoulder]           road: nothing is ever drawn here     [R shoulder] │
│                                                                          │
│  ◄ signal ►                                                    ┌──┐      │
│   ╭─────╮               ┌─ dashboard ─┐                 ┌────┐ │G │      │
│  (  wheel )             │ 42 km/h  D  │                 │BRK │ │A │      │
│   ╰─────╯               └─────────────┘                 │    │ │S │      │
└──────────────────────────────────────────────────────────────────────────┘
```

| Control | Size | Behaviour |
|---|---|---|
| Wheel | 150 wide arc | Drag sideways. Small moves are fine-grained, large moves grow faster. |
| Signal stalk | 72 x 64 each side | Tap on, tap off. Cancels itself after a turn, not after a lane change, as in a real car. |
| Brake | 96 x 130 | Deeper press lower down. |
| Gas | 64 x 130 | Same. |
| Mirrors | the mirror itself, at least 64 x 48 | Tap: 0.7 s glance, and the mirror enlarges. Hold: keep looking. |
| Shoulder targets | 64 x 72, at both screen edges | Tap: look to the side. Hold: full shoulder check. Release: return. |
| Gear, free look | 64 x 48 | Shown only below 10 km/h. |
| Panel | 48 x 48 | Hazards, horn, lights, wipers, defrost, parking brake. |

**Pedals under the right thumb, mirrors on both sides.** The left thumb covers the wheel, signal, left shoulder and left mirror. The right thumb covers the pedals, right shoulder, right mirror and centre mirror. For a left lane change, the left thumb must leave the wheel, so the wheel holds its angle for up to 1 s and then eases back. The pedals hold for the same time.

**Alternative layout to compare (B):** both shoulder targets and all mirrors on the right, wheel on the left never released. The right thumb leaves the pedals instead. Compare lane-keeping error and missed observations.

**In the drive:** speed, current instruction, captions, and the posted limit in lessons only. No score. Safety messages are at most six words.

**Prompts in guided mode:** the next target gets a yellow ring and a word ("Mirror"). Prompts drop out one at a time: ring first, then the word, then the ghost path.

## 4. Wireframes

### Home
```
┌──────────────────────────────────────────────────────────────┐
│ G2 Ready                                        [Settings]   │
│ ┌──────────────────────────────────────────────────────────┐ │
│ │ Continue                                                 │ │
│ │ Lesson 7: Lane changes · on your own · 6 min             │ │
│ └──────────────────────────────────────────────────────────┘ │
│ Skills    ✓ Stops   ✓ Right turns   2/3 Lane changes   ...   │
│ [ Mock test ]                 [ Real Car Plan: card 3 new ]  │
│ Status: Building skills                                      │
└──────────────────────────────────────────────────────────────┘
```
The status is one of: Building skills, Almost there, Ready for in-car practice.

### Debrief
```
┌──────────────────────────────────────────────────────────────┐
│ Good drive, with one thing to fix.                           │
│ You moved left without a shoulder check.                     │
│ ┌──────── driver view ───────┐ ┌──────── overhead ─────────┐ │
│ │ replay, 10 s               │ │ car, look cone, cyclist   │ │
│ └────────────────────────────┘ └───────────────────────────┘ │
│  look track:  centre mirror ▬   signal ▬▬▬▬▬   shoulder ✕    │
│ △ 1 of 3   Before you move over, look over your left         │
│            shoulder. A mirror cannot show that space.        │
│ [ Practise this now ]                  [ Next fix ] [ Done ] │
│ ▸ Full score sheet                                           │
└──────────────────────────────────────────────────────────────┘
```

### Mock Result
```
┌──────────────────────────────────────────────────────────────┐
│ Not passed this time                                         │
│ The car behind had to brake when you changed lanes.          │
│ Critical 1   Major 0   Minor 2                               │
│ [ See the 3 things to fix ]                                  │
│ What happens in real life: wait at least 10 days, then rebook│
│ This is the game's own scoring. DriveTest does not publish   │
│ its pass mark.                                               │
└──────────────────────────────────────────────────────────────┘
```

## 5. Review against section 12

| Check | Result |
|---|---|
| One accent, red for safety only | Yes. Green is limited to "learned", with a tick. |
| Fixed: the first draft put the centre mirror target over the road | Moved onto the mirror itself. |
| Fixed: Home had four equal buttons | Continue is now the only large one. |
| Fixed: result screen opened with counts | It now opens with the reason. |
| First launch under 60 s | One notice, one button. To be timed on a phone. |
| Nothing covers the road centre | True on paper. To be checked on screenshots at 20:9 and 4:3. |
| Three taps to anything | Longest path is Home, Settings, Comfort, option: the option itself is the fourth tap. Accepted. |
