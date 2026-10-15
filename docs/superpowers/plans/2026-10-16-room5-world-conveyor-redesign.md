# Room 5 World Conveyor Redesign Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make both Room 5 purification puzzles playable through spaced world apparatus and a visible conveyor, with reliable SEND, readable outcomes, and intact chemistry and progression.

**Architecture:** Keep `PurificationChainRoute`, its validator/evaluator, and the two `PurificationBenchController2D` stages as the chemistry and progression core. A small stage-specific choice model maps world selector settings to a route. World controls edit those choices; a conveyor presenter animates the selected path and the evaluator's streams; the existing close-up becomes result-only. Rebuild and save only `PurificationLab.unity` after the runtime contracts work.

**Tech Stack:** Unity 6000.6.2f1, C#, Unity Input System, TextMeshPro, Ink, NUnit EditMode-hosted Unity tests, saved Unity scenes.

**Spec:** [Approved Room 5 world conveyor design](../specs/2026-10-16-room5-world-conveyor-redesign-design.md), extending the [full separation-chain design](../specs/2026-10-14-room5-full-separation-chain-design.md).

**Status:** Creator-approved plan, 2026-10-16. Native execution was selected for the earlier Room 5 plan and remains the execution method when implementation starts.

## Global Constraints

- Preserve `room5_level1`, `room5_level2`, `Room4CrudeState.Delivered`, Chemist D, journal unlocks, per-bay cameras, closing divider, and `AspirinApplicationChamber` transition.
- 5-1 succeeds with crude vial → cooling → filtration → retained-solid collection; say **isolated aspirin crystals**, never certified pure or medicine-ready.
- 5-2 succeeds with bicarbonate then hydroxide, routing benzoate aqueous to A, phenoxide aqueous to B, methylbenzene-rich organic to C. These are fractions; the existing later-acidification card remains required.
- A physically complete wrong route must run. Missing active-path choices block SEND with a named, highlighted control. Retrying after a wrong inspection preserves choices and vial; RESET explicitly clears the current trial.
- 5-1 has three world selectors; 5-2 has two wash selectors and three receiver diverters. Diagnostic filter/distillation choices unlock only after one inspected extraction run.
- The sample travels on selected world conveyor segments before result inspection. There are no OUT/IN badges, bottom status strip, or permanent instruction panel. Keep the north-wall hint conceptual and use named art slots only.
- Do not start by requiring the user to run the novice test: the creator explicitly chose to test after implementation. Record the 8/10 learning target as unverified until then.
- The working tree contains unrelated dirty files. Stage exact task files only. Use a disposable Unity project copy if the user's open editor locks the source project; never overwrite its `Library` or unrelated scene edits.

## File and interface map

| Responsibility | Files |
| --- | --- |
| Stage-specific selector state and route projection | Create `Assets/EsterQuest/Scripts/Purification/PurificationConveyorChoices.cs` and `PurificationConveyorController2D.cs`; modify `PurificationBenchController2D.cs` to accept a projected editing route. |
| World controls and SEND feedback | Create `PurificationWorldSelector2D.cs`; modify `PurificationWorldWash2D.cs`, `PurificationWorldMethod2D.cs`, `PurificationWorldSend2D.cs`, `PurificationResetControl2D.cs`; retire `PurificationWorldPort2D.cs` at scene cutover. |
| Actual `E` interaction handoff | Modify `Assets/EsterQuest/Scripts/Interaction/PlayerInteractor2D.cs` and, only if needed to report visible-message state, `InteractionUI.cs`. |
| World route drawing and playback | Modify `PurificationWorldRoute2D.cs`; create `PurificationConveyorSegment2D.cs` and `PurificationConveyorPresenter2D.cs`; retire panel-only `PurificationSamplePresenter2D.cs` at scene cutover if no other scene uses it. |
| Result inspection and duplicate-jar contents | Modify `PurificationBenchPanel2D.cs`, `PurificationSampleWindow2D.cs`, `PurificationBenchController2D.cs`; create `PurificationFractionMap.cs` to aggregate streams by destination for display. Change `PurificationChainEvaluator.cs` only for the filter-before-cooling observation; keep `PurificationExtractionRules.cs` chemically authoritative. |
| Authored world and saved scene | Modify `Assets/EsterQuest/Editor/PurificationLabSceneSetup.cs` and `Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity`; preserve non-generated children and other scenes. |
| Regression evidence | Update `PurificationWorldInteractionTests.cs`, `PurificationWorldProgressionPlayModeTests.cs`, `PurificationWorldStationsSceneTests.cs`, `Assets/EsterQuest/Editor/Tests/PurificationLabSceneTests.cs`, `PurificationBenchControllerTests.cs`, and `docs/superpowers/room5-manual-playtest-guide.md`; add focused test files by responsibility. |

