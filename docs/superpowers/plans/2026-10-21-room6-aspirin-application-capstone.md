# Room 6 Aspirin Application Chamber Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make Room 6 a playable, world-embedded aspirin evidence case with specific feedback, journal closure, a prototype-end screen, and verified 12-level traversal.

**Architecture:** A small pure evaluator decides whether four evidence choices form a coherent aspirin case. World evidence cards and a review table own interaction; a room narrative component connects reviews to Mentor, the labmate, journal, progression, and the end screen. A Room 6-only editor builder saves the placeholder layout, while tests and a recorded full run prove the result.

**Tech Stack:** Unity 6000.6.2f1, C#, Unity 2D physics/Input System, Ink, TextMeshPro, NUnit EditMode and PlayMode tests.

**Spec:** [Approved Room 6 capstone design](../specs/2026-10-21-room6-aspirin-application-capstone-design.md).

## Global Constraints

- Keep `room6`, `room6_level1`, the saved `AspirinApplicationChamber` scene, and Room 5-2's existing transition names and gating.
- Use the established E interaction, `InteractableObject.SetInteractionFocus`, `NpcInkInteractable`, `LabmateMistakeTracker`, `JournalManager`, and `LevelProgressionManager` patterns; do not add a new movement control or full-screen result popup.
- Treat Room 5-1's accepted aspirin jar as an archived specimen in Room 6; Room 5-2 remains the separate methyl benzoate assessment.
- The accepted story is salicylic acid + ethanoic anhydride with a suitable acid catalyst and controlled warming → crude aspirin + ethanoic acid; cooling then filtering retains aspirin crystals. Do not call that isolation proof of analytical purity or medical approval. Allow either suitable acid catalyst taught in Room 4.
- Make placeholders and interaction text readable at 640×360 and 16:9; keep Mentor south of a horizontal review table, clear approaches, and labmate navigation around all colliders.
- The current checkout contains unrelated Room 2–5 changes. Inspect the task-owned diff before every commit and stage only the intended files or hunks. Preserve the saved Room 6 arrival objects and Room 5 builder's read-only final-scene validation.
- Run named Unity fixtures in the Editor Test Runner while the project is open. Batch-mode `-runTests` is an alternative only with a free project lock; require completed result XML containing the selected tests and zero failures before reporting a pass.

## Review Focus

1. **Additively preloaded Room 6 while Room 5 is active:** automatic Mentor dialogue and Room 6 card interactions must wait for Room 6 to be the active scene. Task 5 tests this.
2. **A card assigned to the wrong station or a stale card after scene re-entry:** reject the choice without altering a different table slot. Tasks 1 and 2 test this.
3. **Two nearby cards in player reach:** only the focused card highlights and receives E, with the selected table slot unambiguous. Task 5 tests this at the target resolution.
4. **Success dialogue closed early or an end screen dismissed with E:** show the ending once and suppress that same E from immediately re-triggering the table. Task 4 tests this.
5. **Repeated review, room revisit, or an already cleared `room6_level1`:** no second completion, duplicate journal unlock, or automatic ending; controls remain usable. Tasks 3 and 4 test this.

---

### Task 1: Pure aspirin case evaluation

**Files:** Create `Assets/EsterQuest/Scripts/Capstone/AspirinCaseRules.cs` and its `.meta`; create `Assets/EsterQuest/Editor/AspirinCaseRulesTests.cs` and its `.meta`.

**Interfaces:** Define `AspirinEvidenceStation { Structure, Reaction, Isolation, Application }`, `AspirinReviewStatus { Incomplete, Wrong, Accepted }`, `AspirinEvidenceChoice`, and `AspirinCaseReview` with `Status`, `Station`, and `Choice` properties. `AspirinCaseRules.IsChoiceForStation(AspirinEvidenceStation, AspirinEvidenceChoice) : bool` and `AspirinCaseRules.Evaluate(IReadOnlyDictionary<AspirinEvidenceStation, AspirinEvidenceChoice>) : AspirinCaseReview` are the only rule entry points.

The `AspirinEvidenceChoice` IDs are `None`; `StructureIsolatedAspirin`, `StructureCrudeAspirin`, `StructureSalicylicAcid`, `StructureMethylSalicylate`; `ReactionAnhydrideCatalystWarm`, `ReactionFischerWater`, `ReactionWrongDonor`, `ReactionMissingConditions`; `IsolationCoolFilterSolid`, `IsolationFilterFirst`, `IsolationFiltrate`, `IsolationAppearanceMeansPure`; and `ApplicationResearchCandidate`, `ApplicationSameAsSalicylic`, `ApplicationScentProof`, `ApplicationReadyForPatients`. The first ID in each station group is accepted. Evaluate all missing stations first, then the first wrong station, always in Structure → Reaction → Isolation → Application order. Preserve the actual wrong `Choice` in the result so Mentor can distinguish mistakes.

