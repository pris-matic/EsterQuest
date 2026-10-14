# Room 5 Full Separation Chain Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace Room 5's walking-lane puzzle with an on-demand, fixed-port separation bench: isolate aspirin in 5-1, then route three extraction fractions in 5-2.

**Architecture:** A finite route model validates physical links separately from a deterministic chemistry evaluator. A bench controller owns progression and trial state; a close-up panel owns keyboard port selection; a presenter animates the evaluator's stream results. The saved Room 5 scene supplies two compact bays while retaining the existing progression, camera, NPC, journal, and exit contracts.

**Tech Stack:** Unity 6000.6.2f1, C#, Unity Input System, TextMeshPro, Ink, NUnit EditMode/PlayMode tests, saved Unity scenes.

**Spec:** [Room 5 full separation chain design](../specs/2026-10-14-room5-full-separation-chain-design.md).

## Global Constraints

- Keep progression IDs `room5_level1` and `room5_level2`, Room 4's `Room4CrudeState.Delivered` handoff, and final scene `AspirinApplicationChamber` / `room6_level1`.
- 5-1 uses the delivered crude aspirin-containing vial. A successful run is cooling -> filtration -> retained crystals; the output is **isolated aspirin crystals**, never certified pure or medicine-ready.
- 5-2 starts a separate benzoic acid + phenol in methylbenzene mixture. The successful order is bicarbonate then hydroxide, yielding benzoate aqueous, phenoxide aqueous, and methylbenzene-rich organic **fractions**. Explain later recovery without simulating it.
- Filtering or distilling the 5-2 mixture is a runnable diagnostic choice, not a required winning station. Strong base first, weak base twice, and mislabeled vessel links must run and show their actual stream contents.
- Only incomplete, cyclic, stage-incompatible, or physically incompatible links block Send. A chemically unsuitable but complete route runs and gives outcome-specific feedback. Reset never consumes the Room 4 vial.
- Keep the world visually sparse: no parallel sample/control lanes, large foreground sample frame, duplicate START instructions, or always-on route panel. The close-up opens by interaction; north-wall hints and D's dialogue introduce the task.
- Preserve the per-bay camera, closing divider, Senior Chemist D's hub and bay appearances and movement speed, Fellow Labmate's free navigation, and the final exit. The saved `.unity` scene must be updated, not only its builder.
- Use named art slots. Do not wire final Room 5 sprites until the creator provides per-room art instructions.
- The working tree contains unrelated changes and untracked Room 5 files. Stage exact task files only; do not reset or overwrite those changes. Unity batch tests need an isolated project copy if the user's editor holds the main project lock.

## File and interface map

| Responsibility | Files |
| --- | --- |
| Fixed socket grammar and route validation | Create `Assets/EsterQuest/Scripts/Purification/PurificationChainRoute.cs`, `PurificationRouteValidator.cs` |
| Chemistry state and per-bay outcomes | Create `PurificationChainResult.cs`, `PurificationChainEvaluator.cs`, `PurificationExtractionRules.cs` in the same folder |
| Trial/progression owner | Create `PurificationBenchController2D.cs`; retire old `PurificationFlowStation2D.cs` only at scene cutover |
| Close-up controls and stream presentation | Create `PurificationBenchPanel2D.cs`, `PurificationSamplePresenter2D.cs` |
| World interactions | Modify `PurificationHintBoard2D.cs`, `PurificationSampleWindow2D.cs`, `PurificationResetControl2D.cs` to use the new controller |
| Authoring and saved scene | Modify `Assets/EsterQuest/Editor/PurificationLabSceneSetup.cs` and `Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity` |
| Dialogue, journal, Ink build | Modify `Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.ink` and `.json`, `Assets/EsterQuest/Data/JournalEntryData.asset`, and expose a dialogue-only compile method in `Assets/EsterQuest/Editor/CohesionSceneApply.cs` |
| Verification | Add focused `Assets/EsterQuest/Editor/PurificationChain*Tests.cs`; migrate the old Room 5 tests under `Assets/EsterQuest/Editor/Tests/` plus `PurificationSampleFollowRegressionTests.cs`, `CohesionSavedSceneRegressionTests.cs`, and the Room 5 assertion in `ReactionSetupWingSceneTests.cs`; update `docs/superpowers/room5-manual-playtest-guide.md` |