## Review Focus

1. Moving from one selector to another after a short local message: the first `E` press must operate the new selector. Task 1 pins this with actual keyboard input.
2. Changing a 5-1 filter-first choice after previously selecting COOL → FILTER: rebuild the active route without a loop or stale line. Task 2 tests this.
3. Assigning two 5-2 streams to one jar: SEND must run and show combined contents there and empty unused jars. Tasks 2 and 5 test this.
4. Sending a correct route while the Room 4 vial is absent, or pressing SEND during playback: no result starts; a specific local status explains the first case. Tasks 3 and 4 test this.
5. Entering either bay at 640×360 with HUD visible: all switches must be reachable, the first station discoverable, and no label/control hidden. Tasks 6 and 7 test this in scene and Game view.

## Verification command

Use the existing focused runner against the disposable Unity copy, refreshing changed `Assets`, `Packages`, and `ProjectSettings` files before each run. From the project root:

```powershell
& '.superpowers/sdd/2026-10-14-room5-full-separation-chain/run-focused-test.ps1' -Filter '<ExactTestClass>' -Platform EditMode -Label '<unique-label>'
```

The runner must write NUnit XML with the selected tests present and `failed="0"`. A missing XML, zero selected tests, or an editor-lock message is not a pass. Do not run simultaneous Unity processes against one copy. First make each new behavior test fail under NUnit against the current implementation, then implement and rerun it. If a new C# type does not compile yet, use a compile-safe reflection/scene assertion first; a compiler error is not the intended red test.

### Task 1: One-press world interaction

**Files:** Modify `PlayerInteractor2D.cs`; conditionally modify `InteractionUI.cs`; create `Assets/EsterQuest/Editor/PurificationConveyorInputTests.cs` and `.meta`.

**Interfaces:** `PlayerInteractor2D` keeps one visible message owner. `E` dismisses a message only while interacting again with that same owner and while its message is actually shown; switching to a different focused object immediately operates it. Dialogue dismissal remains unchanged.

- [ ] **Step 1: Write failing keyboard tests.** `EFromSelectorToAnotherSelectorRunsBothOnce` asserts two world objects each receive exactly one `Interact` on consecutive `E` presses after movement. `RepeatedEAtSelectorCyclesWithoutInvisibleDismissal` asserts two presses at one switch select two choices when no legacy message is visible. `LegacyMessageAtSameObjectStillDismisses` preserves existing dialogue-style behavior.
  ```csharp
  Assert.That(first.InteractCount, Is.EqualTo(1));
  Assert.That(second.InteractCount, Is.EqualTo(1));
  Assert.That(selector.InteractCount, Is.EqualTo(2));
  ```
- [ ] **Step 2: Run** `-Filter PurificationConveyorInputTests`; expect the first two behavior assertions to fail under NUnit.
- [ ] **Step 3: Implement** message ownership/visibility handling in `PlayerInteractor2D.TryInteract()` and on focus change. Keep `InteractionUI.ShowMessage`/`HideMessage` semantics for other rooms; expose `IsMessageVisible` only if the interactor cannot determine it otherwise.
- [ ] **Step 4: Run** `PurificationConveyorInputTests` and existing interaction tests to zero failures; commit only Task 1 files.

