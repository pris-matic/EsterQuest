using NUnit.Framework;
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
    public void NpcBodiesMatchTheHubsSharpSampleSquare()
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

            Assert.That(body.sprite, Is.SameAs(reference.sprite), npcName);
            Assert.That(body.sharedMaterial,
                Is.SameAs(reference.sharedMaterial), npcName);
            Assert.That(body.bounds.size.x, Is.EqualTo(1f).Within(0.01f),
                npcName);
            Assert.That(body.bounds.size.y, Is.EqualTo(1f).Within(0.01f),
                npcName);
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
