using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;

public class LabmateMistakeSourceTests
{
    private const BindingFlags PrivateInstance =
        BindingFlags.Instance | BindingFlags.NonPublic;

    private readonly List<GameObject> createdObjects =
        new List<GameObject>();

    private LabmateMistakeTracker tracker;

    [SetUp]
    public void CreateTracker()
    {
        tracker = CreateObject("Mistake tracker")
            .AddComponent<LabmateMistakeTracker>();
        Invoke(tracker, "Awake");
    }

    [TearDown]
    public void DestroyObjects()
    {
        if (tracker != null)
        {
            Invoke(tracker, "OnDestroy");
        }

        typeof(PuzzleSelectionManager).GetField(
                "<Instance>k__BackingField",
                BindingFlags.Static | BindingFlags.NonPublic)
            .SetValue(null, null);

        for (int index = createdObjects.Count - 1; index >= 0; index--)
        {
            if (createdObjects[index] != null)
            {
                Object.DestroyImmediate(createdObjects[index]);
            }
        }

        createdObjects.Clear();
    }

    [Test]
    public void WrongCrateWithTwoCollidersRecordsOnceUntilFullyExited()
    {
        GameObject zoneObject = CreateObject("Alcohol analyzer zone");
        PuzzleTargetZone zone = zoneObject.AddComponent<PuzzleTargetZone>();
        SetField(zone, "targetId", "alcohol_analyzer");
        SetField(zone, "requiredObjectId", "SampleCrate_Alcohol");

        GameObject controllerObject = CreateObject("World puzzle", false);
        WorldPuzzleController controller =
            controllerObject.AddComponent<WorldPuzzleController>();
        SetField(controller, "levelId", "room1_level1");
        SetField(controller, "requiredTargetZones", new[] { zone });
        controllerObject.SetActive(true);
        Invoke(controller, "OnEnable");

        GameObject crate = CreateObject("SampleCrate_Alkane");
        crate.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        crate.AddComponent<PushableObject>();
        Collider2D firstCollider = CreateChildCollider(crate, "First collider");
        Collider2D secondCollider = CreateChildCollider(crate, "Second collider");

        Invoke(zone, "OnTriggerEnter2D", firstCollider);
        Invoke(zone, "OnTriggerEnter2D", secondCollider);

        LabmateMistakeSnapshot firstAttempt =
            tracker.GetSnapshot("room1_level1");
        Assert.That(firstAttempt.Count, Is.EqualTo(1));
        Assert.That(
            firstAttempt.MostRecentMistakeKey,
            Is.EqualTo("alcohol_analyzer:alkane"));

        Invoke(zone, "OnTriggerExit2D", firstCollider);
        Invoke(zone, "OnTriggerExit2D", secondCollider);
        Invoke(zone, "OnTriggerEnter2D", firstCollider);

        Assert.That(
            tracker.GetSnapshot("room1_level1").Count,
            Is.EqualTo(2));
    }

    [Test]
    public void IncorrectGenericAnalyzerRecordsItsSourceAndSelectedSample()
    {
        PuzzleSelectionManager selection = CreateSelectionManager();
        MoleculeSample sample = CreateSample("Phenol", "phenol");
        selection.SelectObject(sample);

        GenericSampleAnalyzer analyzer = CreateObject("Alcohol analyzer")
            .AddComponent<GenericSampleAnalyzer>();
        SetField(analyzer, "correctSampleId", "isopropanol");
        SetField(analyzer, "levelId", "room2_level2");
        SetField(analyzer, "mistakeSourceId", "room2_l2_alcohol");

        analyzer.Interact(null);

        LabmateMistakeSnapshot snapshot =
            tracker.GetSnapshot("room2_level2");
        Assert.That(snapshot.Count, Is.EqualTo(1));
        Assert.That(
            snapshot.MostRecentMistakeKey,
            Is.EqualTo("room2_l2_alcohol:phenol"));
    }