### Task 2: Finite conveyor choices and route projection

**Files:** Create `PurificationConveyorChoices.cs`, `PurificationConveyorController2D.cs`, their `.meta` files, and `Assets/EsterQuest/Editor/PurificationConveyorChoicesTests.cs`; modify `PurificationBenchController2D.cs` for `bool ReplaceEditingRoute(PurificationChainRoute route)`. Modify `PurificationChainResult.cs` and `PurificationChainEvaluator.cs` for a distinct filter-before-cooling outcome.

**Interfaces:** `AspirinFeedChoice { Unset, Cool, Filter, Direct }`, `AspirinCoolChoice { Unset, Filter, Direct }`, `AspirinFilterChoice { Unset, SolidToProduct, FiltrateToProduct, FiltrateToCool }`, and `FractionJarChoice { Unset, A, B, C }`. `PurificationConveyorControlId { Feed, CoolOutlet, FilterOutlet, Wash1, Wash2, FirstAqueous, SecondAqueous, FinalOrganic }`. `PurificationConveyorChoices(PurificationChainStage stage)` stores the three relevant route choices; `SetFeed`, `SetCoolOutlet`, `SetFilterOutlet`, `SetFractionJar(PurificationPortId output, FractionJarChoice jar)`, and `Reset` change them. `BuildRoute(PurificationWash first, PurificationWash second, PurificationSourceMethod method)` creates a fresh `PurificationChainRoute`; `FirstMissing(PurificationChainRoute route)` maps validator failures to a named active control. `PurificationConveyorController2D.Configure(PurificationBenchController2D bench, PurificationWorldRoute2D display)`, `Choices`, `Cycle(PurificationConveyorControlId id)`, `ResetChoices()`, and `CurrentLabel(id)` own this model at runtime and project it onto the bench. The bench accepts the fresh route only while its bay is active and editing. Add `PurificationOutcome.FilterBeforeCooling` for the filter → cool → receiver trial.

- [ ] **Step 1: Write failing tests.** `AspirinSuccessProjectsThreeLinks` checks COOL → FILTER → retained solid; `FilterFirstTerminatesAtReceiverWithoutCycle` checks FILTER → COOL → DIRECT even after a prior COOL → FILTER setting; `FilterFirstOutcomeSaysCrystalsFormedAfterFilter` checks the distinct, chemically accurate wrong-run result; `ChangingOneChoiceRemovesStaleLinks` checks no previously selected route remains; `DuplicateJarChoicesRemainRunnable` checks two fraction outputs may target A; `InactiveAspirinSelectorsAreNotMissing` checks DIRECT is runnable without cool/filter settings; `DiagnosticMethodRetainsExtractionChoices` checks toggling Filter/Distillation/Extraction restores five extraction choices.
  ```csharp
  Assert.That(PurificationRouteValidator.Validate(filterFirst).IsComplete, Is.True);
  Assert.That(PurificationChainEvaluator.Evaluate(filterFirst).Outcome,
      Is.EqualTo(PurificationOutcome.FilterBeforeCooling));
  Assert.That(PurificationRouteValidator.Validate(duplicateJarRoute).IsComplete, Is.True);
  ```
- [ ] **Step 2: Run** `PurificationConveyorChoicesTests`; expect missing behavior to fail under NUnit.
- [ ] **Step 3: Implement** the choice model, serialized scene controller, and `ReplaceEditingRoute`. Project only the active path and keep fixed extraction links. A filter-first projection forces the cooling outlet to the direct receiver for that trial, while retaining the user's previously chosen cooling setting for later routes. Correct evaluator feedback for this path; the filter retained nothing, and downstream cooling formed a slurry that was not filtered again.
- [ ] **Step 4: Run** route-choice, `PurificationChainRouteTests`, `PurificationAspirinChainTests`, and `PurificationExtractionChainTests`; commit Task 2 files.

