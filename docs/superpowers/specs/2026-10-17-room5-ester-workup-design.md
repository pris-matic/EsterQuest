# Room 5-2 selective ester workup

**Status:** Implementation requested, 2026-10-17. This replaces the 5-2 sample, chemistry, route controls, recovery station, and 5-2 feedback in the [result-handoff design](2026-10-17-room5-result-handoff-and-recovery-design.md) and [world-conveyor design](2026-10-16-room5-world-conveyor-redesign-design.md). Keep their 5-1 aspirin isolation, visible world conveyor, one-container handoff to Senior Chemist D, Fellow Labmate feedback, camera bounds, journal, and progression requirements where this document does not change them.

## Intent and learning target

5-1 teaches isolation of a solid ester-containing product, aspirin, by cooling and filtration. 5-2 transfers the purification idea to a **liquid ester** already familiar from earlier rooms: methyl benzoate. The player must identify which impurities are present, select only the useful workup methods, retain the ester-bearing fraction, and bring **one result jar** to D. The target is a clean sample obtained with justified handling, not a claim of analytical purity or pharmaceutical readiness. Every fully configured route runs, including poor choices and using every apparatus. D explains the actual chemistry and any avoidable yield or handling loss; the Fellow Labmate gives a matching clue after D's check.

This is a prepared assessment sample, not the untouched Fischer reaction mixture. D's introduction and the sample label state that excess methanol, acid catalyst, and any carrier solvent have already been removed. The remaining vial contains liquid methyl benzoate, residual unreacted benzoic acid, and water. This limited composition is essential: an untouched reaction mixture could reasonably need additional solvent removal and distillation, so calling those steps universally wrong would misteach the workup.

## Approaches considered

- **Keep benzoic acid / phenol / methylbenzene:** a valid acid-base extraction challenge, but the recovered target is not an ester.
- **Force every purification method into the winning route:** shows more apparatus, but makes method selection meaningless and contradicts the defined sample's needs.
- **Use a prepared methyl benzoate assessment vial and optional inline methods (chosen):** directly purifies an ester and lets the player test unnecessary or harmful choices without pretending that every extra step contaminates the product.

## Correct route and apparatus

The single intended route is **bypass pre-filter → aqueous sodium bicarbonate wash in a separating funnel → retain the ester-rich organic fraction → pass it through a drying cartridge → bypass final distillation → collect one methyl benzoate jar → present it to D**. The bicarbonate wash converts leftover benzoic acid to water-soluble benzoate. The organic fraction retains the neutral ester; the aqueous fraction stays visible in a separate waste/observation receiver. The drying cartridge contains and retains its drying material behind a mesh, so it does not leave loose solid in the product. It represents the drying and subsequent separation of the agent as one conceptual station.

Do not label the organic fraction simply as the upper or lower layer. Layer order depends on the liquid system; the world presentation uses **ORGANIC** and **AQUEOUS** phase labels, distinct shapes, and color, with no chemical verdict before D. The player still reasons that a neutral ester remains in the organic fraction while benzoate moves to the aqueous fraction.

Five spaced world controls set this route, each initially **unset** and each with an explicit bypass where relevant:

1. **Pre-filter:** USE or BYPASS.
2. **Funnel wash:** NONE, WATER, BICARBONATE, or HYDROXIDE.
3. **Funnel outlet:** ORGANIC or AQUEOUS continues to the downstream line; the other fraction remains visible at its receiver.
4. **Drying cartridge:** USE or BYPASS.
5. **Final distillation:** USE or BYPASS.

SEND names the first unset control and does not run an incomplete configuration. Once all five choices are set, SEND always animates the selected track, including wrong chemistry. The chosen rail lights; bypass rails remain visibly connected; the moving sample pauses at used stations. There is no route-editing popup or pre-D success/failure verdict. The result shelf produces one current-run jar. The player picks it up and presents it at D's reachable table. Level completion happens only after D's correct conversation ends.

## Consequences and feedback

