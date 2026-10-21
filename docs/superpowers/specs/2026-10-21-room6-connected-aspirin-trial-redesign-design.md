# Room 6 redesign — connected aspirin trial

**Status:** Proposed design for creator review. No gameplay or scene changes are authorized by this document alone. This design would supersede the four-evidence-card Room 6 design after approval.

## Why Room 6 needs changing

The current Room 6 asks for four independent record selections and a final check. It recalls prior chemistry but does not make an action in one puzzle affect the next. Its own [earlier spec](2026-10-21-room6-aspirin-application-capstone-design.md) identified the risk that an evidence case could feel like a quiz, then chose it over a hands-on trial. The current screenshot demonstrates that risk.

The [GDD](../../../pdfsplits/Game%20Design%20Document.pdf) §4.7, §6.2–6.3, and §7.5 asks the final area to integrate prior knowledge in world mechanisms. The creator has clarified that the *gameplay* should connect previous rooms too. The capstone will therefore follow **one modeled aspirin sample** from starting structure through reaction, isolation, and Mentor's conclusion. It remains one level, `room6_level1`.

## Approaches and decision

| Approach | What it gives | Main cost |
| --- | --- | --- |
| **Connected trial (recommended)** | Familiar inspect, push, setup, and conveyor actions cause one sample to change and move; errors have visible consequences | Requires a new Room 6 coordinator and scene layout |
| Full replay of Rooms 1–5 | Literal reuse of every puzzle | Repeats solved answers, lengthens the ending, and crowds the chamber |
| Keep four cards, add small simulations | Smaller code change | Still makes four separate answers rather than one process |

The connected trial is a compact **application test**, not a second copy of Rooms 4 and 5. One meaningful decision or movement from each prior mechanic is enough. The player makes a new supervised teaching batch; the Room 5 aspirin jar remains an archived reference rather than being consumed or remade in the story.

## One sample, four linked phases

```text
Inspect structures and dock reactants
      ↓ chosen starting material and reaction partner
Set catalyst and controlled warming → RUN
      ↓ observed crude reaction sample
Fixed aqueous step; set cooling, filtering, and collection → SEND
      ↓ one observed result jar
Present the jar to Mentor and defend its application claim
      ↓ room6_level1 clear and prototype ending
```

Each phase is a world station with a short label, a reachable `E` control, and visible apparatus or sample. Every completed trial carries its actual input and outcome to the next station, including a wrong trial; the purification station cannot turn a non-aspirin input into aspirin. Incomplete settings explain the missing control locally. Complete but unsuitable choices run and yield a specific observation. The player can revise the affected phase without replaying earlier successful phases; changing an upstream phase invalidates any downstream result jar.

| Earlier room | Playable callback in Room 6 | New purpose |
| --- | --- | --- |
| Introduction Hub | Push a chosen model onto a marked target | The placement supplies the actual trial input. |
| Functional Group Hall | Inspect structures at an analyzer | Choose a starter with the groups needed for the target change. |
| Esterification Chambers | Pair two reactant models and compare product/co-product | Distinguish aspirin acetylation from the familiar acid-plus-alcohol ester route. |
| Reaction Setup Wing | Choose catalyst and position controlled warming | Turn a proposed pair into an observed crude product. |
| Purification Lab | Set world levers, view tracks, and SEND one sample | Choose the relevant cooling/filter route and collect the right outlet. |

### Phase 1 — inspect and dock (Rooms 1–3)

- Three spaced, inspectable starting models include **salicylic acid**, **benzoic acid**, and **methyl salicylate**. The familiar analyzer shows the structure of the model placed on its pad; the player may also inspect a model before pushing it. The player must recognize that salicylic acid has the ring-attached phenolic OH and a COOH group; aspirin changes the former while keeping the latter.
- Push **one model** onto the marked starter dock and one onto the **reaction-partner** dock. The latter's three labeled choices are **ethanoic anhydride**, **ethanoic acid**, and **ethanol**. Ethanoic anhydride is the relevant acetyl donor. Ethanol recalls Room 3's acid-plus-alcohol route but is not an acetyl donor for this target. The **occupied docks**, not an earlier E selection, determine the trial inputs. Replacing a model returns the former occupant to its marked home. This uses Room 1's deliberate placement, Room 2's structure reading, and Room 3's physical reactant pairing without requiring a new bond-drawing interface.
- The model's before/after view identifies the oxygen connection after a successful run: ring `–OH` becomes ring `–O–C(=O)CH₃`, while `–COOH` remains. The aspirin route gives **ethanoic acid**, not the water co-product of the earlier acid-plus-alcohol ester model. The player must infer that distinction from the structures and observed output.

### Phase 2 — set and run the reaction (Room 4)

