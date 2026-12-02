using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class NpcWorldSpriteTests
{
    private static readonly string[] ScenePaths =
    {
        "Assets/EsterQuest/Scenes/Bootstrap.unity",
        "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity",
        "Assets/EsterQuest/Scenes/Rooms/FunctionalGroupHall.unity",
        "Assets/EsterQuest/Scenes/Rooms/EsterificationChambers.unity",
        "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity",
        "Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity",
        "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity"
    };

    private static readonly Dictionary<string, string> ExpectedSheet = new()
    {
        ["Fellow Labmate"] = "labmateSprite",
        ["Mentor"] = "mentorSprite",
        ["Senior Chemist A"] = "seniorChemistASPrite",
        ["Senior Chemist B"] = "seniorChemistBSPrite",
        ["Senior Chemist C"] = "seniorChemistCSprite",
        ["Senior Chemist D"] = "seniorChemistD"
    };

    private static readonly BindingFlags Instance = BindingFlags.Instance |
        BindingFlags.Public | BindingFlags.NonPublic;

    [Test]
    public void EachNpcSheetHasStableDirectionalFrames()
    {
        string root = "Assets/EsterQuest/OwnAssets/Characters/";
        foreach (string sheet in ExpectedSheet.Values.Distinct())
        {
            string path = root + "revamped sprites/" + sheet + ".png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point),
                sheet + " must stay crisp at pixel-art scale");
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>().ToArray();
            Assert.That(sprites.Length, Is.EqualTo(12), sheet);
            foreach (Sprite sprite in sprites)
            {
                int index = int.Parse(sprite.name.Split('_').Last());
                Assert.That(sprite.rect, Is.EqualTo(new Rect(
                    index % 3 * 32, (3 - index / 3) * 32, 32, 32)),
                    sprite.name + " must not crop or shift between frames");
                Assert.That(sprite.pivot, Is.EqualTo(new Vector2(16f, 16f)),
                    sprite.name + " must share the same centre pivot");
            }
        }
    }

    [Test]
    public void EveryNpcUsesItsDirectionalSheetInTheSavedScenes()
    {
        int illustrated = 0;
        int chemistD = 0;
        foreach (string path in ScenePaths)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                foreach (NpcInkInteractable npc in scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<NpcInkInteractable>(true)))
                {
                    string speaker = new SerializedObject(npc)
                        .FindProperty("speakerName").stringValue;
                    if (speaker == "Senior Chemist D") chemistD++;

                    Assert.That(ExpectedSheet.ContainsKey(speaker), Is.True,
                        npc.name + " is an unmapped NPC");
                    Transform visual = npc.transform.Find("Body_Box") ??
                        npc.transform.Find("BodyBox") ??
                        npc.transform.Find("MentorArtSlot") ??
                        npc.transform.Find("ChemistDArtSlot");
                    Assert.That(visual, Is.Not.Null, npc.name);
                    SpriteRenderer sprite = visual.GetComponentInChildren<SpriteRenderer>(true);
                    Assert.That(sprite, Is.Not.Null, npc.name);
                    Assert.That(sprite.enabled, Is.True, npc.name);
                    Assert.That(sprite.color, Is.EqualTo(Color.white), npc.name);
                    NpcSpriteAnimator2D animator =
                        npc.GetComponent<NpcSpriteAnimator2D>();
                    Assert.That(animator, Is.Not.Null,
                        npc.name + " needs movement frames");
                    SerializedObject binding = new SerializedObject(animator);
                    int idleFrame = binding.FindProperty("idleFacing").enumValueIndex * 3;
                    Assert.That(sprite.sprite?.name,
                        Is.EqualTo(ExpectedSheet[speaker] + "_" + idleFrame), npc.name);
                    Assert.That(binding.FindProperty("visual").objectReferenceValue,
                        Is.SameAs(sprite), npc.name + " animates its visible renderer");
                    string[] directions =
                        { "downFrames", "rightFrames", "leftFrames", "upFrames" };
                    for (int direction = 0; direction < directions.Length; direction++)
                    {
                        SerializedProperty frames = binding.FindProperty(directions[direction]);
                        Assert.That(frames.arraySize, Is.EqualTo(3),
                            npc.name + " " + directions[direction]);
                        for (int frame = 0; frame < 3; frame++)
                            Assert.That((frames.GetArrayElementAtIndex(frame)
                                    .objectReferenceValue as Sprite)?.name,
                                Is.EqualTo(ExpectedSheet[speaker] + "_" +
                                    (direction * 3 + frame)),
                                npc.name + " " + directions[direction] + "[" + frame + "]");
                    }
                    Assert.That(sprite.transform.localScale,
                        Is.EqualTo(new Vector3(6f, 6f, 1f)), npc.name);
                    Assert.That(npc.GetComponent<BoxCollider2D>().size,
                        Is.EqualTo(Vector2.one), npc.name);
                    illustrated++;
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        Assert.That(illustrated, Is.GreaterThanOrEqualTo(12));
        Assert.That(chemistD, Is.GreaterThanOrEqualTo(2));
    }

    [Test]
    public void ApplyingNpcArtKeepsChemistsOnDirectionalSheets()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity",
            OpenSceneMode.Additive);
        try
        {
            NpcSpriteArtSetup.ApplyScene(scene);
            foreach (NpcInkInteractable npc in scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<NpcInkInteractable>(true)))
            {
                string speaker = new SerializedObject(npc)
                    .FindProperty("speakerName").stringValue;
                if (speaker != "Senior Chemist A" &&
                    speaker != "Senior Chemist B") continue;
                SpriteRenderer sprite = npc.transform.Find("Body_Box")
                    .GetComponentInChildren<SpriteRenderer>(true);
                Assert.That(sprite.sprite.name,
                    Is.EqualTo(ExpectedSheet[speaker] + "_0"), npc.name);
            }
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [TestCase("SeniorChemist_A_Placeholder", "seniorChemistASPrite")]
    [TestCase("SeniorChemist_B_Placeholder", "seniorChemistBSPrite")]
    [TestCase("SeniorChemist_C_Placeholder", "seniorChemistCSprite")]
    [TestCase("Mentor_Introduction_Placeholder", "mentorSprite")]
    public void MovingNpcUsesEachDirectionalCycleAndReturnsToIdlePose(
        string npcName, string sheet)
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity",
            OpenSceneMode.Additive);
        try
        {
            NpcInkInteractable npc = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<NpcInkInteractable>(true))
                .Single(item => item.name == npcName);
            Component animator = npc.GetComponent("NpcSpriteAnimator2D");
            Assert.That(animator, Is.Not.Null);
            Transform art = npc.transform.Find("Body_Box") ??
                npc.transform.Find("BodyBox") ??
                npc.transform.Find("MentorArtSlot");
            SpriteRenderer visual = art
                .GetComponentInChildren<SpriteRenderer>();
            MethodInfo advance = animator.GetType().GetMethod("Advance", Instance);
            Assert.That(advance, Is.Not.Null);

            Vector3 original = npc.transform.position;
            advance.Invoke(animator, new object[] { 0f });
            Vector3[] directions =
                { Vector3.down, Vector3.right, Vector3.left, Vector3.up };
            for (int direction = 0; direction < directions.Length; direction++)
            {
                npc.transform.position += directions[direction] * 0.1f;
                advance.Invoke(animator, new object[] { 0.1f });
                Assert.That(visual.sprite.name,
                    Is.EqualTo(sheet + "_" + (direction * 3 + 1)),
                    npcName + " moving " + directions[direction]);
                advance.Invoke(animator, new object[] { 0.1f });
                Assert.That(visual.sprite.name,
                    Is.EqualTo(sheet + "_" + direction * 3),
                    npcName + " idle " + directions[direction]);
            }
            npc.transform.position = original;
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void TinyPathCorrectionsKeepFacingAndAdvanceTheWalkCycle()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity",
            OpenSceneMode.Additive);
        try
        {
            NpcInkInteractable npc = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<NpcInkInteractable>(true))
                .Single(item => item.name == "SeniorChemist_B_Placeholder");
            NpcSpriteAnimator2D animator = npc.GetComponent<NpcSpriteAnimator2D>();
            SpriteRenderer sprite = npc.transform.Find("Body_Box")
                .GetComponentInChildren<SpriteRenderer>();
            MethodInfo advance = animator.GetType().GetMethod("Advance", Instance);
            Assert.That(advance, Is.Not.Null);
            Vector3 original = npc.transform.position;

            advance.Invoke(animator, new object[] { 0f });
            npc.transform.position += new Vector3(0.1f, 0f);
            advance.Invoke(animator, new object[] { 0.1f });
            npc.transform.position += new Vector3(0.08f, 0.09f);
            advance.Invoke(animator, new object[] { 0.1f });
            Assert.That(sprite.sprite.name, Is.EqualTo("seniorChemistBSPrite_4"),
                "A small upward path correction should keep the right-facing walking pose.");
            npc.transform.position += new Vector3(0.09f, -0.08f);
            advance.Invoke(animator, new object[] { 0.1f });
            Assert.That(sprite.sprite.name, Is.EqualTo("seniorChemistBSPrite_4"),
                "At 0.2 seconds the first walking pose should still be visible.");
            npc.transform.position += new Vector3(0.1f, 0f);
            advance.Invoke(animator, new object[] { 0.1f });
            Assert.That(sprite.sprite.name, Is.EqualTo("seniorChemistBSPrite_3"),
                "The correction should not restart the walk timer before the next pose.");
            npc.transform.position += new Vector3(0.1f, 0f);
            advance.Invoke(animator, new object[] { 0.24f });
            Assert.That(sprite.sprite.name, Is.EqualTo("seniorChemistBSPrite_5"),
                "The walking cycle should keep time through small path corrections.");
            npc.transform.position = original;
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [TestCase(-2f, 0f, 6)]
    [TestCase(2f, 0f, 3)]
    [TestCase(0f, -2f, 0)]
    [TestCase(0f, 2f, 9)]
    public void ConversationFacesThePlayerAndRestoresTheWorkstationPose(float x, float y, int expectedFrame)
    {
        const string sheet = "seniorChemistD";
        var npc = new GameObject("NPC conversation facing test");
        try
        {
            var sprite = npc.AddComponent<SpriteRenderer>();
            var animator = npc.AddComponent<NpcSpriteAnimator2D>();
            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(
                    "Assets/EsterQuest/OwnAssets/Characters/revamped sprites/" + sheet + ".png")
                .OfType<Sprite>().OrderBy(frame => int.Parse(frame.name.Split('_').Last())).ToArray();
            animator.Configure(sprite, frames);
            animator.ConfigureIdleFacing(NpcSpriteAnimator2D.Direction.Up);
            Assert.That(sprite.sprite, Is.SameAs(frames[9]));

            typeof(NpcSpriteAnimator2D).GetMethod("FaceDuringConversation", Instance)
                .Invoke(animator, new object[] { (Vector2)npc.transform.position + new Vector2(x, y) });
            typeof(NpcSpriteAnimator2D).GetMethod("Advance", Instance)
                .Invoke(animator, new object[] { 0.2f });
            Assert.That(sprite.sprite, Is.SameAs(frames[expectedFrame]));

            typeof(NpcSpriteAnimator2D).GetMethod("EndConversationFacing", Instance).Invoke(animator, null);
            Assert.That(sprite.sprite, Is.SameAs(frames[9]));
        }
        finally { UnityEngine.Object.DestroyImmediate(npc); }
    }

    [TestCase(60, "seniorChemistBSPrite", 5f)]
    [TestCase(120, "seniorChemistBSPrite", 5f)]
    [TestCase(60, "seniorChemistD", 4f)]
    [TestCase(120, "seniorChemistD", 4f)]
    public void WalkCycleSurvivesRenderFramesBetweenPhysicsSteps(int renderHz, string sheet, float authoredRate)
    {
        var npc = new GameObject("NPC animation cadence test");
        try
        {
            var sprite = npc.AddComponent<SpriteRenderer>();
            var animator = npc.AddComponent<NpcSpriteAnimator2D>();
            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(
                    "Assets/EsterQuest/OwnAssets/Characters/revamped sprites/" +
                    sheet + ".png")
                .OfType<Sprite>()
                .OrderBy(item => int.Parse(item.name.Split('_').Last()))
                .ToArray();
            animator.Configure(sprite, frames);
            typeof(NpcSpriteAnimator2D).GetField("framesPerSecond", Instance)
                .SetValue(animator, authoredRate);
            MethodInfo advance = typeof(NpcSpriteAnimator2D)
                .GetMethod("Advance", Instance);
            int previousPhysicsStep = 0;
            var observed = new HashSet<string>();
            string poseAtQuarterSecond = null;
            for (int frame = 1; frame <= renderHz; frame++)
            {
                int physicsStep = Mathf.FloorToInt(frame * 50f / renderHz);
                if (physicsStep != previousPhysicsStep)
                {
                    npc.transform.position = new Vector3(physicsStep * 0.024f, 0f);
                    previousPhysicsStep = physicsStep;
                }
                advance.Invoke(animator, new object[] { 1f / renderHz });
                observed.Add(sprite.sprite.name);
                if (frame == Mathf.CeilToInt(0.23f * renderHz))
                    poseAtQuarterSecond = sprite.sprite.name;
            }
            Assert.That(observed, Does.Contain(sheet + "_5"),
                "No-motion render frames between 50 Hz physics steps must not reset the walk cycle.");
            Assert.That(poseAtQuarterSecond,
                Is.EqualTo(sheet + "_4"),
                "A walking pose should remain visible for about a quarter second.");
            for (int frame = 0; frame < renderHz / 5; frame++)
                advance.Invoke(animator, new object[] { 1f / renderHz });
            Assert.That(sprite.sprite.name, Is.EqualTo(sheet + "_3"),
                "A genuinely stopped NPC must return to its facing idle pose promptly.");
        }
        finally { UnityEngine.Object.DestroyImmediate(npc); }
    }
}
