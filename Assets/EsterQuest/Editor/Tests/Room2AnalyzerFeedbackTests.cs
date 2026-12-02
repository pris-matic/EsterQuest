using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class Room2AnalyzerFeedbackTests
{
    private const string Art = "Assets/EsterQuest/OwnAssets/RoomDesign/";

    [Test]
    public void WrongStandaloneResultCanBeReplacedByAWinningResult()
    {
        Type type = Type.GetType("Room2AnalyzerFace2D, Assembly-CSharp");
        Assert.That(type, Is.Not.Null);
        GameObject root = new GameObject("Analyzer");
        try
        {
            SpriteRenderer frame = Child(root, "Frame");
            SpriteRenderer content = Child(root, "Content");
            Component face = root.AddComponent(type);
            Set(face, "frameRenderer", frame);
            Set(face, "contentRenderer", content);
            Set(face, "frameSprite", Sprite("analyzersTwo", 0));
            Set(face, "nameSprite", Sprite("analyzersTwo", 1));
            Set(face, "cards", Cards(type));
            Call(face, "ShowName");
            Call(face, "PresentAnalysis", "ethanol", "Ethanol", false);
            Assert.That(content.sprite.name, Is.EqualTo("functionGroupsAsset_13"));
            Call(face, "PresentAnalysis", "ethanoic_acid", "Ethanoic acid",
                true);
            Assert.That(content.sprite.name, Is.EqualTo("functionGroupsAsset_2"));
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    [Test]
    public void MissingSelectionDoesNotChangeStandaloneAnalyzerFace()
    {
        var owner = new GameObject("Analyzer");
        var manager = new GameObject("Selection manager");
        try
        {
            PuzzleSelectionManager selection =
                manager.AddComponent<PuzzleSelectionManager>();
            typeof(PuzzleSelectionManager).GetMethod("Awake",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(selection, null);
            GenericSampleAnalyzer analyzer =
                owner.AddComponent<GenericSampleAnalyzer>();
            Type type = Type.GetType("Room2AnalyzerFace2D, Assembly-CSharp");
            Assert.That(type, Is.Not.Null);
            Component face = owner.AddComponent(type);
            SpriteRenderer content = Child(owner, "Content");
            Set(face, "contentRenderer", content);
            Set(face, "nameSprite", Sprite("analyzersTwo", 1));
            Set(analyzer, "analyzerFace", face);
            Call(face, "ShowName");
            analyzer.Interact(null);
            Assert.That(content.sprite.name, Is.EqualTo("analyzersTwo_1"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(owner);
            UnityEngine.Object.DestroyImmediate(manager);
        }
    }

    [Test]
    public void SolvedCombinedAnalysisKeepsItsSubmittedSamplesWhenInteractedAgain()
    {
        GameObject manager = new GameObject("Selection manager");
        GameObject station = new GameObject("Combined station");
        GameObject[] input = {
            new GameObject("Arene"), new GameObject("Hydroxyl"),
            new GameObject("Acid") };
        GameObject[] sampleObjects = {
            new GameObject("Methylbenzene"), new GameObject("Isopropanol"),
            new GameObject("Ethanoic acid"), new GameObject("Decoy") };
        try
        {
            PuzzleSelectionManager selection =
                manager.AddComponent<PuzzleSelectionManager>();
            typeof(PuzzleSelectionManager).GetMethod("Awake",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(selection, null);
            SampleSubmissionSlot[] slots = input.Select(item =>
                item.AddComponent<SampleSubmissionSlot>()).ToArray();
            MoleculeSample[] samples = sampleObjects.Select(item =>
                item.AddComponent<MoleculeSample>()).ToArray();
            for (int i = 0; i < 3; i++)
                typeof(SampleSubmissionSlot).GetProperty("SubmittedSample")
                    .GetSetMethod(true).Invoke(slots[i], new object[] { samples[i] });
            Room2CombinedAnalysisVisual2D state =
                station.AddComponent<Room2CombinedAnalysisVisual2D>();
            Set(state, "areneSlot", slots[0]);
            Set(state, "hydroxylSlot", slots[1]);
            Set(state, "acidSlot", slots[2]);
            state.PresentSuccess();
            Set(slots[0], "combinedVisualState", state);
            selection.SelectObject(samples[3]);

            slots[0].Interact(null);

            Assert.That(slots[0].SubmittedSample, Is.SameAs(samples[0]));
            Assert.That(selection.SelectedObject, Is.SameAs(samples[3]));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(manager);
            UnityEngine.Object.DestroyImmediate(station);
            foreach (GameObject item in input)
                UnityEngine.Object.DestroyImmediate(item);
            foreach (GameObject item in sampleObjects)
                UnityEngine.Object.DestroyImmediate(item);
        }
    }

    [UnityTest]
    public IEnumerator WrongStandaloneResultRestoresItsNameAfterFiveRealSeconds()
    {
        yield return new EnterPlayMode();
        GameObject root = new GameObject("Timed analyzer");
        try
        {
            SpriteRenderer frame = Child(root, "Frame");
            SpriteRenderer content = Child(root, "Content");
            Room2AnalyzerFace2D face = root.AddComponent<Room2AnalyzerFace2D>();
            Set(face, "frameRenderer", frame);
            Set(face, "contentRenderer", content);
            Set(face, "frameSprite", Sprite("analyzersTwo", 0));
            Set(face, "nameSprite", Sprite("analyzersTwo", 1));
            Set(face, "cards", Cards(typeof(Room2AnalyzerFace2D)));
            face.ShowName();
            face.PresentAnalysis("ethanol", "Ethanol", false);
            Assert.That(content.sprite.name,
                Is.EqualTo("functionGroupsAsset_13"));
            yield return new WaitForSecondsRealtime(4.7f);
            Assert.That(content.sprite.name,
                Is.EqualTo("functionGroupsAsset_13"));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(content.sprite.name, Is.EqualTo("analyzersTwo_1"));
        }
        finally { UnityEngine.Object.Destroy(root); }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator CombinedFeedbackUpdatesAllThreeInputsImmediatelyAndCancelsAnOldReset()
    {
        yield return new EnterPlayMode();
        GameObject root = new GameObject("Combined feedback test");
        try
        {
            SampleSubmissionSlot[] slots = new SampleSubmissionSlot[3];
            Room2AnalyzerFace2D[] faces = new Room2AnalyzerFace2D[3];
            SpriteRenderer[] contents = new SpriteRenderer[3];
            int[] names = { 3, 5, 1 };
            for (int i = 0; i < faces.Length; i++)
            {
                GameObject station = new GameObject("Face " + i);
                station.transform.SetParent(root.transform);
                slots[i] = station.AddComponent<SampleSubmissionSlot>();
                SpriteRenderer frame = Child(station, "Frame");
                contents[i] = Child(station, "Content");
                faces[i] = station.AddComponent<Room2AnalyzerFace2D>();
                Set(faces[i], "frameRenderer", frame);
                Set(faces[i], "contentRenderer", contents[i]);
                Set(faces[i], "frameSprite", Sprite("analyzersTwo", 0));
                Set(faces[i], "nameSprite", Sprite("analyzersTwo", names[i]));
                Set(faces[i], "neutralSprite", Sprite("functionGroupsAsset", 1));
                Set(faces[i], "cards", CombinedCards());
                faces[i].ShowName();
            }

            string[] ids = { "methylbenzene", "isopropanol", "cyclohexane" };
            MoleculeSample[] samples = new MoleculeSample[3];
            for (int i = 0; i < slots.Length; i++)
            {
                samples[i] = new GameObject(ids[i]).AddComponent<MoleculeSample>();
                samples[i].transform.SetParent(root.transform);
                Set(samples[i], "sampleId", ids[i]);
                Set(samples[i], "sampleDisplayName", ids[i]);
                typeof(SampleSubmissionSlot).GetProperty("SubmittedSample")
                    .GetSetMethod(true).Invoke(slots[i], new object[] { samples[i] });
                faces[i].ShowSubmitted(ids[i], ids[i]);
                Assert.That(contents[i].sprite.name,
                    Does.StartWith("functionGroupsGray_"));
            }

            Room2CombinedAnalysisVisual2D state =
                root.AddComponent<Room2CombinedAnalysisVisual2D>();
            Set(state, "areneSlot", slots[0]);
            Set(state, "hydroxylSlot", slots[1]);
            Set(state, "acidSlot", slots[2]);
            Set(state, "areneFace", faces[0]);
            Set(state, "hydroxylFace", faces[1]);
            Set(state, "acidFace", faces[2]);
            Set(state, "rejectionSeconds", 1f);

            state.PresentFailure();
            Assert.That(contents[0].sprite.name,
                Is.EqualTo("functionGroupsAsset_12"));
            Assert.That(contents[1].sprite.name,
                Is.EqualTo("functionGroupsAsset_6"));
            Assert.That(contents[2].sprite.name,
                Is.EqualTo("functionGroupsAsset_15"));

            state.BeginRetry();
            faces[0].ShowSubmitted("methylbenzene", "Methylbenzene");
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.That(contents[0].sprite.name,
                Is.EqualTo("functionGroupsGray_4"),
                "An old rejection must not erase a new gray submission.");
            Assert.That(contents[1].sprite.name, Is.EqualTo("analyzersTwo_5"));

            Set(samples[2], "sampleId", "ethanoic_acid");
            state.PresentSuccess();
            Assert.That(contents[0].sprite.name,
                Is.EqualTo("functionGroupsAsset_9"));
            Assert.That(contents[1].sprite.name,
                Is.EqualTo("functionGroupsAsset_3"));
            Assert.That(contents[2].sprite.name,
                Is.EqualTo("functionGroupsAsset_2"));
            Assert.That(state.IsSolved, Is.True);
            state.BeginRetry();
            Assert.That(contents[0].sprite.name,
                Is.EqualTo("functionGroupsAsset_9"));
        }
        finally { UnityEngine.Object.Destroy(root); }
        yield return new ExitPlayMode();
    }

    private static Array CombinedCards()
    {
        Type cardType = typeof(Room2AnalyzerFace2D).GetNestedType("CardEntry");
        Array cards = Array.CreateInstance(cardType, 4);
        var values = new[] {
            (id: "methylbenzene", gray: 4, green: 9, red: 12),
            (id: "isopropanol", gray: 2, green: 3, red: 6),
            (id: "cyclohexane", gray: 5, green: -1, red: 15),
            (id: "ethanoic_acid", gray: 0, green: 2, red: -1)
        };
        for (int i = 0; i < values.Length; i++)
        {
            object card = Activator.CreateInstance(cardType);
            cardType.GetField("sampleId").SetValue(card, values[i].id);
            cardType.GetField("graySprite").SetValue(card,
                Sprite("functionGroupsGray", values[i].gray));
            if (values[i].green >= 0)
                cardType.GetField("greenSprite").SetValue(card,
                    Sprite("functionGroupsAsset", values[i].green));
            if (values[i].red >= 0)
                cardType.GetField("redSprite").SetValue(card,
                    Sprite("functionGroupsAsset", values[i].red));
            cards.SetValue(card, i);
        }
        return cards;
    }

    private static SpriteRenderer Child(GameObject parent, string name)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent.transform);
        return child.AddComponent<SpriteRenderer>();
    }

    private static Sprite Sprite(string sheet, int index) =>
        AssetDatabase.LoadAllAssetsAtPath(Art + sheet + ".png")
            .OfType<Sprite>().Single(item => item.name == sheet + "_" + index);

    private static Array Cards(Type faceType)
    {
        Type cardType = faceType.GetNestedType("CardEntry");
        Array cards = Array.CreateInstance(cardType, 2);
        object accepted = Activator.CreateInstance(cardType);
        cardType.GetField("sampleId").SetValue(accepted, "ethanoic_acid");
        cardType.GetField("greenSprite").SetValue(accepted,
            Sprite("functionGroupsAsset", 2));
        cards.SetValue(accepted, 0);
        object rejected = Activator.CreateInstance(cardType);
        cardType.GetField("sampleId").SetValue(rejected, "ethanol");
        cardType.GetField("redSprite").SetValue(rejected,
            Sprite("functionGroupsAsset", 13));
        cards.SetValue(rejected, 1);
        return cards;
    }

    private static void Set(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, name);
        field.SetValue(target, value);
    }

    private static void Call(Component target, string name, params object[] args)
    {
        target.GetType().GetMethod(name).Invoke(target, args);
    }
}