- The water bath and vessel are already mounted so the player does not rebuild Room 4's entire apparatus. They choose a catalyst bottle and push the heater to its marked controlled-warming stop. Either previously taught suitable acid catalyst is accepted. The player presses **RUN** at the rig; no loose object starts a reaction merely by touching the dock.
- The reaction uses the docked pair, catalyst, and heater state. A correct run shows the modeled transformation and creates a **crude aspirin-containing vial**, with ethanoic acid noted as the co-product. It does not label the crude vial pure. A complete but wrong material or partner choice produces an inspectable **trial vial** with its actual input history and a non-target outcome, never an invented named aspirin product. The supervised game model cannot RUN until its catalyst and heater are set, and creates no vial while either is missing.
- A trial vial can be shown to Mentor for an explanation or sent onward to see whether the chosen separation would recover the target. The purification evaluator receives the **reaction outcome type**. It may show other material following a route, but a vial without the aspirin target cannot yield an aspirin-labeled final jar. The labmate offers a more focused hint after a repeated error. The apparatus does not reveal the entire correct answer.

### Phase 3 — route and isolate (Room 5)

- Interacting with any completed reaction vial places it at a short, visible train-track-style conveyor. A fixed aqueous step is shown where the warm trial mixture enters the cooler; the player does not need another lever for it. The player uses separate world levers to choose **cooling or bypass**, **filter before or after cooling**, and **retained solid or liquid filtrate** as the single collected result. The selected 90-degree tracks brighten; **VIEW** frames the route, and **SEND** pauses movement and follows the sample, as in Room 5.
- For an aspirin-containing input, the intended route adds water as a fixed modeled step, cools the mixture to form crystals, filters it, and collects the retained solid. Filtering while aspirin remains dissolved, skipping separation, or taking the filtrate runs to an inspectable but unsuitable result. A separate **DISTILLATION** branch is the single extra-method comparison: it is selectable and runnable, but its collector does not receive isolated aspirin crystals. The apparatus shows where the modeled residue remains instead of making material disappear. This branch stays off the main track and is not required for success; extra handling is not represented as automatically improving purity.
- For a non-target input, the same visible route runs and may separate material, but the output history still lacks an identified aspirin component. This is the causal check that purification cannot repair a wrong reaction identity. It does not claim that every wrong mixture lacks all solids.
- One result jar appears on the shelf after a complete run. A later SEND replaces it; the old jar cannot be submitted. The jar's history records what entered and which outlet was collected. The accepted result remains **isolated aspirin crystals**, not an analytical purity certificate. Cooling and cold filtration match the conceptual sequence in the [RSC aspirin synthesis](https://edu.rsc.org/experiments/synthesis-of-aspirin-on-a-microscale/556.article) and [recrystallisation teaching resource](https://edu.rsc.org/resources/purifying-by-recrystallisation-16-18-years/4017336.article).

### Phase 4 — present and conclude (final application)

- The player picks up the single result jar and presents it at Mentor's horizontal checking table. Mentor stands below the table, as in the existing room convention. Mentor identifies the sample using its full chain history, including wrong completed attempts; the labmate gives a mistake-specific follow-up after an unsuccessful check. A wrong reaction trial vial can also be presented for diagnosis, but cannot satisfy the final check.
- When the jar is suitable, Mentor asks one short **application question in dialogue**, not at another grid of four cards. The answer choices contrast an isolated research specimen requiring further assessment with an unsupported purity/patient-ready or scent-based claim. The accepted conclusion is that the changed structure and isolated sample support an aspirin **research specimen** for further assessment. Crystal appearance, scent, or the modeled route alone cannot establish medical-grade purity or suitability for patients. A claim that overreaches receives a specific explanation and can be revised without remaking a correct jar.
- The Ink choice records an explicit claim outcome that the Room 6 coordinator reads when Mentor's confirmation dialogue closes. `room6_level1` clears **only after** a suitable jar, the supported claim choice, and the completed confirmation line; closing dialogue before that point leaves the trial retryable and uncleared. The existing one-time 12/12 prototype-end screen follows Mentor's closing line; closing it returns movement, interaction, and journal access.

## What the player learns from mistakes

| Mistake | Observable result | Feedback direction |
| --- | --- | --- |
| Benzoic acid starter | No phenolic ring OH for the target change | Compare the substituents on the ring, not only the COOH group. |
| Methyl salicylate starter | The acid group has already changed while phenolic OH remains | Identify *which* oxygen must be acetylated in aspirin. |
| Ethanoic acid or ethanol reaction partner | The proposed pair does not model the intended aspirin acetyl transfer | Compare its role and co-product with the Room 3 ester-and-water pattern. |
| Missing catalyst or heater not at stop | Trial cannot complete controlled warming | Name the missing condition; leave previous material choices in place. |
| Filter before cooling or keep filtrate | The selected jar lacks the retained crystals | Trace whether a solid existed at the filter and which outlet held it. |
| Distillation branch | The modeled residue remains away from the selected crystal collector | Explain why this route has not collected the requested aspirin crystals; a complete wrong route remains runnable. |
| Correct jar, unsupported medicinal claim | Jar remains a valid isolated research sample | Distinguish isolation from analytical purity and patient suitability. |

