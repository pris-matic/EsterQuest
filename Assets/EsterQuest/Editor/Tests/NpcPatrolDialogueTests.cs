using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class NpcPatrolDialogueTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

    [Test]
    public void SeniorChemistWalksDuringMentorDialogueAndPausesForOwn()
    {
        SimulationMode2D previousSimulationMode = Physics2D.simulationMode;
        FieldInfo instanceField = typeof(InkDialogueController).GetField(
            "<Instance>k__BackingField", PrivateStatic);
        InkDialogueController previousController =
            (InkDialogueController)instanceField.GetValue(null);

        GameObject chemist = null;
        GameObject left = null;
        GameObject right = null;
        GameObject mentor = null;
        GameObject dialogueHost = null;

        try
        {
            Physics2D.simulationMode = SimulationMode2D.Script;

            chemist = new GameObject("Senior Chemist A");
            chemist.transform.position = new Vector3(34f, -3.5f, 0f);
            Rigidbody2D body = chemist.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            chemist.AddComponent<NpcInkInteractable>();
            NpcPatrol2D patrol = chemist.AddComponent<NpcPatrol2D>();

            left = new GameObject("Patrol left");
            left.transform.position = new Vector3(28f, -3.5f, 0f);
            right = new GameObject("Patrol right");
            right.transform.position = new Vector3(36f, -3.5f, 0f);
            patrol.Configure(new[] { left.transform, right.transform }, 1.2f);
            typeof(NpcPatrol2D).GetField("body", PrivateInstance)
                .SetValue(patrol, body);

            mentor = new GameObject("Mentor");
            NpcInkInteractable mentorNpc = mentor.AddComponent<NpcInkInteractable>();
            dialogueHost = new GameObject("Active mentor dialogue");
            dialogueHost.SetActive(false);
            InkDialogueController controller =
                dialogueHost.AddComponent<InkDialogueController>();
            instanceField.SetValue(null, controller);

            typeof(NpcPatrol2D).GetMethod("FixedUpdate", PrivateInstance)
                .Invoke(patrol, null);
            Physics2D.Simulate(Time.fixedDeltaTime);
            Assert.That(body.position.x, Is.LessThan(33.99f),
                "The test patrol must move before any dialogue begins.");
            float positionBeforeMentorDialogue = body.position.x;

            typeof(InkDialogueController).GetField(
                "<IsDialogueActive>k__BackingField", PrivateInstance)
                .SetValue(controller, true);

            typeof(InkDialogueController).GetField(
                "<ActiveNpc>k__BackingField", PrivateInstance)
                .SetValue(controller, mentorNpc);
            Assert.That(controller.ActiveNpc, Is.SameAs(mentorNpc));
            Assert.That(chemist.GetComponent<NpcInkInteractable>(),
                Is.Not.SameAs(mentorNpc));

            typeof(NpcPatrol2D).GetMethod("FixedUpdate", PrivateInstance)
                .Invoke(patrol, null);
            Physics2D.Simulate(Time.fixedDeltaTime);

            Assert.That(body.position.x,
                Is.LessThan(positionBeforeMentorDialogue - 0.01f),
                "Chemist A should walk while the mentor is speaking.");

            float positionBeforeOwnDialogue = body.position.x;
            typeof(InkDialogueController).GetField(
                "<ActiveNpc>k__BackingField", PrivateInstance)
                .SetValue(controller,
                    chemist.GetComponent<NpcInkInteractable>());
            typeof(NpcPatrol2D).GetMethod("FixedUpdate", PrivateInstance)
                .Invoke(patrol, null);
            Physics2D.Simulate(Time.fixedDeltaTime);
            Assert.That(body.position.x,
                Is.EqualTo(positionBeforeOwnDialogue).Within(0.001f),
                "Chemist A should stop when the player speaks to A.");
        }
        finally
        {
            instanceField.SetValue(null, previousController);
            Physics2D.simulationMode = previousSimulationMode;
            Object.DestroyImmediate(dialogueHost);
            Object.DestroyImmediate(mentor);
            Object.DestroyImmediate(right);
            Object.DestroyImmediate(left);
            Object.DestroyImmediate(chemist);
        }
    }

    [Test]
    public void LabmatePatrolStopsBeforeASolidCollider()
    {
        SimulationMode2D previousSimulationMode = Physics2D.simulationMode;
        GameObject labmate = null;
        GameObject wall = null;
        GameObject target = null;
        GameObject returnPoint = null;

        try
        {
            Physics2D.simulationMode = SimulationMode2D.Script;
            labmate = new GameObject("Fellow Labmate");
            labmate.transform.position = Vector3.zero;
            BoxCollider2D labmateCollider =
                labmate.AddComponent<BoxCollider2D>();
            labmateCollider.size = new Vector2(0.2f, 0.2f);
            Rigidbody2D body = labmate.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            labmate.AddComponent<NpcInkInteractable>();
            FellowLabmateFollower2D safeMover =
                labmate.AddComponent<FellowLabmateFollower2D>();
            NpcPatrol2D patrol = labmate.AddComponent<NpcPatrol2D>();

            wall = new GameObject("Wall");
            wall.transform.position = new Vector3(0.35f, 0f, 0f);
            BoxCollider2D wallCollider = wall.AddComponent<BoxCollider2D>();
            wallCollider.size = new Vector2(0.2f, 1f);

            target = new GameObject("Target");
            target.transform.position = new Vector3(1f, 0f, 0f);
            returnPoint = new GameObject("Return");
            returnPoint.transform.position = Vector3.zero;
            patrol.Configure(
                new[] { target.transform, returnPoint.transform },
                20f);

            typeof(FellowLabmateFollower2D).GetMethod(
                    "Awake", PrivateInstance)
                .Invoke(safeMover, null);
            typeof(NpcPatrol2D).GetMethod("Awake", PrivateInstance)
                .Invoke(patrol, null);
            Physics2D.SyncTransforms();

            typeof(NpcPatrol2D).GetMethod("FixedUpdate", PrivateInstance)
                .Invoke(patrol, null);
            Physics2D.Simulate(Time.fixedDeltaTime);

            Assert.That(body.position.x, Is.LessThanOrEqualTo(0.151f),
                "The labmate patrol must use collision-safe movement.");
        }
        finally
        {
            Physics2D.simulationMode = previousSimulationMode;
            Object.DestroyImmediate(returnPoint);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(wall);
            Object.DestroyImmediate(labmate);
        }
    }
}
