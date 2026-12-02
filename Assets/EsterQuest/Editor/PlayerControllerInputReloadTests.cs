using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class PlayerControllerInputReloadTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    [Test]
    public void ReenabledControllerReadsInputWhenRuntimeControlsWereLost()
    {
        // A script reload can restore the component without calling Awake again.
        // An inactive fixture lets us invoke that OnEnable -> Update path directly.
        var player = new GameObject("Player input reload fixture");
        player.SetActive(false);
        var controller = player.AddComponent<PlayerController>();
        var onEnable = typeof(PlayerController).GetMethod("OnEnable", PrivateInstance);
        var onDisable = typeof(PlayerController).GetMethod("OnDisable", PrivateInstance);
        var update = typeof(PlayerController).GetMethod("Update", PrivateInstance);
        var controlsField = typeof(PlayerController).GetField("playerControls", PrivateInstance);

        try
        {
            Assert.That(onEnable, Is.Not.Null);
            Assert.That(update, Is.Not.Null);
            Assert.That(controlsField, Is.Not.Null);

            onEnable.Invoke(controller, null);
            Assert.DoesNotThrow(() => update.Invoke(controller, null));
            var controls = (PlayerControls)controlsField.GetValue(controller);
            Assert.That(controls.Movement.Move.enabled, Is.True);
            Assert.That(controller.MovementInput, Is.EqualTo(Vector2.zero));
        }
        finally
        {
            onDisable?.Invoke(controller, null);
            var controls = (PlayerControls)controlsField?.GetValue(controller);
            if (controls != null)
                Object.DestroyImmediate(controls.asset);
            Object.DestroyImmediate(player);
        }
    }
}
