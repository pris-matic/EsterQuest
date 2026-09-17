VAR current_room = ""
VAR current_level = ""
VAR current_objective = ""
VAR objective_complete = false
VAR mistake_count = 0
VAR last_mistake = ""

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
You have reached the Functional Group Hall's final challenge. Our goal here is to identify the functional groups in salicylic acid from its structure and explain the evidence for each answer.
-> mentor_functional_final_menu

= mentor_functional_final_menu
+ [How should I approach it?]
    Examine the structure as a whole. Notice which atoms are connected and how they are bonded before deciding on a group.
    -> mentor_functional_final_menu
+ [How do I submit an answer?]
    Select samples for both submission tables, then use the Salicylic Acid Analyzer to check your reasoning.
    -> mentor_functional_final_menu
+ [I am ready to begin.]
    Take your time. I will be here if you want to review the goal.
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
    Nice work. I can walk with you toward the next area.
- mistake_count == 0:
    Hello! I will be working nearby while we explore this area.
- else:
    I saw the latest result. We can talk through what the structure shows.
}
-> fellow_labmate_menu

= fellow_labmate_menu
+ [Talk it through.]
    {
    - objective_complete:
        We can compare what we learned as we walk onward.
    - mistake_count == 0:
        I like comparing observations with someone else. What feature has caught your eye here?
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
        - last_mistake == "salicylic:first_slot:propanone":
            Trace the -OH bond. Is it attached directly to the aromatic ring?
        - last_mistake == "salicylic:second_slot:ethyl_acetate":
            Look at the carbon bearing C=O. Is -OH attached there too?
        - last_mistake == "salicylic:both_slots:propanone:ethyl_acetate":
            Let's check each submitted pattern against its own table, one at a time.
        - else:
            Compare each submitted pattern with its own station label.
        }
    - else:
        What feature does the current station ask us to compare?
    }
    -> fellow_labmate_menu
+ [I'll keep exploring.]
    See you around the room.
    -> END
