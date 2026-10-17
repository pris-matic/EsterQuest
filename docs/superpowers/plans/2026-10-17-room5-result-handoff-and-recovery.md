# Room 5 Result Handoff and Recovery Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Keep the world conveyor while making each run end in one physical sample that Chemist D checks, with a second recovery phase for 5-2.

**Architecture:** The existing route evaluator remains authoritative for cooling, filtration, and selective washes. A pure recovery evaluator interprets the actual contents of one selected 5-2 jar. The bench owns run versions and stage transitions; small world interactables handle recovery, pickup, and D presentation; dialogue and visual presenters consume the checked result without deciding chemistry.

**Tech Stack:** Unity 6.6, C#, 2D physics, A* Pathfinding Project, Ink dialogue, NUnit Unity EditMode/PlayMode tests.

**Spec:** [Room 5 result handoff and single-product recovery](../specs/2026-10-17-room5-result-handoff-and-recovery-design.md). Read the [world conveyor spec](../specs/2026-10-16-room5-world-conveyor-redesign-design.md) for retained controls and layout.

## Global Constraints

- Keep the existing `room5_level1` and `room5_level2` IDs, Room 4 vial handoff, divider, final-chamber exit, and saved cleared state.
- Preserve three world selectors in 5-1 and two wash plus three receiver switches in 5-2; only chosen-path controls must be set before SEND.
- A complete wrong route runs; an incomplete route names the missing switch. Every complete run yields one container that D can discuss.
- Before D checks a sample, display observations and target receiver labels, but no chemical-content list or success/failure verdict.
- 5-2 recovery acidifies, filters, rinses, and dries one selected fraction in a fixed, visible sequence; only a full correct three-way route with a clean benzoic-acid sample clears the bay.
- The optional diagnostic filter and distillation apparatus appear after D checks the first unsuccessful extraction. They are not required in the winning route.
- Use placeholders and named art slots. Do not wire creator art without new per-room instructions.
- Preserve pre-existing uncommitted workspace changes. Stage and review only task-owned hunks when committing.

**Test runner:** In Unity Test Runner, select **EditMode → named fixture → Run Selected** for pure/unit and scene tests; select **PlayMode → named fixture → Run Selected** for traversal tests. A pass means all selected cases are green. When batchmode is available, use Unity 6000.6.2f1 with `-projectPath` set to this checkout, `-runTests`, the matching `-testPlatform`, and `-testFilter` set to the fixture named in each task; require a result XML with zero failures. If licensing prevents Unity from launching, record that exact blocker instead of claiming a test pass.

## Review Focus

1. **Duplicate receiver assignments:** merged streams must be evaluated by their actual combined contents, and an empty selected jar must still produce a presentable result (Task 1 test).
2. **Clean target with incomplete separation:** bicarbonate twice can recover clean benzoic acid, yet D must reject the unfinished three-component route without claiming target contamination (Tasks 1 and 4 tests).
3. **Stale carried container:** new SEND, RESET, bay transition, or reload must invalidate an old selection; D must reject it (Tasks 2 and 3 tests).
4. **Dialogue interruption:** reaching D or starting a line must not clear the level; completion follows the end of the correct conversation, and a failed dialogue start must not award progress (Task 4 test).
5. **World reach and text at both resolutions:** SEND, recovery, shelf, D table, side apparatus, and hints must stay reachable and readable at 640×360 and 1920×1080 (Task 6 scene and manual checks).

---

## File map

