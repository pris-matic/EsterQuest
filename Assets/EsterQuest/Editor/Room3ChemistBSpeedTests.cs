using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class Room3ChemistBSpeedTests
{
    [Test]
    public void RoomToRoomTravelUsesThreeQuartersOfSerializedSpeed()
    {
        var actor = new GameObject("Chemist B speed test");
        var points = new GameObject("Chemist B route");
        try
        {
            NpcInkInteractable npc = actor.AddComponent<NpcInkInteractable>();
            Room3ChemistBDirector director =
                actor.AddComponent<Room3ChemistBDirector>();
            Transform first = new GameObject("First table").transform;
            Transform second = new GameObject("Second table").transform;
            first.SetParent(points.transform);
            second.SetParent(points.transform);
            first.position = Vector3.zero;
            second.position = new Vector3(10f, 0f);
            director.Configure(npc, new[] { first, second },
                new[] { new ChemistTravelRoute { waypoints = new[] { first } },
                    new ChemistTravelRoute { waypoints = new[] { second } } });
            director.QueueAdvance(1);
            director.BeginQueuedTravelNow();

            typeof(Room3ChemistBDirector).GetMethod("AdvanceTravel",
                    BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(director, new object[] { 1f });

            Assert.That(actor.transform.position.x,
                Is.EqualTo(2.25f).Within(0.001f));
        }
        finally
        {
            Object.DestroyImmediate(actor);
            Object.DestroyImmediate(points);
        }
    }
}
