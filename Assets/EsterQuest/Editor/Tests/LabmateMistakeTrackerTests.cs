using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class LabmateMistakeTrackerTests
{
    private GameObject trackerObject;
    private Component tracker;
    private Type trackerType;

    [SetUp]
    public void CreateTracker()
    {
        trackerType = Type.GetType(
            "LabmateMistakeTracker, Assembly-CSharp");

        Assert.That(
            trackerType,
            Is.Not.Null,
            "Stage 2 requires a LabmateMistakeTracker runtime component.");

        trackerObject = new GameObject("Labmate mistake tracker test");
        tracker = trackerObject.AddComponent(trackerType);
    }

    [TearDown]
    public void DestroyTracker()
    {
        if (trackerObject != null)
        {
            UnityEngine.Object.DestroyImmediate(trackerObject);
        }
    }

    [Test]
    public void LatestMistakeReplacesThePreviousKeyForItsLevel()
    {
        Record("room2_level1", "room2_l1_acid:ethanol");
        Record("room2_level1", "room2_l1_acid:propanone");

        object snapshot = GetSnapshot("room2_level1");

        Assert.That(Read<int>(snapshot, "Count"), Is.EqualTo(2));
        Assert.That(
            Read<string>(snapshot, "MostRecentMistakeKey"),
            Is.EqualTo("room2_l1_acid:propanone"));
    }

    [Test]
    public void MistakesRemainIndependentBetweenLevels()
    {
        Record("room2_level1", "room2_l1_acid:ethanol");
        Record("room2_level2", "room2_l2_alcohol:phenol");

        object firstLevel = GetSnapshot("room2_level1");
        object secondLevel = GetSnapshot("room2_level2");

        Assert.That(Read<int>(firstLevel, "Count"), Is.EqualTo(1));
        Assert.That(
            Read<string>(firstLevel, "MostRecentMistakeKey"),
            Is.EqualTo("room2_l1_acid:ethanol"));
        Assert.That(Read<int>(secondLevel, "Count"), Is.EqualTo(1));
        Assert.That(
            Read<string>(secondLevel, "MostRecentMistakeKey"),
            Is.EqualTo("room2_l2_alcohol:phenol"));
    }

    [Test]
    public void EmptyLevelOrMistakeIsRejectedWithoutChangingState()
    {
        Assert.That(Record("", "room2_l1_acid:ethanol"), Is.False);
        Assert.That(Record("room2_level1", ""), Is.False);

        object snapshot = GetSnapshot("room2_level1");

        Assert.That(Read<int>(snapshot, "Count"), Is.Zero);
        Assert.That(
            Read<string>(snapshot, "MostRecentMistakeKey"),
            Is.Empty);
    }

    [Test]
    public void ANewTrackerStartsWithNoMistakes()
    {
        object snapshot = GetSnapshot("room2_level3");

        Assert.That(Read<int>(snapshot, "Count"), Is.Zero);
        Assert.That(
            Read<string>(snapshot, "MostRecentMistakeKey"),
            Is.Empty);
    }

    private bool Record(string levelId, string mistakeKey)
    {
        MethodInfo method = trackerType.GetMethod("RecordMistake");
        Assert.That(method, Is.Not.Null);
        return (bool)method.Invoke(tracker, new object[] { levelId, mistakeKey });
    }

    private object GetSnapshot(string levelId)
    {
        MethodInfo method = trackerType.GetMethod("GetSnapshot");
        Assert.That(method, Is.Not.Null);
        return method.Invoke(tracker, new object[] { levelId });
    }

    private static T Read<T>(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null);
        return (T)property.GetValue(target);
    }
}