- `Assets/EsterQuest/Scripts/Purification/PurificationResultSample.cs`: immutable per-run sample, phase, contents, route outcome, recovery verdict, run version, and accepted status.
- `Assets/EsterQuest/Scripts/Purification/PurificationRecoveryEvaluator.cs`: pure selected-jar acidification/recovery calculation and 5-1/diagnostic sample conversion.
- `Assets/EsterQuest/Scripts/Purification/PurificationBenchController2D.cs`: editing, playback, recovery, pickup, D-check, retry, and completion state.
- `Assets/EsterQuest/Scripts/Purification/PurificationRecoveryStation2D.cs`, `PurificationResultShelf2D.cs`, `PurificationResultSample2D.cs`, `Room5InspectionTable2D.cs`: distinct world interactions; no chemistry rules.
- `Assets/EsterQuest/Scripts/Purification/Room5ChemistDDirector2D.cs`: outcome knot, D movement, and conversation-end handoff.
- `Assets/EsterQuest/Scripts/Purification/PurificationConveyorPresenter2D.cs`, `PurificationWorldRoute2D.cs`, `PurificationFractionInspect2D.cs`, `PurificationSampleWindow2D.cs`: observation-only world display; remove obsolete result close-up path.
- `Assets/EsterQuest/Scripts/Dialogue/FellowLabmateDirector2D.cs`, `Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.ink` and generated `.json`, `Assets/EsterQuest/Data/JournalEntryData.asset`: mistake-specific dialogue after D and checked-result journal updates.
- `Assets/EsterQuest/Editor/PurificationLabSceneSetup.cs`, `Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity`: reachable world objects, side apparatus, D tables, camera-safe spacing.
- Relevant tests in `Assets/EsterQuest/Editor/` and `Assets/EsterQuest/Editor/Tests/` own the cases below. Preserve existing tests for old flows only if those flows remain supported; otherwise update their expected stage transition.

## Task 1: Pure final-sample chemistry

**Files:** Create `PurificationResultSample.cs`, `PurificationRecoveryEvaluator.cs`; test `Assets/EsterQuest/Editor/PurificationRecoveryEvaluatorTests.cs`.

**Interfaces:** `PurificationRecoveryEvaluator.Recover(PurificationChainResult extraction, PurificationPortId selectedJar, int runVersion) -> PurificationResultSample`; `PurificationRecoveryEvaluator.FromAspirin(PurificationChainResult result, int runVersion) -> PurificationResultSample`; `PurificationRecoveryEvaluator.FromDiagnostic(PurificationChainResult result, int runVersion) -> PurificationResultSample`. `PurificationResultSample` exposes `RunVersion`, `Stage`, `RouteOutcome`, `Contents`, `Phase`, `Verdict`, and `Accepted`. Define `PurificationSampleVerdict` values for clean target, clean target with incomplete separation, mixed recovery, wrong fraction, empty fraction, aspirin crystals, aspirin wrong result, and the two diagnostics.

- [ ] **Step 1:** Write tests asserting correct bicarbonate→hydroxide routing plus jar A yields accepted benzoic acid; strong-first jar A yields mixed recovery; bicarbonate-twice jar A yields clean target but `Accepted == false`; duplicate-jar streams combine; empty jar produces `EmptyFraction`; jar B/C selection is rejected; the 5-1 retained-solid route is accepted and a filtrate trial is not; diagnostic filter and distillation each yield one rejected observation sample.
- [ ] **Step 2:** Run focused EditMode tests and confirm they fail on the missing evaluator/types, rather than test setup.
- [ ] **Step 3:** Implement the immutable result and evaluator. Find streams by destination jar and OR their `PurificationComponent` flags. Convert benzoate to benzoic acid and phenoxide to phenol for the simplified acidification; `Accepted` requires both correct route and clean target.
- [ ] **Step 4:** Run the focused tests and existing `PurificationChainEvaluator`/`PurificationExtractionRules` tests; expect all pass. Commit only this task's files after reviewing the staged diff.

## Task 2: Bench state and run identity

**Files:** Modify `PurificationBenchController2D.cs`; test `Assets/EsterQuest/Editor/PurificationBenchControllerTests.cs` and `Assets/EsterQuest/Editor/Tests/PurificationWorldProgressionPlayModeTests.cs`.