`PurificationChainRoute` is a finite graph, not a generic pipe editor. Its `PurificationPortId` enum contains `SourceOut`, `CoolIn`, `CoolOut`, `FilterIn`, `FilterSolidOut`, `FilterLiquidOut`, `DirectReceiverIn`, `AspirinProductIn`, `Extraction1In`, `Extraction1AqueousOut`, `Extraction1OrganicOut`, `Extraction2In`, `Extraction2AqueousOut`, `Extraction2OrganicOut`, `BenzoateJarIn`, `PhenoxideJarIn`, `MethylbenzeneJarIn`, `DistillationIn`, and `DiagnosticIn`. Noneditable discard and diagnostic outlets are rendered by the bench; they do not need player links. `PurificationWash` has `None`, `Bicarbonate`, and `Hydroxide`. A route stores one destination per output, two wash choices, and `PurificationChainStage` (`AspirinIsolation`, `Extraction`). This type list is the shared contract for the tasks below.

## Test command and result rule

Run focused tests in a Unity project copy that includes the current workspace changes, or use the open editor's Test Runner. From that copy's project root, the PowerShell command is:

```powershell
$room5Unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe'
$room5Project = (Get-Location).Path
$room5Xml = Join-Path $room5Project 'Temp\room5-focused.xml'
$room5Log = Join-Path $room5Project 'Temp\room5-focused.log'
& $room5Unity -batchmode -nographics -projectPath $room5Project -runTests -testPlatform EditMode -testFilter PurificationChainRouteTests -testResults $room5Xml -logFile $room5Log
```

Replace only `-testFilter` with the exact class named in each task; use `-testPlatform PlayMode` for PlayMode tests. A completed XML with the selected tests present and `failed="0"` is PASS. A missing XML, editor-lock message, or license failure is **not** a test result. Do not run two Unity processes against the same project path.

## Review Focus

1. Repeated `E` while the panel is opening or a run is animating must not connect twice, send twice, or trigger a world interactable. Task 4 tests it.
2. A disconnected outlet or a liquid-to-solid-only link must be blocked **before** Send, but a complete wrong wash or receiver route must be allowed to run. Tasks 1 and 3 test the distinction.
3. Re-entering a cleared bay must show the completed state and stay cleared; Reset cannot reopen it. Tasks 4 and 8 test it.
4. Entering 5-1 without the delivered Room 4 vial must explain the missing handoff and leave the divider closed. Tasks 4 and 8 test it.
5. At 640×360, socket labels and fraction contents must remain legible and D, the player, and Fellow Labmate must reach the bench, wall hint, and exit without obstruction. Tasks 6 and 8 check it.

---

### Task 1: Finite links and physical validation

**Files:** Create `PurificationChainRoute.cs`, `PurificationRouteValidator.cs`, their Unity `.meta` files, and `Assets/EsterQuest/Editor/PurificationChainRouteTests.cs`.

**Interfaces:** `PurificationChainRoute(PurificationChainStage stage)`, `bool TryConnect(PurificationPortId output, PurificationPortId input, out string issue)`, `void SetWash(int passNumber, PurificationWash wash)`, `void Reset()`, `IReadOnlyList<PurificationLink> Links`, and `PurificationRouteValidator.Validate(PurificationChainRoute route): PurificationRouteValidation`. Validation returns `IsComplete` and an issue code (`None`, `MissingLink`, `IncompatiblePort`, `Cycle`, `WrongStage`, `UnsetWash`). Later tasks consume this immutable validation result; chemistry is not evaluated here.

