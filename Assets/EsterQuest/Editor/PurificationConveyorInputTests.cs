using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed class PurificationConveyorInputTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    private GameObject root;
    private PlayerInteractor2D interactor;
    private InteractionUI interactionUI;
    private GameObject messagePanel;
    private Keyboard keyboard;
    private object inputFixture;
    private MethodInfo press;
    private MethodInfo release;

    [SetUp]
    public void SetUp()
    {
        System.Type fixtureType = System.Type.GetType(
            "UnityEngine.InputSystem.InputTestFixture, Unity.InputSystem.TestFramework");
        Assert.That(fixtureType, Is.Not.Null);
        inputFixture = System.Activator.CreateInstance(fixtureType);
        fixtureType.GetMethod("Setup").Invoke(inputFixture, null);
        press = fixtureType.GetMethod("Press");
        release = fixtureType.GetMethod("Release");
        root = new GameObject("Conveyor input test");

        var uiObject = new GameObject("Interaction UI");
        uiObject.transform.SetParent(root.transform);
        interactionUI = uiObject.AddComponent<InteractionUI>();
        messagePanel = new GameObject("Legacy message panel");
        messagePanel.transform.SetParent(uiObject.transform);
        TMP_Text messageText = new GameObject("Message text").AddComponent<TextMeshPro>();
        messageText.transform.SetParent(messagePanel.transform);
        SetPrivate(interactionUI, "messagePanel", messagePanel);
        SetPrivate(interactionUI, "messageText", messageText);
        messagePanel.SetActive(false);

        var player = new GameObject("Player interaction trigger");
        player.transform.SetParent(root.transform);
        interactor = player.AddComponent<PlayerInteractor2D>();
        SetPrivate(interactor, "interactionUI", interactionUI);

        keyboard = InputSystem.AddDevice<Keyboard>();
        ReleaseE();
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
        inputFixture?.GetType().GetMethod("TearDown").Invoke(inputFixture, null);
    }

    [Test]
    public void EFromSelectorToAnotherSelectorRunsBothOnce()
    {
        ConveyorInputCountingInteractable first = AddControl("Feed selector", 0f);
        ConveyorInputCountingInteractable second = AddControl("Cooling outlet", 3f);

        PressE();
        interactor.transform.position = new Vector2(3f, 0f);
        PressE();

        Assert.That(first.InteractCount, Is.EqualTo(1));
        Assert.That(second.InteractCount, Is.EqualTo(1),
            "Changing focus must not spend E dismissing an invisible message.");
    }

    [Test]
    public void RepeatedEAtSelectorCyclesWithoutInvisibleDismissal()
    {
        ConveyorInputCountingInteractable selector = AddControl("Wash selector", 0f);

        PressE();
        PressE();

        Assert.That(selector.InteractCount, Is.EqualTo(2),
            "A world switch with no message should respond to every E press.");
    }

    [Test]
    public void LegacyMessageAtSameObjectStillDismisses()
    {
        ConveyorInputCountingInteractable note = AddControl("Wall note", 0f);
        note.ShowLegacyMessage = true;

        PressE();
        Assert.That(messagePanel.activeSelf, Is.True);
        PressE();

        Assert.That(note.InteractCount, Is.EqualTo(1));
        Assert.That(messagePanel.activeSelf, Is.False);
    }

    [Test]
    public void MessageFromPreviousObjectDoesNotConsumeNewSelectorPress()
    {
        ConveyorInputCountingInteractable note = AddControl("Wall note", 0f);
        note.ShowLegacyMessage = true;
        ConveyorInputCountingInteractable selector = AddControl("Filter outlet", 3f);

        PressE();
        Assert.That(messagePanel.activeSelf, Is.True);
        interactor.transform.position = new Vector2(3f, 0f);
        PressE();

        Assert.That(selector.InteractCount, Is.EqualTo(1));
        Assert.That(messagePanel.activeSelf, Is.False);
    }

    private ConveyorInputCountingInteractable AddControl(string name, float x)
    {
        var item = new GameObject(name);
        item.transform.SetParent(root.transform);
        item.transform.position = new Vector2(x, 0f);
        var control = item.AddComponent<ConveyorInputCountingInteractable>();
        var collider = item.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        typeof(PlayerInteractor2D).GetMethod("OnTriggerEnter2D", PrivateInstance)
            .Invoke(interactor, new object[] { collider });
        return control;
    }

    private void PressE()
    {
        press.Invoke(inputFixture, new object[] { keyboard.eKey, -1d, 0d, false });
        Assert.That(keyboard.eKey.wasPressedThisFrame, Is.True,
            "The injected keyboard press must be visible to the game update. " +
            "current=" + (Keyboard.current == keyboard) +
            ", isPressed=" + keyboard.eKey.isPressed +
            ", updated=" + keyboard.wasUpdatedThisFrame +
            ", mode=" + InputSystem.settings.updateMode);
        typeof(PlayerInteractor2D).GetMethod("Update", PrivateInstance)
            .Invoke(interactor, null);
        ReleaseE();
    }

    private void ReleaseE()
    {
        release.Invoke(inputFixture, new object[] { keyboard.eKey, -1d, 0d, false });
    }

    private static void SetPrivate(object target, string name, object value)
    {
        target.GetType().GetField(name, PrivateInstance).SetValue(target, value);
    }
}

public sealed class ConveyorInputCountingInteractable : InteractableObject
{
    public int InteractCount { get; private set; }
    public bool ShowLegacyMessage { get; set; }

    public override void Interact(InteractionUI interactionUI)
    {
        InteractCount++;
        if (ShowLegacyMessage) interactionUI.ShowMessage("A short wall note.");
    }
}