    [Test]
    public void EmptyOrCorrectGenericAnalyzerSubmissionRecordsNothing()
    {
        PuzzleSelectionManager selection = CreateSelectionManager();
        GenericSampleAnalyzer analyzer = CreateObject("Acid analyzer")
            .AddComponent<GenericSampleAnalyzer>();
        SetField(analyzer, "correctSampleId", "benzoic_acid");
        SetField(analyzer, "levelId", "room2_level2");
        SetField(analyzer, "completesLevelDirectly", false);
        SetField(analyzer, "mistakeSourceId", "room2_l2_acid");

        analyzer.Interact(null);
        selection.SelectObject(CreateSample("Benzoic acid", "benzoic_acid"));
        analyzer.Interact(null);

        Assert.That(
            tracker.GetSnapshot("room2_level2").Count,
            Is.Zero);
    }

    [TestCase(
        "cyclohexane", "ethyl_acetate", "propanone",
        "salicylic:arene:cyclohexane")]
    [TestCase(
        "methylbenzene", "ethyl_acetate", "ethanoic_acid",
        "salicylic:hydroxyl:ethyl_acetate")]
    [TestCase(
        "methylbenzene", "isopropanol", "propanone",
        "salicylic:carboxylic_acid:propanone")]
    public void CombinedAnalyzerRecordsOnlyTheFirstIncorrectGroup(
        string areneSampleId,
        string hydroxylSampleId,
        string carboxylicAcidSampleId,
        string expectedKey)
    {
        SampleSubmissionSlot areneSlot = CreateObject("Arene slot")
            .AddComponent<SampleSubmissionSlot>();
        SampleSubmissionSlot hydroxylSlot = CreateObject("Hydroxyl slot")
            .AddComponent<SampleSubmissionSlot>();
        SampleSubmissionSlot carboxylicAcidSlot =
            CreateObject("Carboxylic acid slot")
            .AddComponent<SampleSubmissionSlot>();
        SetSubmittedSample(
            areneSlot,
            CreateSample("Arene sample", areneSampleId));
        SetSubmittedSample(
            hydroxylSlot,
            CreateSample("Hydroxyl sample", hydroxylSampleId));
        SetSubmittedSample(
            carboxylicAcidSlot,
            CreateSample("Carboxylic acid sample", carboxylicAcidSampleId));

        CombinedSampleAnalyzer analyzer = CreateObject("Combined analyzer")
            .AddComponent<CombinedSampleAnalyzer>();
        ConfigureCombinedAnalyzer(
            analyzer,
            areneSlot,
            hydroxylSlot,
            carboxylicAcidSlot);
        SetField(analyzer, "levelId", "room2_level3");

        analyzer.Interact(null);

        LabmateMistakeSnapshot snapshot =
            tracker.GetSnapshot("room2_level3");
        Assert.That(snapshot.Count, Is.EqualTo(1));
        Assert.That(snapshot.MostRecentMistakeKey, Is.EqualTo(expectedKey));
        Assert.That(areneSlot.HasSubmittedSample(), Is.False);
        Assert.That(hydroxylSlot.HasSubmittedSample(), Is.False);
        Assert.That(carboxylicAcidSlot.HasSubmittedSample(), Is.False);
    }

    [Test]
    public void CombinedAnalyzerCompletesOnceWhenAllThreeGroupsAreCorrect()
    {
        SampleSubmissionSlot areneSlot = CreateObject("Arene slot")
            .AddComponent<SampleSubmissionSlot>();
        SampleSubmissionSlot hydroxylSlot = CreateObject("Hydroxyl slot")
            .AddComponent<SampleSubmissionSlot>();
        SampleSubmissionSlot carboxylicAcidSlot =
            CreateObject("Carboxylic acid slot")
                .AddComponent<SampleSubmissionSlot>();
        SetSubmittedSample(
            areneSlot,
            CreateSample("Methylbenzene", "methylbenzene"));
        SetSubmittedSample(
            hydroxylSlot,
            CreateSample("Isopropanol", "isopropanol"));
        SetSubmittedSample(
            carboxylicAcidSlot,
            CreateSample("Ethanoic acid", "ethanoic_acid"));

        CombinedSampleAnalyzer analyzer = CreateObject("Combined analyzer")
            .AddComponent<CombinedSampleAnalyzer>();
        ConfigureCombinedAnalyzer(
            analyzer,
            areneSlot,
            hydroxylSlot,
            carboxylicAcidSlot);
        SetField(analyzer, "levelId", string.Empty);

        int completionCount = 0;
        var completion = new UnityEvent();
        completion.AddListener(() => completionCount++);
        SetField(analyzer, "onAnalysisCompleted", completion);

        analyzer.Interact(null);
        analyzer.Interact(null);

        Assert.That(completionCount, Is.EqualTo(1));
        Assert.That(
            tracker.GetSnapshot("room2_level3").Count,
            Is.Zero);
    }

