# Room 5 world conveyor redesign

**Status:** Design sections approved 2026-10-16; written spec awaiting creator review. This replaces the Room 5 port-control and world-presentation sections of the [full separation-chain spec](2026-10-14-room5-full-separation-chain-design.md). Its chemistry, learning goals, dialogue, journal, and progression requirements remain in force.

## Intent

Room 5 must feel like a physical purification lab. The player walks to visible apparatus, chooses what each station does, watches the sample move along a conveyor, and inspects the resulting fractions. The current small OUT/IN controls cluster at the bottom of the bay, some receivers are outside the first camera view, and SEND can appear unresponsive. A novice must be able to find every control and understand what changed after a run at both 640×360 and 1920×1080.

5-1 still isolates crystals from the crude aspirin-containing vial brought from Room 4. 5-2 still uses a separate mixture of benzoic acid and phenol in methylbenzene, two selective washes, and three labeled fractions. Complete chemical mistakes run and show their actual outcomes. Empty or physically incomplete configurations stop with a specific local prompt. The player may revise one choice and retry without losing the sample.

## Approach and interaction model

Three approaches were compared. Manual OUT/IN linking preserves the current graph editor but demands too many tiny nearby targets. Carrying the sample between separate apparatus would repeat the game's grabbing mechanic. **Use a fixed visible conveyor with station switches and branch diverters.** It keeps the new routing mechanic, makes the route readable in the world, and gives future art a clear slot at each station.

The player uses `E` at one control attached to each apparatus or branch. Each press cycles that control's finite choices, showing the current choice in short text and lighting only its selected conveyor path. Unselected branches remain faint but visible; the route remains legible without color through arrows, position, and labels. No OUT/IN badges, repeated START labels, bottom status strip, or permanent instruction panel remain. The north-wall hint and Chemist D's optional explanations remain conceptual. A nearby SEND control runs the current setup; a nearby RESET control clears only the current trial. Inspecting the result opens a readable close-up, while building and sample travel stay in the room.

At each bay, place the sample feed, apparatus, switch, SEND, result station, and collection vessels in distinct reachable areas. Leave at least one player-width walking gap between solid props and between interaction triggers. Put the main conveyor across the central bench, with its controls on the player-facing side; place receivers in a separate, clearly labeled receiving area linked by drawn branches. The camera can follow the player along the bench. The first 640×360 view must show a recognizable sample feed and the next apparatus, with a clear cue leading toward any later station. No control may be hidden behind the objective HUD or a wall. Preserve per-bay camera bounds and free movement for the Fellow Labmate.

## 5-1: aspirin isolation choices

The central conveyor has a sample feed, cooling bath, filter, liquid receiver, retained-solid collector, and a small waste vessel. Three world controls determine the route:

1. **Feed selector:** send the crude sample to COOL, FILTER, or DIRECT RECEIVER.
2. **Cooling outlet selector:** when cooling is used, send its output to FILTER or DIRECT RECEIVER.
3. **Filter selector:** send RETAINED SOLID or FILTRATE to the product collector, or send the filtrate onward to COOL for the filter-first trial. The unchosen filter fraction remains visible at its own vessel or on the filter.

The successful path is feed → cool → filter → retained-solid collector. The evaluator must still produce distinct results for filter-before-cooling, cooling without filtering, collecting filtrate, and direct collection. The moving sample pauses briefly at cooling and filtering so a short local caption can name what formed or passed through. The player inspects the result at the world result station and collects the retained crystals before the divider opens. The result must call them **isolated aspirin crystals**, without claiming analytical purity or medicine readiness.

Only selectors on the chosen path need a setting. For example, a direct-receiver trial can run without setting the cooling and filter controls. FILTER → COOL must then terminate at the direct receiver; it cannot loop back to the filter.

## 5-2: extraction choices

