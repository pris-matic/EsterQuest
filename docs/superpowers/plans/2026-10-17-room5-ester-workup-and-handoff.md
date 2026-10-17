# Room 5 Ester Workup and Result Handoff Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Keep Room 5's world conveyor, make each run end with one result jar checked by Chemist D, and replace 5-2's acid/phenol assessment with selective purification of methyl benzoate.

**Architecture:** Keep the existing 5-1 route/evaluator. Give 5-2 a separate five-choice workup model that returns observable conveyor steps, actual jar contents, and separate quality/efficiency judgments. The bench owns each run's identity and D handoff; world levers only set choices, while D and the labmate consume checked outcomes. Remove the old live two-wash/three-jar and result-popup paths from the saved scene.

**Tech Stack:** Unity 6.6, C#, 2D physics, A* Pathfinding Project, Ink dialogue, NUnit EditMode/PlayMode tests.

**Spec:** [Room 5-2 selective ester workup](../specs/2026-10-17-room5-ester-workup-design.md), plus shared [result handoff and single-product recovery](../specs/2026-10-17-room5-result-handoff-and-recovery-design.md) where not superseded.

## Global Constraints

- 5-2 vial: methyl benzoate, residual benzoic acid, water; excess methanol, acid catalyst, and carrier solvent were removed before play. D must explain this before the first run.
- Exact accepted route: BYPASS pre-filter, BICARBONATE wash, ORGANIC outlet, USE drying cartridge, BYPASS final distillation. A complete alternative route always runs and produces one presentable jar.
- Assess sample contents and process efficiency separately. Clean but unnecessarily handled results are rejected for the explicit efficiency objective without being called contaminated. Strong hydroxide means sustained contact in the modeled station and qualitative ester/yield loss, never instantaneous total destruction.
- Every lever starts unset, including USE/BYPASS levers. SEND reports the first unset choice. No pre-D chemical verdict or full-screen result popup.
- A current-run jar must be carried to D; completion follows the end of D's correct dialogue. Wrong D checks reopen editing and unlock a mistake-specific labmate hint. Stale jars never satisfy a later run.
- Preserve 5-1 aspirin isolation, `room5_level1` / `room5_level2` save IDs, Room 4 vial handoff, D's move between bays, per-bay cameras, final exit, north-wall hints, and the game's existing controls.
- Work in this checkout because its current uncommitted scene and gameplay work is the implementation baseline; do not overwrite or stage unrelated user changes. Use named placeholders; no creator-provided Room 5 art is wired.

## Review Focus

1. **Clean but inefficient:** extra pre-filter and/or distillation can yield a clean jar but cannot pass; D must state quality and efficiency separately (Tasks 1, 4).
2. **Combined errors:** aqueous selection, skipped drying, and a wrong wash can coexist; result contents must drive D's priority, not a misleading single switch label (Tasks 1, 4).
3. **Stale result:** SEND, RESET, bay change, and reload invalidate carried jars without consuming the assessment sample (Task 2).
4. **Dialogue interruption:** starting D's line is insufficient for completion; a failed or interrupted dialogue leaves a usable jar (Task 4).
5. **World access:** every lever, SEND, shelf, and D table can be reached without overlapping interaction triggers at 640×360 and 1920×1080 (Task 5).

---

## File map

- `Assets/EsterQuest/Scripts/Purification/PurificationEsterWorkupChoices.cs`: five explicitly set control choices and first-missing validation.
- `Assets/EsterQuest/Scripts/Purification/PurificationEsterWorkupEvaluator.cs`: pure chemistry, streams, process quality, primary outcome, and playback steps.
- `Assets/EsterQuest/Scripts/Purification/PurificationChainResult.cs`: add ester/water components, relevant outcomes/stations, and optional quality/efficiency metadata; keep old 5-1 constructors working.
- `Assets/EsterQuest/Scripts/Purification/PurificationBenchController2D.cs`: per-stage route selection, run versions, playback, one-jar handoff, D check, retries, completion.
- `Assets/EsterQuest/Scripts/Purification/PurificationResultSample2D.cs`, `PurificationResultShelf2D.cs`, `Room5InspectionTable2D.cs`: physical current-run jar and D presentation, following the Room 4 shelf/table pattern.
- `Assets/EsterQuest/Scripts/Purification/PurificationEsterWorkupControl2D.cs`: five world lever types; updates bench choices and short local label.
- `Assets/EsterQuest/Scripts/Purification/PurificationConveyorPresenter2D.cs`, `PurificationWorldRoute2D.cs`: selected rails, step playback, observable phase labels only, no pre-D verdict.
- `Assets/EsterQuest/Scripts/Purification/Room5ChemistDDirector2D.cs`, `Assets/EsterQuest/Scripts/Dialogue/FellowLabmateDirector2D.cs`, Ink source/compiled JSON, journal asset: outcome-specific D and labmate feedback, progression after dialogue.
- `Assets/EsterQuest/Editor/PurificationLabSceneSetup.cs`, `Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity`: in-world workup stations, bypass rails, result shelves, D tables, clear walking/interaction space.
- Tests in `Assets/EsterQuest/Editor/` and `Assets/EsterQuest/Editor/Tests/`; update `docs/superpowers/room5-manual-playtest-guide.md` without replacing unrelated edits.