Do not force a full-chain restart for a mistake at the last question. Repeated failures in one category deepen the labmate hint, matching earlier rooms. RUN and SEND show a missing choice at its actual station, rather than silently doing nothing. Trial outcomes must be distinguishable with text and shape as well as color.

## Beginner presentation

The current objective names only the next meaningful action: inspect and dock, prepare the rig, route the vial, or show Mentor. Later apparatus stays visible as a preview of the chain but is unpowered until it has an input. Short world labels sit beside physically separate controls; full molecular structures and explanations appear only on inspection or in dialogue. Focus highlights only the object in E range. The conveyor's selected track uses orthogonal rails and a moving sample, with VIEW beside SEND. A failed RUN or SEND restores movement and camera after its observed stop. No persistent tutorial panel or four-answer grid covers the room.

The design target is a single compact capstone, roughly one new trial rather than five repeated levels. A first-time player should be able to say **which group changed, why this reaction partner and controlled setup were needed, why the solid outlet was kept, and what the final jar does not prove**. The creator's playthrough will test pacing and clarity; automated tests alone cannot establish that target.

## Room, narrative, and progression

- Replace the sixteen evidence-card objects and four-slot review grid with a left-to-right sequence: inspection/docks, compact reaction rig, purification conveyor, result shelf, and Mentor table. Keep Mentor's table reachable from the reaction rig even before a sample reaches the conveyor, so a wrong reaction vial can be presented. Preserve the Room 5 entrance, room walls/doors, camera bounds, NPC navigation, and clear walking gaps; expand the chamber only if a 640×360 scene pass shows the stations need it.
- Mentor introduces the whole goal at entry and reviews the result at the end. The wall hint gives concepts only. The labmate responds to the most recent phase-specific mistake. No permanent instruction overlay, result popup, or answer text printed on tiny world cards.
- Journal discoveries unlock when the player observes the structure, reaction product, and separation result. Completion records the structural change, the suitable reaction conditions, and why cooled filtration yielded an isolated solid. Wrong-run notes can point to the relevant comparison without unlocking the answer early.
- Preserve the `room6_level1` progression ID and the Room 5-2 exit. Existing cleared saves remain cleared; a fresh save is needed to test the redesigned capstone end to end. Unfinished choices reset on scene re-entry, matching the current prototype's level-state pattern, while a retry **within** the room preserves prior valid phases. The ending remains idempotent.
- The present four-card implementation is replaced in the saved scene and current dialogue/journal copy. Keep reusable Mentor, labmate, journal, and ending infrastructure; remove obsolete cards and tests when no scene or code references them.

## Implementation boundary and acceptance

After this design is approved, write a separate task-by-task implementation plan. The Room 6 coordinator owns its own phase state and is the only component that completes `room6_level1`. Reuse chemistry evaluation and visual interaction patterns where appropriate. Do **not** drop the Room 3–5 controllers into Room 6 unchanged: they bind to their old level IDs and can complete earlier levels.

The coordinator must carry actual trial data through the chain: `docked starter + docked partner + catalyst + heat → typed reaction outcome → fixed aqueous step + cooling/filter route + collected outlet → result jar history`. New capstone docks accept one candidate in each physical role, including wrong pairs, and pass their identities to a capstone evaluator; Room 3's combination controller rejects such pairs early and must not be reused unchanged. A downstream evaluator consumes the upstream outcome rather than checking unrelated correct flags.

Each RUN and SEND gets a monotonically increasing trial version. Replacing either docked model, moving the heater away, or changing catalyst invalidates the reaction vial, purification output, and any carried result; the other still-valid physical settings remain. Changing a conveyor lever invalidates its result jar but keeps the reaction vial and rig in place. Old versioned vials disappear from shelves and are refused by the feed or Mentor if a stale carried reference remains. A retry at the application dialogue retains a correct jar. RESET at the rig restores its local models/conditions and downstream results; RESET at the conveyor clears only route choices and its result. These actions never consume the source materials.

Acceptance requires: one continuous visible sample history; a meaningful Room 1/2/3 inspection-and-docking action, Room 4 setup/run, and Room 5 route/SEND; specific runnable wrong outcomes and local retry; one jar presented to Mentor; no clear before the supported application conclusion; readable world controls and active focus at 640×360; journal and ending exactly once; Room 5-to-6 progression still works. Automated tests should cover phase invalidation, wrong chemistry and fraction outcomes, focus, saved-scene wiring, and end-state idempotency. The creator's fresh 12-level Game-view run remains the final proof of pacing and beginner clarity.