The separate mixture automatically feeds wash 1. Its organic layer automatically continues to wash 2. Each funnel has one visible **wash selector** with bicarbonate and hydroxide choices. Three branch diverters choose a destination among jars A, B, and C for wash-1 aqueous, wash-2 aqueous, and final organic output. The receiving area keeps the jars physically separate. Each selected branch illuminates a right-angle conveyor or pipe path to its jar; other paths remain faint. The player makes five meaningful choices: two washes and three receiver assignments.

The intended route uses bicarbonate first, hydroxide second, and sends the resulting benzoate-containing aqueous fraction to A, phenoxide-containing aqueous fraction to B, and methylbenzene-rich organic fraction to C. Hydroxide first, bicarbonate twice, and mislabeled receiver routes all run and show where each tracked component actually went. Filtering and distillation remain optional diagnostic methods after one complete extraction run, presented on a separate side console so the first attempt stays focused on the two washes. The result inspection and Chemist D give the specific wrong-run explanation. A successful inspection leads to the existing short recovery card explaining that later acidification would recover neutral compounds; acknowledging it opens the final chamber.

Duplicate receiver assignments are allowed as complete wrong trials: the result shows mixed fractions in that jar and empty jars at the unselected destinations. When a diagnostic method is selected, its own fixed route runs without requiring the two wash controls or three extraction diverters; returning to extraction restores the player's prior choices.

## SEND, playback, and feedback

SEND never fails silently. Before running, it checks the active bay, delivered vial for 5-1, unset station choices, unassigned branches, and route compatibility. It points to the first missing control by name and highlights it in the world. A valid complete route always runs, even when its chemistry or jar labels are wrong. SEND is visually separated from other controls and has an unambiguous prompt. It must work with one `E` press after the player walks from another control; interacting with a station repeatedly must cycle choices without a hidden extra dismissal press.

During a run, a sample marker travels on the selected conveyor segments. At each station, local visual changes show crystals/filtrate or aqueous/organic streams; brief captions describe observations rather than giving away the next answer. Editing is locked until playback ends. The player then walks to the result station to inspect the complete fraction map. Wrong-run contents remain visible while editing resumes. RESET is optional for a fresh attempt and never consumes the Room 4 vial. A completed stage retains its result on revisit.

The existing deterministic `PurificationChainRoute`, validator, evaluator, and bench controller remain the chemistry source of truth. New world switches translate choices into route links and wash settings; conveyor visuals read the configured route and returned `PurificationChainResult`. The old `PurificationWorldPort2D` badges and build view are removed from the saved Room 5 scene. The close-up may continue to show results, terms, and the recovery card, but does not own route editing. Fix the shared `PlayerInteractor2D` message handoff so a message from one object cannot eat the first `E` press at another, and controls that show only local status can respond to consecutive presses. Preserve legacy dialogue-message dismissal at the same object.

## Verification and beginner gate

- Write failing tests for keyboard-driven `E` input across consecutive controls and SEND, not only direct `Interact()` calls. Verify incomplete SEND names a missing switch and a complete wrong route runs.
- Test the three 5-1 selectors and five 5-2 choices against the existing evaluator, including revising one choice and replaying. Verify progression still requires result inspection, crystal collection, and 5-2 recovery acknowledgement.
- Regenerate and save `PurificationLab.unity`. Scene tests must verify station/control reach, separate triggers, receiver placement, hint on the north wall, Chemist D, labmate navigation, per-bay camera bounds, and divider/final exit behavior.
- Capture both bays at 640×360 and 1920×1080 while walking the route. Confirm the HUD covers no station control, labels do not overlap, SEND and receivers are discoverable, the sample visibly reaches the selected branch, and result text is readable.
- A first-time player tries both bays without being told the routes. Record where they hesitate, whether they can explain cooling versus filtering and mild versus strong wash, and whether wrong-run feedback suggests a sensible next change. The 8/10 beginner-learning target remains unverified until this observation.

## Scope boundaries

Use placeholders and named art slots; do not wire the creator's Room 5 art without per-room instructions. Do not add extra chemistry stages, new compounds, or additional mandatory purification methods. Retain the existing Room 4 handoff, Chemist D dialogue and hub role, journal updates, normal progression IDs, room transitions, and save behavior.