**Interfaces:** `int RunVersion`; `PurificationResultSample CurrentSample`; `bool TryRecover(PurificationPortId jar, out string reason)`; `bool TryPickUp(out PurificationResultSample sample)`; `bool CanPresent(PurificationResultSample sample)`; `bool BeginPresentation(int runVersion)`; `void CancelPresentation(int runVersion)`; `bool FinishPresentation(int runVersion)`; existing `TrySend`, `AdvanceRunStep`, `ResetTrial`, `IsCompleted`, and `ResultShown` remain callable. Add explicit `AwaitingRecovery`, `AwaitingPickup`, `AwaitingChemist`, and `Presenting` states; remove `RecoveryCard` completion as a live path.

- [ ] **Step 1:** Write failing tests for SEND → 5-1 pickup → begin D presentation → finish and SEND → 5-2 select jar → recovery → pickup → begin D presentation → finish. Assert SEND/pickup alone never completes either level, finish without begin fails, cancelled/failed dialogue leaves pickup available, wrong D check returns to editing, repeat after wrong route works, RESET/new SEND expires previous `RunVersion`, and reload has no transient sample but retains cleared stages.
- [ ] **Step 2:** Run focused tests and confirm the expected state/progression failures.
- [ ] **Step 3:** Implement the state transitions using Task 1's result, incrementing version when trial identity changes. Move failure/repeat accounting and optional-method unlock from result display to D's completed check. Keep the original vial reusable on retry.
- [ ] **Step 4:** Run focused bench and progression tests; expect pass. Commit task-owned hunks after staged-diff review.

## Task 3: World recovery, shelf, and presentation objects

**Files:** Create `PurificationRecoveryStation2D.cs`, `PurificationResultShelf2D.cs`, `PurificationResultSample2D.cs`, `Room5InspectionTable2D.cs`; test `Assets/EsterQuest/Editor/PurificationWorldHandoffTests.cs`.

**Interfaces:** The recovery station cycles jar A/B/C via `E` and calls `bench.TryRecover`; the shelf exposes one `PurificationResultSample2D` for `bench.CurrentSample`; selecting it uses `PuzzleSelectionManager`. The D table checks `sample.Bench == bench`, `sample.RunVersion == bench.RunVersion`, and `bench.CanPresent(sample.Result)` before asking the D director to start the exact conversation. Invalid selection shows a local reason.

- [ ] **Step 1:** Write failing interaction tests for world `E` through recovery, shelf selection, and D table. Include an empty wrong result, repeated pickup, cross-bay selection, stale sample after RESET/new SEND, and D not yet at the table.
- [ ] **Step 2:** Run those tests and confirm the missing world handoff behavior fails.
- [ ] **Step 3:** Implement each interactable with its own prompt and reach collider, using the Room 4 shelf/table selection pattern. Do not show a chemical name on the uninspected jar. Invalidate selection when the run version changes.
- [ ] **Step 4:** Run handoff tests; expect pass. Commit task-owned hunks after staged-diff review.

## Task 4: D's verdict, labmate hints, and journal

**Files:** Modify `Room5ChemistDDirector2D.cs`, `FellowLabmateDirector2D.cs`, `Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.ink`, compiled `Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.json`, `Assets/EsterQuest/Data/JournalEntryData.asset`; test `Assets/EsterQuest/Editor/PurificationChainNarrativeTests.cs` and create `Assets/EsterQuest/Editor/Room5ChemistHandoffTests.cs`.

**Interfaces:** `bool Room5ChemistDDirector2D.TryPresent(PurificationBenchController2D bench, PurificationResultSample sample)` calls `bench.BeginPresentation`, starts the verdict knot, and registers one `InkDialogueController.DialogueEnded` completion for that sample's run version. Call `bench.CancelPresentation` if Ink cannot start. Map `PurificationSampleVerdict` plus `RouteOutcome` and repeat count to a stable knot. On every completed check, call `bench.FinishPresentation`; on wrong completion also call `LabmateMistakeTracker.Instance.RecordMistake(levelId, mistakeKey)`; on correct 5-1 completion move D to the second bay. Journal discoveries and post-check receiver descriptions are published then.

