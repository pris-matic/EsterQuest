# Room 5 result handoff and single-product recovery

**Status:** Design for creator review, 2026-10-17. This replaces the result-inspection, 5-2 completion, dialogue-trigger, and optional-method presentation requirements in the [world conveyor design](2026-10-16-room5-world-conveyor-redesign-design.md) and [full separation-chain design](2026-10-14-room5-full-separation-chain-design.md). Keep their approved world switches, visible conveyor, beginner clues, chemistry model, camera limits, and room progression where this document does not change them.

## Intent and success criteria

Room 5 should still be a world-embedded conveyor puzzle. The player walks to apparatus and levers, sends a sample along visible track-like conveyor branches, carries **one result container per run** to Senior Chemist D, and hears what that sample demonstrates. The current on-screen result verdict and close-up should no longer resolve the chemistry for the player. The Fellow Labmate gives a contextual hint after D has identified a mistake, as in earlier rooms.

The first bay teaches cooling, filtration, and collecting the retained aspirin crystals. The second bay is a harder two-phase assessment: separate benzoic acid, phenol, and methylbenzene into three fractions, then choose a fraction and recover **one benzoic-acid sample** for D. The goal is a correctly separated mixture *and* a relatively clean recovered target, not three original compounds carried to D. A first-time player should be able to find the controls, understand what happened on the track, and use D's feedback to revise one choice at a time. The beginner-learning target remains at least 8/10 **after** observation with a novice; it is not a verified score.

## Approaches considered

- **Keep the current result monitor and three-fraction finish:** smallest code change, but the monitor answers the chemistry before D and the final result feels like a routing report rather than a product.
- **Require filter, distillation, and two washes on every successful run:** displays every method, but forces chemically irrelevant steps and obscures the selective-wash lesson.
- **Use one physical handoff and a second recovery phase in 5-2 (chosen):** preserves the successful conveyor controls, adds a clear product goal, and makes the higher-level challenge selection plus recovery. Filter and distillation remain meaningful apparatus choices without being arbitrary mandatory steps.

## Shared run and handoff

SEND checks only whether the active route has all choices it needs. An incomplete setup shows one local message naming the missing switch; a complete chemically wrong route still runs. The selected conveyor branches light, the sample marker moves through the apparatus, and the resulting streams stay visible at their receiving places. The in-world display may name observable phases such as crystals, filtrate, aqueous, and organic. Before D checks a container, it does not announce success/failure or print its actual chemical contents. Jar labels show their intended destinations, not a guarantee of what arrived.

After playback, one pick-up interaction at the result shelf gives the player the current run's container. It can be a solid, liquid, mixed, or apparently empty result; every complete route can be presented to D. D remains beside a reachable inspection table in each bay. Presenting the current container there starts outcome-specific dialogue. The stage remains uncleared until that conversation ends. D identifies the observed contents and explains the result; the journal and post-check receiver descriptions then record what was learned. A wrong check reopens the switches for another run and unlocks a matching Fellow Labmate hint. Repeating the same error gives a stronger nudge. An old container cannot be presented after a new SEND, RESET, stage transition, or scene reload.

Remove the full-screen result close-up, the extra RESULT acknowledgement, and the second collection step. Keep short local prompts for missing controls, pick-up, and presentation. The wall hint remains conceptual, and D introduces each bay before play as now. Talking to D without a result keeps the introduction or conceptual help; it does not complete a stage.

## Bay 5-1: isolated aspirin crystals

Keep the delivered Room 4 crude aspirin vial, sample feed, cooling bath, filter, liquid receiver, retained-solid collector, waste vessel, and three world selectors. The player chooses feed destination, cooling outlet, and filter outlet; only controls on the chosen path must be set. The successful path is feed → cool → filter → retained solid. The resulting container is the retained aspirin crystals, with modeled soluble material in the filtrate. D explains **isolated crystals**, not analytically pure or medicine-ready aspirin.

Filter-first, bypass, slurry, and filtrate-collection trials still run. The shelf provides the chosen result container even if it is liquid or empty. D distinguishes those mistakes, then the Fellow Labmate can refer to the same observed result. A correct presentation completes 5-1 and sends D toward the second bay. The divider does not open merely because SEND or pick-up occurred.

## Bay 5-2: separate, select, recover