- [ ] Write `PurificationChainRouteTests`: the 5-1 links `SourceOut->CoolIn`, `CoolOut->FilterIn`, `FilterSolidOut->AspirinProductIn` are complete; the 5-2 extraction graph is complete with both washes set; replacing a link changes only that output; missing outlet, cycle, aqueous output to `Extraction2In`, and wrong-stage port report the named issue; a **complete** strong-first or swapped-vessel graph remains physically valid.
- [ ] Run the exact Test command with `-testFilter PurificationChainRouteTests`; expect RED because the route types are absent.
- [ ] Implement only the finite port adjacency/phase rules from the spec. The correct 5-2 links are `SourceOut->Extraction1In`, `Extraction1AqueousOut->BenzoateJarIn`, `Extraction1OrganicOut->Extraction2In`, `Extraction2AqueousOut->PhenoxideJarIn`, `Extraction2OrganicOut->MethylbenzeneJarIn`; `SourceOut->FilterIn` and `SourceOut->DistillationIn` are complete diagnostic alternatives. A 5-1 direct receiver, cool-then-receiver, and filter-then-cool route must also validate so wrong chemistry can run.
- [ ] Re-run the focused test; require selected tests in XML and `failed="0"`.
- [ ] Commit only these source, test, and `.meta` files with `feat: model Room 5 station links`.

### Task 2: Aspirin isolation evaluator

**Files:** Create `PurificationChainResult.cs`, `PurificationChainEvaluator.cs`, their `.meta` files, and `Assets/EsterQuest/Editor/PurificationAspirinChainTests.cs`.

**Interfaces:** `PurificationChainEvaluator.Evaluate(PurificationChainRoute route): PurificationChainResult` rejects a physically incomplete route. The result exposes `Success`, `PurificationOutcome Outcome`, `IReadOnlyList<PurificationStream> Streams`, and `Feedback`. Each stream has `Outlet`, `Destination`, `PurificationPhase`, and `[Flags] PurificationComponent` content. `PurificationOutcome` includes `AspirinIsolated`, `NoCrystalsAtFilter`, `UnseparatedSlurry`, and `FiltrateCollected`.

- [ ] Write `PurificationAspirinChainTests` for the exact successful 5-1 links: the retained-solid stream contains aspirin and the liquid stream contains modeled soluble impurity; success names isolated crystals without claiming purity. Test filter-before-cool, cool-to-receiver, direct receiver, and choosing `FilterLiquidOut->AspirinProductIn`; assert their distinct stream states, failure codes, and explanations.
- [ ] Run `-testFilter PurificationAspirinChainTests`; expect RED for the missing evaluator.
- [ ] Implement the 5-1 branch of `Evaluate` using route links and explicit sample states. Keep the input as the Room 4 crude mixture; do not model yields or claim that all impurity is removed. Return reason codes as well as readable feedback.
- [ ] Re-run the focused tests to PASS; commit only Task 2 files with `feat: evaluate aspirin isolation chain`.

### Task 3: Three-component extraction evaluator

**Files:** Create `PurificationExtractionRules.cs` and `.meta`, modify `PurificationChainEvaluator.cs` / `PurificationChainResult.cs`, create `Assets/EsterQuest/Editor/PurificationExtractionChainTests.cs` and `.meta`.

**Interfaces:** `PurificationExtractionRules.Evaluate(PurificationChainRoute route): PurificationChainResult` is called by `PurificationChainEvaluator.Evaluate` for `Extraction`. Add outcomes `ThreeFractionsRouted`, `StrongBaseFirst`, `WeakBaseTwice`, `WrongFractionLabels`, `FilterRetainsNothing`, and `DistillationLeavesMixedResidue`. Components distinguish `BenzoicAcid`, `Phenol`, `Methylbenzene`, `Benzoate`, and `Phenoxide`.