- [ ] **Step 1: Write failing EditMode tests.** `AllFourAcceptedChoicesPass`; parameterized `EveryDecoyIdentifiesItsOwnStationAndChoice`; `FirstMissingStationIsNamedBeforeWrongChoice`; `CrossStationChoiceIsRejected`; and `NullOrEmptySelectionsAreIncomplete` assert the exact statuses and stable order above.
- [ ] **Step 2: Run the fixture red.** Test Runner → EditMode → `AspirinCaseRulesTests` → Run Selected. Expected: compile or test failure because the rule API does not yet exist.
- [ ] **Step 3: Implement the enum types, immutable review result, and two static methods in `AspirinCaseRules.cs`.** The evaluator must not reference GameObjects, Ink, or journal state.
- [ ] **Step 4: Run the fixture green.** The selected tests all pass, including every decoy and missing case.
- [ ] **Step 5: Commit only Task 1 files** after inspecting their diff.

### Task 2: World card selection and table state

**Files:** Create `Assets/EsterQuest/Scripts/Capstone/AspirinCaseController2D.cs`, `AspirinEvidenceCard2D.cs`, and `AspirinCaseReviewTable2D.cs` with `.meta`; create `Assets/EsterQuest/Editor/AspirinCaseWorldInteractionTests.cs` with `.meta`.

**Interfaces:** `AspirinCaseController2D : MonoBehaviour, ILevelObjectiveState` exposes `Configure(TMP_Text[] slotLabels)`, `GetSelection(AspirinEvidenceStation) : AspirinEvidenceChoice`, `TrySelect(AspirinEvidenceStation, AspirinEvidenceChoice) : bool`, `Review() : AspirinCaseReview`, `GetObjectiveOnEntry() : string`, `EvidenceChanged` and `Reviewed` events. `AspirinEvidenceCard2D : InteractableObject` exposes `Configure(AspirinCaseController2D owner, AspirinEvidenceStation station, AspirinEvidenceChoice choice, string label, string observation, SpriteRenderer focus, SpriteRenderer selected)`; E calls `TrySelect`. `AspirinCaseReviewTable2D : InteractableObject` exposes `Configure(AspirinCaseController2D owner)` and calls `Review`. The controller owns one choice per station and four table-slot views; changing a card updates only its slot and retains the other three.

- [ ] **Step 1: Write failing tests.** Assert that choosing any card updates exactly one slot, replacing a choice is immediate, invalid/stale cards cannot change state, `Review` reports missing or first wrong evidence without clearing the level, and a correct four-card state emits one accepted review. Assert `SetInteractionFocus` changes only the targeted card's highlight and selected indication persists after focus leaves.
- [ ] **Step 2: Run `AspirinCaseWorldInteractionTests` red** in EditMode Test Runner. Expected: absent controller/cards/table API.
- [ ] **Step 3: Implement the three components.** Use short in-world labels and the existing readable `DialogueBoxUI`/`InteractionUI` for inspect text; the table slot retains a visible short name or icon. Do not create a modal results screen. Guard interactions by active scene and `room6_level1` location.
- [ ] **Step 4: Run `AspirinCaseRulesTests` and `AspirinCaseWorldInteractionTests` green.** Review must remain edit-and-retry, with no resource cost.
- [ ] **Step 5: Commit only Task 2 files** after inspecting their diff.

### Task 3: Mentor review, labmate hints, and journal

**Files:** Create `Assets/EsterQuest/Scripts/Capstone/AspirinCaseNarrative2D.cs` and `.meta`; modify `Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.ink` and compiled `EsterQuestDialogue.json`; modify `Assets/EsterQuest/Data/JournalEntryData.asset`; create `Assets/EsterQuest/Editor/AspirinCaseNarrativeTests.cs` and `.meta`.