    [Test]
    public void CombinedAnalyzerDoesNotRecordAnEmptySubmission()
    {
        CombinedSampleAnalyzer analyzer = CreateObject("Combined analyzer")
            .AddComponent<CombinedSampleAnalyzer>();
        ConfigureCombinedAnalyzer(
            analyzer,
            CreateObject("Arene slot").AddComponent<SampleSubmissionSlot>(),
            CreateObject("Hydroxyl slot")
                .AddComponent<SampleSubmissionSlot>(),
            CreateObject("Carboxylic acid slot")
                .AddComponent<SampleSubmissionSlot>());

        analyzer.Interact(null);

        Assert.That(
            tracker.GetSnapshot("room2_level3").Count,
            Is.Zero);
    }

    private static void ConfigureCombinedAnalyzer(
        CombinedSampleAnalyzer analyzer,
        SampleSubmissionSlot areneSlot,
        SampleSubmissionSlot hydroxylSlot,
        SampleSubmissionSlot carboxylicAcidSlot)
    {
        SetField(analyzer, "areneSubmissionSlot", areneSlot);
        SetField(analyzer, "hydroxylSubmissionSlot", hydroxylSlot);
        SetField(
            analyzer,
            "carboxylicAcidSubmissionSlot",
            carboxylicAcidSlot);
        SetField(analyzer, "correctAreneSampleId", "methylbenzene");
        SetField(analyzer, "correctHydroxylSampleId", "isopropanol");
        SetField(
            analyzer,
            "correctCarboxylicAcidSampleId",
            "ethanoic_acid");
    }

    private GameObject CreateObject(string name, bool active = true)
    {
        var gameObject = new GameObject(name);
        gameObject.SetActive(active);
        createdObjects.Add(gameObject);
        return gameObject;
    }

    private Collider2D CreateChildCollider(GameObject parent, string name)
    {
        GameObject child = CreateObject(name);
        child.transform.SetParent(parent.transform);
        return child.AddComponent<BoxCollider2D>();
    }

    private MoleculeSample CreateSample(string name, string sampleId)
    {
        MoleculeSample sample = CreateObject(name)
            .AddComponent<MoleculeSample>();
        SetField(sample, "sampleId", sampleId);
        SetField(sample, "sampleDisplayName", name);
        return sample;
    }

    private PuzzleSelectionManager CreateSelectionManager()
    {
        PuzzleSelectionManager selection =
            CreateObject("Selection manager")
                .AddComponent<PuzzleSelectionManager>();
        Invoke(selection, "Awake");
        return selection;
    }

    private static void SetSubmittedSample(
        SampleSubmissionSlot slot,
        MoleculeSample sample)
    {
        typeof(SampleSubmissionSlot).GetField(
                "<SubmittedSample>k__BackingField",
                PrivateInstance)
            .SetValue(slot, sample);
    }

    private static void SetField(
        object target,
        string fieldName,
        object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            PrivateInstance);
        Assert.That(
            field,
            Is.Not.Null,
            $"{target.GetType().Name} needs field '{fieldName}'.");
        field.SetValue(target, value);
    }

    private static void Invoke(
        object target,
        string methodName,
        params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            PrivateInstance);
        Assert.That(method, Is.Not.Null);
        method.Invoke(target, arguments);
    }
}
