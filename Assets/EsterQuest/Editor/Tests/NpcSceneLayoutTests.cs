using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NpcSceneLayoutTests
{
    private Scene hub;

    [SetUp]
    public void OpenIntroductionHub()
    {
        hub = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity",
            OpenSceneMode.Additive);
    }

    [TearDown]
    public void CloseIntroductionHub()
    {
        if (hub.IsValid() && hub.isLoaded)
        {
            EditorSceneManager.CloseScene(hub, true);
        }
    }

    [Test]
    public void NpcBodiesUseDirectionalArtWithSharpCollisionBoxes()
    {
        SpriteRenderer reference = Find("SampleCrate_Alcohol")
            .GetComponent<SpriteRenderer>();
        Assert.That(reference.sprite, Is.Not.Null);

        foreach (string npcName in new[] {
            "Mentor_Introduction_Placeholder",
            "SeniorChemist_A_Placeholder",
            "SeniorChemist_B_Placeholder",
            "SeniorChemist_C_Placeholder"
        })
        {
            GameObject npc = Find(npcName);
            SpriteRenderer body = npc.transform.Find("Body_Box")
                .GetComponent<SpriteRenderer>();

            Assert.That(body.sprite, Is.Not.Null, npcName);
            Assert.That(npc.GetComponent<NpcSpriteAnimator2D>(), Is.Not.Null,
                npcName);
            Assert.That(body.sharedMaterial,
                Is.SameAs(reference.sharedMaterial), npcName);
            Assert.That(body.transform.localScale,
                Is.EqualTo(new Vector3(6f, 6f, 1f)), npcName);
            Assert.That(npc.GetComponent<BoxCollider2D>().size,
                Is.EqualTo(Vector2.one), npcName);
        }
    }

    [Test]
    public void MentorGreetsTheOriginalPlayerStartAndChemistPatrolsAcrossHub()
    {
        Vector3 mentorPosition =
            Find("Mentor_Introduction_Placeholder").transform.position;
        Vector3 originalPlayerStart = new Vector3(38f, -4f, 0f);
        Assert.That(Vector3.Distance(mentorPosition, originalPlayerStart),
            Is.LessThan(2f));

        float left = Find("SeniorChemist_A_Waypoint_Left")
            .transform.position.x;
        float right = Find("SeniorChemist_A_Waypoint_Right")
            .transform.position.x;
        Assert.That(right - left, Is.GreaterThanOrEqualTo(8f));
    }

    [TestCase("SeniorChemist_B_Placeholder", "ChemicalTable",
        "seniorChemistBSPrite_0", NpcSpriteAnimator2D.Direction.Down)]
    [TestCase("SeniorChemist_D_Placeholder", "TeachingStorage",
        "seniorChemistD_9", NpcSpriteAnimator2D.Direction.Up)]
    public void StationaryChemistFacesTheirWorkstation(
        string npcName, string workstationName, string idleSprite,
        NpcSpriteAnimator2D.Direction facing)
    {
        Physics2D.SyncTransforms();
        GameObject npc = Find(npcName);
        Bounds body = npc.GetComponent<BoxCollider2D>().bounds;
        Bounds station = Find(workstationName).GetComponent<BoxCollider2D>().bounds;
        float clearance = facing == NpcSpriteAnimator2D.Direction.Down
            ? body.min.y - station.max.y
            : station.min.y - body.max.y;

        Assert.That(body.center.x, Is.EqualTo(station.center.x).Within(0.05f));
        Assert.That(clearance, Is.GreaterThan(0f).And.LessThan(0.75f));

        var animator = new SerializedObject(npc.GetComponent<NpcSpriteAnimator2D>());
        Assert.That(animator.FindProperty("idleFacing").enumValueIndex,
            Is.EqualTo((int)facing));
        SpriteRenderer visual = npc.transform.Find("Body_Box")
            .GetComponent<SpriteRenderer>();
        Assert.That(visual.sprite.name, Is.EqualTo(idleSprite));
    }

    private GameObject Find(string objectName)
    {
        foreach (GameObject root in hub.GetRootGameObjects())
        {
            foreach (Transform child in
                root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == objectName)
                {
                    return child.gameObject;
                }
            }
        }

        Assert.Fail($"Introduction Hub is missing {objectName}.");
        return null;
    }
}
