VAR current_room = ""
VAR current_level = ""
VAR current_objective = ""
VAR objective_complete = false
VAR mistake_count = 0
VAR last_mistake = ""
VAR room4_crude_ready = false
VAR room6_active_station = 0
VAR room6_handoff_destination = 0
VAR room6_review_complete = false
VAR labmate_last_conversation = ""
VAR checked_ester = ""
VAR checked_product = ""
VAR checked_scent = ""
VAR checked_ester_mismatch = "Unknown"
VAR check_accepted = false
VAR check_valid = false
VAR room3_last_checked_ester = ""
VAR room3_checked_ester_recap = ""
LIST answered_topics = first_topic, second_topic, third_topic, fourth_topic

=== mentor_intro ===
{mentor_intro > 1:
    What would you like to go over before you head on?
- else:
    Welcome. Your labmate and I will be nearby. Start with the samples on those tables and take a close look at their structures. When you see E beside something, press E to use it. J opens your journal.
}
~ answered_topics = ()
-> mentor_intro_menu

= mentor_intro_menu
{LIST_COUNT(answered_topics) == 2:
    -> END
}
+ {not (answered_topics ? first_topic)} [What should I do first?]
    ~ answered_topics += first_topic
    The first station asks you to compare samples. Read its label, inspect the candidates, then try the one that fits. # portrait:thinking
    -> mentor_intro_menu
+ {not (answered_topics ? second_topic)} [How do I interact with things?]
    ~ answered_topics += second_topic
    Walk close enough for the E marker to appear, then press E. J opens your journal whenever you want to check a note. # portrait:thinking
    -> mentor_intro_menu