**Interfaces:** `AspirinCaseNarrative2D.Configure(AspirinCaseController2D controller, NpcInkInteractable mentor)` subscribes to `Reviewed` and exposes `event Action SuccessDialogueFinished` for Task 4. For missing evidence it announces the station and keeps the objective actionable. For a wrong complete review it maps `(Station, Choice)` to a `mentor_room6_*` Ink knot, records `room6:<station>` in `LabmateMistakeTracker`, sets the revise objective, and unlocks the corresponding `hint_room6_<station>` once. On first structure-card inspection it unlocks `disc_room6_case`. For accepted review it calls `CompleteLevel("room6_level1")` once, starts `mentor_room6_success`, and raises `SuccessDialogueFinished` when that dialogue closes. Provide `mentor_room6_intro` as a one-time automatic knot and a repeatable goal reminder. Add four `fellow_labmate` branches keyed by `last_mistake` plus a completed-room line. Reuse `CohesionSceneApply.CompileDialogueOnly()` to regenerate JSON.

Journal IDs: `disc_room6_case` (ManualDiscovery), `hint_room6_structure`, `hint_room6_reaction`, `hint_room6_isolation`, `hint_room6_application` (FeedbackEvent), and `note_room6_aspirin_case` plus `progress_room6_level1` (LevelCompleted on `room6_level1`). The discovery unlocks only on structure-station inspection. No pre-unlocked entry reveals the answer.

- [ ] **Step 1: Write failing narrative tests.** Cover one wrong choice per station and each corresponding Mentor knot/hint ID, repeat wrong review without duplicate journal entries, missing station without a mistake count, and correct review clearing once. Assert the Ink story contains every referenced knot and the journal asset contains all seven IDs with matching unlock types.
- [ ] **Step 2: Run `AspirinCaseNarrativeTests` red** in EditMode Test Runner. Expected: missing narrative component/entries/knots.
- [ ] **Step 3: Implement the narrative component and author Ink/journal content.** Mentor identifies the observed contradiction; the labmate gives a category-specific next comparison and a more direct repeat hint. Preserve existing Room 1–5 Ink branches. Compile Ink to JSON using the existing editor method and require no compiler errors.
- [ ] **Step 4: Run narrative and earlier dialogue/journal fixtures green.** In particular run `AspirinCaseNarrativeTests`, `PurificationChainNarrativeTests`, and `DialogueUiSceneTests`.
- [ ] **Step 5: Commit only Task 3 files** after reviewing Ink/JSON and the journal diff.

### Task 4: One-time prototype ending

**Files:** Create `Assets/EsterQuest/Scripts/Capstone/AspirinCaseEndScreen2D.cs` and `.meta`; create `Assets/EsterQuest/Editor/AspirinCaseEndScreenTests.cs` and `.meta`; complete the Task 3 narrative hookup.

**Interfaces:** `AspirinCaseEndScreen2D.Configure(AspirinCaseNarrative2D narrative, GameObject panel)`, `ShowOnce()`, `Hide()`, and `IsVisible` own a Room 6 screen-space panel stating the 12/12 completion and offering E/Esc to return to the chamber. It locates the persistent Bootstrap player at runtime, then uses `PlayerController.SetMovementLocked(this, true)` and `PlayerInteractor2D.SetInteractionLocked(this, true)` while visible; it releases both on hide/disable and suppresses the dismissal E in the interactor. It subscribes to narrative's `SuccessDialogueFinished`, even if that dialogue was dismissed early. No automatic show on a later room visit.

- [ ] **Step 1: Write failing tests.** `SuccessDialogueEndShowsOnce`, `InterruptedSuccessDialogueStillShowsEnding`, `DismissalRestoresMovementAndInteractionWithoutRetrigger`, and `RevisitOrRepeatedReviewDoesNotReopenEnding` verify the exact behavior.
- [ ] **Step 2: Run `AspirinCaseEndScreenTests` red** in EditMode Test Runner.
- [ ] **Step 3: Implement the end-screen component and narrative hookup.** Use a concise TMP panel in Room 6; it must not claim that an assay or medical approval happened.
- [ ] **Step 4: Run ending and narrative fixtures green.** Confirm no control lock remains after close or component disable.
- [ ] **Step 5: Commit only Task 4 files** after inspecting the diff.

### Task 5: Saved Room 6 scene and physical interaction proof

**Files:** Create `Assets/EsterQuest/Editor/AspirinApplicationChamberSceneSetup.cs` and `.meta`; modify `Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity` and `Assets/EsterQuest/Editor/RoomCameraZoneSceneSetup.cs`; create `Assets/EsterQuest/Editor/AspirinApplicationChamberSceneTests.cs` and `.meta`; extend `Assets/EsterQuest/Editor/CohesionSavedSceneRegressionTests.cs` only for the new arrival/progression assertions.