- [ ] Write `PurificationExtractionChainTests`: bicarbonate then hydroxide with correct links yields aqueous benzoate, aqueous phenoxide, and methylbenzene-rich organic streams; hydroxide first co-extracts benzoate and phenoxide; bicarbonate twice leaves phenol with methylbenzene; swapping two jars preserves actual chemistry but fails labeling; filter yields no retained solid; distillation yields a methylbenzene-rich diagnostic stream and a mixed benzoic-acid/phenol residue.
- [ ] Run `-testFilter PurificationExtractionChainTests`; expect RED for the unimplemented extraction branch.
- [ ] Implement selective component transfer and the two diagnostic alternatives. Represent ionic forms in aqueous outputs and keep neutral forms in organic outputs. No pKa, temperatures, quantitative purity, or later acidification simulation.
- [ ] Re-run the focused tests to PASS; commit only Task 3 files with `feat: evaluate Room 5 extraction fractions`.

### Task 4: Bench trial, gating, and input ownership

**Files:** Create `PurificationBenchController2D.cs` and `.meta`, `Assets/EsterQuest/Editor/PurificationBenchControllerTests.cs` and `.meta`.

**Interfaces:** `PurificationBenchController2D : MonoBehaviour, ILevelObjectiveState` exposes `Configure(PurificationChainStage stage, string levelId, MonoBehaviour presenter)`, `bool TryConnect(PurificationPortId output, PurificationPortId input, out string issue)`, `void SetWash(int pass, PurificationWash wash)`, `bool TrySend()`, `void MarkResultInspected()`, `bool TryCollectAspirin()`, `void ResetTrial()`, `LastResult`, `FailedAttempts`, `IsActiveBay`, `IsCompleted`, `CanRun`, and `GetObjectiveOnEntry()`. Define `IPurificationSamplePresenter` here with `Play(route, result, Action onShown)`, `RenderCompleted(result)`, and `ResetView()`; `Configure` requires its `MonoBehaviour` argument to implement that interface. Tests use a fake presenter, so this task compiles before Task 5. Presenter completion calls back once; the controller owns `CompleteLevel`, never the view.

- [ ] Write `PurificationBenchControllerTests`: preview/config changes do not complete a stage; one Send starts one run; repeated Send during animation is ignored; a wrong complete route increments failures but leaves gates closed; an incomplete route does not increment failures; 5-1 requires `Room4CrudeState.Delivered`, result inspection, and retained-solid collection; 5-2 clears only after the correct result is shown; Reset preserves Delivered; cleared re-entry stays complete and cannot be reset.
- [ ] Run `-testFilter PurificationBenchControllerTests`; expect RED because the controller is absent.
- [ ] Implement the controller against Tasks 1–3. Guard by active scene/`currentLevelId` as the old station does, and keep short objective text. Defer display and keyboard input to Task 5.
- [ ] Re-run the focused tests to PASS; commit only Task 4 files with `feat: manage Room 5 chain trials`.

### Task 5: Close-up controls and visible streams

**Files:** Create `PurificationBenchPanel2D.cs`, `PurificationSamplePresenter2D.cs`, their `.meta` files, and `Assets/EsterQuest/Editor/PurificationBenchPresentationTests.cs` plus `.meta`.

**Interfaces:** `PurificationBenchPanel2D.Configure(PurificationBenchController2D owner, PlayerController player, PlayerInteractor2D interactor)`; `Open()`, `Close()`, `Select(PurificationPortId port)`, `CancelSelection()`, and `PressSend()` own keyboard focus, link preview, and panel visibility. `PurificationSamplePresenter2D : MonoBehaviour, IPurificationSamplePresenter` implements `Play(PurificationChainRoute route, PurificationChainResult result, Action onShown)` to animate to the actual outlets and invoke `onShown` once; `RenderCompleted(result)` and `ResetView()` support re-entry/reset.

- [ ] Write `PurificationBenchPresentationTests`: opening the panel disables player movement and world `E` interaction while saving prior enabled states; selecting an output draws preview only; selecting an input confirms one link; `Esc` cancels selection or closes; opening `E` cannot also select/send; dialogue and animation suppress edits; the presenter labels every visible 5-2 stream with text/phase/shape, not only color; completion callback occurs once; closing during an animation cannot duplicate or lose the result.
- [ ] Run `-testFilter PurificationBenchPresentationTests`; expect RED because panel/presenter are absent.
- [ ] Implement a close-up sized for a **640×360 reference canvas** with labels at least 16 reference pixels and keyboard focus via arrows/WASD, `E` to select/confirm, `Esc` to cancel/close. Disable `PlayerController` and `PlayerInteractor2D` only while the panel owns input; restore their previous enabled states on close or destroy. Keep Send distinct from link selection and keep the result visible until acknowledged.
- [ ] Re-run focused tests to PASS; commit only Task 5 files with `feat: show and control Room 5 separation bench`.