### Task 3: Wrong-run retry and SEND readiness

**Files:** Modify `PurificationBenchController2D.cs`, `PurificationWorldSend2D.cs`, and `PurificationResetControl2D.cs`; update `PurificationBenchControllerTests.cs`; create `PurificationConveyorSendTests.cs` and `.meta`.

**Interfaces:** `bool TrySend(out string reason, out PurificationPortId missingOutput)` is an overload of the existing `TrySend()`. `MarkResultInspected()` returns a failed run to `Editing` while retaining `LastResult` and current choices; a successful run still requires crystal collection or recovery-card acknowledgement. `ResetTrial()` clears choices and result only on explicit RESET. The world SEND receives the choice model/controller and names/highlights `FirstMissing`; it does not open a Build panel.

- [ ] **Step 1: Write failing tests.** `MissingVialNamesRoom4Handoff`, `MissingActiveSelectorNamesItsStation`, `CompleteWrongWashRuns`, `WrongInspectionPreservesChoicesForOneChange`, `SendDuringPlaybackDoesNotStartSecondRun`, and `ResetDoesNotConsumeDeliveredVial` assert the named states and outcomes.
  ```csharp
  Assert.That(bench.TrySend(out string reason, out _), Is.False);
  Assert.That(reason, Does.Contain("Room 4"));
  Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.Editing));
  Assert.That(bench.LastResult.Outcome, Is.EqualTo(PurificationOutcome.StrongBaseFirst));
  ```
- [ ] **Step 2: Run** `PurificationConveyorSendTests` and `PurificationBenchControllerTests`; record the behavioral failures.
- [ ] **Step 3: Implement** readiness and wrong-run state transitions. The controller remains the sole caller of `PurificationChainEvaluator.Evaluate`; SEND uses its reason and only local world status. Wire RESET to clear both the choice model and bench route.
- [ ] **Step 4: Rerun** both classes to zero failures; commit Task 3 files.

### Task 4: World switches and visible conveyor playback

**Files:** Create `PurificationWorldSelector2D.cs`, `PurificationConveyorSegment2D.cs`, `PurificationConveyorPresenter2D.cs` and `.meta`; modify `PurificationWorldRoute2D.cs`, `PurificationWorldWash2D.cs`, `PurificationWorldMethod2D.cs`, `PurificationWorldSend2D.cs`; update `PurificationWorldInteractionTests.cs`; create `PurificationConveyorPlaybackTests.cs` and `.meta`.

**Interfaces:** `PurificationWorldSelector2D.Configure(PurificationConveyorController2D owner, PurificationConveyorControlId id, TMP_Text label)` cycles one finite choice per `Interact`. `PurificationConveyorSegment2D.Configure(PurificationPortId output, PurificationPortId input, Vector2[] waypoints)` stores one drawn route segment and exposes `IsBright` for visual tests. `PurificationWorldRoute2D.RefreshRoute(PurificationChainRoute route)` dims unselected segments and brightens selected right-angle branches, using arrows/labels as well as color; `HighlightMissing(PurificationConveyorControlId id)` marks one control. `PurificationConveyorPresenter2D.Configure(PurificationBenchController2D bench, PurificationBenchPanel2D resultPanel, PurificationWorldRoute2D display)` plus `IPurificationSamplePresenter` moves a sample marker along the relevant segments, invokes `onShown`, advances each step after a short observation pause, and renders the completed result without opening the close-up. It cancels motion on RESET/scene unload.

