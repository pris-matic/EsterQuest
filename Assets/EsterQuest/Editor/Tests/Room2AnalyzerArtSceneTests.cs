using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Room2AnalyzerArtSceneTests
{
    private const string Path =
        "Assets/EsterQuest/Scenes/Rooms/FunctionalGroupHall.unity";
    private Scene scene;

    [SetUp]
    public void Open() => scene = EditorSceneManager.OpenScene(
        Path, OpenSceneMode.Additive);

    [TearDown]
    public void Close() => EditorSceneManager.CloseScene(scene, true);

    [Test]
    public void AllRoomTwoSamplesUseReadableWhitePickupPlaques()
    {
        Assert.That(scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
            .Where(renderer => renderer.sprite != null &&
                (renderer.sprite.name == "extraAssets_0" ||
                 renderer.sprite.name == "extraAssets_1")), Is.Empty,
            "The dark molecular boards belong to Room 1.");
        foreach (var expected in new[] {
            (bay: "Level2-1_GuidedRecognition", id: "ethanoic_acid", sprite: "extraAssets_2"),
            (bay: "Level2-1_GuidedRecognition", id: "propanone", sprite: "extraAssets_3"),
            (bay: "Level2-1_GuidedRecognition", id: "ethanol", sprite: "extraAssets_4"),
            (bay: "Level2-2_GroupComparison", id: "isopropanol", sprite: "extraAssets_7"),
            (bay: "Level2-2_GroupComparison", id: "benzoic_acid", sprite: "extraAssets_6"),
            (bay: "Level2-2_GroupComparison", id: "phenol", sprite: "extraAssets_5"),
            (bay: "Level2-2_GroupComparison", id: "ethyl_acetate", sprite: "extraAssets_9"),
            (bay: "Level2-3_Mastery", id: "ethyl_acetate", sprite: "extraAssets_9"),
            (bay: "Level2-3_Mastery", id: "methylbenzene", sprite: "extraAssets_10"),
            (bay: "Level2-3_Mastery", id: "propanone", sprite: "extraAssets_3"),
            (bay: "Level2-3_Mastery", id: "isopropanol", sprite: "extraAssets_7"),
            (bay: "Level2-3_Mastery", id: "ethanoic_acid", sprite: "extraAssets_2"),
            (bay: "Level2-3_Mastery", id: "cyclohexane", sprite: "extraAssets_9")
        })
        {
            GameObject bay = Find(expected.bay);
            MoleculeSample sample = bay.GetComponentsInChildren<MoleculeSample>(true)
                .Single(item => item.SampleId == expected.id);
            Transform art = sample.transform.Find("Room2PickupArt");
            Assert.That(art, Is.Not.Null, expected.bay + "/" + expected.id);
            SpriteRenderer plaque = art.Find("WhiteFormulaPlaque")
                .GetComponent<SpriteRenderer>();
            Assert.That(plaque.sprite.name, Is.EqualTo(expected.sprite));
            Assert.That(plaque.bounds.size.x * 360f / 13f,
                Is.GreaterThanOrEqualTo(56f),
                "White plaque needs at least 56 pixels at 640x360.");
            TMP_Text name = art.Find("SampleName").GetComponent<TMP_Text>();
            Assert.That(name.font.name, Is.EqualTo("GNF"));
            Assert.That(name.fontSize * name.transform.lossyScale.y *
                360f / 13f, Is.GreaterThanOrEqualTo(9f),
                "Sample names need a readable 640x360 text size.");
            Assert.That(art.GetComponentsInChildren<Collider2D>(true), Is.Empty);
            Assert.That(sample.GetComponent<Collider2D>(), Is.Not.Null);
            Canvas oldLabel = sample.GetComponentInChildren<Canvas>(true);
            if (oldLabel != null)
                Assert.That(oldLabel.enabled, Is.False,
                    "Old floating labels should not duplicate the plaque name.");
        }
    }

    [Test]
    public void EveryAnalyzerHasAStandaloneFrameAtItsOriginalPosition()
    {
        foreach (var expected in new[] {
            (name: "AnalyzerTable", label: "analyzersTwo_1",
                position: new Vector3(-41.08f, 28.21f, 0f)),
            (name: "AlcoholAnalyzerTable", label: "analyzersTwo_2",
                position: new Vector3(-9f, 0.5f, 0f)),
            (name: "CarboxylicAcidAnalyzerTable", label: "analyzersTwo_1",
                position: new Vector3(-3f, 0.5f, 0f)),
            (name: "AreneSubmissionTable", label: "analyzersTwo_3",
                position: new Vector3(-10.15f, -0.05f, 0f)),
            (name: "HydroxylSubmissionTable", label: "analyzersTwo_5",
                position: new Vector3(-5.15f, -0.05f, 0f)),
            (name: "CarboxylicAcidSubmissionTable", label: "analyzersTwo_1",
                position: new Vector3(0.05f, -0.05f, 0f)),
            (name: "SalicylicAcidAnalyzer", label: "analyzersTwo_4",
                position: new Vector3(-5.15f, 2.67f, 0f))
        })
        {
            GameObject owner = Find(expected.name);
            Assert.That(owner.transform.localPosition, Is.EqualTo(expected.position), expected.name);
            Assert.That(owner.transform.Find("StationCabinet"), Is.Null, expected.name);
            Assert.That(owner.GetComponent<Collider2D>(), Is.Not.Null, expected.name);
            Room2AnalyzerFace2D face = owner.GetComponent<Room2AnalyzerFace2D>();
            Transform art = owner.transform.Find("Room2AnalyzerArt");
            Assert.That(art, Is.Not.Null, expected.name);
            if (expected.name == "SalicylicAcidAnalyzer")
            {
                Assert.That(face, Is.Null, "The final analyzer has a fixed name.");
                Assert.That(art.GetComponentsInChildren<TMP_Text>(true), Is.Empty);
            }
            else
            {
                Assert.That(face, Is.Not.Null, expected.name);
            }

            SpriteRenderer frame = art.Find("Frame").GetComponent<SpriteRenderer>();
            SpriteRenderer content = art.Find("Content").GetComponent<SpriteRenderer>();
            Assert.That(frame.enabled && content.enabled, Is.True, expected.name);
            Assert.That(frame.sprite.name, Is.EqualTo("analyzersTwo_0"));
            Assert.That(content.sprite.name, Is.EqualTo(expected.label));
            Assert.That(frame.bounds.size.x * 360f / 13f,
                Is.GreaterThanOrEqualTo(66f),
                "Frame needs at least 66 pixels at 640x360.");
            Assert.That(art.GetComponentsInChildren<SpriteRenderer>().Length,
                Is.EqualTo(2), "Each analyzer uses one frame and one display.");
            Assert.That(art.GetComponentsInChildren<Collider2D>(true), Is.Empty);
        }
    }

    [Test]
    public void AddedWorldTextHasReadableRenderedHeightAt640By360()
    {
        float pixelsPerWorldUnit = 360f / 13f;
        foreach (Room2AnalyzerFace2D face in scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Room2AnalyzerFace2D>(true)))
        {
            TMP_Text status = face.transform.Find("Room2AnalyzerArt/Status")
                .GetComponent<TMP_Text>();
            string original = status.text;
            status.text = "Ethanoic acid";
            status.ForceMeshUpdate();
            float renderedPixels = status.GetRenderedValues(false).y *
                Mathf.Abs(status.transform.lossyScale.y) * pixelsPerWorldUnit;
            status.text = original;
            Assert.That(renderedPixels, Is.GreaterThanOrEqualTo(8f),
                face.name + " state text is too small in the game camera.");
        }

        foreach (MoleculeSample sample in scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<MoleculeSample>(true))
            .Where(item => item.transform.Find("Room2PickupArt") != null))
        {
            TMP_Text caption = sample.transform.Find("Room2PickupArt/SampleName")
                .GetComponent<TMP_Text>();
            Assert.That(caption.enabled, Is.False, sample.name + " has a floor caption.");
            TMP_Text formula = sample.transform.Find("Room2PickupArt/Formula")?.GetComponent<TMP_Text>();
            if (formula == null) continue;
            Assert.That(formula.enabled, Is.True, sample.name);
            formula.ForceMeshUpdate();
            float renderedPixels = formula.GetRenderedValues(false).y *
                Mathf.Abs(formula.transform.lossyScale.y) * pixelsPerWorldUnit;
            Assert.That(renderedPixels, Is.GreaterThanOrEqualTo(8f),
                sample.name + " formula is too small in the game camera.");
        }
    }

    [Test]
    public void ThreeExistingNotesCarryWallBoardsWithoutExtraColliders()
    {
        foreach (string name in new[] {
            "ResearchNote_CarboxylicAcid", "ResearchNote_GroupComparison",
            "ResearchNote_SalicylicAcid" })
        {
            GameObject note = Find(name);
            Assert.That(note.transform.Find("Room2WallBoardArt"), Is.Not.Null,
                name);
            Assert.That(note.GetComponent<Collider2D>(), Is.Not.Null);
            Assert.That(note.transform.Find("Room2WallBoardArt")
                .GetComponentsInChildren<Collider2D>(true), Is.Empty);
        }
    }

    [Test]
    public void EveryReceivingAnalyzerUsesItsOwnCorrectRedAndGreenCards()
    {
        foreach (var expected in new[] {
            (analyzer: "AnalyzerTable", id: "ethanoic_acid", color: "greenSprite", sprite: "functionGroupsAsset_2"),
            (analyzer: "AnalyzerTable", id: "ethanol", color: "redSprite", sprite: "functionGroupsAsset_13"),
            (analyzer: "AnalyzerTable", id: "propanone", color: "redSprite", sprite: "functionGroupsAsset_11"),
            (analyzer: "AlcoholAnalyzerTable", id: "isopropanol", color: "greenSprite", sprite: "functionGroupsAsset_3"),
            (analyzer: "AlcoholAnalyzerTable", id: "benzoic_acid", color: "redSprite", sprite: "functionGroupsAsset_7"),
            (analyzer: "AlcoholAnalyzerTable", id: "phenol", color: "redSprite", sprite: "functionGroupsAsset_10"),
            (analyzer: "AlcoholAnalyzerTable", id: "ethyl_acetate", color: "redSprite", sprite: "functionGroupsAsset_14"),
            (analyzer: "CarboxylicAcidAnalyzerTable", id: "benzoic_acid", color: "greenSprite", sprite: "functionGroupsAsset_4"),
            (analyzer: "CarboxylicAcidAnalyzerTable", id: "isopropanol", color: "redSprite", sprite: "functionGroupsAsset_6"),
            (analyzer: "CarboxylicAcidAnalyzerTable", id: "phenol", color: "redSprite", sprite: "functionGroupsAsset_10"),
            (analyzer: "CarboxylicAcidAnalyzerTable", id: "ethyl_acetate", color: "redSprite", sprite: "functionGroupsAsset_14")
        })
        {
            Room2AnalyzerFace2D face = Find(expected.analyzer)
                .GetComponent<Room2AnalyzerFace2D>();
            Assert.That(face, Is.Not.Null, expected.analyzer);
            SerializedProperty card = Card(face, expected.id);
            Assert.That(card.FindPropertyRelative(expected.color)
                .objectReferenceValue.name, Is.EqualTo(expected.sprite),
                expected.analyzer + "/" + expected.id);
            Assert.That(card.FindPropertyRelative("graySprite")
                .objectReferenceValue, Is.Null,
                "2-1 and 2-2 do not use gray cards.");
        }
    }

    [Test]
    public void FinalBayHasGrayInputsAndTheExactWinningSet()
    {
        foreach (var expected in new[] {
            (analyzer: "AreneSubmissionTable", id: "methylbenzene", gray: "functionGroupsGray_4", green: "functionGroupsAsset_9"),
            (analyzer: "HydroxylSubmissionTable", id: "isopropanol", gray: "functionGroupsGray_2", green: "functionGroupsAsset_3"),
            (analyzer: "CarboxylicAcidSubmissionTable", id: "ethanoic_acid", gray: "functionGroupsGray_0", green: "functionGroupsAsset_2")
        })
        {
            Room2AnalyzerFace2D face = Find(expected.analyzer)
                .GetComponent<Room2AnalyzerFace2D>();
            Assert.That(face, Is.Not.Null);
            SerializedProperty card = Card(face, expected.id);
            Assert.That(card.FindPropertyRelative("graySprite")
                .objectReferenceValue.name, Is.EqualTo(expected.gray));
            Assert.That(card.FindPropertyRelative("greenSprite")
                .objectReferenceValue.name, Is.EqualTo(expected.green));
            SerializedProperty acid = Card(face, "ethanoic_acid");
            Assert.That(acid.FindPropertyRelative("redSprite")
                .objectReferenceValue?.name, Is.EqualTo("room2EthanoicAcidRed"),
                expected.analyzer + " should use the matching red card for ethanoic acid.");
        }
        Assert.That(Find("SalicylicAcidAnalyzer")
            .GetComponent<Room2CombinedAnalysisVisual2D>(), Is.Not.Null);
        var state = new SerializedObject(Find("SalicylicAcidAnalyzer")
            .GetComponent<Room2CombinedAnalysisVisual2D>());
        Assert.That(state.FindProperty("rejectionSeconds").floatValue,
            Is.EqualTo(5f).Within(0.001f));
        foreach (string analyzer in new[] { "AnalyzerTable",
            "AlcoholAnalyzerTable", "CarboxylicAcidAnalyzerTable" })
            Assert.That(new SerializedObject(Find(analyzer)
                .GetComponent<Room2AnalyzerFace2D>())
                .FindProperty("wrongResultSeconds").floatValue,
                Is.EqualTo(5f).Within(0.001f), analyzer);
    }

    [Test]
    public void ApplyingArtworkTwiceRemovesLegacyBasesAndPreservesFacesAndColliders()
    {
        Transform combined = Find("SalicylicAcidAnalyzer").transform;
        if (combined.Find("StationCabinet") == null)
        {
            var legacyCabinet = new GameObject("StationCabinet", typeof(SpriteRenderer));
            legacyCabinet.transform.SetParent(combined, false);
        }
        combined.localPosition = new Vector3(-5.1499987f, 4.045273f, 0f);

        int colliders = scene.GetRootGameObjects().Sum(root =>
            root.GetComponentsInChildren<Collider2D>(true).Length);
        Room2AnalyzerArtSetup.ApplyToScene(scene);
        int firstRenderers = scene.GetRootGameObjects().Sum(root =>
            root.GetComponentsInChildren<SpriteRenderer>(true).Length);
        Room2AnalyzerArtSetup.ApplyToScene(scene);

        Assert.That(scene.GetRootGameObjects().Sum(root =>
            root.GetComponentsInChildren<Collider2D>(true).Length),
            Is.EqualTo(colliders));
        Assert.That(scene.GetRootGameObjects().Sum(root =>
            root.GetComponentsInChildren<SpriteRenderer>(true).Length),
            Is.EqualTo(firstRenderers));
        Assert.That(scene.GetRootGameObjects().Sum(root =>
            root.GetComponentsInChildren<Room2AnalyzerFace2D>(true).Length),
            Is.EqualTo(6));
        Assert.That(scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Any(item => item.name == "StationCabinet"), Is.False);
        Assert.That(combined.localPosition, Is.EqualTo(new Vector3(-5.15f, 2.67f, 0f)));
        Assert.That(combined.Find("Room2AnalyzerArt/Status"), Is.Null);
        Assert.That(scene.GetRootGameObjects().Sum(root =>
            root.GetComponentsInChildren<Room2CombinedAnalysisVisual2D>(true)
                .Length), Is.EqualTo(1));
    }

    private static SerializedProperty Card(Room2AnalyzerFace2D face,
        string id)
    {
        SerializedProperty cards = new SerializedObject(face)
            .FindProperty("cards");
        for (int index = 0; index < cards.arraySize; index++)
        {
            SerializedProperty card = cards.GetArrayElementAtIndex(index);
            if (card.FindPropertyRelative("sampleId").stringValue == id)
                return card;
        }
        Assert.Fail(face.name + " is missing card for " + id);
        return null;
    }

    private GameObject Find(string name) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
        .Single(item => item.name.Trim() == name).gameObject;
}
