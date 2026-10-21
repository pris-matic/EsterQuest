# Room 6 — Aspirin Application Chamber capstone design

**Status:** Design for owner review. Covers Week 10's final level, journal content, ending, and complete-run proof. Room 6 is not yet implemented.

## Intent and continuity

The final chamber should make the apprentice use the ideas learned across the preceding eleven levels to explain one aspirin case. It is one level (`room6_level1`), not another synthesis or purification lesson. The player should connect **functional groups, ester formation, suitable reactants and conditions, isolation, and why a structural change matters to an application**. Mentor introduces and reviews the case; the fellow labmate gives targeted help after a failed review. The puzzle lives in the world and uses the established interaction key.

The [GDD](../../../pdfsplits/Game%20Design%20Document.pdf), sections 2.2–2.4, 4.4–4.7, and 6.2–6.4, calls for a single integrative aspirin capstone, medicinal context, gradual difficulty, and retryable explanatory feedback. Room 4-2 already models crude aspirin synthesis. Room 5-1 already isolates aspirin crystals; Room 5-2 then assesses a separate ester workup. The accepted aspirin jar from Room 5-1 is represented in Room 6 as an **archived research specimen**. The player does not need to carry it through Room 5-2.

The player's final conclusion is that the case identifies and isolates an aspirin sample relevant to the academy's medicinal research. Isolated crystals do not by themselves prove analytical purity or readiness for patient use. The ending celebrates a sound chemical explanation and recommends further assessment; it does not claim the prototype batch is a medicine that can be dispensed.

## Approaches considered

| Approach | Strength | Cost | Decision |
| --- | --- | --- | --- |
| **Aspirin evidence case** | Requires connections among all prior lessons in one coherent investigation; familiar world interactions | Can feel like a quiz if evidence is reduced to tiny text | **Chosen.** Use physical stations, visible records, and a shared review table. |
| Faulty batch repair | Strong diagnosis and causal reasoning | Repeats Room 4 and 5 failure correction and de-emphasizes the final application | Not chosen. |
| Mini-lab replay | Hands-on reuse of prior apparatus | Long, cluttered, and largely repeats solved procedures | Not chosen. |

## Player flow and world layout

1. The player enters from Room 5 after `room5_level2` is cleared. The existing Room 6 scene has a floor, walls, arrival, camera zone, and labmate navigation; implementation expands its clear walking area only as needed to fit the new stations. Mentor's one-time entrance dialogue frames the task: reconstruct and defend the academy's aspirin research case using records from the prior rooms. It states the goal without giving the four answers.
2. Four separated, labeled stations surround one central **review table**. The player walks up and presses the established interact key. Each station offers a small set of physical jars or record cards; the player may inspect, select, and replace a choice. A selected card or jar remains visibly represented on the review table. Reuse existing selection/highlight and dialogue conventions, with readable inspect text rather than tiny world labels or a large full-screen result panel.
3. The stations are **structure and specimen**, **reaction record**, **isolation record**, and **application conclusion**. Each contributes one selected evidence record. They can be visited in any order. The player never needs to repeat a completed earlier puzzle or replay the entire game after a wrong Room 6 choice.
4. At the review table, Mentor checks whether all four records are present and tell a consistent aspirin story. An incomplete case names the missing station without clearing the level. A wrong complete case produces Mentor's specific explanation, leaves all choices editable, and enables the labmate's related hint. Only an accepted case clears `room6_level1`.
5. Mentor's closing dialogue provides narrative closure. After it closes, a concise prototype-end screen confirms all 12 levels are complete. The player can close the screen, remain in Room 6, and read the journal. Revisiting Mentor or the room does not replay the ending automatically.

The layout should keep the entrance, all four stations, the table, Mentor, and the following labmate apart. The review table is horizontal and Mentor stands on its south side, matching the established table perspective. Every interactable has a clear approach and focused highlight. Wall hints are conceptual, and no persistent tutorial panel covers the room.

## Evidence and answer model

Each station has a few plausible, readable choices. A choice must explain a relationship, not merely supply a name. Use the same chemical structures and terminology already introduced in Rooms 2–5.