- [ ] **Step 1: Write failing tests.** `SelectorCyclesOneChoicePerPress`, `UnselectedBranchesStayFaint`, `SendMovesSampleOnlyOnSelectedSegments`, `CoolingAndFilteringShowDistinctStationCaptions`, `WashSplitsShowTwoLabeledStreams`, `PlaybackLocksEditing`, and `ResetCancelsMotion` cover controls and playback. Test world `E` through the interactor as well as direct component calls.
  ```csharp
  Assert.That(owner.Choices.Feed, Is.EqualTo(AspirinFeedChoice.Cool));
  Assert.That(selectedSegment.IsBright, Is.True);
  Assert.That(otherSegment.IsBright, Is.False);
  Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.AwaitingInspection));
  ```
- [ ] **Step 2: Run** `PurificationWorldInteractionTests` and `PurificationConveyorPlaybackTests`; expect the new behavior to fail.
- [ ] **Step 3: Implement** controls/display/presenter. Keep the stage result model unchanged; use the evaluator's `PurificationStep` and streams for observations. Replace the panel presenter only after the world presenter drives `StepPlayback` to `AwaitingInspection` without a panel open.
- [ ] **Step 4: Rerun** both test classes and existing presenter tests; commit Task 4 files.

### Task 5: Result close-up and merged receiver contents

**Files:** Create `PurificationFractionMap.cs` and `.meta`; modify `PurificationBenchPanel2D.cs`, `PurificationSampleWindow2D.cs`, `PurificationWorldRoute2D.cs`, `Room5ChemistDDirector2D.cs`, `Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.ink` and `.json`; update `PurificationBenchPresentationTests.cs`, `PurificationChainNarrativeTests.cs`, and `PurificationBenchControllerTests.cs`.

**Interfaces:** `PurificationFractionMap.ForDestination(PurificationChainResult result, PurificationPortId destination)` returns a `PurificationFraction` with combined `Components` and `IsEmpty`. The panel opens only from `InspectResult` after playback and shows the full fraction map, specific cause, and existing later-acidification card. Wrong result inspection leaves the result visible in the world while editing resumes.

- [ ] **Step 1: Write failing tests.** `TwoOutputsToOneJarShowCombinedComponentsAndEmptyOthers`, `WrongResultExplainsStrongFirstOrWeakTwice`, `FilterBeforeCoolingHasItsOwnAccurateExplanation`, `InspectResultOpensReadableCloseUp`, `AspirinStillRequiresSolidCollection`, and `ExtractionStillRequiresRecoveryAcknowledgement` assert display and gate behavior. Include the diagnostic filter/distillation outcomes.
  ```csharp
  Assert.That(PurificationFractionMap.ForDestination(result, PurificationPortId.BenzoateJarIn).Components,
      Is.EqualTo(PurificationComponent.Benzoate | PurificationComponent.Phenoxide));
  Assert.That(PurificationFractionMap.ForDestination(result, PurificationPortId.PhenoxideJarIn).IsEmpty, Is.True);
  Assert.That(bench.IsCompleted, Is.False);
  ```
- [ ] **Step 2: Run** the presentation/narrative/controller classes; expect the new receiver-map and result-only behavior to fail.
- [ ] **Step 3: Implement** destination aggregation and result display. Remove route editing, OUT/IN focus, and SEND from the close-up only after world selectors handle them. Add a Chemist D response and compiled Ink knot for `FilterBeforeCooling`; preserve the other outcome-specific dialogue, conceptual wall hint, journal unlocks, and product wording.
- [ ] **Step 4: Rerun** the three classes; commit Task 5 files.

### Task 6: Clean saved world layout

**Files:** Modify `PurificationLabSceneSetup.cs` and `PurificationLab.unity`; update `PurificationWorldStationsSceneTests.cs` and `Assets/EsterQuest/Editor/Tests/PurificationLabSceneTests.cs`.

**Interfaces:** Each `Room5_Level*` contains a central conveyor with separate `SourceStation`, apparatus stations, one reachable selector per meaningful choice, `SendSampleControl`, `ResetTrial`, `InspectResult`, and separate receiving area. `BenchPanel` is result-only. The 5-2 side diagnostic console stays away from the first extraction choices. Art slots remain named, and saved scene references point to the new components rather than old `PurificationWorldPort2D` badges.

