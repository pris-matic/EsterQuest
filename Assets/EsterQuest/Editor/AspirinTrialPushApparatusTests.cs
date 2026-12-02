using NUnit.Framework;
using UnityEngine;

public sealed class AspirinTrialPushApparatusTests
{
    private GameObject root;

    [SetUp]
    public void Open() => root = new GameObject("Room 6 rig test");

    [TearDown]
    public void Close() => Object.DestroyImmediate(root);

    [Test]
    public void VesselRemainsLooseUntilBathIsInstalledThenBothSnapAndReset()
    {
        AspirinTrialController2D owner = Child("Trial").AddComponent<AspirinTrialController2D>();
        Transform support = Child("Support").transform;
        support.position = new Vector2(2f, 0f);
        Transform target = Child("Vessel target").transform;
        target.position = support.position;
        BoxCollider2D bounds = Child("Rig bounds").AddComponent<BoxCollider2D>();
        bounds.isTrigger = true;
        bounds.size = new Vector2(12f, 8f);
        AspirinTrialPushApparatus2D bath = Piece("Bath", owner,
            AspirinTrialApparatusKind.Bath, support, bounds);
        AspirinTrialPushApparatus2D vessel = Piece("Vessel", owner,
            AspirinTrialApparatusKind.Vessel, target, bounds);

        vessel.transform.position = target.position;
        vessel.GetComponent<Rigidbody2D>().position = target.position;
        Assert.That(vessel.AttemptDock(), Is.EqualTo(AspirinTrialApparatusDockResult.BathMissing));
        Assert.That(vessel.GetComponent<BoxCollider2D>().enabled, Is.True);
        Assert.That(vessel.transform.position.x, Is.EqualTo(0f).Within(0.01f),
            "An early vessel must not obstruct the bath support.");
        Assert.That(owner.State.VesselPlaced, Is.False);
        Assert.That(bath.AttemptDock(), Is.EqualTo(AspirinTrialApparatusDockResult.Installed));
        Assert.That(owner.State.BathPlaced, Is.True);
        Assert.That(bath.GetComponent<BoxCollider2D>().enabled, Is.False);
        Assert.That(vessel.AttemptDock(), Is.EqualTo(AspirinTrialApparatusDockResult.Installed));
        Assert.That(owner.State.VesselPlaced, Is.True);
        Assert.That(vessel.GetComponent<BoxCollider2D>().enabled, Is.False);

        bath.Configure(owner, AspirinTrialApparatusKind.Bath, support,
            bounds, 2.2f, null);
        owner.State.ResetRig();
        bath.ResetToHome();
        vessel.ResetToHome();
        Assert.That(bath.GetComponent<BoxCollider2D>().enabled, Is.True);
        Assert.That(vessel.GetComponent<BoxCollider2D>().enabled, Is.True);
        Assert.That(bath.transform.position.x, Is.EqualTo(0f).Within(0.01f));
    }

    private AspirinTrialPushApparatus2D Piece(string name,
        AspirinTrialController2D owner, AspirinTrialApparatusKind kind,
        Transform target, Collider2D bounds)
    {
        GameObject item = Child(name);
        item.transform.position = Vector2.zero;
        item.AddComponent<BoxCollider2D>();
        item.AddComponent<Rigidbody2D>();
        item.AddComponent<PushableObject>();
        return item.AddComponent<AspirinTrialPushApparatus2D>()
            .Configure(owner, kind, target, bounds, 2.2f, null);
    }

    private GameObject Child(string name)
    {
        var item = new GameObject(name);
        item.transform.SetParent(root.transform, false);
        return item;
    }
}