+ [I'll take a look around.]
    Good. Come back if something catches you out. # portrait:happy
    -> END

=== mentor_functional_group_final ===
{mentor_functional_group_final > 1:
    Want a hand comparing the structures or using the analyzer?
- else:
    One molecule, three features. Find a reference for each part of salicylic acid, then let the analyzer compare them.
}
~ answered_topics = ()
-> mentor_functional_final_menu

= mentor_functional_final_menu
{LIST_COUNT(answered_topics) == 2:
    -> END
}
+ {not (answered_topics ? first_topic)} [How should I approach it?]
    ~ answered_topics += first_topic
    Look at the whole structure first. A ring, an OH, and an acid group can sit on the same molecule; their bonds tell you which is which. # portrait:thinking
    -> mentor_functional_final_menu
+ {not (answered_topics ? second_topic)} [How do I submit an answer?]
    ~ answered_topics += second_topic
    Select a reference sample, then press E at its matching table to submit it. Do that for all three tables before using the Salicylic Acid Analyzer. # portrait:thinking
    -> mentor_functional_final_menu
+ [I'll compare the three samples.]
    I'll be here if you want to talk it through. # portrait:happy
    -> END

=== mentor_esterification_final ===
{room3_last_checked_ester != "":
    B signed off on that last sample. You made {room3_last_checked_ester}. The ring kept its OH. # portrait:happy # journal_room3_reveal:last
    -> mentor_esterification_debrief
}
{mentor_esterification_final > 1:
    What would you like to go over at the model?
- else:
    This target has more than a ring to match. Check the groups on the acid and alcohol, then build the ester at the central drawing. The docks will reveal the pieces you can use.
}
~ answered_topics = ()
-> mentor_esterification_final_menu

= mentor_esterification_final_menu
{LIST_COUNT(answered_topics) == 2:
    -> END
}
+ {not (answered_topics ? first_topic)} [What should I compare?]
    ~ answered_topics += first_topic
    Compare the acid-derived and alcohol-derived sides of the proposed -COO- connection. Look for any extra OH on an acid's ring. Benzyl alcohol also has an OH, but it sits on a CH2OH side chain. # portrait:thinking
    -> mentor_esterification_final_menu
+ {not (answered_topics ? second_topic)} [How do I use this model?]
    ~ answered_topics += second_topic
    Dock one acid and one alcohol. Each reveals its pieces at once. Select a piece with E and place it at a bond point on the central drawing. RUN MODEL checks what you built, including water in this chamber. # portrait:thinking
    -> mentor_esterification_final_menu
+ [I'll see what the pieces make.]
    When you have an ester sample, bring it to Chemist B. # portrait:happy
    -> END

= mentor_esterification_debrief
+ {room3_checked_ester_recap != ""} [What did the checked samples turn out to be?]
    Here are the ones B checked: {room3_checked_ester_recap}. Look at where the carbon chains attach when you compare your sketches. # journal_room3_reveal:all
    -> END
+ [Let's head to the next lab.]
    You're ready. See you in the next wing. # portrait:happy
    -> END

=== senior_chemist_a ===
{senior_chemist_a > 1:
    Something catch your eye on those labels?
- else:
    I was looking at those sample labels. One bond can change what you call the whole molecule.
}
-> senior_a_menu

= senior_a_menu
+ [What are you looking for in those structures?]
    A small connection that changes the whole answer. I've missed one before, so I trace the bonds twice.
    -> END
+ [I'll look at the samples.]
    Tell me which bond catches your eye.
    -> END

=== room2_demo_analyzer ===
Think this one takes sample cards? # portrait:thinking
This one's a demo. The one through the divider takes the cards. I want to see what it does when we get one right. # speaker:Fellow Labmate # portrait:happy
Let's go look at the cards. # portrait:happy
-> END

=== senior_chemist_a_room2_arrival ===
{
- current_level == "room2_level1":
    -> first_bay
- current_level == "room2_level2":
    -> second_bay
- current_level == "room2_level3":
    -> final_bay
- else:
    -> orientation
}

= orientation
{orientation > 1:
    Ready to try an analyzer? # journal_discovery:disc_room2_intro
- else:
    Welcome to the Functional Group Hall. There’s a demo here, and the analyzer you’ll use is just through the divider. Take a look at the sample cards before you try it. # journal_discovery:disc_room2_intro
}
-> orientation_choices

= orientation_choices
* [What does an analyzer check?]
    It checks for a group on the card you bring over. You'll have time to read the label before you try it.
    -> orientation_choices
* [Which way is the first bench?]
    Through that divider. I'll meet you at the analyzer.
    -> orientation_choices
+ [I'll look around.]
    Take your time.
    -> END

= first_bay
{first_bay > 1:
    Did a bond on one of the cards catch your eye?
- else:
    Here's your first sample tray. What catches your eye on the labels?
}
-> first_bay_choices

= first_bay_choices
* [What should I look at first?]
    Trace the <color=#24576B>bonds around the OH</color>. For a carboxylic acid, C=O and OH meet at the same carbon.
    -> first_bay_choices
* [How do I check my reasoning?]
    Bring one card to the carboxylic acid analyzer. Watch which structure it accepts.
    -> first_bay_choices
+ [I'll inspect the structures.]
    Tell me what catches your eye later. # portrait:happy
    -> END

= second_bay
{second_bay > 1:How's the comparison going?|Now there are two analyzers. An OH can show up in more than one kind of structure.}
-> second_bay_choices

= second_bay_choices
* [What should I look at first?]
    In the alcohol here, OH is attached to a chain carbon that makes only single bonds. In the acid, OH and C=O share a carbon.
    -> second_bay_choices
* [How do I check my reasoning?]
    Try each card at the analyzer for the group you found. See if both screens agree with your picks.
    -> second_bay_choices
+ [I'll inspect the structures.]
    Good. See what the bonds have in common.
    -> END

= final_bay
{final_bay > 1:Which part are you comparing now?|This time you'll use three references to check different parts of one molecule.}
-> final_bay_choices

= final_bay_choices
* [What should I look at first?]
    Find the ring, the OH attached to the ring, and the acid group. Check one feature at a time.
    -> final_bay_choices
* [How do I check my reasoning?]
    Submit a card at each table. When all three screens have a card, run the combined analyzer.
    -> final_bay_choices
+ [I'll inspect the structures.]
    Take it one feature at a time.
    -> END

=== senior_chemist_b ===
{senior_chemist_b > 1:
    Want another look at what I'm building?
- else:
    I'm checking a model someone left at the bench. The pieces nearly connect, which makes the missing bond interesting.
}
-> senior_b_menu

= senior_b_menu
+ [What are you making at that bench?]
    I'm seeing what these two structures can build. The drawing looks promising, but I'll trust the product over my guess.
    -> END
+ [I'll see you in the chambers.]
    I'll bring this drawing along.
    -> END

=== senior_chemist_b_room3_arrival ===
{senior_chemist_b_room3_arrival > 1:
    Is it the docks or the drawing you want to look at again?
- else:
    An acid and an alcohol can make an ester. Put one of each on the side docks and see which pieces appear. I'm curious what you'll connect at the central model.
    The jar colors help you keep track of the samples here. Some of these esters are colorless liquids in the lab. Bring me what you make and I'll check the structure.
}
~ answered_topics = ()
-> senior_b_room3_arrival_menu

= senior_b_room3_arrival_menu
{LIST_COUNT(answered_topics) == 2:
    -> END
}
+ {not (answered_topics ? first_topic)} [How do the docks work?]
    ~ answered_topics += first_topic
    Bring an acid cart and an alcohol cart to their matching docks. Each dock gives you pieces for its side of the drawing.
    -> senior_b_room3_arrival_menu
+ {not (answered_topics ? second_topic)} [How do I use the drawing?]
    ~ answered_topics += second_topic
    {
    - current_level == "room3_level2":
        You'll build both sides yourself this time. Use E to select and place the pieces, then use RUN MODEL. Bring the ester sample to my table.
    - current_level == "room3_level3":
        Look at what's attached to the ring as you build. Use E to select and place the pieces, then use RUN MODEL. Bring the ester sample to my table.
    - else:
        Once the carts are docked, you'll have a few guide pieces to start from. Use E to add the loose pieces, then use RUN MODEL. Bring the ester sample to my table.
    }
    -> senior_b_room3_arrival_menu
+ [I'll begin.]
    I'll look at whatever your model produces. # portrait:happy
    -> END

=== senior_chemist_b_room3_check ===
{
- check_valid == false:
    I need the model's product jar before I can check it.
- else:
    {
    - check_accepted:
        Its connected acid and alcohol sides match the target. Good work. # portrait:happy
    - checked_ester_mismatch == "Acid":
        The acid side differs from the target. Take another look at what the acid dock gave you.
    - checked_ester_mismatch == "Alcohol":
        The alcohol side differs from the target. Take another look at what the alcohol dock gave you.
    - checked_ester_mismatch == "Both":
        Both sides differ from the target. Compare what came from each dock.
    - else:
        This ester doesn't match the target. Compare what came from each dock.
    }
}
-> END

=== senior_chemist_b_room3_byproduct ===
This is {checked_product}, a by-product. I need the ester sample at this table.
-> END

=== senior_chemist_c_room4_arrival ===
~ answered_topics = ()
{current_level == "room4_level2":
    -> senior_c_room4_aspirin_greeting
}
-> senior_c_room4_ester_greeting

= senior_c_room4_ester_greeting
{senior_c_room4_ester_greeting > 1:
    Which part of the run do you want to go over?
- else:
    Benzoic acid is already in the vessel. Which alcohol would give us the ethyl benzoate on that target card? Add your choice, then bring me what comes out. # journal_discovery:disc_room4_intro
    Watch the bath status as it warms. The tint helps you track the mixture. I'll check the sample and the run record together. # journal_discovery:note_room4_warm_control
}
-> senior_c_room4_menu

= senior_c_room4_aspirin_greeting
{senior_c_room4_aspirin_greeting > 1:
    Need a second pair of eyes on the setup?
- else:
    I'll check your jar here. I always start with the run record. What went in and when you stopped heating tell me a lot about the sample. # journal_discovery:note_room4_warm_control
}
-> senior_c_room4_menu

= senior_c_room4_menu
{LIST_COUNT(answered_topics) == 4:
    -> END
}
+ {not (answered_topics ? first_topic)} [What should I compare?]
    ~ answered_topics += first_topic
    {current_level == "room4_level2":
        I compare what's in the jar with the target card. I look for the acetyl group on the ring oxygen, then make sure the acid group is still there.
    - else:
        Inspect the alcohol candidates and the target's alcohol-derived group. Does the proposed group fit this target?
    }
    -> senior_c_room4_menu
+ {not (answered_topics ? second_topic)} [What do the bath and vessel do?]
    ~ answered_topics += second_topic
    {current_level == "room4_level2":
        The outer bath holds the water. That's the one you slide onto the support. The sample goes in the inner vessel, which you seat inside the bath.
    - else:
        The inner reaction vessel holds the proposed mixture. The outer water bath surrounds that vessel, and the heater warms the bath from below. Both are already in place here.
    }
    -> senior_c_room4_menu
+ {not (answered_topics ? third_topic)} [Why does a catalyst matter?]
    ~ answered_topics += third_topic
    {current_level == "room4_level2":
        The acid gives the molecules an easier path, so they react faster. It takes part along the way, then returns to its original form and can help again.
    - else:
        An acid catalyst helps the modeled reaction without becoming a main reactant. Selecting a bottle leaves the vessel unchanged; you still need to charge the dropper and add its drops.
    }
    -> senior_c_room4_menu
+ {not (answered_topics ? fourth_topic)} [What does the warming unit do?]
    ~ answered_topics += fourth_topic
    {current_level == "room4_level2":
        The heater warms the bath water, which passes that heat to the vessel. I watch the bath, too. The water keeps the sample warm for a bit after the heater is parked.
    - else:
        Dock the heater beneath the bath to warm it. Lifting the vessel ends that contact; sliding the heater away lets the bath cool with the vessel still inside. The rail shows where to stop.
    }
    -> senior_c_room4_menu
+ [I'll try the setup.]
    Bring me the sample when the run finishes.
    -> END

=== senior_chemist_c_room4_ethyl_benzoate ===
This is ethyl benzoate. The two-carbon group attached through oxygen matches our target; the reference scent is warm and floral-fruity. The structure, rather than the scent alone, is why I can accept this sample. # portrait:happy
-> END

=== senior_chemist_c_room4_short_warm ===
This sample was taken from the bath early. Some ester may have formed, but starting material remains in this partly reacted mixture. I cannot accept it as the completed target trial. Watch the warm-stage status, then try again and bring me the new product.
-> END

=== senior_chemist_c_room4_prolonged_ester ===
This sample may contain ethyl benzoate, but the vessel stayed warm beyond the planned stage. Its quality is uncertain, so I cannot accept it as a controlled target trial. Repeat the warm stage, then bring me the new product.
-> END

=== senior_chemist_c_room4_prolonged_aspirin ===
This sample may contain crude aspirin, but it remained warm beyond the controlled stage we planned for this research trial. I cannot use that history as evidence of a controlled preparation. Repeat the warm stage, then bring me the new product.
-> END

=== senior_chemist_c_room4_methyl_benzoate ===
This is methyl benzoate. Its floral-fruity scent could be misleading: the oxygen-linked group has one carbon, while our ethyl target has two. Try another alcohol for the next run.
-> END

=== senior_chemist_c_room4_water ===
This is water, the by-product. The ester is the other output; bring that jar to my table for its check.
-> END

=== senior_chemist_c_room4_water_catalyst ===
This is an unfinished trial mixture, not a verified target jar. Water cannot play the acid-catalyst role in this setup. Choose the acid source for this reaction, charge the dropper, and add drops to the vessel before another controlled run.
-> END

=== senior_chemist_c_room4_wrong_starting_material ===
This run gave us a mixture I can't identify from the jar alone. Benzoic acid lacks the ring-attached OH that needs to receive the acetyl group in our aspirin target.
-> END

=== senior_chemist_c_room4_wrong_donor ===
This run gave us a mixture I can't identify from the jar alone. Ethanoic acid was the wrong donor for this aspirin route. Compare its structure with the other donor before you try again.
-> END

=== senior_chemist_c_room4_aspirin ===
This jar contains crude aspirin. The ring oxygen has gained an acetyl group, and the COOH group remains. It's still mixed with the rest of the reaction, so collect the separate crude vial for purification. If you're curious, I can check the ethanoic acid by-product too. # portrait:happy
-> END

=== senior_chemist_c_room4_ethanoic_acid ===
This is ethanoic acid, the by-product of this aspirin run. A vinegar-like smell could come from this acid or its residue; it wouldn't prove the other jar contains aspirin. The crude product is the other output.
-> END

=== mentor_reaction_setup_final ===
{mentor_reaction_setup_final > 1:
    Want to talk through your next step?
- else:
    Take a minute with the aspirin target card. Find one group you recognize and start there. Choose your starter and donor one at a time, then bring them to the empty vessel.
}
~ answered_topics = ()
-> mentor_reaction_setup_menu

= mentor_reaction_setup_menu
{LIST_COUNT(answered_topics) == 4:
    -> END
}
+ {not (answered_topics ? first_topic)} [How should I choose a starting molecule?]
    ~ answered_topics += first_topic
    Compare the groups attached to each candidate ring with the aspirin target. Which starting structure can support the proposed change? # portrait:thinking
    -> mentor_reaction_setup_menu
+ {not (answered_topics ? second_topic)} [How should I choose a donor?]
    ~ answered_topics += second_topic
    An acetyl donor supplies the group that attaches to the starting molecule. Compare the donor structures and the role each can serve in this modeled route. # portrait:thinking
    -> mentor_reaction_setup_menu
+ {not (answered_topics ? third_topic)} [When is the setup ready to check?]
    ~ answered_topics += third_topic
    Both reactants and the catalyst drops need to reach the vessel, with the bath and heater arranged around it. A ready setup can run; only its output tells us what it made. # portrait:thinking
    -> mentor_reaction_setup_menu
+ {not (answered_topics ? fourth_topic)} [What happens when I start the run?]
    ~ answered_topics += fourth_topic
    Once the bath starts warming, watch the status panel. When it says READY — STOP HEAT, lift the vessel or slide the heater to PARKED. # portrait:thinking
    Bring the result to C. If she accepts it, pick up the crude vial from the output shelf and take it to the Purification Lab. # portrait:thinking
    -> mentor_reaction_setup_menu
+ {room3_checked_ester_recap != ""} [What were the esters B checked?]
    B checked these samples: {room3_checked_ester_recap}. Compare the carbon chains in your notes if you want a closer look. # journal_room3_reveal:all
    -> mentor_reaction_setup_menu
+ [I'll assemble the model.]
    Bring the output to C when the warm stage ends. # portrait:happy
    -> END

=== senior_chemist_c ===
{senior_chemist_c > 1:
    Want another look at the wing map?
- else:
    The wing map's here on the lesson table. I check it myself when I'm heading to a different wing.
}
-> senior_c_menu

= senior_c_menu
+ [What's on the map?]
    It shows how the research wings connect. Open it here once and you can pull it up from your journal later.
    -> END
+ [I'll take a look.]
    Go ahead. It's easier to get your bearings here than at the next doorway.
    -> END

=== senior_chemist_d ===
{senior_chemist_d > 1:
    Curious about one of these jars?
- else:
    These jars look similar from here. Their contents may tell a different story.
}
-> senior_d_hub_menu

= senior_d_hub_menu
+ [Why are you watching the jars?]
    I follow each fraction. Where the solid or liquid ends up tells me more than how tidy the jar looks.
    -> END
+ [I'll leave you to sort them out.]
    I'll keep these apart until I know what's in them.
    -> END

=== senior_chemist_d_room5_arrival ===
{senior_chemist_d_room5_arrival > 1:
    Want to trace a route through the bench together?
- else:
    The vial you brought from the reaction bench still contains crude aspirin in a liquid mixture. Route it through this bench and bring me the result jar. I'll check what it actually holds.
}
~ answered_topics = ()
-> senior_d_room5_menu

= senior_d_room5_menu
{LIST_COUNT(answered_topics) == 2:
    -> END
}
+ {not (answered_topics ? first_topic)} [How do I connect the apparatus?]
    ~ answered_topics += first_topic
    Use E at each switch to choose a track. SEND runs a complete route, even when it leads to the wrong outlet. Collect the jar from the result shelf and bring it here.
    -> senior_d_room5_menu
+ {not (answered_topics ? second_topic)} [What can a filter hold?]
    ~ answered_topics += second_topic
    A filter retains solid particles. Dissolved material travels with the liquid, so look for evidence of a solid before you rely on filtration.
    -> senior_d_room5_menu
+ [I'll inspect the crude sample.]
    Watch what changes before the sample reaches the filter.
    -> END

=== mentor_purification_final ===
{mentor_purification_final > 1:
    Which step are you deciding on for this vial?
- else:
    This prepared vial contains methyl benzoate, residual benzoic acid, and water. Inspect it, then choose which workup steps this sample needs. Bring the single result jar to D.
}
~ answered_topics = ()
-> mentor_purification_final_menu

= mentor_purification_final_menu
{LIST_COUNT(answered_topics) == 2:
    -> END
}
+ {not (answered_topics ? first_topic)} [What is the goal of this workup?]
    ~ answered_topics += first_topic
    Keep the ester-rich fraction while removing the acid and water. Even a clean result may lose product to unnecessary handling. # portrait:thinking
    -> mentor_purification_final_menu
+ {not (answered_topics ? second_topic)} [How should I choose a route?]
    ~ answered_topics += second_topic
    Read the feed label to decide what to use or bypass. Choose a wash and an outlet at the funnel. Then send the sample and bring the result jar to D. # portrait:thinking
    -> mentor_purification_final_menu
+ [I'll look at the prepared vial.]
    Good. Let its contents guide the route. # portrait:happy
    -> END

=== senior_chemist_d_room5_level2 ===
{senior_chemist_d_room5_level2 > 1:
    Want to talk through the wash or the outlets?
- else:
    Bring me the result jar when you're ready. We can talk through the wash or the layers before you choose a route.
}
~ answered_topics = ()
-> senior_d_level2_menu

= senior_d_level2_menu
{LIST_COUNT(answered_topics) == 2:
    -> END
}
+ {not (answered_topics ? first_topic)} [What does the wash remove?]
    ~ answered_topics += first_topic
    A wash can move an acidic impurity into the aqueous layer. Its strength matters: too little leaves acid behind, while prolonged contact with a strong base can cost some ester. Check the feed and wash labels before choosing.
    -> senior_d_level2_menu
+ {not (answered_topics ? second_topic)} [What do the layers mean?]
    ~ answered_topics += second_topic
    Aqueous means the water-based layer; organic is the ester-rich layer. The labels describe contents, not which layer is on top. Choose which fraction reaches the result jar.
    We color the layers here so you can follow them through the funnel. Check the outlet label before you pick a jar.
    -> senior_d_level2_menu
+ [I'll try a route.]
    A complete route will run even if it is unsuitable. Watch the fractions, then let me check the one jar you chose.
    -> END

=== senior_d_room5_aspirin_filter_first ===
The filter shows no aspirin crystals in its solid outlet. The sample reached it while aspirin was dissolved, so that material went through with the liquid.
-> END

=== senior_d_room5_aspirin_filter_first_repeat ===
The filter still shows no aspirin crystals. The sample reached it while aspirin was dissolved, so its solid outlet was empty. Try changing the sample before it reaches the filter, then inspect both outlets.
-> END

=== senior_d_room5_aspirin_cool_after_filter ===
Cooling the filtrate formed crystals, but they appeared after the filter. The solid collector has not isolated them. Which order would let the filter retain the new crystals?
-> END

=== senior_d_room5_aspirin_cool_after_filter_repeat ===
The crystals still form downstream of the filter. Before cooling, the dissolved aspirin passes through with the liquid, leaving the filter's solid outlet empty. Cool the sample before it reaches the filter so the filter can retain the new crystals.
-> END

=== senior_d_room5_aspirin_bypass_slurry ===
The receiver holds crystals mixed with liquid. You formed a solid, but the route did not separate that solid from the liquid.
-> END

=== senior_d_room5_aspirin_bypass_slurry_repeat ===
The receiver again holds crystals mixed with liquid. Cooling formed a solid, but sending the slurry straight to the receiver carries both phases together. Which station can retain the solid while liquid passes?
-> END

=== senior_d_room5_aspirin_bypass_liquid ===
The receiver contains dissolved aspirin together with the rest of the crude liquid. No solid was formed or separated on this route.
-> END

=== senior_d_room5_aspirin_bypass_liquid_repeat ===
The receiver still contains dissolved aspirin and soluble material. Sending crude liquid directly there changes no physical property. Look for a way to form visible crystals before trying to isolate a solid.
-> END

=== senior_d_room5_aspirin_filtrate ===
You collected the filtrate, the liquid that passed through. The aspirin crystals remained on the filter instead of entering that receiver.
-> END

=== senior_d_room5_aspirin_filtrate_repeat ===
The filtrate receiver again lacks the retained aspirin crystals. After the cooled slurry reaches the filter, compare the solid outlet with the liquid outlet and connect the one that contains your product.
-> END

=== senior_d_room5_aspirin_mixed_product ===
Both filter outlets feed the product vessel. The crystals and filtrate have mixed again, so the vessel does not contain isolated aspirin.
-> END

=== senior_d_room5_aspirin_mixed_product_repeat ===
Both outlets still feed the product vessel. Cooling formed crystals, and filtration separated them from liquid, but sending both streams to the same vessel undoes that separation. Follow only the solid outlet to collect the crystals.
-> END

=== senior_d_room5_aspirin_fallback ===
This stream still contains more than the fraction you want. Inspect what is dissolved, what is solid, and which outlet receives each part.
-> END

=== senior_d_room5_aspirin_fallback_repeat ===
This stream is still not the isolated solid. Follow the sample through every station, inspect both outputs where they split, and choose the outlet containing aspirin crystals.
-> END

=== senior_d_room5_aspirin_success ===
The filter caught the aspirin crystals. You've isolated them from the liquid. We haven't measured their purity here. I'll keep this jar. There's a fresh vial waiting at the next bench.
-> END

=== senior_d_room5_ester_success ===
This jar holds dry methyl benzoate without the residual benzoic acid from the feed. The bicarbonate wash moved the acid into water; you kept the ester-rich organic layer and dried it. You also spared the sample two unnecessary steps. I can accept this workup.
-> END

=== senior_d_room5_ester_wrong_layer ===
This jar came from the aqueous outlet, so it lacks the target methyl benzoate. The organic and aqueous labels name contents, not a fixed top or bottom layer; the ester-rich fraction went elsewhere.
-> END
=== senior_d_room5_ester_wrong_layer_repeat ===
The collected jar is aqueous again; the ester-rich organic fraction went elsewhere. Trace the funnel's ORGANIC outlet before you run it again.
-> END

=== senior_d_room5_ester_yield ===
There's still methyl benzoate here, but the long hydroxide wash cost you some of it through hydrolysis. A clean-looking remainder doesn't undo that loss. Which milder wash would remove the benzoic acid?
-> END
=== senior_d_room5_ester_yield_repeat ===
Strong hydroxide is still causing avoidable ester loss during this modeled prolonged wash. Which weaker base can move the residual benzoic acid into water?
-> END

=== senior_d_room5_ester_yield_and_waste ===
This jar still has methyl benzoate, but the strong wash reduced the yield. I also found an empty pre-filter or an unnecessary final distillation in the route. Deal with the wash first; then check which stations this feed actually needs.
-> END
=== senior_d_room5_ester_yield_and_waste_repeat ===
The strong wash still reduces yield, and the extra apparatus still adds handling. Use the selective mild wash and only the stations needed for this feed.
-> END

=== senior_d_room5_ester_acid ===
Residual benzoic acid remains in this ester jar. A plain water wash, or no wash, did not transfer that acid into the aqueous fraction. Check the wash choice at the funnel.
-> END
=== senior_d_room5_ester_acid_repeat ===
The ester jar still includes benzoic acid. Water alone does not make that acidic impurity leave as aqueous benzoate; try the selective bicarbonate wash.
-> END

=== senior_d_room5_ester_wet ===
The acid has been removed, but this organic ester sample still contains water. The drying cartridge separates that residual water before collection.
-> END
=== senior_d_room5_ester_wet_repeat ===
The organic sample is still wet. The funnel separates bulk layers, while the drying cartridge addresses residual water in the ester layer.
-> END

=== senior_d_room5_ester_filter ===
This jar is chemically clean, but the pre-filter retained no solid from the liquid feed. The extra handling was unnecessary for this prepared vial, so try again with an efficient route.
-> END
=== senior_d_room5_ester_filter_repeat ===
The sample remains clean, but pre-filtering still retains nothing. Bypass that station for this liquid feed.
-> END

=== senior_d_room5_ester_distillation ===
The ester is clean, but that last distillation added handling without removing anything we were tracking. This prepared vial had already lost its excess methanol and carrier solvent. Another workup might need that step; this one doesn't.
-> END
=== senior_d_room5_ester_distillation_repeat ===
The clean jar was distilled again despite this prepared feed having no excess methanol or carrier solvent to remove. Bypass final distillation here.
-> END

=== senior_d_room5_ester_overprocessed ===
The methyl benzoate in this jar is clean, but the pre-filter held no solid and final distillation was unnecessary for this prepared batch. You used more handling than this purification needed. Revise both decisions.
-> END
=== senior_d_room5_ester_overprocessed_repeat ===
The jar is clean, yet both unnecessary stations remain in the route. Bypass the pre-filter and final distillation for this feed.
-> END

=== senior_d_room5_extraction_strong_first ===
The strong wash moved both acidic components into the same aqueous stream. They were no longer separated by their different responses to a mild base.
-> END

=== senior_d_room5_extraction_strong_first_repeat ===
The strong wash again moved both benzoic acid and phenol into one aqueous stream. Hydroxide acts on both here; compare what bicarbonate, the milder wash, can move before the stronger wash is used.
-> END

=== senior_d_room5_extraction_weak_twice ===
Phenol remained in the organic stream after the second weak wash. Bicarbonate moved benzoic acid, but it did not move phenol in this model.
-> END

=== senior_d_room5_extraction_weak_twice_repeat ===
Phenol still remains with methylbenzene in the organic stream. Repeating bicarbonate does not make it strong enough to move phenol; compare the other wash after benzoic acid has left.
-> END

=== senior_d_room5_extraction_wrong_jars ===
The jar label does not match the stream sent to it. Inspect the aqueous and organic outlets, then follow each stream to its destination jar.
-> END

=== senior_d_room5_extraction_wrong_jars_repeat ===
The jar labels still do not match their contents. The first aqueous stream contains benzoate, the later aqueous stream contains phenoxide, and neutral methylbenzene remains organic. Trace each outlet before reconnecting it.
-> END

=== senior_d_room5_extraction_filter ===
The filter retained no solid from this liquid mixture. A filter cannot separate these dissolved components by their acid behavior.
-> END

=== senior_d_room5_extraction_filter_repeat ===
The filter again retained no solid: benzoic acid, phenol, and methylbenzene entered as a liquid mixture. Compare which wash can transfer each acid into an aqueous layer instead.
-> END

=== senior_d_room5_extraction_distillation ===
Distillation leaves a mixed residue in this simplified run. It does not use the different acid responses that would separate the tracked components here.
-> END

=== senior_d_room5_extraction_distillation_repeat ===
Distillation again leaves benzoic acid and phenol together in the residue. This bench's intended separation depends on how each acid responds to bicarbonate or hydroxide, then where the aqueous and organic streams go.
-> END

=== senior_d_room5_extraction_fallback ===
This stream has not reached its matching fraction jar. Inspect the reported contents of every aqueous and organic outlet before changing the route.
-> END

=== senior_d_room5_extraction_fallback_repeat ===
The stream still reaches the wrong fraction. Compare the compounds present after each wash, then trace each aqueous or organic outlet to the jar named for that fraction.
-> END

=== mentor_room6_intro ===
We'll follow one aspirin research batch all the way through. Start at the rack and follow the numbered stations as each result moves on. Bring the final jar to me yourself; I want to see what the whole run shows.
Aspirin crystals can look white in the jar. At the end, I'll compare the dry sample's melting range with the reference.
-> END

=== mentor_room6_reminder ===
{
- room6_review_complete:
    I have the sample from that run. Your journal has the results if you want to look back through them.
- room6_handoff_destination == 4:
    If the reaction vial is still on the output shelf, press E there to send it. Follow the belt to first isolation. The station loads the vial as it arrives.
- room6_handoff_destination == 5:
    If the first-pass jar is still at the collector, press E there to send it to the workup bench. The collector gives the crystals their first rinse if needed. Load the jar at the intake when it arrives.
- room6_handoff_destination == 6:
    Bring that jar to my table. We can look at what the route collected before you try again.
- room6_active_station == 1:
    Start at the rack. Inspect a starter, carry it to DISPATCH, and follow its belt to the balance.
- room6_active_station == 2:
    At the balance, tare the scale before you weigh your portion. Load the dry flask for the next belt.
- room6_active_station == 3:
    The measured flask goes to the reaction rig. Set up the bath and vessel there, then get your donor and catalyst ready.
- room6_active_station == 4:
    Add ice water at first isolation and get the filter ready. Choose a route that will catch the solid.
- room6_active_station == 5:
    Keep using your current jar at the workup bench. Bring it to my table when the sample is dry.
- room6_active_station == 6:
    Bring the dry sample from the workup bench to my table when you're ready. I'll compare it with the reference.
- else:
    Follow the numbered stations, then bring the final jar to me yourself.
}
-> END

=== mentor_room6_missing_sample ===
I don't have the current result to check yet. Look for its jar at the latest station's output shelf, then bring it to my table.
-> END

=== mentor_room6_wrong_starter ===
This starter cannot give the target change. Compare both groups on its ring with salicylic acid: aspirin needs the phenolic ring oxygen to receive an acetyl group while the carboxylic acid group remains.
-> END

=== mentor_room6_starter_benzoic ===
Benzoic acid has a free COOH, but no phenolic ring OH for the intended acetylation. Revisit the starter rack and compare both ring groups with the aspirin target before dispatching another sample.
-> END

=== mentor_room6_starter_methyl_salicylate ===
Methyl salicylate has a phenolic ring OH, but its acid site is a methyl ester rather than the free COOH aspirin retains. The reaction and purification cannot restore that missing free acid group. Revisit the starter rack.
-> END

=== mentor_room6_starter_phenol ===
Phenol has a phenolic ring OH and may form a phenolic ester, but it has no COOH group. Aspirin needs that acid group as well as the changed ring oxygen. Revisit the starter rack before repeating the physical batch.
-> END

=== mentor_room6_wrong_partner ===
This partner did not supply the acetyl group in our aspirin model. Compare the donor's structure with the fragment the target gained; this isn't the acid-and-alcohol route from the earlier chambers.
-> END

=== mentor_room6_wrong_acyl ===
Propanoic anhydride supplied a longer group, so this is a different ester. Even clean crystals can show a narrow range shifted from the aspirin reference. Revisit the partner at the reaction rig.
-> END

=== mentor_room6_missing_condition ===
The dropper delivered water. This trial needs an acid catalyst. Check the bottle label before you charge the dropper for the next run.
-> END

=== mentor_room6_reagent_limited ===
The flask held too little ethanoic anhydride for the charged amount of starter in this modeled trial. Some starting material could remain. Compare the weighed solid with the liquid volume actually poured, then prepare a new batch at the reaction rig.
-> END

=== mentor_room6_insufficient_sample ===
There isn't enough material here for the comparison. That's an amount problem, not proof that every remaining crystal is impure. Trace where solid was lost on the workup bench.
-> END

=== mentor_room6_short_warm ===
The vessel left the bath before the planned warm stage was ready. This vial may contain aspirin, but some starter could remain. Filtering it later won't tell us whether the reaction finished. Repeat the warm stage with the current pair, then bring the new result forward.
-> END

=== mentor_room6_prolonged_warm ===
The vessel stayed warm past the controlled stage. This sample may contain aspirin, but a later crystal or melting-range result can't establish that the run followed our plan. Repeat the warm stage and send a new vial through the chain.
-> END

=== mentor_room6_crude_vial ===
This is still a crude reaction vial. First isolate its crystals, then send the collected jar on for recrystallization before bringing me a dry portion.
-> END

=== mentor_room6_early_filtration ===
The sample reached the filter before cooling formed aspirin crystals. Dissolved material passed through with the liquid, so the retained-solid outlet did not collect the requested crystals. Try cooling before filtering.
-> END

=== mentor_room6_filtrate ===
This jar came from the filtrate, the liquid that passed through the filter. After cooling, the aspirin crystals stayed on the filter. Trace the solid and liquid outlets before choosing which to collect.
-> END

=== mentor_room6_filter_gap ===
The paper left a gap at the first filter, and some crystals slipped through. Fit the matching paper, then use SEND again with the same vial.
-> END

=== mentor_room6_distillation ===
This distillation branch left a modeled residue away from the selected crystal collector. It has not isolated the requested aspirin crystals. Trace where the sample goes after the aqueous step and cooling.
-> END

=== mentor_room6_non_target_downstream ===
The separation route cannot turn a non-target reaction vial into aspirin. This jar still carries the identity of its starting pair. Compare the docked structures and the observed reaction product before repeating the downstream route.
-> END

=== mentor_room6_first_pass ===
These are first-pass crystals. The cold rinse and filter separated them from liquid, but this isn't the finished sample. Send this jar to the recrystallization bench.
-> END

=== mentor_room6_polish_missing ===
This first-pass sample hasn't completed the workup. Send the same jar to the recrystallization bench, then bring me its dried result.
-> END

=== mentor_room6_wet_sample ===
The polished crystals are still wet. Residual solvent can spoil a melting-range observation. Dry the current sample at the filter bench before carrying it to my table.
-> END

=== mentor_room6_quality_missing ===
The sample is dry, but I have not compared it with the aspirin reference yet. Take the current container from the workup output shelf and bring it to my table for the comparison.
-> END

=== mentor_room6_low_yield ===
This workup lost avoidable solid. Hot washing or too much warm solvent can keep more material dissolved and reduce the amount recovered. That is a yield problem; it does not by itself prove the remaining crystals are impure. Repeat the affected operation with the current batch.
-> END

=== mentor_room6_no_crystals ===
The sample reached the filter before new crystals had formed, so there's little for the solid collector to catch. Try the same jar again. Let it cool until crystals appear on the tray, then filter them.
-> END

=== mentor_room6_broad_range ===
The melting range is broad or depressed, so I can't call this the cleaner sample we wanted. The crude collector already gave it a first rinse. Check what happened during redissolving, cooling, filtering, the final wash, and drying before you send another dry portion.
-> END

=== mentor_room6_incomplete_polish ===
This workup missed a cleaning step, so I can't treat the jar as a well-purified sample. The crude solid already had its first cold rinse. Look at the later redissolving, cooling, second filtration, final wash, and drying, then send me a new dry portion.
-> END

=== mentor_room6_success ===
The melting range is close to the aspirin reference, and your notes show how you got there. That's careful work. I'll keep the sample here for research. It isn't for medical use. # portrait:happy
-> END

=== fellow_labmate ===
~ temp conversation = "{current_room}/{current_level}/{objective_complete}/{last_mistake}/{mistake_count}/{room4_crude_ready}/{room6_active_station}/{room6_handoff_destination}/{room6_review_complete}"
{labmate_last_conversation == conversation:
    -> fellow_labmate_followup
}
~ labmate_last_conversation = conversation
{
- current_level == "room6_level1":
    {room6_review_complete:
        -> fellow_labmate_cleared
    - else:
        -> fellow_labmate_trial_opening
    }
- objective_complete:
    -> fellow_labmate_cleared
- current_level == "room4_level2" and room4_crude_ready:
    C's finished checking the jar. Our vial's on the output shelf.
- mistake_count > 0:
    -> fellow_labmate_attempt
- else:
    -> fellow_labmate_arrival
}
-> fellow_labmate_menu

= fellow_labmate_followup
{cycle:
- Want another look together?
- I'm right here if you need a second pair of eyes.
- We can go over it again if you like.
}
-> fellow_labmate_menu

= fellow_labmate_arrival
{
- current_level == "room1_level1":
    Those samples look pretty similar from here. Want to take a closer look?
- current_level == "room2_level1":
    I keep getting distracted by the names on these samples. Maybe the bonds will tell us more.
- current_level == "room2_level2":
    Two analyzers here. I want to see how their labels differ.
- current_level == "room2_level3":
    Three tables for one molecule? Let's see what each one is looking for.
- current_level == "room3_level1":
    Two docks and one drawing. I want to see what shows up when we roll a cart in.
- current_level == "room3_level2":
    This target looks a bit longer. I wonder which side changed.
- current_level == "room3_level3":
    That ring caught my eye. I want a closer look at what's attached to it.
- current_level == "room4_level1":
    The bath's already in place. I'll watch the status with you when we warm it up.
- current_level == "room4_level2":
    There's more to put together here. We can take it a piece at a time.
- current_level == "room5_level1":
    I keep trying to follow the tracks with my eyes. Want to trace one together?
- current_level == "room5_level2":
    This feed is different from the last one. I'm curious which stations we'll actually need.
- else:
    Want to take a look around together?
}
-> fellow_labmate_menu

= fellow_labmate_cleared
{
- current_level == "room1_level1":
    The analyzer took it! I had to look twice at those labels.
- current_level == "room2_level3":
    All three went through. That was satisfying.
- current_level ? "room2_":
    That one passed. Those bonds were easy to miss at first.
- current_level ? "room3_":
    B accepted our sample. I liked seeing that drawing come together.
- current_level == "room4_level1":
    That run worked out. I was watching the bath almost the whole time.
- current_level == "room4_level2":
    We've got the vial. I'll come with you to purification.
- current_level == "room5_level1":
    We caught the crystals! I wasn't sure where they'd end up.
- current_level == "room5_level2":
    D accepted the jar! I wasn't sure how many stations we'd need.
- current_level == "room6_level1":
    That batch made it all the way through. I'm glad we stuck with it.
- else:
    We got through that one. Ready to move on?
}
-> fellow_labmate_menu

= fellow_labmate_attempt
{
- current_level == "room1_level1":
    {mistake_count == 1:The analyzer turned that one down. I want another look at its label.|We've had that reading before. Can we put the labels side by side?}
- last_mistake == "room2_l1_acid:ethanol":
    {mistake_count == 1:I see why we tried the ethanol. The label looked close.|The ethanol looked close to me again. Something about its bonds must be different.}
- last_mistake == "room2_l1_acid:propanone":
    {mistake_count == 1:I thought the double bond on propanone might be enough.|That double bond caught my eye again. Let's look at what else is attached.}
- current_level ? "room2_":
    {mistake_count == 1:That reference didn't go through. Which detail were we matching?|We hit that snag before. Can we trace the bonds on this one again?}
- last_mistake ? ":wrong_role":
    {mistake_count == 1:Those carts didn't land where I expected. Let's check the docks.|The docks caught me out again. Can we check what each one is marked for?}
- last_mistake ? ":nonreacting_pair":
    {mistake_count == 1:I thought those two carts might work together.|I want to see what our two carts have in common.}
- last_mistake ? ":invalid_structure":
    {mistake_count == 1:That drawing fooled me. It looked finished from here.|I keep thinking we have the drawing done. Can we follow each side from the center?}
- last_mistake ? ":checked:":
    B's sample check gave us something to compare with the target.
- current_level ? "room3_":
    Want to look back at what we put into the model?
- last_mistake ? ":short_warm":
    {mistake_count == 1:That warm stage went by faster than I expected.|I still haven't caught the bath's change in status. Let's watch it together.}
- last_mistake ? ":prolonged_warm":
    I lost track of the bath status there too.
- last_mistake ? ":wrong_acetyl_donor":
    {mistake_count == 1:I want another look at the donor we picked.|That donor tripped us up before. Let's give its drawing a closer look.}
- last_mistake ? ":wrong_starting_material":
    {mistake_count == 1:I thought the ring on that starter looked close.|I keep coming back to that starter. One part of the ring drawing looks different.}
- last_mistake ? ":wrong_alcohol":
    {mistake_count == 1:I want another look at the alcohol we picked.|The same part of that alcohol label is throwing me off. Let's hold it up to the target.}
- (last_mistake ? ":missing_catalyst") or (last_mistake ? ":wrong_catalyst"):
    {mistake_count == 1:I was watching the dropper. Let's start there.|The dropper is worth another look. Something's getting missed there.}
- current_level ? "room4_":
    Want to look at what the rig is waiting for?
- last_mistake == "room5:NoCrystalsAtFilter":
    {mistake_count == 1:I kept watching the filter for something to stay behind.|That filter came up empty again. Let's look further back along the track.}
- last_mistake == "room5:FilterBeforeCooling":
    I was watching the filter when the sample went through. The cooling bath surprised me later.
- current_level == "room5_level1":
    I had trouble keeping track of where that sample ended up. Can we trace the route?
- last_mistake == "room5:EsterWrongLayer":
    I lost track of the outlets when the layers split.
- (last_mistake == "room5:EsterResidualAcid") or (last_mistake == "room5:EsterYieldReduced") or (last_mistake == "room5:EsterYieldAndWaste"):
    {mistake_count == 1:I want to look at the wash we chose.|The wash is where I keep getting stuck. Can we look at those bottles again?}
- current_level == "room5_level2":
    I want to see which stations made a difference to that jar.
- else:
    Want to go over the last attempt together?
}
-> fellow_labmate_menu

= fellow_labmate_trial_opening
{
- room6_handoff_destination == 4:
    The filter bench is next for this vial. I'll go with you.
- room6_handoff_destination == 5:
    We caught some solid. Let's see what the next bench does with it.
- room6_active_station == 1:
    {mistake_count > 0:We're back at the rack. Want a second pair of eyes on those labels?|I've been looking at the starter labels. Want to compare notes before we pick?}
- room6_active_station == 2:
    We're at the balance now. I'll check the reading with you.
- room6_active_station == 3:
    {
    - last_mistake == "room6:short_warm":
        I think we stopped that bath a little early.
    - last_mistake == "room6:prolonged_warm":
        I lost track of when the bath status changed.
    - (last_mistake == "room6:condition") or (last_mistake == "room6:reagent_limited"):
        I want to double-check what made it into that flask.
    - else:
        Let's check what makes it into the flask at this rig.
    }
- room6_active_station == 4:
    {
    - (last_mistake == "room6:filter_setup") or (last_mistake == "room6:filter_paper"):
        That first filter's worth another look.
    - else:
        The vial's made it to the filter bench. I'll watch where it goes.
    }
- room6_active_station == 5:
    {
    - last_mistake == "room6:polish_final_wash":
        I want to go over the final rinse.
    - last_mistake == "room6:polish_recollect":
        I was watching the tray. Want to hear what I saw?
    - else:
        This is the second pass for the jar we collected. Let's see what changes here.
    }
- room6_active_station == 6:
    Mentor can check the jar now. I'm curious what she'll make of the whole run.
- else:
    We made it to the final bench. Let's find our station.
}
-> fellow_labmate_menu

= fellow_labmate_menu
+ [What did you notice?]
    {
    - objective_complete and current_level == "room3_level1":
        That last piece clicked right into place. Come on, let's see what the next bench has.
    - objective_complete and current_level == "room3_level2":
        The pieces connected this time. I noticed the pear-like scent too.
    - objective_complete and current_level == "room3_level3":
        I almost missed the OH on that ring. Let's see what Mentor noticed.
    - objective_complete and current_level == "room4_level1":
        C accepted that run. The next bay gives us a different starting structure to work with.
    - objective_complete and current_level == "room4_level2":
        I thought we were done when the bath stopped. Then C pointed out the crude product was still mixed in with the rest.
    - objective_complete and current_level == "room5_level1":
        The solid went into the jar we kept. At the next bench, we get a different sort of mixture.
    - objective_complete and current_level == "room5_level2":
        I like that we could leave the extra stations alone once we knew what was in the feed.
    - room6_review_complete and current_level == "room6_level1":
        Mentor checked the whole batch. I want to see how our notes changed from the first station to this one.
    - objective_complete and current_level == "room1_level1":
        There it is, the OH! Come on, let's see what they've got in the next room.
    - objective_complete and current_level == "room2_level1":
        A was right about following the bonds. That acid group took me a second look.
    - objective_complete and current_level == "room2_level2":
        I thought those two oxygen groups looked alike at first. The bonds made the difference.
    - objective_complete and current_level == "room2_level3":
        All three turned green! I wasn't sure about that ring. Next room?
    - objective_complete:
        Come on, let's see what the next bench asks us.
    - current_level == "room4_level2" and room4_crude_ready:
        C had the result jar to check. The separate vial is the one we need to take with us.
    - mistake_count == 0 and current_level != "room6_level1":
        {
        - (current_level == "room1_level1") or (current_level ? "room2_"):
            I'd read what the analyzer is asking for, then see where it shows up on the labels.
        - current_level ? "room3_":
            Each dock gives us a different side of the drawing. I'd check what shows up after we use each one.
        - current_level ? "room4_":
            The status at the rig tells us if a piece or a dose is still missing.
        - current_level ? "room5_":
            We can look at the track switches before we send anything through.
        - else:
            Let's see what the next bench is set up for.
        }
    - current_level == "room1_level1":
        {
        - last_mistake == "alcohol_analyzer:alkane":
            { mistake_count >= 2:
                I still can't find an O on that label. The station's hydroxyl group needs OH together.
            - else:
                That sample only shows carbon and hydrogen. Do you see an OH on any of the others?
            }
        - else:
            Compare the latest sample's label with the feature named by the station.
        }
    - current_level == "room2_level1":
        {
        - last_mistake == "room2_l1_acid:ethanol":
            { mistake_count >= 2:
                I see the OH again, but no C=O on its carbon. Can we trace both bonds on one atom?
            - else:
                It does have OH. Does that same carbon carry C=O as well?
            }
        - last_mistake == "room2_l1_acid:propanone":
            { mistake_count >= 2:
                We found the carbonyl twice. Its carbon still needs an OH bond for the acid group.
            - else:
                There's C=O. I can't see OH attached to its carbon; can you?
            }
        - else:
            Compare the bonds around the feature the current analyzer highlighted.
        }
    - current_level == "room2_level2":
        {
        - last_mistake == "room2_l2_alcohol:phenol":
            That OH is on the ring. Is that the same attachment the alcohol table is asking for?
        - last_mistake == "room2_l2_acid:ethyl_acetate":
            The C=O is there, but its other oxygen connects onward. Where's the OH the acid table needs?
        - else:
            Compare the submitted structure with the current analyzer's label, one bond at a time.
        }
    - current_level == "room2_level3":
        {
        - last_mistake == "salicylic:arene:cyclohexane":
            A ring by itself is not necessarily an arene. Compare its bond pattern with the aromatic ring in salicylic acid.
        - last_mistake == "salicylic:hydroxyl:ethyl_acetate":
            Find the -OH feature, then check what it is attached directly to in salicylic acid.
        - last_mistake == "salicylic:carboxylic_acid:propanone":
            You found C=O. For a carboxylic acid, C=O and -OH must share the same carbon.
        - last_mistake == "salicylic:arene:propanone":
            Start by finding the six-carbon aromatic ring rather than an isolated C=O group.
        - last_mistake == "salicylic:hydroxyl:cyclohexane":
            The hydroxyl reference needs -OH. A carbon ring by itself does not provide that group.
        - last_mistake == "salicylic:carboxylic_acid:ethyl_acetate":
            An ester has C=O and oxygen, but the required acid pattern has -OH on that same carbon.
        - else:
            Compare the most recent sample with the feature named on that table.
        }
    - current_level == "room3_level1":
        {
        - last_mistake == "room3_level1:checked:methyl_ethanoate":
            That jar says methyl, while our target says ethyl. Which dock supplied that side? # journal_hint:hint_room3_level1_wrong_ester
        - last_mistake == "room3_level1:wrong_role":
            A cart's in the wrong dock. Can we check the acid and alcohol labels? A matching cart is what brings up its pieces. # journal_hint:hint_room3_level1_wrong_role
        - last_mistake == "room3_level1:nonreacting_pair":
            Both docks have the same sort of reactant. We need two different roles for this model. # journal_hint:hint_room3_level1_nonreacting_pair
        - last_mistake == "room3_level1:invalid_structure":
            The pieces are here, but those bonds don't make the ester connection yet. Can we trace from C=O to the O side of the drawing?
        - else:
            Check the two inputs you used, then look at what came out. # journal_hint:hint_room3_level1_compare_inputs
        }
    - current_level == "room3_level2":
        {
        - last_mistake == "room3_level2:checked:ethyl_ethanoate":
            The alcohol side's still ethyl. Which cart would give us propyl? # journal_hint:hint_room3_level2_ethyl_ethanoate
        - last_mistake == "room3_level2:checked:ethyl_propanoate":
            The acid side changed, but the alcohol side still says ethyl. Let's look at that dock. # journal_hint:hint_room3_level2_ethyl_propanoate
        - last_mistake == "room3_level2:checked:propyl_propanoate":
            The propyl side fits; it's the other side that changed. Which acid cart did we dock? # journal_hint:hint_room3_level2_propyl_propanoate
        - last_mistake == "room3_level2:wrong_role":
            I'd check the docks before changing the drawing. The pieces show up when each cart is in its matching dock. # journal_hint:hint_room3_level2_wrong_role
        - last_mistake == "room3_level2:nonreacting_pair":
            That's two of the same reactant role. Could we compare one acid cart with one alcohol cart? # journal_hint:hint_room3_level2_nonreacting_pair
        - last_mistake == "room3_level2:invalid_structure":
            Those bonds put one piece in a different place from the target outline. Let's trace the C=O and the O side before we run it again.
        - else:
            Check the two inputs you used, then look at what came out. # journal_hint:hint_room3_level2_compare_inputs
        }
    - current_level == "room3_level3":
        {
        - last_mistake == "room3_level3:checked:ethyl_salicylate":
            The ring side looks familiar, but the jar says ethyl. Let's check the alcohol cart. # journal_hint:hint_room3_level3_ethyl_salicylate
        - last_mistake == "room3_level3:checked:benzyl_salicylate":
            That alcohol brought a whole ring-side chain with it. The target's alcohol side is shorter. # journal_hint:hint_room3_level3_benzyl_salicylate
        - last_mistake == "room3_level3:checked:methyl_benzoate":
            We have a ring, but I can't find the extra OH on that acid cart. # journal_hint:hint_room3_level3_methyl_benzoate
        - last_mistake == "room3_level3:checked:ethyl_benzoate":
            Both sides differ here. Let's compare the acid's ring groups, then the alcohol's carbon side. # journal_hint:hint_room3_level3_ethyl_benzoate
        - last_mistake == "room3_level3:checked:benzyl_benzoate":
            Two rings caught my eye, but the target has an extra OH on its acid ring and a smaller alcohol side. # journal_hint:hint_room3_level3_benzyl_benzoate
        - last_mistake == "room3_level3:wrong_role":
            Let's check the dock labels before we look at the ring. Each dock reveals pieces for the cart it accepts. # journal_hint:hint_room3_level3_wrong_role
        - last_mistake == "room3_level3:nonreacting_pair":
            We docked two of the same role again. That won't give the model both sides it needs. # journal_hint:hint_room3_level3_nonreacting_pair
        - last_mistake == "room3_level3:invalid_structure":
            All the pieces reached the drawing, but those bonds make a different arrangement. Can we follow each side outward from C=O?
        - else:
            Check the two inputs you used, then look at what came out. # journal_hint:hint_room3_level3_compare_inputs
        }
    - current_level == "room4_level1":
        {
        - last_mistake == "room4_level1:short_warm":
            We stopped before the bath said READY. I want to watch that status on the next run. # journal_hint:hint_room4_short_warm
        - last_mistake == "room4_level1:prolonged_warm":
            The status passed READY while the vessel was still warm. Let's catch that change next time. # journal_hint:hint_room4_prolonged_warm
        - last_mistake == "room4_level1:empty_alcohol":
            I can still see an empty place for the alcohol. Which shelf jar matches that side of the target? # journal_hint:hint_room4_empty_alcohol
        - last_mistake == "room4_level1:wrong_alcohol":
            { mistake_count >= 2:
                The alcohol side is still different. I'm counting the carbons on that side of each candidate now. # journal_hint:hint_room4_wrong_alcohol
            - else:
                This one might react, but its alcohol side doesn't look like the target's. # journal_hint:hint_room4_wrong_alcohol
            }
        - last_mistake == "room4_level1:missing_catalyst":
            We picked a bottle, but I don't think any drops reached the vessel yet. # journal_hint:hint_room4_missing_catalyst
        - last_mistake == "room4_level1:wrong_catalyst":
            The dropper was charged from the water bottle. C might want us to check that source. # journal_hint:hint_room4_wrong_catalyst
        - last_mistake == "room4_level1:vessel_unprepared":
            The inner vessel hasn't reached the bath yet. I can see its empty place inside. # journal_hint:hint_room4_vessel_unprepared
        - last_mistake == "room4_level1:heater_parked":
            The heater is still at its parking mark. The bath's over there on the rail. # journal_hint:hint_room4_heater_parked
        - else:
            That status still shows a gap. Let's see which part of the setup it points to.
        }
    - current_level == "room4_level2":
        {
        - last_mistake == "room4_level2:short_warm":
            We lifted the vessel before READY. Let's watch the status when we repeat this batch. # journal_hint:hint_room4_short_warm
        - last_mistake == "room4_level2:prolonged_warm":
            The status went past READY before we stopped the bath. I noticed it too. # journal_hint:hint_room4_prolonged_warm
        - last_mistake == "room4_level2:empty_starting_material":
            There's still no starter in the vessel. Which shelf jar has the ring groups in the target drawing? # journal_hint:hint_room4_empty_starting_material
        - last_mistake == "room4_level2:wrong_starting_material":
            { mistake_count >= 2:
                I keep coming back to that OH on the ring. Does this starter have the oxygen the target changes? # journal_hint:hint_room4_wrong_starting_material
            - else:
                Something's missing from this starter's ring. Can we compare it with the target drawing? # journal_hint:hint_room4_wrong_starting_material
            }
        - last_mistake == "room4_level2:empty_acetyl_donor":
            The donor's place is still empty. Which jar could supply the group in the target drawing? # journal_hint:hint_room4_empty_acetyl_donor
        - last_mistake == "room4_level2:wrong_acetyl_donor":
            { mistake_count >= 2:
                This donor keeps leading us away from the target. Can we look at how its carbonyl groups connect? # journal_hint:hint_room4_wrong_acetyl_donor
            - else:
                I thought that donor might work. Can we compare its structure with the other one? # journal_hint:hint_room4_wrong_acetyl_donor
            }
        - last_mistake == "room4_level2:missing_catalyst":
            We selected a bottle, but the vessel didn't get any drops. The dropper's still here. # journal_hint:hint_room4_missing_catalyst
        - last_mistake == "room4_level2:wrong_catalyst":
            We used the water source for those drops. Let's look at the bottle labels again. # journal_hint:hint_room4_wrong_catalyst
        - last_mistake == "room4_level2:bath_unplaced":
            The bath is still away from its support. I can see the mark where it should sit. # journal_hint:hint_room4_bath_unplaced
        - last_mistake == "room4_level2:vessel_unprepared":
            The bath is there, but the inner vessel hasn't been seated in it yet. # journal_hint:hint_room4_vessel_unprepared
        - last_mistake == "room4_level2:heater_parked":
            The heater never left its parking mark. The bath is waiting at the support. # journal_hint:hint_room4_heater_parked
        - else:
            That status still shows a gap. Let's see which part of the setup it points to.
        }
    - current_level == "room5_level1":
        {
        - last_mistake == "room5:NoCrystalsAtFilter":
            { mistake_count >= 2:
                We sent liquid straight to the filter again. What would have to change upstream for that solid outlet to hold anything?
            - else:
                We sent it straight through. What would the filter have to catch?
            }
        - last_mistake == "room5:FilterBeforeCooling":
            The crystals appeared after the filter. Could we compare the order of those two stations?
        - last_mistake == "room5:UnseparatedSlurry":
            I can see crystals and liquid together in that receiver. We haven't split them yet.
        - last_mistake == "room5:UnseparatedLiquid":
            That receiver looks much like the feed. We didn't give the sample a chance to change state.
        - last_mistake == "room5:FiltrateCollected":
            { mistake_count >= 2:
                We collected the liquid outlet again. The other outlet still held the solid we saw at the filter.
            - else:
                We followed the liquid line. What did the other filter outlet keep?
            }
        - last_mistake == "room5:MixedProductCollected":
            Both outlets ended up in one vessel. We separated them and then put them together again.
        - else:
            Let's follow the lit track from the sample to the receiver. Where did the solid go?
        }
    - current_level == "room5_level2":
        {
        - last_mistake == "room5:EsterWrongLayer":
            { mistake_count >= 2:
                We took the same water-side outlet again. The ORGANIC label is on the other branch.
            - else:
                We collected from the water-side branch. Which outlet has the ester-rich layer?
            }
        - last_mistake == "room5:EsterResidualAcid":
            { mistake_count >= 2:
                That acid stayed with the ester after another plain-water wash. The other wash label mentions a mild base.
            - else:
                D still found acid in that jar. We tried water; what was the other wash choice?
            }
        - last_mistake == "room5:EsterWet":
            D found water left in the organic jar. The funnel split the layers, but we bypassed the next station.
        - last_mistake == "room5:EsterYieldReduced":
            Some ester was lost during that strong wash. The feed only had residual benzoic acid to remove.
        - last_mistake == "room5:EsterYieldAndWaste":
            We lost ester at the wash and also sent it through extra equipment. I'd change one choice at a time.
        - last_mistake == "room5:EsterUnnecessaryFilter":
            That pre-filter's solid outlet stayed empty. Did the feed show any solid to begin with?
        - last_mistake == "room5:EsterUnnecessaryDistillation":
            D said the excess solvent was already gone before this vial reached us. What was left for that last station to do?
        - last_mistake == "room5:EsterOverprocessed":
            The jar was clean, yet two stations handled material they couldn't remove. We can compare each with the feed label.
        - else:
            Let's check where the organic fraction went and what each station actually removed.
        }
    - current_level == "room6_level1":
        {
        - room6_active_station == 1:
            { mistake_count > 0:
                Some of those labels have one group from the target. I'd check for both ring groups before we pick again.
            - else:
                The rings look similar to me. I'd compare what's attached to each one before we pick.
            }
        - room6_active_station == 2:
            The balance shows what we've weighed, and the flask is still waiting for its charge. Let's check the readout before sending it on.
        - room6_active_station == 3:
            {
            - last_mistake == "room6:short_warm":
                We stopped before the bath said READY. Let's watch that status on another run. # journal_hint:hint_room6_short_warm
            - last_mistake == "room6:prolonged_warm":
                The bath went past READY while the vessel was still in. Let's remember that when we get a result. # journal_hint:hint_room6_prolonged_warm
            - last_mistake == "room6:condition":
                We selected the liquid and catalyst sources, but did both actually reach the flask?
            - last_mistake == "room6:reagent_limited":
                The poured volume looks small beside that weighed charge. Can we compare both readouts? # journal_hint:hint_room6_reagent_limited
            - else:
                The bath, vessel, and heater each have a place here. I want to watch what reaches the vessel before RUN.
            }
        - room6_active_station == 4:
            {
            - last_mistake == "room6:short_warm":
                We stopped the bath before READY back at the rig. Let's keep that timing in mind as this vial moves on. # journal_hint:hint_room6_short_warm
            - last_mistake == "room6:prolonged_warm":
                The bath went past READY while the vessel was still in. Let's remember that when we get a result. # journal_hint:hint_room6_prolonged_warm
            - last_mistake == "room6:reagent_limited":
                The poured volume looked small beside the weighed charge. We can compare those readouts before the next run. # journal_hint:hint_room6_reagent_limited
            - last_mistake == "room6:filter_setup":
                The sample stopped at the first filter. I can see an empty connection at that apparatus. # journal_hint:hint_room6_filter_setup
            - last_mistake == "room6:filter_paper":
                That paper leaves a gap at the filter edge. Some solid could miss the collector. # journal_hint:hint_room6_filter_paper
            - last_mistake == "room6:isolation":
                The sample followed that branch. Where did we first see solid, and which outlet did it reach?
            - last_mistake == "room6:crude_rinse":
                The collector includes a brief cold rinse. The jar that leaves here is still the first-pass sample. # journal_hint:hint_room6_crude_rinse
            - else:
                Let's follow the vial through the visible tracks and watch which outlet receives the solid.
            }
        - room6_active_station == 5:
            {
            - last_mistake == "room6:polish_solvent":
                The grains changed as the warm solvent went in. Did we keep adding it after they disappeared?
            - last_mistake == "room6:polish_recollect":
                I can't see crystals on that tray yet. What would the second filter collect right now?
            - last_mistake == "room6:polish_final_wash":
                Did the crystals get their final rinse before we dried them? If they did, let's check which water we used. # journal_hint:hint_room6_polish_final_wash
            - last_mistake == "room6:polish_wet":
                The current sample still looks wet. The drying step is just beside the filter.
            - last_mistake == "room6:insufficient_sample":
                There's very little solid left on the tray. I wonder where we lost it along this bench. # journal_hint:hint_room6_insufficient_sample
            - else:
                This bench works on the same jar we caught earlier. Let's watch it dissolve, reform, and dry before we carry it away.
            }
        - room6_active_station == 6:
            The final jar is ready for Mentor's table. I can tell you what we did, but she'll check what the whole batch shows.
        - else:
            Let's find the numbered station for the current jar.
        }
    - else:
        What feature does the current station ask us to compare?
    }
    -> END
+ [Let's keep looking.]
    {cycle:
    - I'll keep an eye on the samples.
    - See you at the bench.
    - All right, I'm here if you need me.
    }
    -> END