- [ ] **Step 1: Write failing saved-scene tests.** Check exactly three 5-1 selectors and five 5-2 choices, spacing between trigger bounds, at least one player-width aisle around solids, receiver separation, first feed near bay entry, north-wall hint, visible SEND, no `PurificationWorldPort2D` or `RouteStatus` bottom strip, D/labmate reachability, camera zones, and unchanged divider/final-exit IDs.
  ```csharp
  Assert.That(first.GetComponentsInChildren<PurificationWorldSelector2D>().Length, Is.EqualTo(3));
  Assert.That(second.GetComponentsInChildren<PurificationWorldPort2D>().Length, Is.Zero);
  Assert.That(second.Find("RouteStatus"), Is.Null);
  Assert.That(new SerializedObject(exit).FindProperty("requiredLevelId").stringValue,
      Is.EqualTo("room5_level2"));
  ```
- [ ] **Step 2: Run** both scene-test classes against the current saved scene; expect layout assertions to fail.
- [ ] **Step 3: Update** the Room 5 builder and use only `PurificationLabSceneSetup.ApplyFromCommandLine` in the disposable project. Inspect generated YAML and save **only** the Room 5 scene; do not invoke broad scene rebuilds. Bring the intended scene output into the workspace after comparing the diff. Retire obsolete port/panel-only components only after no scene or test references them.
- [ ] **Step 4: Rerun** scene tests and Room 5 camera/navigation/divider tests; commit exact builder, scene, and test files.

### Task 7: Normal progression, visual gate, and player test guide

**Files:** Update `PurificationWorldProgressionPlayModeTests.cs`, `Assets/EsterQuest/Editor/Tests/PurificationLabPlayModeTests.cs`, `docs/superpowers/room5-manual-playtest-guide.md`; add any focused missing regression in `Assets/EsterQuest/Editor/`.

**Interfaces:** Tests use normal hub → Room 4 vial handoff → 5-1 → 5-2 → final-chamber progression and actual world `E` interactions. An inspected wrong trial can be corrected by changing one choice without RESET.

- [ ] **Step 1: Write failing end-to-end tests.** Drive 5-1 direct/cool-only/filter-first mistakes and success; inspect and collect crystals. Drive 5-2 strong-first, weak-twice, duplicate/swap jars, then success; inspect, acknowledge recovery, and open final door. Assert D dialogue, HUD objectives, journal notes, Fellow Labmate movement, and closing divider survive.
  ```csharp
  Assert.That(progress.IsLevelCleared("room5_level1"), Is.False); // before crystal collection
  Assert.That(progress.IsLevelCleared("room5_level2"), Is.False); // before recovery acknowledgement
  Assert.That(finalDoor.IsUnlocked, Is.True); // after both complete
  ```
- [ ] **Step 2: Run** the progression classes; fix only integration gaps revealed by failures and rerun to zero failures. Run the full relevant Room 4/5, camera, divider, and interaction test filters once after the saved scene is final.
- [ ] **Step 3: Inspect** both bays in Game view at exactly 640×360 and 1920×1080. Record whether the HUD obscures a control, whether each selector/SEND/receiver is discoverable and reachable, whether the sample visibly follows chosen branches, and whether result text is readable. Correct concrete visual defects and recheck.
- [ ] **Step 4: Update** the playtest guide with the successful routes, each runnable wrong route and expected feedback, one-choice retry, RESET, diagnostics, and final exit. Leave a first-time-player observation sheet for the creator's later test; do not state that the 8/10 learning target has been verified until that observation occurs. Commit exact test and guide files.

## Completion handoff

Report code and saved-scene changes, focused NUnit XML counts, 640×360 and 1920×1080 observations, and any remaining user-run playtest question. The previous port-control implementation plan is superseded in its Room 5 control, presentation, and verification tasks by this plan; its chemistry and progression decisions remain in force through the linked designs.
