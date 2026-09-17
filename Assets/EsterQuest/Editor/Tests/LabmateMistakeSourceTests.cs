using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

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
        "phenol", "ethyl_acetate",
        "salicylic:second_slot:ethyl_acetate")]
    [TestCase(
        "propanone", "benzoic_acid",
        "salicylic:first_slot:propanone")]
    [TestCase(
        "propanone", "ethyl_acetate",
        "salicylic:both_slots:propanone:ethyl_acetate")]
    public void CombinedAnalyzerRecordsOneKeyForEachFailureShape(
        string firstSampleId,
        string secondSampleId,
        string expectedKey)
    {
        SampleSubmissionSlot firstSlot = CreateObject("First slot")
            .AddComponent<SampleSubmissionSlot>();
        SampleSubmissionSlot secondSlot = CreateObject("Second slot")
            .AddComponent<SampleSubmissionSlot>();
        SetSubmittedSample(
            firstSlot,
            CreateSample("First sample", firstSampleId));
        SetSubmittedSample(
            secondSlot,
            CreateSample("Second sample", secondSampleId));

        CombinedSampleAnalyzer analyzer = CreateObject("Combined analyzer")
            .AddComponent<CombinedSampleAnalyzer>();
        SetField(analyzer, "firstSubmissionSlot", firstSlot);
        SetField(analyzer, "secondSubmissionSlot", secondSlot);
        SetField(analyzer, "correctFirstSampleId", "phenol");
        SetField(analyzer, "correctSecondSampleId", "benzoic_acid");
        SetField(analyzer, "levelId", "room2_level3");

        analyzer.Interact(null);

        LabmateMistakeSnapshot snapshot =
            tracker.GetSnapshot("room2_level3");
        Assert.That(snapshot.Count, Is.EqualTo(1));
        Assert.That(snapshot.MostRecentMistakeKey, Is.EqualTo(expectedKey));
    }

    [Test]
    public void CombinedAnalyzerDoesNotRecordAnEmptySubmission()
    {
        CombinedSampleAnalyzer analyzer = CreateObject("Combined analyzer")
            .AddComponent<CombinedSampleAnalyzer>();
        SetField(
            analyzer,
            "firstSubmissionSlot",
            CreateObject("First slot").AddComponent<SampleSubmissionSlot>());
        SetField(
            analyzer,
            "secondSubmissionSlot",
            CreateObject("Second slot").AddComponent<SampleSubmissionSlot>());

        analyzer.Interact(null);

        Assert.That(
            tracker.GetSnapshot("room2_level3").Count,
            Is.Zero);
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