| Station | Accepted evidence | Meaningful wrong evidence and what it tests |
| --- | --- | --- |
| Structure and specimen | The archived **isolated aspirin** sample. Relative to salicylic acid, its phenolic ring oxygen is acetylated to an ester linkage, while the carboxylic acid group remains. | Unchanged salicylic acid; crude aspirin treated as an isolated sample; or methyl salicylate, which esterifies a different site and leaves the phenolic OH. |
| Reaction record | Salicylic acid plus ethanoic anhydride, with a suitable acid catalyst and controlled warming, models crude aspirin plus ethanoic acid. Accept either previously taught suitable catalyst rather than enforcing one arbitrary acid. | Room 3's acid-plus-alcohol route and water co-product; wrong acetyl donor; missing catalyst or warming. The record must connect input, transformation, and output. |
| Isolation record | Cool the crude mixture to form crystals, then filter and keep the retained solid. The filtrate is a different outlet. Isolation is not an analytical purity result. | Filter before cooling; keep filtrate; or declare visible crystals to be proof of purity. |
| Application conclusion | The structural modification and the evidence above identify an isolated aspirin research sample. Aspirin is the medicinally relevant example under study, but this case does not establish medical-grade quality or patient suitability. | Treat aspirin and salicylic acid as structurally identical; use scent as identification or purity proof; infer a ready-to-dispense medicine from crystal appearance alone. |

The wrong choices should be close enough to prior lessons to require transfer, not joke answers. At most one major chemistry idea is encoded per card. The player can inspect full names and structures before choosing. Chemistry claims follow the [Royal Society of Chemistry aspirin synthesis resource](https://edu.rsc.org/experiments/synthesis-of-aspirin-on-a-microscale/556.article), its [aspirin melting-point teaching resource](https://edu.rsc.org/resources/the-melting-point-of-aspirin-16-18-years/4017339.article), and the [National Library of Medicine aspirin entry](https://medlineplus.gov/druginfo/meds/a682878.html). The game presents conceptual models, not quantities or a laboratory protocol.

## Feedback, dialogue, and accessibility

- Mentor has an entrance introduction, optional goal reminder, incomplete-review line, one mistake-specific line for each evidence category, and a success/ending line. Review identifies the first contradiction in a stable order and describes the observed mismatch. It does not dump all correct answers.
- After each wrong review, the labmate offers a hint matched to that mismatch and may become more direct after a repeat. The hint describes what evidence to compare; the player still changes the card. Wrong reviews have no consumable cost or progress reset.
- The active review table and currently targeted station highlight. Selection state is visible before review. Interact text is readable at the project's target Game view, including 640×360 and 16:9. Longer explanations use existing dialogue UI; no chemical answer depends only on color, scent, or small print.
- The objective changes from inspecting the case to presenting it once the four records are filled. A failed review returns the objective to revising the evidence. Success changes it to reviewing the completed research case or journal.

## Progression, journal, and ending

- Entry is gated by the existing Room 5-2 exit. `room6_level1` can clear only through the accepted Mentor review. The cleared state is idempotent, and revisiting cannot issue a second success event.
- On entry, the journal records a short objective and location/progress update. Inspecting the structure/specimen station unlocks a concise **case clue** only when encountered. Significant wrong reviews unlock the matching **Feedback and Hints** note once. Accepted review unlocks one **Chemistry Note** that ties together the four concepts and one **Progress** entry marking the final level complete. No later answer appears in a pre-unlocked note.
- The ending is a short, readable prototype-end state shown after Mentor's success dialogue. It states that the apprentice connected the academy's aspirin case from structure through isolation and completed 12/12 levels. It offers a clear way back to Room 6 and the journal. It does not imply a purity assay or medical approval was performed.

## Week 10 implementation and proof boundary

This spec is the source for a separate implementation plan. That plan should cover, in order: Room 6 core evidence rules; world station and review interactions; Mentor/labmate dialogue and journal entries; ending and progression; focused regression tests; saved scene blockout; and a complete-run technical pass. Avoid unrelated changes to earlier puzzles unless the full pass reveals an actual blocker.

The complete-run proof starts at a fresh Introduction Hub state and plays the **1 + 3 + 3 + 2 + 2 + 1 = 12** levels in order with no Inspector edits or manually set flags. For every level and transition, record the entry objective, required action, one useful wrong/retry path, clear flag, journal update, door behavior, camera, NPC movement, and any console error. Verify Room 5-2 opens Room 6, Room 6 cannot clear early, the correct review clears it once, and the ending can be dismissed without losing completion. Capture at least one readable target-resolution pass and log bugs, unclear instructions, pacing problems, and missing feedback in a dated Week 10 playtest report with reproduction steps and disposition. Fix blockers and repeat the affected path, then complete the full route again before claiming Week 10's end-of-week proof.

Automated tests can cover evidence evaluation, idempotent completion, journal IDs, saved-scene references, and transition gating. They do not replace the required human playthrough and beginner comprehension check.