## Task 1: Pure ester workup and outcomes

**Files:** Create `PurificationEsterWorkupChoices.cs`, `PurificationEsterWorkupEvaluator.cs`; modify `PurificationChainResult.cs`; add `Assets/EsterQuest/Editor/PurificationEsterWorkupEvaluatorTests.cs`.

**Interfaces:** `PurificationEsterWorkupChoices` exposes `PreFilter`, `Wash`, `Outlet`, `Drying`, `Distillation`, `IsComplete`, `FirstMissing`, `Reset()`, and setters. `PurificationEsterWorkupEvaluator.Evaluate(PurificationEsterWorkupChoices) -> PurificationChainResult` requires a complete route. `PurificationChainResult` retains `Success`, `Outcome`, `Steps`, `Streams`, and `Feedback`, and gains `ProductContents`, `AqueousContents`, `IsChemicallyClean`, `IsEfficient`, and `YieldReduced` with safe defaults for 5-1.

- [ ] **Step 1:** Write focused tests: all choices unset identifies pre-filter first; exact route yields ester-only dry organic product and `Success`; water/none leaves acid; aqueous outlet loses ester; bypass drying leaves water; hydroxide reduces yield; pre-filter and distillation produce clean but inefficient outcomes; every-apparatus route runs and is rejected for its actual effects; combined errors prioritize product loss over inefficiency.
- [ ] **Step 2:** Run `PurificationEsterWorkupEvaluatorTests` in Unity EditMode and confirm failures are due to absent behavior or types.
- [ ] **Step 3:** Implement the choices and evaluator as pure C#; append outcome/component/station values without changing old 5-1 numeric values. Use `PurificationStep` for each used or bypassed station and track both organic and aqueous contents.
- [ ] **Step 4:** Run this fixture and existing 5-1 `PurificationAspirinChainTests`; require zero failures. Review the diff for false purity claims.

## Task 2: Bench run state and result identity

**Files:** Modify `PurificationBenchController2D.cs`; create `PurificationResultSample.cs`; update `PurificationBenchControllerTests.cs` and relevant `PurificationWorldProgressionPlayModeTests.cs`.

**Interfaces:** `PurificationEsterWorkupChoices WorkupChoices`; `int RunVersion`; `PurificationResultSample CurrentSample`; `bool TrySend(out string reason, out PurificationPortId missingOutput)` still supports 5-1; `bool TryPickUp(out PurificationResultSample sample)`; `bool BeginPresentation(int runVersion)`; `void CancelPresentation(int runVersion)`; `bool FinishPresentation(int runVersion)`; `ResetTrial()`; `IsCompleted`. Preserve 5-1 route APIs for existing world switches.

- [ ] **Step 1:** Write tests for complete and incomplete 5-2 SEND, 5-1 and 5-2 playback → jar pickup → D presentation → dialogue-end completion, wrong check → retry, reset/new run invalidating old sample, cross-bay rejection, reload of a cleared bay showing the new canonical route, and interruption recovery.
- [ ] **Step 2:** Run focused EditMode/PlayMode fixtures to see the intended failures.
- [ ] **Step 3:** Route only 5-2 through Task 1's choices/evaluator; move both bays' progress grant from popup/collection into `FinishPresentation` after a correct D result. Bind current samples to bench and run version; invalidate on trial changes.
- [ ] **Step 4:** Run bench and progression fixtures; require zero failures and unchanged 5-1 chemistry.

## Task 3: World levers, conveyor, and jar objects

**Files:** Create `PurificationEsterWorkupControl2D.cs`, `PurificationResultSample2D.cs`, `PurificationResultShelf2D.cs`, `Room5InspectionTable2D.cs`; modify `PurificationConveyorPresenter2D.cs` and `PurificationWorldRoute2D.cs`; add/update `PurificationWorldHandoffTests.cs`, `PurificationConveyorInputTests.cs`, `PurificationConveyorPlaybackTests.cs`.

