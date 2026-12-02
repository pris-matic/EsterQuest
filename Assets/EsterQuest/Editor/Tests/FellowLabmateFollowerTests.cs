using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class FellowLabmateFollowerTests
{
    private const BindingFlags PublicInstance =
        BindingFlags.Instance | BindingFlags.Public;
    private const BindingFlags PublicStatic =
        BindingFlags.Static | BindingFlags.Public;

    private Type followerType;

    [SetUp]
    public void FindFollowerType()
    {
        followerType = Type.GetType(
            "FellowLabmateFollower2D, Assembly-CSharp");
        Assert.That(
            followerType,
            Is.Not.Null,
            "Stage 2 requires FellowLabmateFollower2D.");
    }

    [Test]
    public void SelectsAPointTheRequestedPathDistanceBehindThePlayer()
    {
        MethodInfo select = followerType.GetMethod(
            "SelectTrailTarget",
            PublicStatic);
        Assert.That(select, Is.Not.Null);

        var trail = new List<Vector2>
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(2f, 1f)
        };

        Vector2 target = (Vector2)select.Invoke(
            null,
            new object[] { trail, 1.5f });

        Assert.That(target.x, Is.EqualTo(1f).Within(0.001f));
        Assert.That(target.y, Is.EqualTo(0.5f).Within(0.001f));
    }

    [Test]
    public void UsesTheOldestPointWhenTheRecordedTrailIsTooShort()
    {
        MethodInfo select = followerType.GetMethod(
            "SelectTrailTarget",
            PublicStatic);
        var trail = new List<Vector2>
        {
            new Vector2(4f, 2f),
            new Vector2(4.5f, 2f)
        };

        Vector2 target = (Vector2)select.Invoke(
            null,
            new object[] { trail, 2.2f });

        Assert.That(target, Is.EqualTo(trail[0]));
    }

    [Test]
    public void TraversalTargetsEachCornerBeforeTheFinalStandOffPoint()
    {
        MethodInfo select = followerType.GetMethod(
            "SelectNextTraversalTarget",
            PublicStatic,
            null,
            new[]
            {
                typeof(IReadOnlyList<Vector2>),
                typeof(Vector2),
                typeof(float),
                typeof(float)
            },
            null);
        Assert.That(select, Is.Not.Null);

        var trail = new List<Vector2>
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(2f, 1f)
        };

        Vector2 first = (Vector2)select.Invoke(
            null,
            new object[] { trail, Vector2.zero, 0.5f, 0.1f });
        Vector2 aroundCorner = (Vector2)select.Invoke(
            null,
            new object[] { trail, new Vector2(1f, 0f), 0.5f, 0.1f });

        Assert.That(first, Is.EqualTo(new Vector2(1f, 0f)));
        Assert.That(aroundCorner, Is.EqualTo(new Vector2(1f, 1f)));
        Assert.That(first, Is.Not.EqualTo(new Vector2(1.5f, 1f)),
            "The labmate must not steer directly across a bent route.");
    }

    [Test]
    public void TraversalProgressesPastRepeatedBreadcrumbPositions()
    {
        MethodInfo select = followerType.GetMethod(
            "SelectNextTraversalTarget",
            PublicStatic,
            null,
            new[]
            {
                typeof(IReadOnlyList<Vector2>),
                typeof(Vector2),
                typeof(float),
                typeof(float),
                typeof(int).MakeByRefType()
            },
            null);
        Assert.That(
            select,
            Is.Not.Null,
            "Traversal needs a persistent breadcrumb cursor.");

        var trail = new List<Vector2>
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 0f),
            new Vector2(0f, 1f),
            new Vector2(0f, 2f)
        };
        int traversalIndex = 0;

        Vector2 first = SelectWithProgress(
            select,
            trail,
            trail[0],
            0.5f,
            ref traversalIndex);
        Vector2 second = SelectWithProgress(
            select,
            trail,
            first,
            0.5f,
            ref traversalIndex);
        Vector2 third = SelectWithProgress(
            select,
            trail,
            second,
            0.5f,
            ref traversalIndex);

        Assert.That(first, Is.EqualTo(trail[1]));
        Assert.That(second, Is.EqualTo(trail[2]));
        Assert.That(third, Is.EqualTo(trail[3]),
            "Returning to the same position must advance to its later " +
            "breadcrumb occurrence instead of looping backward.");
    }

    [Test]
    public void TraversalKeepsTargetingTheFinalStandOffSegment()
    {
        MethodInfo select = followerType.GetMethod(
            "SelectNextTraversalTarget",
            PublicStatic,
            null,
            new[]
            {
                typeof(IReadOnlyList<Vector2>),
                typeof(Vector2),
                typeof(float),
                typeof(float),
                typeof(int).MakeByRefType()
            },
            null);
        Assert.That(select, Is.Not.Null);

        var trail = new List<Vector2>
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(2f, 0f)
        };
        int traversalIndex = 0;

        Vector2 fullWaypoint = SelectWithProgress(
            select,
            trail,
            trail[0],
            0.75f,
            ref traversalIndex);
        Vector2 standOff = SelectWithProgress(
            select,
            trail,
            fullWaypoint,
            0.75f,
            ref traversalIndex);
        Vector2 nextTick = SelectWithProgress(
            select,
            trail,
            new Vector2(1.1f, 0f),
            0.75f,
            ref traversalIndex);

        Assert.That(fullWaypoint, Is.EqualTo(trail[1]));
        Assert.That(standOff, Is.EqualTo(new Vector2(1.25f, 0f)));
        Assert.That(nextTick, Is.EqualTo(standOff),
            "Once the final segment begins, later ticks must not target " +
            "the previous full breadcrumb again.");
    }

    [Test]
    public void PausesOnlyForItsOwnActiveConversation()
    {
        MethodInfo shouldPause = followerType.GetMethod(
            "ShouldPauseForDialogue",
            PublicStatic);
        Assert.That(shouldPause, Is.Not.Null);

        var selfObject = new GameObject("Fellow labmate");
        var otherObject = new GameObject("Mentor");
        try
        {
            NpcInkInteractable self =
                selfObject.AddComponent<NpcInkInteractable>();
            NpcInkInteractable other =
                otherObject.AddComponent<NpcInkInteractable>();

            Assert.That(
                shouldPause.Invoke(
                    null,
                    new object[] { true, self, self }),
                Is.True);
            Assert.That(
                shouldPause.Invoke(
                    null,
                    new object[] { true, other, self }),
                Is.False);
            Assert.That(
                shouldPause.Invoke(
                    null,
                    new object[] { false, self, self }),
                Is.False);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(selfObject);
            UnityEngine.Object.DestroyImmediate(otherObject);
        }
    }

    [Test]
    public void KeepsOnlyTheConfiguredNumberOfBreadcrumbs()
    {
        var labmate = new GameObject("Fellow labmate");
        try
        {
            labmate.AddComponent<Rigidbody2D>();
            Component follower = labmate.AddComponent(followerType);
            MethodInfo configureTrail = followerType.GetMethod(
                "ConfigureTrail",
                PublicInstance);
            MethodInfo record = followerType.GetMethod(
                "RecordPlayerPosition",
                PublicInstance);
            PropertyInfo count = followerType.GetProperty(
                "RecordedPositionCount",
                PublicInstance);

            Assert.That(configureTrail, Is.Not.Null);
            Assert.That(record, Is.Not.Null);
            Assert.That(count, Is.Not.Null);

            configureTrail.Invoke(follower, new object[] { 0.1f, 3 });
            for (int index = 0; index < 5; index++)
            {
                record.Invoke(
                    follower,
                    new object[] { new Vector2(index, 0f) });
            }

            Assert.That((int)count.GetValue(follower), Is.EqualTo(3));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(labmate);
        }
    }

    private static Vector2 SelectWithProgress(
        MethodInfo select,
        IReadOnlyList<Vector2> trail,
        Vector2 position,
        float distanceBehind,
        ref int traversalIndex)
    {
        object[] arguments =
        {
            trail,
            position,
            distanceBehind,
            0.1f,
            traversalIndex
        };
        Vector2 target = (Vector2)select.Invoke(null, arguments);
        traversalIndex = (int)arguments[4];
        return target;
    }
}
