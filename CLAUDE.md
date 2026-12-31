# G2 Ready

First-person trainer for the Ontario G2 road test. Android first; keep everything portable to iOS.

- `docs/SPEC.md` is the owner's brief and the source of truth. Read it first.
- `docs/PROGRESS.md` says what is done, what is next and what is broken. Update it at the end of each phase.
- `docs/DECISIONS.md` records choices. Add to it; do not rewrite history.

## Layout
- The repo root is the Unity project. Game code is under `Assets/G2/`.
- `Assets/G2/Core/` is plain C# with no `UnityEngine` reference. Car physics, observation engine, scoring and scripted drivers live there.
- `Assets/G2/Resources/Data/` holds rules, route, maps and text. Never hard-code a rule, threshold or player-facing string.
- `core-tests/` runs the core tests without Unity: `dotnet test core-tests`. The same files run in the Unity Test Runner.
- `python3 tools/make_docs.py` rebuilds `docs/RULES.md` and `docs/ROUTE_SIGN_CHECKLIST.md` after a data change.

## Rules
- No Android-only code outside `Assets/G2/Game/Platform/`.
- Never show a pass probability or "you will pass". Never ask for a real licence number.
- Never say a feature works unless it was run. Name the device or test.
- No keystores, passwords or tokens in the repo.
