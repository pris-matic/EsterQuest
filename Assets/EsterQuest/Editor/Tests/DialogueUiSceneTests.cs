using System.Reflection;
using NUnit.Framework;
using UnityEditor;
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
    public void SavedDialogueHasCompactFramesAndASeparateFooter()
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
        Assert.That(portrait.sizeDelta.y, Is.LessThanOrEqualTo(72f));
        Assert.That(portrait.sizeDelta.x, Is.EqualTo(portrait.sizeDelta.y));
        Assert.That(conversation.sizeDelta.y, Is.LessThanOrEqualTo(80f));
        Assert.That(viewport.rect.height, Is.GreaterThanOrEqualTo(54f),
            "The compact box should have room for four GNF lines.");
        Assert.That(conversation.GetComponent<Image>().sprite, Is.Not.Null);
        Assert.That(portrait.GetComponent<Image>().sprite, Is.Not.Null);
        Assert.That(conversation.Find("DialogueInterior")
            .GetComponent<Image>().color.a, Is.EqualTo(1f));
        RectTransform portraitInterior = portrait.Find("PortraitInterior")
            .GetComponent<RectTransform>();
        Assert.That(portraitInterior.rect.width, Is.GreaterThan(50f));
        Assert.That(portraitInterior.GetComponent<Image>().color,
            Is.EqualTo(Color.white),
            "Opaque white portrait backgrounds should blend into the frame.");
        Assert.That(viewport.GetComponent<RectMask2D>(), Is.Not.Null);
        RectTransform keyHint = conversation.Find("KeyHint")
            .GetComponent<RectTransform>();
        Assert.That(keyHint.anchorMax.y, Is.EqualTo(0f),
            "The key hint must stay in its own bottom footer.");
        Assert.That(keyHint.anchoredPosition.y + keyHint.rect.height,
            Is.LessThanOrEqualTo(viewport.offsetMin.y),
            "The footer must stay clear of the body viewport.");
        Assert.That(conversation.GetComponentInChildren<ScrollRect>(true),
            Is.Null, "Dialogue scrolling should use the existing text offset.");
        Assert.That(conversation.Find("DialogueText"), Is.Null,
            "Story text belongs inside the clipped viewport.");
        TMP_FontAsset gameFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Nytrock/Global Nytrock Font/TMP/GNF.asset");
        Assert.That(gameFont, Is.Not.Null);
        TMP_Text storyText = viewport.Find("DialogueText").GetComponent<TMP_Text>();
        Assert.That(storyText.font, Is.EqualTo(gameFont));
        Assert.That(storyText.fontSharedMaterial, Is.EqualTo(gameFont.material));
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
    public void SavedDialogueHasEveryAvailablePortraitExpression()
    {
        DialogueBoxUI controller = Find("GameUI").transform
            .Find("DialogueRoot").GetComponent<DialogueBoxUI>();
        foreach (string field in new[] {
            "playerThinkingPortrait", "playerHappyPortrait",
            "mentorThinkingPortrait", "mentorHappyPortrait",
            "labmateThinkingPortrait", "labmateHappyPortrait",
            "seniorChemistAHappyPortrait", "seniorChemistBHappyPortrait",
            "seniorChemistCHappyPortrait"
        })
        {
            FieldInfo slot = typeof(DialogueBoxUI).GetField(field,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(slot, Is.Not.Null, field + " slot is missing");
            Assert.That(slot.GetValue(controller), Is.InstanceOf<Sprite>(),
                field + " is not connected in the saved scene");
        }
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
                "A second reading may change their first interpretation.",
                "They compare the sample with a known reference.",
                "Then they record what still needs checking."
            });
            ui.ShowControlledDialogue(
                longText, "Mentor", "Press 1-3 to choose",
                new[] { "Ask about the goal", "Ask for a hint",
                    "End the conversation" });

            float maximum = ReadFloat(ui, "maxScroll");
            RectTransform testViewport = dialogueClone.transform
                .Find("DialogueBox/DialogueViewport")
                .GetComponent<RectTransform>();
            TMP_Text testText = dialogueClone.transform
                .Find("DialogueBox/DialogueViewport/DialogueText")
                .GetComponent<TMP_Text>();
            float preferred = testText.GetPreferredValues(
                longText,
                Mathf.Max(1f, testText.rectTransform.rect.width),
                10000f).y;
            Assert.That(maximum, Is.GreaterThan(0f),
                $"Long replies need a reachable lower section. " +
                $"open={ui.IsOpen}, canvas={canvasObject.GetComponent<RectTransform>().rect.size}, " +
                $"viewport={testViewport.rect.size}, " +
                $"textHeight={testText.rectTransform.rect.height}, " +
                $"preferred={preferred}");
            Assert.That(dialogueClone.transform.Find("PortraitBox")
                .gameObject.activeSelf, Is.True);
            TMP_Text hint = dialogueClone.transform
                .Find("DialogueBox/KeyHint").GetComponent<TMP_Text>();
            Assert.That(hint.text, Does.Contain("Up/Down or Wheel scroll"));
            Assert.That(dialogueClone.transform.Find("ChoicePanel")
                .gameObject.activeSelf, Is.True);
            Assert.That(testText.text, Does.Not.Contain("1. Ask about the goal"));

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
                    "Down Arrow must reveal the lower spoken reply.");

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
            testText.ForceMeshUpdate();
            TMP_LineInfo lastLine = testText.textInfo.lineInfo[
                testText.textInfo.lineCount - 1];
            float lastLineBottom = testViewport.InverseTransformPoint(
                content.TransformPoint(new Vector3(0f, lastLine.descender))).y;
            Assert.That(lastLineBottom,
                Is.GreaterThanOrEqualTo(testViewport.rect.yMin - 0.05f),
                "Scrolling to the end should reveal the whole final line.");

            ui.SetContent("A short reply.");
            Assert.That(ReadFloat(ui, "scrollOffset"), Is.EqualTo(0f));
            Assert.That(ReadFloat(ui, "maxScroll"), Is.EqualTo(0f));
            Assert.That(hint.text, Is.EqualTo("Press 1-3 to choose"));

            ui.ShowDialogue("An object description.");
            Assert.That(dialogueClone.transform.Find("PortraitBox")
                .gameObject.activeSelf, Is.False);
            RectTransform plainDialogue = dialogueClone.transform.Find("DialogueBox")
                .GetComponent<RectTransform>();
            Assert.That(plainDialogue.rect.width, Is.EqualTo(
                dialogueClone.GetComponent<RectTransform>().rect.width));
            Assert.That(plainDialogue.rect.height, Is.LessThanOrEqualTo(80f));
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

    [Test]
    public void MouseWheelScrollsLongDialogueWithoutAKeyboardAndClampsAtBothEnds()
    {
        GameObject canvasObject;
        GameObject dialogueClone;
        DialogueBoxUI ui = CreateTestDialogue(
            out canvasObject, out dialogueClone);
        object inputFixture = CreateInputFixture();
        Mouse mouse = InputSystem.AddDevice<Mouse>(
            "DialogueWheelTestMouse");
        Keyboard previousKeyboard = Keyboard.current;

        try
        {
            ui.ShowControlledDialogue(LongDialogue(),
                "Mentor", "Press 1-3 to choose");
            float maximum = ReadFloat(ui, "maxScroll");
            Assert.That(maximum, Is.GreaterThan(32f));
            TMP_Text hint = dialogueClone.transform
                .Find("DialogueBox/KeyHint").GetComponent<TMP_Text>();
            Assert.That(hint.text, Does.Contain("Up/Down"));
            Assert.That(hint.text, Does.Contain("Wheel"));
            Assert.That(hint.text, Does.Contain("Press 1-3 to choose"));

            SetField(ui, "openedFrame", -1);
            ScrollWithoutKeyboard(mouse, ui, -1f);
            Assert.That(ReadFloat(ui, "scrollOffset"),
                Is.EqualTo(32f).Within(0.01f));
            RectTransform content = dialogueClone.transform
                .Find("DialogueBox/DialogueViewport/DialogueText")
                .GetComponent<RectTransform>();
            Assert.That(content.anchoredPosition.y,
                Is.EqualTo(32f).Within(0.01f));

            ScrollWithoutKeyboard(mouse, ui, 1f);
            Assert.That(ReadFloat(ui, "scrollOffset"),
                Is.EqualTo(0f).Within(0.01f));

            ScrollWithoutKeyboard(mouse, ui, -120f);
            Assert.That(ReadFloat(ui, "scrollOffset"),
                Is.EqualTo(32f).Within(0.01f));
            ScrollWithoutKeyboard(mouse, ui, 120f);
            Assert.That(ReadFloat(ui, "scrollOffset"),
                Is.EqualTo(0f).Within(0.01f));

            ScrollWithoutKeyboard(mouse, ui, -120000f);
            Assert.That(ReadFloat(ui, "scrollOffset"),
                Is.EqualTo(maximum).Within(0.01f));
            ScrollWithoutKeyboard(mouse, ui, 120000f);
            Assert.That(ReadFloat(ui, "scrollOffset"),
                Is.EqualTo(0f).Within(0.01f));
        }
        finally
        {
            SetKeyboardCurrent(previousKeyboard);
            InputSystem.RemoveDevice(mouse);
            DestroyInputFixture(inputFixture);
            DestroyTestDialogue(canvasObject, dialogueClone);
        }
    }

    [Test]
    public void WheelDoesNotMoveDialogueOnOpeningFrameWhenClosedOrWhenShort()
    {
        GameObject canvasObject;
        GameObject dialogueClone;
        DialogueBoxUI ui = CreateTestDialogue(
            out canvasObject, out dialogueClone);
        Mouse mouse = InputSystem.AddDevice<Mouse>(
            "DialogueGuardTestMouse");

        try
        {
            ui.ShowControlledDialogue(LongDialogue(),
                "Mentor", "Press 1-3 to choose");
            Assert.That(ReadFloat(ui, "maxScroll"), Is.GreaterThan(0f));
            InputSystem.QueueDeltaStateEvent(
                mouse.scroll, new Vector2(0f, -120f));
            InputSystem.Update();
            SetField(ui, "openedFrame", Time.frameCount);
            Invoke(ui, "Update");
            Assert.That(ReadFloat(ui, "scrollOffset"), Is.EqualTo(0f),
                "Input on the opening frame must not scroll text.");

            SetField(ui, "openedFrame", -1);
            ui.HideDialogue();
            Scroll(mouse, ui, -120f);
            Assert.That(ReadFloat(ui, "scrollOffset"), Is.EqualTo(0f),
                "A closed dialogue must ignore wheel input.");

            ui.ShowControlledDialogue("A short reply.",
                "Mentor", "Press 1-3 to choose");
            SetField(ui, "openedFrame", -1);
            Scroll(mouse, ui, -120f);
            Assert.That(ReadFloat(ui, "scrollOffset"), Is.EqualTo(0f));
            Assert.That(ReadFloat(ui, "maxScroll"), Is.EqualTo(0f));
            TMP_Text hint = dialogueClone.transform
                .Find("DialogueBox/KeyHint").GetComponent<TMP_Text>();
            Assert.That(hint.text, Is.EqualTo("Press 1-3 to choose"));
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            DestroyTestDialogue(canvasObject, dialogueClone);
        }
    }

    [Test]
    public void ArrowAndNumberChoiceKeysStillWorkAfterWheelScrolling()
    {
        GameObject canvasObject;
        GameObject dialogueClone;
        DialogueBoxUI ui = CreateTestDialogue(
            out canvasObject, out dialogueClone);
        object inputFixture = CreateInputFixture();
        Mouse mouse = InputSystem.AddDevice<Mouse>(
            "DialogueCoexistenceTestMouse");
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>(
            "DialogueCoexistenceTestKeyboard");

        try
        {
            ui.ShowControlledDialogue(LongDialogue(),
                "Mentor", "Press 1-3 to choose");
            SetField(ui, "openedFrame", -1);
            Scroll(mouse, ui, -120f);
            Assert.That(ReadFloat(ui, "scrollOffset"),
                Is.EqualTo(32f).Within(0.01f));

            PressKey(inputFixture, keyboard, Key.UpArrow);
            Invoke(ui, "Update");
            Assert.That(ReadFloat(ui, "scrollOffset"),
                Is.EqualTo(0f).Within(0.01f));
            ReleaseKey(inputFixture, keyboard, Key.UpArrow);

            int selectedChoice = -1;
            ui.ChoiceSelected += index => selectedChoice = index;
            PressKey(inputFixture, keyboard, Key.Digit2);
            Invoke(ui, "Update");
            Assert.That(selectedChoice, Is.EqualTo(1));
            ReleaseKey(inputFixture, keyboard, Key.Digit2);

            PressKey(inputFixture, keyboard, Key.Numpad3);
            Invoke(ui, "Update");
            Assert.That(selectedChoice, Is.EqualTo(2));
            ReleaseKey(inputFixture, keyboard, Key.Numpad3);

            PressKey(inputFixture, keyboard, Key.DownArrow);
            Invoke(ui, "Update");
            Assert.That(ReadFloat(ui, "scrollOffset"),
                Is.EqualTo(32f).Within(0.01f));
            ReleaseKey(inputFixture, keyboard, Key.DownArrow);

            int advances = 0;
            ui.AdvanceRequested += () => advances++;
            PressKey(inputFixture, keyboard, Key.E);
            Invoke(ui, "Update");
            Assert.That(advances, Is.EqualTo(1));
            ReleaseKey(inputFixture, keyboard, Key.E);

            PressKey(inputFixture, keyboard, Key.Escape);
            Invoke(ui, "Update");
            Assert.That(ui.IsOpen, Is.False);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            DestroyInputFixture(inputFixture);
            DestroyTestDialogue(canvasObject, dialogueClone);
        }
    }

    [TestCase(Key.Digit1)]
    [TestCase(Key.E)]
    public void ChoiceOrAdvanceWithWheelLeavesReplacementPageAtTop(
        Key activationKey)
    {
        GameObject canvasObject;
        GameObject dialogueClone;
        DialogueBoxUI ui = CreateTestDialogue(
            out canvasObject, out dialogueClone);
        object inputFixture = CreateInputFixture();
        Mouse mouse = InputSystem.AddDevice<Mouse>(
            "DialoguePageChangeTestMouse");
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>(
            "DialoguePageChangeTestKeyboard");

        try
        {
            ui.ShowControlledDialogue(LongDialogue(),
                "Mentor", "Press 1 to choose or E to continue");
            Assert.That(ReadFloat(ui, "maxScroll"), Is.GreaterThan(32f));
            SetField(ui, "openedFrame", -1);

            int pageChanges = 0;
            ui.ChoiceSelected += _ =>
            {
                pageChanges++;
                ui.ShowControlledDialogue(LongDialogue(),
                    "Mentor", "Press E to continue");
            };
            ui.AdvanceRequested += () =>
            {
                pageChanges++;
                ui.ShowControlledDialogue(LongDialogue(),
                    "Mentor", "Press E to continue");
            };

            InputSystem.QueueDeltaStateEvent(
                mouse.scroll, new Vector2(0f, -120f));
            PressKey(inputFixture, keyboard, activationKey);
            Invoke(ui, "Update");

            Assert.That(pageChanges, Is.EqualTo(1));
            Assert.That(ReadFloat(ui, "maxScroll"), Is.GreaterThan(32f));
            Assert.That(ReadFloat(ui, "scrollOffset"), Is.EqualTo(0f),
                "Input for the previous page must not scroll its replacement.");
            RectTransform content = dialogueClone.transform
                .Find("DialogueBox/DialogueViewport/DialogueText")
                .GetComponent<RectTransform>();
            Assert.That(content.anchoredPosition.y, Is.EqualTo(0f));
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            DestroyInputFixture(inputFixture);
            DestroyTestDialogue(canvasObject, dialogueClone);
        }
    }

    private DialogueBoxUI CreateTestDialogue(
        out GameObject canvasObject, out GameObject dialogueClone)
    {
        canvasObject = new GameObject(
            "DialogueTestCanvas", typeof(RectTransform), typeof(Canvas));
        canvasObject.hideFlags = HideFlags.HideAndDontSave;
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObject.GetComponent<RectTransform>().sizeDelta =
            new Vector2(960f, 540f);

        Transform original = Find("GameUI").transform.Find("DialogueRoot");
        dialogueClone = Object.Instantiate(
            original.gameObject, canvasObject.transform, false);
        dialogueClone.hideFlags = HideFlags.HideAndDontSave;
        DialogueBoxUI ui = dialogueClone.GetComponent<DialogueBoxUI>();
        SetField(ui, "playerController", null);
        SetField(ui, "playerInteractor", null);
        SetField(ui, "interactionUI", null);
        Invoke(ui, "Awake");
        return ui;
    }

    private static void DestroyTestDialogue(
        GameObject canvasObject, GameObject dialogueClone)
    {
        Object.DestroyImmediate(dialogueClone);
        Object.DestroyImmediate(canvasObject);
    }

    private static string LongDialogue()
    {
        return string.Join("\n", new[] {
            "A chemist observes the sample carefully.",
            "They record what they see before drawing a conclusion.",
            "Different functional groups give different clues.",
            "They check the evidence again before choosing an answer.",
            "The group checks whether every observation fits.",
            "They discuss another possible explanation.",
            "A careful comparison can resolve the uncertainty.",
            "1. Ask about the goal",
            "2. Ask for a hint",
            "3. End the conversation"
        });
    }

    private static void Scroll(Mouse mouse, DialogueBoxUI ui, float amount)
    {
        InputSystem.QueueDeltaStateEvent(
            mouse.scroll, new Vector2(0f, amount));
        InputSystem.Update();
        Invoke(ui, "Update");
    }

    private static void ScrollWithoutKeyboard(
        Mouse mouse, DialogueBoxUI ui, float amount)
    {
        InputSystem.QueueDeltaStateEvent(
            mouse.scroll, new Vector2(0f, amount));
        InputSystem.Update();
        SetKeyboardCurrent(null);
        Assert.That(Keyboard.current, Is.Null);
        Invoke(ui, "Update");
    }

    private static void SetKeyboardCurrent(Keyboard keyboard)
    {
        typeof(Keyboard).GetProperty("current")
            .GetSetMethod(true).Invoke(null, new object[] { keyboard });
    }

    private static object CreateInputFixture()
    {
        System.Type type = System.Type.GetType(
            "UnityEngine.InputSystem.InputTestFixture, Unity.InputSystem.TestFramework");
        Assert.That(type, Is.Not.Null);
        object fixture = System.Activator.CreateInstance(type);
        type.GetMethod("Setup").Invoke(fixture, null);
        return fixture;
    }

    private static void DestroyInputFixture(object fixture)
    {
        fixture?.GetType().GetMethod("TearDown").Invoke(fixture, null);
    }

    private static void PressKey(object fixture, Keyboard keyboard, Key key)
    {
        fixture.GetType().GetMethod("Press").Invoke(fixture,
            new object[] { keyboard[key], -1d, 0d, false });
    }

    private static void ReleaseKey(object fixture, Keyboard keyboard, Key key)
    {
        fixture.GetType().GetMethod("Release").Invoke(fixture,
            new object[] { keyboard[key], -1d, 0d, false });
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
