VAR current_room = ""
VAR current_level = ""
VAR current_objective = ""
VAR objective_complete = false
VAR mistake_count = 0
VAR last_mistake = ""
VAR checked_ester = ""
VAR checked_product = ""
VAR checked_scent = ""
VAR check_accepted = false
VAR check_valid = false

=== mentor_intro ===
Welcome to EsterQuest. Before we begin, meet your fellow labmate. They'll be working nearby. If an attempt doesn't go as expected, you can talk it through with them. Once this area's objective is complete, they'll follow along with you.
Our goal is to learn how to recognize different functional groups by looking carefully at molecular structures. First, explore this hub and complete its introduction activity.
-> mentor_intro_menu

= mentor_intro_menu
+ [What should I do first?]
    Examine the lesson and chemical tables. Then follow the objective shown on screen at the introduction station. Take your time to observe before choosing a sample.
    -> mentor_intro_menu
+ [How do I interact with things?]
    Walk close to an object until its E marker appears, then press E. You can press J to review your journal while exploring.
    -> mentor_intro_menu
+ [I am ready to explore.]
    Good. If you want to hear the guide again, you can come back and speak with me.
    -> END

=== mentor_functional_group_final ===
You have reached the Functional Group Hall's final challenge. Our goal here is to identify the arene, hydroxyl, and carboxylic acid features in salicylic acid and explain the evidence for each answer.
-> mentor_functional_final_menu

= mentor_functional_final_menu
+ [How should I approach it?]
    Examine the structure as a whole. Notice which atoms are connected and how they are bonded before deciding on a group.
    -> mentor_functional_final_menu
+ [How do I submit an answer?]
    Select one reference sample for each of the three submission tables, then use the Salicylic Acid Analyzer to check your reasoning.
    -> mentor_functional_final_menu
+ [I am ready to begin.]
    Take your time. I will be here if you want to review the goal.
    -> END

=== mentor_esterification_final ===
This final chamber has two acids, salicylic acid and benzoic acid, and three alcohols, including benzyl alcohol. Compare the groups attached to each acid's ring and both parts of the target ester in their structures. Then push one acid and one alcohol to the docks and use the heater to model an ester and water. A familiar scent alone cannot identify the product.
-> mentor_esterification_final_menu

= mentor_esterification_final_menu
+ [What should I compare?]
    Compare the acid-derived and alcohol-derived sides of the proposed -COO- connection. Look for any extra OH on an acid's ring. Benzyl alcohol also has an OH, but it sits on a CH2OH side chain.
    -> mentor_esterification_final_menu
+ [How do I use this model?]
    Push an acid to the acid dock and an alcohol to the alcohol dock, then run the model with the water-bath heater to reveal the ester and water. It shows connectivity and atom bookkeeping, not a step-by-step mechanism or reaction procedure.
    -> mentor_esterification_final_menu
+ [I am ready to inspect the structures.]
    Good. I will be here if you want to review the goal.
    -> END

=== senior_chemist_a ===
Hello. I am on my way to check the equipment, so I can only stop for a moment.
-> senior_a_menu

= senior_a_menu
+ [What is your work like?]
    My days vary. I enjoy the moment when a careful observation changes our plan, even if it takes several attempts to understand the result.
    -> senior_a_menu
+ [I will let you get back to work.]
    Thank you. I hope your time in the lab goes well.
    -> END

=== senior_chemist_b ===
Hello. I am focused on these records, but I have a moment to talk.
-> senior_b_menu

= senior_b_menu
+ [What is your work like?]
    For me, keeping clear notes takes care and patience. I like sharing a useful result with the team so someone else can build on it.
    -> senior_b_menu
+ [I will leave you to your work.]
    Thanks. I need to finish checking these entries.
    -> END

=== senior_chemist_b_room3_arrival ===
Welcome to the Esterification Chambers. I'm Senior Chemist B. Here we use a carboxylic acid and an alcohol to make an ester.
Push one acid model to the acid dock and one alcohol model to the alcohol dock. This simplified model assumes an acid catalyst, so there is no third item to push. Use the water-bath heater switch, then bring the produced ester to my checking table. I'll check it before you move on.
-> senior_b_room3_arrival_menu

= senior_b_room3_arrival_menu
+ [What should I do first?]
    Head to the first chamber. The objective names the ester to make, and your journal will keep your observations.
    -> senior_b_room3_arrival_menu