### Task 6: Rebuild and save the two playable bays

**Files:** Modify `PurificationLabSceneSetup.cs`, `PurificationLab.unity`, `PurificationHintBoard2D.cs`, `PurificationSampleWindow2D.cs`, `PurificationResetControl2D.cs`; update `Assets/EsterQuest/Editor/Tests/PurificationLabSceneTests.cs`, `PurificationFlowStationTests.cs`, `PurificationFlowEvaluatorTests.cs`, `PurificationLabPlayModeTests.cs`, `ReactionSetupWingSceneTests.cs`, `Assets/EsterQuest/Editor/PurificationSampleFollowRegressionTests.cs`, and `CohesionSavedSceneRegressionTests.cs`. Retire obsolete `PurificationFlowStation2D.cs` / `PurificationFlowEvaluator.cs` after those references are migrated.

**Interfaces:** The builder creates two `PurificationBenchController2D` bays named `Room5_Level1` and `Room5_Level2`, each with `BenchArtSlot`, `BenchPanel`, `SampleArtSlot`, `ConceptHintBoard`, and `ResetTrial`. `LevelManager` and `LevelEntryTrigger` point their `objectiveStateSource` to the respective controller. Hint, sample inspection, and Reset interactables call that controller's public methods.

- [ ] Update the saved-scene tests to assert both benches, D, accessible north-wall hints, named art slots, 5-2 filter/distillation alternatives and three fraction receivers, camera zones `room5_1` and `room5_2`, gate IDs, final transition, no `TransparentSampleChannel`/`ControlTrack`/old `WindowFrame`, and free labmate navigation across each bay. Migrate `PurificationSampleFollowRegressionTests` to assert the sample reaches the selected outlet without player escort, and update `CohesionSavedSceneRegressionTests` and `ReactionSetupWingSceneTests` to find the new controller. Test a visible wrong-route result in PlayMode. Add a 640×360 layout assertion for panel bounds and label sizes.
- [ ] Run `-testFilter PurificationLabSceneTests` against the existing scene; expect RED for the missing bench objects and lingering lanes.
- [ ] Rebuild `Bay` in `PurificationLabSceneSetup` around one compact world bench per bay, and generate the close-up panel only for the active bay. Keep the existing spawn, `GateToLevel2`, `ExitDoorToFinalChamber`, D's director, Room 5 camera zones, divider seal, and Room 4 receipt. Give Fellow Labmate a full-bay roaming area clear of solids. Update the three world interactables and retire old flow code only after tests compile against the new interfaces.
- [ ] In the isolated Unity copy, run `& $room5Unity -batchmode -nographics -projectPath $room5Project -executeMethod PurificationLabSceneSetup.ApplyFromCommandLine -logFile (Join-Path $room5Project 'Temp\room5-scene-build.log')`; inspect the saved `PurificationLab.unity` diff and any unintended `AspirinApplicationChamber.unity` diff before bringing only intended scene changes into the source workspace.
- [ ] Run the migrated EditMode scene tests and the Room 5 PlayMode tests to PASS. Stage exact scene, builder, runtime, test, and `.meta` paths (force-add only the intended tests under the ignored `Editor/Tests` directory); commit `feat: replace Room 5 walking lanes with chain benches`.

### Task 7: Chemist D, wall hints, and journal copy

**Files:** Modify `EsterQuestDialogue.ink`, `EsterQuestDialogue.json`, `JournalEntryData.asset`, `PurificationHintBoard2D.cs`, `CohesionSceneApply.cs`; create `Assets/EsterQuest/Editor/PurificationChainNarrativeTests.cs` and `.meta`.