The assessment sample remains benzoic acid and phenol dissolved in methylbenzene. The player first sets bicarbonate or hydroxide at each of two separating funnels and assigns wash-1 aqueous, wash-2 aqueous, and final organic streams to three target receivers. The intended route is bicarbonate first, hydroxide second: aqueous benzoate, aqueous phenoxide, and methylbenzene-rich organic liquid. The track and vessels show the three intermediate fractions but do not ask the player to carry all three to D.

After a complete extraction run, a visible **recovery station** becomes usable. Its world selector chooses one of the three resulting jars. Activating the station visibly acidifies that selected fraction, then filters, rinses, and dries the target solid in a simplified fixed sequence. It places one final container on the result shelf. The player carries only this container to D. The successful choice is the benzoate-containing fraction after the complete three-way separation. D's table gives a short qualitative melting-range check consistent with a relatively clean benzoic-acid sample; it does not claim an exact percentage, analytical certification, or medicine readiness. The explanation briefly shows that acidification converts the soluble benzoate back to benzoic acid. Later recovery of the phenol and solvent may be mentioned, without becoming additional playable requirements.

Wrong complete extraction settings and wrong recovery-jar choices also produce a presentable final container. Hydroxide first puts benzoate and phenoxide together; acidifying that stream cannot count as a clean single-target result. Bicarbonate twice can still give a reasonably clean benzoic-acid sample from the first aqueous fraction, but phenol remains with the organic fraction. D must say that the **whole-mixture separation is incomplete** rather than falsely call that target sample contaminated. Swapped or duplicate receiver assignments show their actual streams; selecting an empty or non-target jar yields the corresponding empty, mixed, or non-target result. The player can revise the route or recovery choice after D's explanation without losing the original assessment sample.

The existing filter and distillation diagnostic methods become recognizable, walk-up world apparatus on a side branch after D checks a first unsuccessful extraction run. They are optional comparisons. A diagnostic run can produce one observation container for D directly; no three-fraction recovery is required for that branch. Filtering a dissolved mixture does not isolate the acid; distillation can remove much solvent while leaving benzoic acid and phenol together. Neither is forced into the winning route. The recovery station's filter is a visible part of the successful *post-extraction* recovery, distinct from filtering the original dissolved mixture.

## Components and state boundaries

Keep `PurificationChainEvaluator` and `PurificationExtractionRules` authoritative for the two existing conveyor routes. Add a small recovery evaluator that takes the actual stream at the selected jar and returns a final-container description and chemistry outcome. It must preserve the distinction between target-container quality and completion of all three fraction assignments. A run identifier binds the route result, chosen recovery jar, result container, D presentation, and post-check feedback. The bench controller owns the transition from editing to playback to pick-up/recovery to D check, then retry or completion. World selectors and apparatus only issue choices; visual presenters only show the selected route, observations, and container. The D director selects dialogue from the checked result and moves after 5-1's correct conversation. The Fellow Labmate receives the checked mistake and repeat count through the existing hint system.

Completed levels retain their existing `room5_level1` and `room5_level2` progression IDs, journal entries, Room 4 vial handoff, divider, final-chamber exit, and saved cleared state. A reload during an unpresented run restores an editable bay with no stale carried result; it never silently awards completion. A cleared bay may show its canonical completed route and D's post-stage dialogue. The two rooms keep their separate camera bounds and enough unobstructed floor for the player, D, and the Fellow Labmate to reach stations and the inspection table.

## Error handling and verification

- Exercise real `E` interactions across selectors, SEND, recovery, pick-up, D's table, retry, and the exit. Verify an incomplete setup names the missing choice while complete wrong chemistry runs.
- Test every 5-1 wrong outlet, the intended route, strong-first, bicarbonate-twice, swapped and duplicate receivers, each recovery-jar choice, optional filter/distillation, repeated mistakes, and a stale-container attempt. Confirm D's words match actual stream contents, especially the clean-target/incomplete-separation case.
- Confirm 5-1 and 5-2 complete only after the respective correct D conversation; a wrong result always permits revision; saved and reloaded stages cannot reuse a temporary container.
- Regenerate and save `PurificationLab.unity`. Check separate world apparatus, shelf, recovery station, D table, reachable triggers and walking gaps, north-wall conceptual hint, labmate navigation, per-bay camera bounds, and the final gate.
- Inspect both bays at 640×360 and 1920×1080. No objective HUD may cover an interaction. Observe a novice play without the solution and record whether they understand the two phases and what to change after D's feedback.

Use named placeholders and art slots. Do not wire the creator's Room 5 art until they give per-room instructions.