+ [I'll begin.]
    Good. I will meet you at the first checking table when you are ready.
    -> END

=== senior_chemist_b_room3_check ===
{
- check_valid == false:
    Please present a produced ester sample at the table.
- else:
    {checked_ester} is described as {checked_scent}.
    {check_accepted:
        This is the ester I was looking for.
    - else:
        This is not the ester I was looking for.
    }
}
-> END

=== senior_chemist_b_room3_byproduct ===
This is {checked_product}, a by-product. I need the ester sample at this table.
-> END

=== senior_chemist_c_room4_arrival ===
You already know which ingredients make an ester. Here we'll compare what changes when water stays in the flask or leaves it during a run. # journal_discovery:disc_room4_intro
The first station has two identical fresh charges and a controlled electric heater. Trace the cold-flow preview before heating either one.
-> senior_c_room4_menu

= senior_c_room4_menu
+ [What should I watch?]
    Follow the condensate through each complete route. Notice where the water goes and whether the upper liquid can return to the flask.
    -> senior_c_room4_menu
+ [Why use two fresh charges?]
    Starting with the same mixture and heating time lets you compare the setups fairly.
    -> senior_c_room4_menu
+ [I'll begin the comparison.]
    Good. Look at both results at the comparison stand when the trials are done.
    -> END

=== mentor_reaction_setup_final ===
In this bay, make the ester benzyl butanoate. Choose the acid and alcohol by their names and structures, then set up the apparatus for two comparable runs. The carrier and catalyst are already prepared.
Trace each connected route before heating. The open condenser and controlled heater let us model the process safely, and the comparison stand will show what changed in the crude mixtures.
-> mentor_reaction_setup_menu

= mentor_reaction_setup_menu
+ [How do I choose the reagents?]
    Read both parts of the target ester name. Match the acid and alcohol labels to those parts, then check their structures.
    -> mentor_reaction_setup_menu
+ [What should I look for in the route?]
    Watch where the condensed liquids travel. A complete path matters, and losing useful material changes the comparison.
    -> mentor_reaction_setup_menu
+ [I'll set up the station.]
    Good. Compare both crude results before you move to the Purification Lab.
    -> END

=== senior_chemist_c ===
Hello. I am reviewing this table before the next group arrives.
-> senior_c_menu

= senior_c_menu
+ [What is your work like?]
    Some days are demanding, and some are especially rewarding. When I am uncertain, I ask a colleague to look with me. We learn from each other.
    -> senior_c_menu
+ [I will let you get back to work.]
    I appreciate it. Enjoy exploring the hub.
    -> END

=== fellow_labmate ===
{
- objective_complete:
    Nice, that worked. I'll walk with you.
- mistake_count == 0:
    Hey! I'll be around while we explore.
- else:
    That last try didn't quite work. Want to talk it through?
}
-> fellow_labmate_menu

= fellow_labmate_menu
+ [Talk it through.]
    {
    - objective_complete and current_level == "room3_level1":
        That has a fruity note. You did it! I'll tag along.
    - objective_complete and current_level == "room3_level2":
        Pear-like and fruity, just like the note said. I'll come with you.
    - objective_complete and current_level == "room3_level3":
        Wintergreen-like! Nice work. I'll follow you to the next area.
    - objective_complete:
        We can compare what we learned as we walk onward.
    - mistake_count == 0:
        Hey, take your time. I'm looking around too.
    - current_level == "room1_level1":
        {
        - last_mistake == "alcohol_analyzer:alkane":
            { mistake_count >= 2:
                Trace each sample label again. The hydroxyl feature includes -OH, not only carbon and hydrogen.
            - else:
                The station asks for a hydroxyl feature. Which sample label actually shows -OH?
            }
        - else:
            Compare the latest sample's label with the feature named by the station.
        }
    - current_level == "room2_level1":
        {
        - last_mistake == "room2_l1_acid:ethanol":
            { mistake_count >= 2:
                The -OH and C=O need to share the same carbon. Trace both bonds in each structure.
            - else:
                You found -OH. Check whether the same carbon also has C=O.
            }
        - last_mistake == "room2_l1_acid:propanone":
            { mistake_count >= 2:
                Start at C=O and trace that same carbon's other bonds. Is -OH there?
            - else:
                You found C=O. Can you find -OH attached to that same carbon too?
            }
        - else:
            Compare the bonds around the feature the current analyzer highlighted.
        }
    - current_level == "room2_level2":
        {
        - last_mistake == "room2_l2_alcohol:phenol":
            Both structures show -OH. Compare what that -OH is attached to.
        - last_mistake == "room2_l2_acid:ethyl_acetate":
            There is C=O here. Is -OH bonded to that carbon, or is another oxygen connection present?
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
            The target name begins with ethyl. Which alcohol label matches that part? # journal_hint:hint_room3_level1_wrong_ester
        - last_mistake == "room3_level1:wrong_role":
            Try the acid on its dock and the alcohol on its dock. # journal_hint:hint_room3_level1_wrong_role
        - last_mistake == "room3_level1:nonreacting_pair":
            Try one acid with one alcohol. # journal_hint:hint_room3_level1_nonreacting_pair
        - else:
            Check the two inputs you used, then look at what came out. # journal_hint:hint_room3_level1_compare_inputs
        }
    - current_level == "room3_level2":
        {
        - last_mistake == "room3_level2:checked:ethyl_ethanoate":
            That's the ester from the first chamber. What alcohol makes propyl? # journal_hint:hint_room3_level2_ethyl_ethanoate
        - last_mistake == "room3_level2:checked:ethyl_propanoate":
            Those two names are easy to swap. Which bottle was your acid? # journal_hint:hint_room3_level2_ethyl_propanoate
        - last_mistake == "room3_level2:checked:propyl_propanoate":
            The propyl part fits. Which acid did you use? # journal_hint:hint_room3_level2_propyl_propanoate
        - last_mistake == "room3_level2:wrong_role":
            Try the acid on its dock and the alcohol on its dock. # journal_hint:hint_room3_level2_wrong_role
        - last_mistake == "room3_level2:nonreacting_pair":
            Try one acid with one alcohol. # journal_hint:hint_room3_level2_nonreacting_pair
        - else:
            Check the two inputs you used, then look at what came out. # journal_hint:hint_room3_level2_compare_inputs
        }
    - current_level == "room3_level3":
        {
        - last_mistake == "room3_level3:checked:ethyl_salicylate":
            That one says ethyl. Check the alcohol label you used; the target says methyl. # journal_hint:hint_room3_level3_ethyl_salicylate
        - last_mistake == "room3_level3:checked:benzyl_salicylate":
            Benzyl alcohol has its OH on the CH2OH side chain. What group did it add? # journal_hint:hint_room3_level3_benzyl_salicylate
        - last_mistake == "room3_level3:checked:methyl_benzoate":
            That acid has a ring, but does it have the extra OH? # journal_hint:hint_room3_level3_methyl_benzoate
        - last_mistake == "room3_level3:checked:ethyl_benzoate":
            Both parts changed. Check the acid's extra OH and the alcohol's name. # journal_hint:hint_room3_level3_ethyl_benzoate
        - last_mistake == "room3_level3:checked:benzyl_benzoate":
            Both bottles have rings here. Check the acid's extra OH and the alcohol's CH2OH side chain. # journal_hint:hint_room3_level3_benzyl_benzoate
        - last_mistake == "room3_level3:wrong_role":
            Try the acid on its dock and the alcohol on its dock. # journal_hint:hint_room3_level3_wrong_role
        - last_mistake == "room3_level3:nonreacting_pair":
            Try one acid with one alcohol. # journal_hint:hint_room3_level3_nonreacting_pair
        - else:
            Check the two inputs you used, then look at what came out. # journal_hint:hint_room3_level3_compare_inputs
        }
    - current_level == "room4_level1":
        {
        - last_mistake == "room4_level1:after_run_drying":
            That dries the sample after it forms. Would it change the reaction while it was running? # journal_hint:hint_room4_after_run_drying
        - last_mistake == "room4_level1:open_flame":
            Let's use the controlled heater. Those vapors shouldn't meet a flame. # journal_hint:hint_room4_open_flame
        - last_mistake == "room4_level1:missing_water_collector":
            That still brings the water back to the flask. Could it stay outside while the reaction runs? # journal_hint:hint_room4_missing_water_collector
        - last_mistake == "room4_level1:missing_organic_return":
            The trap is there, but the upper liquid has no way back yet. # journal_hint:hint_room4_missing_organic_return
        - last_mistake == "room4_level1:unjoined_route":
            Follow the line to the gap. Both ends of that piece need to meet the next ports. # journal_hint:hint_room4_unjoined_route
        - last_mistake == "room4_level1:material_loss":
            We're losing the useful liquid too. We want to keep the water out and bring the rest back. # journal_hint:hint_room4_material_loss
        - else:
            Let's trace the route together from the condenser outlet.
        }
    - current_level == "room4_level2":
        {
        - last_mistake == "room4_level2:propanoic_acid":
            That acid chain looks a little short for butanoate. # journal_hint:hint_room4_propanoic_acid
        - last_mistake == "room4_level2:phenethyl_alcohol":
            This one has an extra carbon between the ring and its OH. Compare the other label. # journal_hint:hint_room4_phenethyl_alcohol
        - last_mistake == "room4_level2:closed_condenser":
            The top needs to stay open while we heat it. # journal_hint:hint_room4_closed_condenser
        - last_mistake == "room4_level2:missing_water_collector":
            That still brings the water back to the flask. Could it stay outside while the reaction runs? # journal_hint:hint_room4_missing_water_collector
        - last_mistake == "room4_level2:missing_organic_return":
            The trap is there, but the upper liquid has no way back yet. # journal_hint:hint_room4_missing_organic_return
        - last_mistake == "room4_level2:unjoined_route":
            Follow the line to the gap. Both ends of that piece need to meet the next ports. # journal_hint:hint_room4_unjoined_route
        - last_mistake == "room4_level2:material_loss":
            We're losing the useful liquid too. We want to keep the water out and bring the rest back. # journal_hint:hint_room4_material_loss
        - else:
            Let's follow the last setup from the condenser outlet.
        }
    - else:
        What feature does the current station ask us to compare?
    }
    -> fellow_labmate_menu
+ [I'll keep exploring.]
    See you around the room.
    -> END
