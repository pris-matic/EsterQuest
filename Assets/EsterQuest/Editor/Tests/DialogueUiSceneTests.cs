using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TMPro;

public class DialogueUiSceneTests
{
    private Scene bootstrap;
    private bool openedForTest;

    [SetUp]
    public void OpenBootstrap()
    {
        const string path = "Assets/EsterQuest/Scenes/Bootstrap.unity";
        bootstrap = SceneManager.GetSceneByPath(path);
        openedForTest = !bootstrap.IsValid() || !bootstrap.isLoaded;
        if (openedForTest)
        {
            bootstrap = EditorSceneManager.OpenScene(
                path, OpenSceneMode.Additive);
        }
    }

    [TearDown]
    public void CloseBootstrap()
    {
        if (openedForTest && bootstrap.IsValid() && bootstrap.isLoaded)
        {
            EditorSceneManager.CloseScene(bootstrap, true);
        }
    }

    [Test]
    public void PortraitAndConversationUseEqualFixedBoxesWithClippedText()
    {
        GameObject gameUi = Find("GameUI");
        Transform root = gameUi.transform.Find("DialogueRoot");
        Assert.That(root, Is.Not.Null,
            "The dialogue boxes need a shared screen-space root.");

        RectTransform portrait = root.Find("PortraitBox")
            .GetComponent<RectTransform>();
        RectTransform conversation = root.Find("DialogueBox")
            .GetComponent<RectTransform>();
        RectTransform viewport = conversation.Find("DialogueViewport")
            .GetComponent<RectTransform>();

        Assert.That(root.gameObject.activeSelf, Is.True);
        Assert.That(portrait.sizeDelta.y, Is.EqualTo(180f));
        Assert.That(conversation.sizeDelta.y, Is.EqualTo(180f));
        Assert.That(portrait.sizeDelta.x, Is.EqualTo(160f));
        Assert.That(viewport.GetComponent<RectMask2D>(), Is.Not.Null);
        RectTransform keyHint = conversation.Find("KeyHint")
            .GetComponent<RectTransform>();
        Assert.That(keyHint.anchorMax.y, Is.EqualTo(0f),
            "The key hint must stay in its own bottom footer.");
        Assert.That(keyHint.sizeDelta.y, Is.EqualTo(24f));
        Assert.That(conversation.GetComponentInChildren<ScrollRect>(true),
            Is.Null, "Dialogue scrolling must use arrow keys only.");
        Assert.That(conversation.Find("DialogueText"), Is.Null,
            "Story text belongs inside the clipped viewport.");
        Assert.That(viewport.Find("DialogueText"), Is.Not.Null);
        DialogueBoxUI controller = root.GetComponent<DialogueBoxUI>();
        Assert.That(controller, Is.Not.Null);
        PlayerInteractor2D playerInteractor = Find("Player")
            .GetComponentInChildren<PlayerInteractor2D>(true);
        Assert.That(playerInteractor, Is.Not.Null);
        Assert.That(typeof(DialogueBoxUI).GetField(
                "playerInteractor",
                BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(controller), Is.SameAs(playerInteractor),
            "The dialogue must disable the player's interaction prompt.");
        Assert.That(gameUi.GetComponentsInChildren<DialogueBoxUI>(true).Length,
            Is.EqualTo(1));
    }

    [Test]
    public void OverflowIsBoundedAndAReplyStartsAtTheTop()
    {
        GameObject canvasObject = new GameObject(
            "DialogueTestCanvas", typeof(RectTransform),
            typeof(Canvas));
        canvasObject.hideFlags = HideFlags.HideAndDontSave;
        GameObject dialogueClone = null;

        try
        {
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasObject.GetComponent<RectTransform>().sizeDelta =
                new Vector2(960f, 540f);

            Transform original = Find("GameUI")
                .transform.Find("DialogueRoot");
            dialogueClone = Object.Instantiate(
                original.gameObject, canvasObject.transform, false);
            dialogueClone.hideFlags = HideFlags.HideAndDontSave;

            DialogueBoxUI ui =
                dialogueClone.GetComponent<DialogueBoxUI>();
            SetField(ui, "playerController", null);
            SetField(ui, "playerInteractor", null);
            SetField(ui, "interactionUI", null);
            Invoke(ui, "Awake");

            string longText = string.Join("\n", new[] {
                "A chemist observes the sample carefully.",
                "They record what they see before drawing a conclusion.",
                "Different functional groups give different clues.",
                "They check the evidence again before choosing an answer.",
                "1. Ask about the goal",
                "2. Ask for a hint",
                "3. End the conversation"
            });
            ui.ShowControlledDialogue(
                longText, "Mentor", "Press 1-3 to choose");

            float maximum = ReadFloat(ui, "maxScroll");
            RectTransform testViewport = dialogueClone.transform
                .Find("DialogueBox/DialogueViewport")
                .GetComponent<RectTransform>();
            TMP_Text testText = dialogueClone.transform
                .Find("DialogueBox/DialogueViewport/DialogueText")
                .GetComponent<TMP_Text>();
            float preferred = testText.GetPreferredValues(
                longText,
                Mathf.Max(1f, testViewport.rect.width - 16f),
                10000f).y;
            Assert.That(maximum, Is.GreaterThan(0f),
                $"Long choices need a reachable lower section. " +
                $"open={ui.IsOpen}, canvas={canvasObject.GetComponent<RectTransform>().rect.size}, " +
                $"viewport={testViewport.rect.size}, " +
                $"textHeight={testText.rectTransform.rect.height}, " +
                $"preferred={preferred}");
            Assert.That(dialogueClone.transform.Find("PortraitBox")
                .gameObject.activeSelf, Is.True);
            TMP_Text hint = dialogueClone.transform
                .Find("DialogueBox/KeyHint").GetComponent<TMP_Text>();
            Assert.That(hint.text, Does.Contain("Up/Down scroll"));

            Keyboard keyboard = InputSystem.AddDevice<Keyboard>(
                "Stage1DialogueTestKeyboard");
            try
            {
                SetField(ui, "openedFrame", -1);
                InputSystem.QueueStateEvent(
                    keyboard, new KeyboardState(Key.DownArrow));
                InputSystem.Update();
                Invoke(ui, "Update");
                Assert.That(ReadFloat(ui, "scrollOffset"),
                    Is.GreaterThan(0f),
                    "Down Arrow must reveal the lower dialogue choices.");

                InputSystem.QueueStateEvent(
                    keyboard, new KeyboardState(Key.UpArrow));
                InputSystem.Update();
                Invoke(ui, "Update");
                Assert.That(ReadFloat(ui, "scrollOffset"),
                    Is.EqualTo(0f).Within(0.01f),
                    "Up Arrow must return to the start of the reply.");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }

            Invoke(ui, "SetScrollOffset", 100000f);
            Assert.That(ReadFloat(ui, "scrollOffset"),
                Is.EqualTo(maximum).Within(0.01f));
            RectTransform content = dialogueClone.transform
                .Find("DialogueBox/DialogueViewport/DialogueText")
                .GetComponent<RectTransform>();
            Assert.That(content.anchoredPosition.y,
                Is.EqualTo(maximum).Within(0.01f));

            ui.SetContent("A short reply.");
            Assert.That(ReadFloat(ui, "scrollOffset"), Is.EqualTo(0f));
            Assert.That(ReadFloat(ui, "maxScroll"), Is.EqualTo(0f));
            Assert.That(hint.text, Is.EqualTo("Press 1-3 to choose"));

            ui.ShowDialogue("An object description.");
            Assert.That(dialogueClone.transform.Find("PortraitBox")
                .gameObject.activeSelf, Is.False);
            Assert.That(dialogueClone.transform.Find("DialogueBox")
                .GetComponent<RectTransform>().sizeDelta.y,
                Is.EqualTo(180f));
            ui.HideDialogue();
        }
        finally
        {
            if (dialogueClone != null)
            {
                Object.DestroyImmediate(dialogueClone);
            }
            Object.DestroyImmediate(canvasObject);
        }
    }

    private static void SetField(
        object target, string name, object value)
    {
        typeof(DialogueBoxUI).GetField(
            name, BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(target, value);
    }

    private static float ReadFloat(DialogueBoxUI ui, string name)
    {
        return (float)typeof(DialogueBoxUI).GetField(
            name, BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(ui);
    }

    private static void Invoke(
        DialogueBoxUI ui, string name, params object[] args)
    {
        typeof(DialogueBoxUI).GetMethod(
            name, BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(ui, args);
    }

    private GameObject Find(string objectName)
    {
        foreach (GameObject sceneRoot in bootstrap.GetRootGameObjects())
        {
            foreach (Transform child in
                sceneRoot.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == objectName)
                {
                    return child.gameObject;
                }
            }
        }

        Assert.Fail($"Bootstrap is missing {objectName}.");
        return null;
    }
}
