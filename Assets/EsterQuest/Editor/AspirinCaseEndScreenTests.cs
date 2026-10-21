using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class AspirinCaseEndScreenTests
{
    private GameObject root;
    private GameObject panel;
    private PlayerController player;
    private PlayerInteractor2D interactor;
    private AspirinCaseNarrative2D narrative;
    private AspirinCaseEndScreen2D ending;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Room 6 ending fixture");
        GameObject playerObject = new GameObject("Player");
        playerObject.transform.SetParent(root.transform);
        playerObject.AddComponent<Rigidbody2D>();
        player = playerObject.AddComponent<PlayerController>();
        Invoke(player, "Awake");
        GameObject interactionZone = new GameObject("InteractionZone");
        interactionZone.transform.SetParent(playerObject.transform);
        interactor = interactionZone.AddComponent<PlayerInteractor2D>();

        narrative = new GameObject("Narrative").AddComponent<AspirinCaseNarrative2D>();
        narrative.transform.SetParent(root.transform);
        panel = new GameObject("Ending panel");
        panel.transform.SetParent(root.transform);
        ending = new GameObject("Ending director").AddComponent<AspirinCaseEndScreen2D>();
        ending.transform.SetParent(root.transform);
        ending.Configure(narrative, panel);
        ending.ConfigurePlayer(player, interactor);
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
    }

    [Test]
    public void SuccessDialogueEndShowsOnce()
    {
        Invoke(narrative, "FinishSuccessDialogue");
        Assert.That(ending.IsVisible, Is.True);
        Assert.That(panel.activeSelf, Is.True);
        Assert.That(player.IsMovementLocked, Is.True);
        Assert.That(interactor.IsInteractionLocked, Is.True);

        ending.Hide();
        Invoke(narrative, "FinishSuccessDialogue");
        Assert.That(ending.IsVisible, Is.False);
        Assert.That(panel.activeSelf, Is.False);
    }

    [Test]
    public void InterruptedSuccessDialogueStillShowsEnding()
    {
        // The narrative finishes its accepted conversation on DialogueEnded
        // regardless of whether Ink reached the final line.
        SetField(narrative, "successDialoguePending", true);
        Invoke(narrative, "OnDialogueEnded");
        Assert.That(ending.IsVisible, Is.True);
        Assert.That(player.IsMovementLocked, Is.True);
    }

    [Test]
    public void DismissalRestoresMovementAndInteractionWithoutRetrigger()
    {
        ending.ShowOnce();
        ending.Hide();
        Assert.That(ending.IsVisible, Is.False);
        Assert.That(player.IsMovementLocked, Is.False);
        Assert.That(interactor.IsInteractionLocked, Is.False);
        Assert.That(GetField<int>(interactor, "suppressInteractionFrame"),
            Is.EqualTo(Time.frameCount));
        ending.ShowOnce();
        Assert.That(ending.IsVisible, Is.False);
    }

    [Test]
    public void RevisitOrRepeatedReviewDoesNotReopenEnding()
    {
        ending.ShowOnce();
        ending.Hide();
        ending.enabled = false;
        ending.enabled = true;
        Invoke(narrative, "FinishSuccessDialogue");
        Assert.That(ending.IsVisible, Is.False);
        Assert.That(player.IsMovementLocked, Is.False);
        Assert.That(interactor.IsInteractionLocked, Is.False);
    }

    [Test]
    public void DisablingWhileOpenReleasesBothLocks()
    {
        ending.ShowOnce();
        ending.enabled = false;
        // EditMode does not dispatch MonoBehaviour lifecycle callbacks for
        // this non-ExecuteAlways component; exercise the runtime callback.
        Invoke(ending, "OnDisable");
        Assert.That(panel.activeSelf, Is.False);
        Assert.That(player.IsMovementLocked, Is.False);
        Assert.That(interactor.IsInteractionLocked, Is.False);
    }

    private static void Invoke(object target, string method)
    {
        target.GetType().GetMethod(method,
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    }

    private static void SetField(object target, string field, object value)
    {
        target.GetType().GetField(field,
            BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }

    private static T GetField<T>(object target, string field)
    {
        return (T)target.GetType().GetField(field,
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }
}