**Interfaces:** `AspirinApplicationChamberSceneSetup.ApplyFromCommandLine()` opens and saves Room 6 only. It preserves `PlayerSpawn`, `ArrivalTrigger`, `LevelManager`, `Route_room6_level1`, and the Room 5 arrival contract. It creates a generated `Room6_Capstone` subtree holding the four separated evidence groups, central horizontal table and Mentor south of it, the four table slots, conceptual wall hint, narrative controller, and ending Canvas. Configure `LevelManager` and `ArrivalTrigger` to read the controller's objective; configure Mentor's one-time introduction with key `mentor_room6_intro_once` for `room6_level1`. Set bounds to west/east `-16/+16` and south/north `-12/+12`; update walls, floor, `Room6_NavigationArea`, and `CameraZone_application` together. Place player spawn at about `(-13,-9)` and companion entry at about `(-11,-9)`, with separate non-overlapping reach triggers. Keep the builder idempotent and validate references before saving.

- [ ] **Step 1: Write failing saved-scene tests.** Assert four evidence groups with the exact allowed choices, one controller/review table/Mentor/ending, correct Room 6 IDs and Room 5 arrival, Mentor south of table, no trigger overlap, walkable approach and companion route, and updated camera bounds. Add a PlayMode active-scene test: preloaded Room 6 does not auto-introduce Mentor or select a card while Room 5 remains active.
- [ ] **Step 2: Run `AspirinApplicationChamberSceneTests` and the new active-scene test red.** Existing placeholder scene lacks the capstone objects.
- [ ] **Step 3: Build and save Room 6 once using the editor menu or `-executeMethod AspirinApplicationChamberSceneSetup.ApplyFromCommandLine` in an isolated Unity copy.** Review the saved scene diff; the Room 5 builder must still validate the arrival read-only. Update the camera setup's Room 6 bounds so later camera rebuilds preserve the new room.
- [ ] **Step 4: Run the new tests plus `CohesionSavedSceneRegressionTests`, `FellowLabmateFreeRoamTests`, and the Room 5 scene/transition tests green.** Inspect 640×360 and ordinary 16:9 Game views: card labels/prompts, Mentor, table, and ending must be legible and no interaction trigger may compete with its neighbor. Walk the labmate around every station.
- [ ] **Step 5: Commit only Task 5 files** after checking the generated scene diff.

### Task 6: End-to-end technical pass and Week 10 evidence

**Files:** Create `docs/superpowers/2026-10-21-week10-full-run-report.md`; add focused regression test files only for actual defects found in this pass.

**Interfaces:** The report is a 12-row run ledger with level ID, entry objective, correct action, tested wrong/retry, clear flag, journal entry, door/scene transition, NPC/camera notes, console status, elapsed/pacing note, and issue ID. Record every door, room transition, progression flag, puzzle, and retry/reset action, including distinct retry controls within one level. Each issue records reproduction, severity, fix commit or deferred reason, and retest result.

- [ ] **Step 1: Run focused EditMode and PlayMode fixtures** for Room 6 plus existing progression, dialogue, Room 4, Room 5, camera, divider, and NPC tests. Record fixture names, counts, date, and any unavailable runner state; a missing XML or locked Editor is not a pass.
- [ ] **Step 2: Perform a fresh-start Game-view playthrough of all `1 + 3 + 3 + 2 + 2 + 1 = 12` levels in order.** Use no Inspector edits, manually set flags, or skip links. At each level record the ledger fields; try one meaningful wrong path for each puzzle type; exercise every retry/reset control, door, and room transition; and inspect any objective or feedback confusion.
- [ ] **Step 3: Verify the final transition and end state.** Room 5-2 opens Room 6; Room 6 cannot clear with missing/wrong evidence; a correct Mentor review clears once; end screen follows dialogue and can close; journal and controls remain available.
- [ ] **Step 4: Triage actual findings.** For each blocker, add a focused failing regression test, make the smallest fix, rerun the affected path, and then repeat the complete 12-level route. Add concrete amendment tasks for defects that need larger changes; leave Week 10 proof unchecked until the rerun is clean.
- [ ] **Step 5: Commit the dated run report** (`git add -f` for ignored docs) and only the test/fix files actually changed. Report remaining non-blocking limitations honestly; claim the end-of-week proof only when the ledger shows a clean beginning-to-end route.