- [ ] **Step 1:** Write failing tests for D's distinct first/repeat explanations for filter-first, filtrate, strong-first, weak-twice, wrong jars, wrong recovery source, and diagnostics. Assert weak-twice describes a clean target but unfinished separation. Assert no level clears before `DialogueEnded`, a failed dialogue start leaves the sample available, and the labmate's hint changes only after the D check.
- [ ] **Step 2:** Run focused narrative tests; confirm expected failures.
- [ ] **Step 3:** Implement the verdict mapping and Ink knots, then recompile Ink with the repository's existing compiler path. Stop selecting D's verdict knot from the old playback `ResultShown` event; subscribe/unsubscribe to `DialogueEnded` for the exact active presentation. Reuse one-time room introductions and prevent a wrong check from moving D.
- [ ] **Step 4:** Run narrative and dialogue tests, including existing Room 3/4 hint regressions; expect pass. Commit task-owned hunks after staged-diff review.

## Task 5: Observation-only conveyor display

**Files:** Modify `PurificationConveyorPresenter2D.cs`, `PurificationWorldRoute2D.cs`, `PurificationFractionInspect2D.cs`, `PurificationSampleWindow2D.cs`; test `Assets/EsterQuest/Editor/PurificationConveyorPlaybackTests.cs` and `Assets/EsterQuest/Editor/PurificationFractionMapTests.cs`.

**Interfaces:** World presenter shows selected track, phase/amount observations, shelf availability, and local missing-control reasons; `ShowCheckedContents(PurificationResultSample sample)` may reveal actual contents only after D's finished check. Old full-screen result and recovery card no longer own progression.

- [ ] **Step 1:** Write failing tests that playback displays phase observations but no `RESULT · ROUTE WORKED`, actual compound names, or verdict before D. After D, fraction inspection and journal may name observed contents; RESET clears old contents. Check the optional filter/distillation track is visible only when unlocked.
- [ ] **Step 2:** Run focused display tests and confirm expected failures.
- [ ] **Step 3:** Remove the result close-up transition and verdict screen, preserve track animation, and distinguish target jar labels from checked contents. Keep SEND's precise incomplete-route status.
- [ ] **Step 4:** Run display and input handoff tests; expect pass. Commit task-owned hunks after staged-diff review.

## Task 6: Saved scene, accessibility, and end-to-end flow

**Files:** Modify `Assets/EsterQuest/Editor/PurificationLabSceneSetup.cs`, save `Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity`; test `Assets/EsterQuest/Editor/Tests/PurificationLabSceneTests.cs`, `PurificationWorldStationsSceneTests.cs`, `PurificationWorldProgressionPlayModeTests.cs`, and `docs/superpowers/room5-manual-playtest-guide.md`.

**Interfaces:** Scene setup creates one shelf and D table in each bay, a 5-2 recovery selector/apparatus, and separate visible filter/distillation side apparatus. It removes the obsolete RESULT monitor and close-up trigger. Keep the north-wall hint, per-bay camera bounds, sample feed, existing five 5-2 switches, and clear player/labmate aisles.

- [ ] **Step 1:** Write failing scene/PlayMode tests for every new object, no old RESULT monitor, separated trigger colliders, D reachable beside each table, labmate path around stations, and gate opening only after the correct D conversation. Add the stale-container and side-apparatus reach cases from Review Focus.
- [ ] **Step 2:** Run focused tests and confirm expected failures.
- [ ] **Step 3:** Update the builder, regenerate and save the scene, and update the manual guide with exact 5-1/5-2 correct and wrong-route walks. Preserve unrelated room scenes and user art.
- [ ] **Step 4:** Run Room 5 EditMode/PlayMode tests and a full starting-hub → Room 5 → final-chamber traversal in the editor; expect pass. Inspect both bays at 640×360 and 1920×1080 for HUD overlap, text readability, world control reach, visible track playback, and D table access. Record the novice observation separately; do not call the 8/10 target verified until it happens. Commit task-owned hunks after staged-diff review.

## Final verification

- [ ] Review the complete diff against the spec, especially current uncommitted work in shared files, and request a fresh code review through the selected execution workflow.
- [ ] Report automated results, any Unity editor/lock/licensing limitations, and the remaining first-time-player observation without claiming it occurred.
