using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class ReactionDockQueryTests
{
    [Test]
    public void EachDockExposesOnlyOneValidRoleCartIndependently()
    {
        ReactionPuzzleDefinition definition = AssetDatabase.LoadAssetAtPath<
            ReactionPuzzleDefinition>(
            "Assets/EsterQuest/Data/Esterification/Room3Level2.asset");
        Assert.That(definition, Is.Not.Null);
        var zoneObject = new GameObject("DockQueryTest");
        var acidObject = new GameObject("AcidCart");
        var secondAcidObject = new GameObject("SecondAcidCart");
        var alcoholObject = new GameObject("AlcoholCart");
        try
        {
            ReactionCombinationZone zone =
                zoneObject.AddComponent<ReactionCombinationZone>();
            zone.Configure(definition);
            ReactionPushToken acid = Token(acidObject, "ethanoic_acid");
            ReactionPushToken secondAcid = Token(secondAcidObject,
                "propanoic_acid");
            ReactionPushToken alcohol = Token(alcoholObject, "ethanol");

            Assert.That(zone.TryGetSingleAcceptedDockComponent("acid", out _),
                Is.False);
            zone.SetDockOccupant("acid", acid, true);
            Assert.That(zone.TryGetSingleAcceptedDockComponent("acid",
                out string acidId), Is.True);
            Assert.That(acidId, Is.EqualTo("ethanoic_acid"));
            Assert.That(zone.TryGetSingleAcceptedDockComponent("alcohol", out _),
                Is.False, "acid parts do not wait for an alcohol cart");

            zone.SetDockOccupant("acid", secondAcid, true);
            Assert.That(zone.TryGetSingleAcceptedDockComponent("acid", out _),
                Is.False, "two carts cannot yield one unambiguous part set");
            zone.SetDockOccupant("acid", secondAcid, false);
            Assert.That(zone.TryGetSingleAcceptedDockComponent("acid", out _),
                Is.True);

            zone.SetDockOccupant("alcohol", acid, true);
            Assert.That(zone.TryGetSingleAcceptedDockComponent("alcohol", out _),
                Is.False, "wrong-role carts do not reveal alcohol parts");
            zone.SetDockOccupant("alcohol", acid, false);
            zone.SetDockOccupant("alcohol", alcohol, true);
            Assert.That(zone.TryGetSingleAcceptedDockComponent("alcohol",
                out string alcoholId), Is.True);
            Assert.That(alcoholId, Is.EqualTo("ethanol"));
            zone.SetDockOccupant("acid", acid, false);
            Assert.That(zone.TryGetSingleAcceptedDockComponent("acid", out _),
                Is.False);
            Assert.That(zone.TryGetSingleAcceptedDockComponent("alcohol", out _),
                Is.True, "clearing acid must preserve the alcohol tray");
        }
        finally
        {
            Object.DestroyImmediate(acidObject);
            Object.DestroyImmediate(secondAcidObject);
            Object.DestroyImmediate(alcoholObject);
            Object.DestroyImmediate(zoneObject);
        }
    }

    private static ReactionPushToken Token(GameObject target, string id)
    {
        ReactionPushToken token = target.AddComponent<ReactionPushToken>();
        var serialized = new SerializedObject(token);
        serialized.FindProperty("componentId").stringValue = id;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return token;
    }
}
