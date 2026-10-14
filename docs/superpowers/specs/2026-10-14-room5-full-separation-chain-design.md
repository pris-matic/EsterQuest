# Room 5: full separation chain in two levels

**Status:** Creator-approved core design, with a 2026-10-15 usability revision under review. The [implementation plan](../plans/2026-10-14-room5-full-separation-chain.md) will follow this revision; implementation has not started. This design supersedes the unimplemented [visible-valve redesign](2026-10-14-room5-visible-valve-redesign-design.md) and its implementation plan.

## Intent and Week 9 scope

The player should learn that making a product and isolating it are different tasks, then use chemical properties to build a separation route. The mechanic is **connecting fixed station ports and routing each output**, with a visible sample run. It differs from Rooms 2–4's identification, grabbing, and pushing. The first bay teaches a short route with the aspirin vial delivered from Room 4. The second asks the player to transfer the routing idea to a three-component extraction mixture based on functional-group examples from earlier rooms. Room 5 stays visually simpler than the preceding rooms, and clearing both bays opens the final chamber through normal progression.

The [GDD](../../../pdfsplits/Game%20Design%20Document.pdf) §4.5 emphasizes the difference between reaction completion and isolation, and introduces crystallization and filtration through conceptual sequencing. Level 5-1 directly meets that goal. The separate acid-base extraction in 5-2 is an intentional creator-approved extension beyond the GDD's introductory example. It teaches how a property can determine which fraction a compound enters without requiring pKa calculations or a full laboratory procedure.

The design target is **at least 8/10 after a first-time-player test**. It is not a score already earned by the current build. The current parallel walking lanes and large sample frame have been reported as confusing and cluttered.

## Approaches considered

| Approach | Advantage | Reason for decision |
| --- | --- | --- |
| **Fixed station ports with an on-demand bench close-up** | Shows a branching route and the contents of every outlet without occupying the room floor | **Selected.** Supports both levels with one rule and keeps text readable. |
| Floor pipes and valves | Makes avatar movement part of each connection | Two extraction passes, three collection vessels, and alternatives would crowd the bays; pipe shape could overshadow the chemistry. |
| Station card queue | Fast to rearrange and retry | A linear queue does not naturally express the required aqueous/organic branches. |

## Player interaction and presentation

Each bay has one recognizable apparatus bench. Pressing `E` at it opens a **close-up of that bench**, not a permanent screen overlay. The player selects a large output socket, sees physically compatible inputs highlighted, then selects an input. A highlighted line previews the connection; `E` confirms it. Keyboard focus can move among sockets and controls without requiring a mouse, with the focused port's full name and phase in a footer. `Esc` cancels a selection or closes the close-up. Connection editing does not move or consume the sample. A separate **Send sample** control runs the currently connected route. The close-up remains visible for the short sample animation and result, then can be closed. The world bench reflects the current sample and collection state, so the player can recognize the outcome after leaving the close-up.

The design uses a **small, finite set of stations and legal socket types**, not an unrestricted pipe editor. The 19 port IDs in the model are shared across both bays; they do not all appear on one screen. 5-2 initially presents **10 selectable ports**, two wash selectors, and Send. After the player's first complete extraction run, successful or not, an optional **Other methods** section becomes available with filter and distillation inputs, raising the visible port count to 12 only when expanded. An incomplete route does not unlock it, and Reset does not hide it again during that visit. The direct receiver belongs to 5-1 and never appears in 5-2. Invalid physical links (for example, connecting a solid-only port to a liquid-only input), disconnected outputs, and cycles cannot be sent; the relevant socket highlights and names the missing or incompatible link. A complete route with a chemically unsuitable station, base order, or fraction label **does run**. The player sees where the material went and receives a specific explanation. This distinction prevents interface errors from masquerading as chemistry feedback. Reset clears only the active bay's trial and never consumes the delivered Room 4 vial.

No giant frame, parallel floor lanes, repeated START labels, or always-on instructions remain. The world view has short apparatus labels, a local `E` prompt, visible sample vessels, a north-wall hint board, a reachable Reset control, Senior Chemist D, and open walking space for the player and Fellow Labmate. D introduces each bay through dialogue; the board gives conceptual clues rather than the full connection order. Sample inspection is on demand. Use shape, text, phase, and position as well as color; color alone does not identify a fraction. All apparatus and vessel visuals remain named placeholder slots until the creator gives per-room art instructions.

## Level 5-1: aspirin crystallization and filtration

The sample is the **actual delivered crude aspirin-containing vial from Room 4**, initially shown as aspirin dissolved in liquid with soluble impurities. Senior Chemist D explains that a completed reaction is not yet an isolated product and introduces the connection controls without supplying the route. The available core stations are a cooling station, a filter, a receiving flask, and a product collector. This is a guided two-process chain: connect the vial through cooling and filtration, then choose whether the collector receives retained solid or filtrate. When retained solid is collected, the liquid outlet automatically leads to a visibly labeled discard flask; when filtrate is collected, the solid remains visibly on the filter. The product collector accepts either output so collecting the wrong fraction can run and teach from its result. A direct-receiver route and reversed process order are allowed trial routes.