| Complete choice | Observed result and D's explanation |
| --- | --- |
| Intended route | Acid moved into aqueous benzoate; the ester-rich organic fraction was dried. D accepts the clean, justified methyl benzoate workup. |
| WATER or NONE instead of BICARBONATE | Water alone may remove a little acid, but unreacted benzoic acid remains in the ester sample. D explains why bicarbonate is the suitable selective wash. |
| Collect AQUEOUS | The jar contains the wash fraction, rich in benzoate and water, rather than the target ester. |
| Bypass drying | Water from the sample or wash remains in the organic product. |
| Use HYDROXIDE | This strong wash is unnecessary for benzoic acid and, with sustained contact in the modeled station, causes some ester hydrolysis/yield loss. D identifies the risk and loss; do not claim any momentary contact instantly destroys all ester. |
| Use pre-filter | No suspended target solid is present, so the ester passes through. The extra transfer is wasteful; filtering before the wash does not solve the acid or water problem. |
| Use final distillation | With no excess methanol or carrier solvent in this prepared vial, it is unneeded polishing and costs handling/yield. If the sample is otherwise clean, D calls it **clean but inefficient**, not contaminated. |
| Use every station | The route completes and produces a jar. D reports its actual contents and lost yield, then asks for a simpler, justified route. Do not silently block SEND or claim a clean jar is chemically impure merely because extra methods were used. |

Combined mistakes may occur. The chemistry evaluator records acid, water, ester presence, and qualitative yield/efficiency separately. D prioritizes the most consequential issue for first feedback: wrong fraction or damaged/lost ester, then residual impurity, then unnecessary handling. The journal may record the complete checked outcome. Repeating a mistake triggers a stronger Fellow Labmate hint. An old jar expires after SEND, RESET, bay change, or reload; incorrect D checks return the world controls to editing without consuming the assessment sample.

The stage objective and D's introduction explicitly say to recover **clean methyl benzoate with only the steps this sample needs**. Thus an otherwise clean but unnecessarily distilled or pre-filtered jar is a valid observation yet does not clear this process-selection challenge. D's words must distinguish quality from efficiency so the rejection is intelligible.

## Presentation and integration

Replace the old two-wash/three-jar 5-2 track and acidification recovery apparatus with one continuous, readable world conveyor. Place the pre-filter, separating funnel, drying cartridge, and distillation apparatus in sequence with bypass rails and a visible organic/aqueous branch at the funnel. Keep levers on the player-facing side, one walking gap between interaction regions, the north-wall conceptual hint, the reset and send controls, D's inspection table, and the Fellow Labmate's free navigation. The initial 640×360 view must show a feed and the next reachable control, with the track leading toward later stations; inspect the full bay also at 1920×1080.

5-1 retains the Room 4 crude aspirin handoff and isolated-crystal language. Both bays use one result jar per run, D's outcome-specific dialogue, labmate feedback, and the existing `room5_level1` / `room5_level2` progression IDs and final-chamber exit. On loading a previously cleared 5-2 save, display the new canonical route without replaying an old three-fraction setup. Update chemistry notes and hints to explain neutral ester versus acidic impurity, wet versus dried organic product, and why a method can be unnecessary even if it is a real laboratory technique. Use named placeholders and art slots; do not wire creator-provided Room 5 art without per-room instructions.

## Verification

- Test the intended route and each row above through the pure evaluator, then through actual `E` interactions, SEND, playback, jar pickup, D conversation, retry, and progression. Include combinations of errors and a clean-but-inefficient result.
- Verify aqueous/organic streams and D's wording match the modeled contents; never print the chemical identity or verdict on the track before D checks the jar.
- Confirm SEND names the first unset lever and accepts every chemically wrong but fully configured route; repeated presses at distinct controls must work without an extra dismissal press.
- Test stale jars, interrupted dialogue, saved clear state, and normal travel from the starting hub through Room 5 to the final chamber.
- Inspect station spacing, collider reach, Fellow Labmate movement, camera bounds, wall hint, and readability at 640×360 and 1920×1080. Observe a novice playthrough before claiming the beginner-learning target was met.

## Chemistry references

- [CSU Bakersfield, *Synthesis of an Ester*](https://www.csub.edu/chemistry/_files/Lab12_Ester.pdf): a liquid-ester workup with bicarbonate/water washing, drying, filtering the drying agent, and distillation when appropriate to the reaction mixture.
- [UCLA, Fischer esterification glossary](https://www.chem.ucla.edu/~harding/IGOC/F/fischer_esterification.html): benzoic acid plus methanol yields methyl benzoate.
- [MSU, saponification of esters](https://s10.lite.msu.edu/res/msu/botonl/b_online/library/newton/Chy251_253/Lectures/Esterification/Esterification.html): strong hydroxide under sustained conditions can hydrolyze methyl benzoate.
- [Merck methyl benzoate data](https://www.merckmillipore.com/DE/en/product/Methyl-benzoate%2CMDA_CHEM-822330): density evidence that phase identity must not be hardcoded to a screen position.