**Interfaces:** Expose `CohesionSceneApply.CompileDialogueOnly()` to compile Ink without rebuilding Rooms 2 or 4. Keep D's hub knot and room arrival automatic-once key; update D's 5-1 and 5-2 room knots. New journal IDs are `hint_room5_aspirin_chain`, `hint_room5_extraction_chain`, `note_room5_aspirin_chain`, `note_room5_extraction_fractions`, `progress_room5_aspirin_isolated`, and `progress_room5_extraction_routed`. The last two unlock from `room5_level1` and `room5_level2` respectively. Keep the *level* IDs; retire old practice-specific journal IDs from new unlock paths.

- [ ] Write `PurificationChainNarrativeTests`: D introduces the bench before each bay without giving a full sequence; 5-1 hint asks about solid formation and filtration; 5-2 hint contrasts carboxylic acid and phenol response to bases; wrong-run feedback names the observed contents; journal calls aqueous streams benzoate/phenoxide and explains later acidification; no player-visible practice-benzoic-acid, mirrored-walk, or old 5-2 aspirin objective remains. Check new IDs and existing progression unlocks.
- [ ] Run `-testFilter PurificationChainNarrativeTests`; expect RED on old copy and missing IDs.
- [ ] Revise Ink, hint scripts, objectives, and journal entries. Retire old Room 5 practice-specific IDs from unlock paths; the current `JournalManager` keeps discoveries only in memory, so verify a fresh load cannot display stale practice entries. Do not change unrelated Room 2/4 dialogue.
- [ ] Compile only Ink via `-executeMethod CohesionSceneApply.CompileDialogueOnly` in the isolated Unity copy; copy the intended JSON, run the narrative tests to PASS, and inspect generated dialogue for errors. Commit only Task 7 files with `feat: teach Room 5 separation outcomes`.

### Task 8: Normal-route verification and player-facing test guide

**Files:** Update `Assets/EsterQuest/Editor/Tests/PurificationLabPlayModeTests.cs`, `Assets/EsterQuest/Editor/CohesionSavedSceneRegressionTests.cs`, `docs/superpowers/room5-manual-playtest-guide.md`; add any missing focused regression test in `Assets/EsterQuest/Editor/`.

**Interfaces:** PlayMode tests use the public bench methods and actual scene interactions; no reflection into the retired walking-lane system.

- [ ] Write or update end-to-end tests for hub -> Room 4 vial delivery -> 5-1 wrong run and Reset -> correct isolation and inspection/collection -> closing divider and D's move -> 5-2 wrong strong-first run and Reset -> correct three fractions -> final-chamber exit. Include missing-vial gating, re-entry of cleared bays, camera bounds, and labmate access to the bench/hint/exit.
- [ ] Run the targeted PlayMode class to RED for any remaining integration gap; fix the owning code, scene, or copy, then run it to PASS. Run the focused EditMode filters from Tasks 1–7 and existing Room 4/5 transition, camera, and divider tests. Require completed XML with zero failures; do not claim a pass from a missing XML.
- [ ] Inspect Game view at 1920×1080 and 640×360 and record legibility, objective overlap, focus order, visible stream outcomes, and reachability in the playtest guide. Replace the old walking-branch instructions with both successful routes and each wrong-route observation from the spec.
- [ ] Ask a first-time player to solve the control tutorial without the chemical answer, then explain the 5-1 solid/filtrate and 5-2 bicarbonate-before-hydroxide reasoning. Record confusion and retries. Only rate the result **8/10 or higher** if this observation supports it; automated tests establish correctness, not learning quality.
- [ ] Commit only final regression and guide changes with `test: verify Room 5 separation chain progression`.

## Completion handoff

Report what changed, which Unity test XML files completed with zero failures, what the 640×360 and 1920×1080 views showed, and any first-time-player confusion. Keep the earlier visible-valve plan as superseded history. Do not start implementation until the creator reviews this plan and chooses its execution method.