On the successful run, cooling makes suspended aspirin crystals visible; filtration then leaves crystals on the filter and liquid filtrate below. The player inspects the result and collects the retained solid. The stage records **isolated aspirin crystals**, not analytically pure aspirin or medicine-ready product. The divider to 5-2 opens. This follows the sequence in the [RSC aspirin microscale practical](https://edu.rsc.org/experiments/synthesis-of-aspirin-on-a-microscale/556.article), which also includes further recrystallization. The [RSC recrystallization resource](https://edu.rsc.org/resources/purifying-by-recrystallisation-16-18-years/4017336.article) distinguishes cold filtration that retains crystals from filtration of a still-dissolved product.

| Trial route or collection | Visible result and feedback |
| --- | --- |
| Filter before cooling | The first filter retains no aspirin crystals; the product remains in liquid. Cooling later cannot retroactively collect it at that filter. |
| Cool, then bypass the filter | Crystals form but remain in the liquid slurry. |
| Cool, filter, then collect filtrate | Crystals remain on the filter while the chosen vessel contains liquid. |
| Cool, filter, collect retained solid | Aspirin crystals are isolated; most modeled soluble impurity follows the filtrate. |

The controls tutorial demonstrates how to select and preview a connection, not which chemical route to choose. The wall hint asks what must exist before a filter can retain the intended product. After a wrong run, the local result immediately explains the observed sample; talking to D gives a follow-up specific to filtering before cooling, bypassing the filter, or collecting filtrate.

## Level 5-2: three-fraction extraction chain

This is a **separate assessment sample**: benzoic acid and phenol dissolved in methylbenzene. Methylbenzene is both the organic liquid in this teaching model and the third tracked component; it is a neutral arene the player encountered in Room 2. No extra aspirin is required or consumed in this bay. After reaching the second bay, D introduces the task once without revealing the route and recalls the earlier distinction between acidic groups and a neutral molecule. The player is asked to route three **labeled fractions**, not to recover three pure original compounds. This is a narrower callback than an ester remaining in the organic layer. Adding an ester would put ester and methylbenzene together in the third fraction, complicating the three-fraction objective without adding a new separation step. D and the journal explicitly explain why the neutral carrier remains in the organic fraction rather than implying that this vessel holds a newly purified product.

The close-up shows two sequential uses of the same separating-funnel technique, as **extraction pass 1** and **extraction pass 2**. They need not appear as two large pieces of floor apparatus. Each pass has an independently chosen wash condition: aqueous sodium bicarbonate or aqueous sodium hydroxide. Each has **aqueous** and **organic** output ports. The first organic outlet can feed the second extraction pass; the aqueous outlets and the last organic outlet connect to three labeled collection vessels. The player can change links and wash choices before Send. Filtering and distillation remain runnable alternate inputs with preconnected diagnostic receivers, but sit inside **Other methods**, revealed after one complete extraction run so the first decision focuses on wash strength and fraction routing. The successful route chooses the relevant extraction stations; the filter and distillation are not forced into a chemically arbitrary winning path.

The intended route and contents are:

```text
Benzoic acid + phenol in methylbenzene
  -> bicarbonate wash and phase split
       aqueous A: benzoate-containing fraction
       organic: phenol + methylbenzene
         -> hydroxide wash and phase split
              aqueous B: phenoxide-containing fraction
              organic C: methylbenzene-rich fraction
```

The aqueous fractions contain **ionic forms**. Later acidification would be needed to recover neutral benzoic acid and phenol; the game shows only a schematic of that chemistry, not a recovery procedure. The methylbenzene vessel is an **organic fraction**, not certified pure. [University of Texas chemistry notes](https://research.cm.utexas.edu/nbauld/teach/ch610bnotes/ch20.htm) support bicarbonate extraction of a carboxylic acid before hydroxide extraction of a phenol, followed by acidification to recover the neutral compounds.

| Complete but unsuitable route | Visible result and specific lesson |
| --- | --- |
| Hydroxide in the first pass | Benzoic acid and phenol move together into one aqueous fraction; three distinct fractions are not obtained. |
| Bicarbonate in both passes | Benzoate leaves in the first aqueous fraction, while phenol stays with methylbenzene; the second aqueous fraction lacks the target phenoxide. |
| Correct washes but mislabeled vessel connections | The stream appears in the vessel that was actually connected; the inspection readout lists its contents and explains the label mismatch. |
| Filter the dissolved input | No solid is retained; the components pass through together. |
| Distill the starting mixture | The simplified model shows a methylbenzene-rich distillate and a residue still containing both acidic components; the three requested fractions are not achieved. |

One-run feedback shows the complete fraction map, including where every tracked component ended up. A wrong route can be edited and rerun without a resource penalty. The result's reason code updates D's next optional conversation: strong base first, weak base twice, swapped jars, filter, and distillation each have a distinct explanation; an unexpected valid but unsuccessful route gets a fraction-specific fallback. D's one-time bay introduction remains separate, and failed trials do not force a new dialogue. Success requires the two selective washes in the right order **and** correctly routed, labeled fractions. After result inspection, a short post-result card schematically shows acidification changing benzoate and phenoxide back to neutral benzoic acid and phenol. The player acknowledges the card to continue; there is no new apparatus choice, product award, or claim of pure recovery. The journal then records that changing acidity changed water solubility, and that routing fractions is different from recovering neutral pure compounds. The final-chamber exit opens after this card is acknowledged.

## Model, scene integration, and persistence

A deterministic **chain evaluator** owns the chemistry state: sample components, dissolved/solid state for 5-1, aqueous/organic phase and ionic form for 5-2, station effects, and resulting stream contents. It takes a finite route configuration and returns stream results plus reason-coded feedback. It does not infer outcomes from colors, positions, sprite names, or animation timing. The board controller owns socket focus, preview, connection editing, Send, Reset, and animation lockout. A world presenter renders the evaluator's results at the appropriate apparatus and collection vessel. Progression and journal updates occur only after a successful completed run and required collection/inspection step.

The existing `PurificationFlowEvaluator` and `PurificationFlowStation2D` model the old walking-lane sequence and cannot express three simultaneous fractions. Replace or adapt them behind the new evaluator/controller boundary and migrate their tests. Preserve the existing `room5_level1` and `room5_level2` progression IDs, the Room 4 crude-vial delivery flag and receipt, Senior Chemist D's movement between bays and hub dialogue, Fellow Labmate freedom of movement, per-bay camera bounds, divider sealing, north-wall hint positions, local reset, and the final-chamber scene transition. Rebuild and save `PurificationLab.unity`; changing only the scene builder is insufficient. Existing journal and Ink copy must be revised so no practice-benzoic-acid, mirrored-walking-lane, or old 5-2 aspirin instructions remain visible. Preserve the level and crude-vial save keys; use new journal IDs for the new aspirin and extraction discoveries. `JournalManager` currently keeps unlocked IDs only in memory, so remove old practice-specific definitions and unlock paths from the new build; there is no persisted journal ID migration to perform.

On re-entry, cleared bays display their completed sample state and stay cleared. Because the current save model records level completion but not the last stream map, the bench reconstructs the canonical successful result when a cleared bay loads. A failed trial never unlocks a door. Reset affects only the current trial. If the delivered Room 4 vial is absent, 5-1 cannot send a sample and gives a clear explanation; the normal route from the hub should deliver it. Closing the board or entering dialogue while editing cannot accidentally Send. Send is disabled during sample animation and while an incomplete physical route is highlighted.

## Verification and 8/10 acceptance gate

- Before building the chemistry model, test a disposable Unity greybox of the actual 5-2 panel at 640×360 with the initial 10 selectable ports, two wash selectors, Send, and the expandable 12-port state. Use the intended keyboard focus order, socket names, footer, and control cue; dummy stream data is enough. One person new to this game's controls should be able to find a port, make one connection, change a wash, and locate Send without coaching. Record misfocus, unreadable labels, and hesitation. If any step is unclear, revise grouping, text, or focus order and repeat this gate before building the final panel. This early control test does not replace the later chemistry learning test.
- Unit-test the success route and each wrong-run outcome in both bays, including all three 5-2 fraction compositions, base order, decoy filter/distillation, mislabeled receivers, and reset. Check that **chemical errors run** while only incomplete/incompatible physical links are blocked before Send.
- Test focus and interaction: preview does not run the sample, a single Send runs once, the board closes without committing, keyboard-only connection is possible, and input during animation or dialogue is ignored.
- Test the **saved scene**, not only the scene builder: bench and wall hint reachability, D and labmate navigation, separate camera bounds, closing divider, Room 4 handoff, `room5_level1`/`room5_level2` completion, save/reload, and exit to the final chamber.
- Inspect 16:9 and 640×360 Game views: readable labels and fractions, unobstructed objective, no lane/window clutter, clear sample motion and outlet states, no overlapping interactables.
- Ask a first-time player to connect and run 5-1 without being told its chemical answer, identify where crystals and filtrate went, then explain in 5-2 why bicarbonate comes before hydroxide and why the two aqueous fractions are not recovered pure benzoic acid and phenol. Record confusion and retries. Only claim **8/10 or higher** if this test shows the controls and chemistry are understandable and the room remains reasonably challenging.

## Week 9 proof

The normal hub-to-Room-4-to-Room-5 route delivers the crude vial. The player clears aspirin isolation in 5-1, builds and tests the three-fraction extraction chain in 5-2, receives chemistry notes and outcome-specific feedback, and enters the final chamber through the unlocked exit. No final art is wired without the creator's per-room instructions.
