# Room 5 manual play guide: separation chain

Use this guide to check the built room, then give the observation sheet at the end to someone new to its controls. The player should reach Room 5 by carrying the crude aspirin vial from Room 4. This guide includes solutions; keep those sections away from the first-time player.

## Controls and entry

- Senior Chemist D introduces each bay. The north-wall hint board and D's later conversation provide clues. Open a world bench with `E`; it opens a close-up rather than moving the sample by walking.
- In the close-up, arrows or WASD move focus, `E` selects an output and then an input, and `Esc` cancels a selection or returns. A focused socket has a yellow outline and a selected output is blue; both cues remain visible when focus returns to the selected outlet. Choose **Send sample** after the route is complete. The footer names the focused socket and its action. **Terms** explains aqueous, organic, retained solid, and filtrate on demand.
- To replace a connection, select its output again, then choose a different compatible input. Other links and wash choices remain in place. An incomplete or physically incompatible route must identify the missing or unsuitable connection before Send. A complete but chemically unsuitable route must run and show the material's actual destination.
- The sample pauses at each meaningful step on its first run; press `E` to continue. Inspect the final result with `E` before closing the panel. The world **RESET** control clears the active bay's trial without using up the Room 4 vial.
- The 5-2 build view has ten drawn endpoints, of which six fraction sockets take keyboard focus. The four fixed source and inter-pass endpoints show the path but do not ask for extra connections. After the first complete extraction result is viewed, **Other methods** appears in the focus order; cycle it to try the diagnostic filter or distillation route. Return to extraction to recover its edited washes and fraction links.

## 5-1: isolate aspirin crystals

The delivered Room 4 vial begins as crude aspirin dissolved in liquid with soluble impurities. It should arrive through normal progression. Without that vial, the bench must explain why Send is unavailable. D's introduction should not give the entire answer.

Successful route:

1. Connect **Source out → Cooling in**.
2. Connect **Cooling out → Filter in**.
3. Connect **Filter retained solid out → Aspirin product in**. The filtrate goes to the labeled discard flask.
4. Send the sample. At the cooling pause, check that aspirin crystals appear; at the filter pause, check that solids stay on the filter while liquid passes through.
5. Inspect the result, close the panel, and collect the retained crystals at the separate world product slot. Only then should 5-1 clear and the divider unlock. The journal should say *isolated aspirin crystals*, not proven pure or medicine-ready aspirin.

| Trial | What the player should see and learn |
| --- | --- |
| Filter before cooling | No aspirin crystals are caught at the filter; dissolved aspirin follows the liquid. |
| Cool, then send directly to the receiver | Crystals form, but remain suspended in an unseparated slurry. |
| Cool, filter, then collect filtrate | The vessel gets liquid; desired crystals remain on the filter. |
| Cool, filter, then send liquid to the direct receiver | The receiver gets filtrate, while the crystals remain on the filter; it is not an unseparated slurry. |
| Cool, filter, then connect both outlets to the product vessel | The crystals and impurity-containing filtrate mix again. This is a complete runnable route, but it cannot clear 5-1. |
| Send the initial sample straight to the receiver | Dissolved product and impurities remain together. |

After each wrong run, inspect the result, talk to D for a mistake-specific optional explanation, then use RESET and try again. Repeat the same error twice to check that D's optional clue becomes more explicit. No failed run should open the divider or consume the vial.

## 5-2: route three fractions

Cross the unlocked divider. It should seal after the player and D reach the second bay. D introduces the new mixture once. This is a separate sample: benzoic acid and phenol dissolved in methylbenzene. The task is to route three labeled **fractions**, not to recover three pure compounds.

Successful route:

1. Set extraction pass 1 to **sodium bicarbonate** and pass 2 to **sodium hydroxide**.
2. Connect **pass 1 aqueous out → Benzoate jar**.
3. Connect **pass 2 aqueous out → Phenoxide jar**.
4. Connect **pass 2 organic out → Methylbenzene jar**. Source to pass 1 and pass 1 organic to pass 2 are already connected and visible.
5. Send the sample. The first paused step should show benzoate moving into the aqueous fraction while phenol and methylbenzene continue in the organic fraction. The second should show phenoxide entering water while methylbenzene stays organic.
6. Inspect all three result cards. The final exit must remain locked until this inspection. Read and acknowledge the recovery card; it depicts later acidification of benzoate and phenoxide to neutral benzoic acid and phenol. It does not award recovered pure compounds. The exit to the final chamber then opens.

| Complete wrong route | What the player should see and learn |
| --- | --- |
| Hydroxide first | Benzoic acid and phenol enter the first aqueous fraction together; later washes cannot separate them into the requested jars. |
| Bicarbonate twice | Benzoate leaves first, but phenol stays with the methylbenzene-rich organic fraction. |
| Correct washes, swapped jar connections | The result cards show the actual contents of the connected jars and identify the label mismatch. |
| Diagnostic filter | Dissolved components travel together; there is no useful solid to retain. |
| Diagnostic distillation | A methylbenzene-rich distillate and a residue containing both acidic components do not make the requested three fractions. |

Inspect each wrong result before RESET. D should explain the specific cause only when spoken to, with a stronger optional clue after two repeats. Try changing a single link and rerunning; the other connections should remain. Diagnostic methods should appear only after a complete extraction run has been viewed. A wrong run, an uninspected correct result, or an unacknowledged recovery card must leave the final exit locked.

## Scene and display checks

- At both 1920×1080 and 640×360 Game views, check the objective does not cover route labels, focused and selected socket colors remain distinct, the footer and **Send sample** stay readable, and Build and Result views do not overlap. In 5-2, all ten drawn endpoints and six focusable sockets should be understandable, and the three fraction cards and step captions should fit on screen.
- Walk from the hub through Room 4 into Room 5. Check D and the labmate can reach each bay's bench, hint board, inspection point, and exit without sticking. Check each bay's camera stays within its own walls and the divider closes behind the player. Check no old glass walking lane, large sample window, or permanent instruction panel remains.
- Reenter Room 5 after both bays clear: each should show its completed sample and remain cleared. Check the journal's aspirin isolation and extraction notes and the normal transition to the final chamber.

The author's disposable standalone capture showed the 5-2 Build and Result panels at **640×360** and **1920×1080**. All ten endpoints, both wash selectors, Send, the footer, and three result cards fit and their labels were readable after a black-on-dark TMP material issue was corrected. The standalone capture supplied example result text and did not include the world objective, actual step motion, or a novice player. Check those in the normal Unity Game view.

## First-time-player observation sheet

Give the player the game controls, but neither successful route. Observe without coaching. Prefer someone other than the person who checked the early controls greybox. Record the resolution, completion time, number of retries, whether they used the wall hint or D's optional clue, and any unreadable or confusing label.

1. Could they open the bench, connect and replace a link, choose washes, find Send, advance a paused step, and inspect a result without help? Where did focus or controls hesitate?
2. After 5-1, can they say what cooling changed, what the filter retained, where filtrate went, and why collecting the liquid would fail?
3. After 5-2, can they explain why bicarbonate precedes hydroxide and name what is in each of the three jars?
4. Can they explain why aqueous benzoate and phenoxide are not yet pure recovered benzoic acid and phenol? Did a wrong-run result suggest a sensible next change?
5. Could they complete both bays without an outside answer? Note the first point where outside help was needed, if any.

The 8/10 beginner-learning target remains unverified until this observation supports it. Automated route and scene tests establish behavior, not whether a novice understands it.