**Interfaces:** Each lever issues one `WorkupChoices` setter and reports its current state. The shelf creates/selects one jar for `CurrentSample`; the D table checks owning bench and `RunVersion`, then asks D to start the matching dialogue. Presenters read `Steps` and `Streams` but never decide chemistry or print outcome/contents before D.

- [ ] **Step 1:** Write actual `E` interaction tests for cycling five controls, cross-control focus, first missing-control SEND, fully set wrong SEND, selected/bypass rail playback, one shelf pickup, stale and wrong-bay presentation; assert no result popup or pre-D success text.
- [ ] **Step 2:** Run focused tests to verify the missing interactions fail.
- [ ] **Step 3:** Implement visible levers, rail state, step motion, shelf, and D table. Keep status messages local and short; remove live old OUT/IN and three-fraction controls from 5-2 without breaking 5-1.
- [ ] **Step 4:** Run focused world/input/playback tests; require zero failures.

## Task 4: D, labmate, and journal feedback

**Files:** Modify `Room5ChemistDDirector2D.cs`, `FellowLabmateDirector2D.cs`, `Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.ink` and generated JSON, `Assets/EsterQuest/Data/JournalEntryData.asset`; update `PurificationChainNarrativeTests.cs`; add `Room5ChemistHandoffTests.cs`.

**Interfaces:** `Room5ChemistDDirector2D.TryPresent(PurificationBenchController2D, PurificationResultSample)` begins D's exact outcome knot, subscribes to `DialogueEnded`, then calls `FinishPresentation` for the same run version. Wrong completion records the outcome for the labmate; correct 5-1 completion starts D's move to 5-2. Failed dialogue start calls `CancelPresentation`.

- [ ] **Step 1:** Write tests for D's prepared-vial introduction, accepted route, water/none wash, wrong layer, wet product, hydroxide, filter, distillation, all-apparatus and combined errors. Assert clean-but-inefficient wording, repeat hints, no pre-D verdict, and no progress before a correct dialogue ends.
- [ ] **Step 2:** Run focused tests to observe the expected failures.
- [ ] **Step 3:** Add concise outcome-specific Ink knots and journal clues; compile Ink with the project's existing compiler. Replace old extraction outcome mapping and card acknowledgement, wire labmate hints after checked wrong results.
- [ ] **Step 4:** Run narrative/dialogue tests, including Room 3/4 labmate regressions; require zero failures.

## Task 5: Saved scene and end-to-end progression

**Files:** Modify `PurificationLabSceneSetup.cs`, save `PurificationLab.unity`, update Room 5 scene/PlayMode tests and `docs/superpowers/room5-manual-playtest-guide.md`.

**Interfaces:** Scene contains a single 5-2 main conveyor with pre-filter, funnel, drying cartridge, distillation, bypass rails, aqueous receiver, one result shelf, five separate levers, SEND/RESET, D table, D and labmate reach paths. 5-1 gets its result shelf and D table. No old RESULT monitor, close-up trigger, three labeled fraction receivers, or acidification recovery station is active.

- [ ] **Step 1:** Write scene and PlayMode assertions for every new station/control, no obsolete result UI, interaction reach, D/labmate corridor, camera bounds, saved cleared states, final exit only after D's accepted 5-2 conversation, and wrong-route retry.
- [ ] **Step 2:** Run focused scene/PlayMode tests and inspect expected failures.
- [ ] **Step 3:** Update builder and regenerate/save the scene; update the manual playtest guide with exact correct and wrong routes. Preserve unrelated existing changes in the editor/setup file.
- [ ] **Step 4:** Run Room 5 EditMode/PlayMode fixtures and normal starting-hub → Room 4 → Room 5 → final-chamber traversal. Check 640×360 and 1920×1080 for labels, HUD overlap, reach, sample motion, and NPC navigation. Record any editor lock or licensing blocker precisely; do not claim a test passed without result output.

## Final verification

- [ ] Compare final code/scene diff with both specs and the dirty baseline; check only task-owned changes were staged or committed.
- [ ] Have a fresh code reviewer inspect chemistry, run identity, dialogue gating, input focus, and world reach; fix any critical/important findings with focused tests.
- [ ] Report automated checks, editor-only/manual checks, and the still-pending novice observation. Do not claim the 8/10 beginner target is proven before that observation.
