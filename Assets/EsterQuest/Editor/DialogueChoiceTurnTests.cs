using System;
using System.IO;
using System.Reflection;
using Ink.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public sealed class DialogueChoiceTurnTests
{
    private GameObject canvasObject;
    private GameObject dialogueRoot;
    private GameObject inkObject;
    private DialogueBoxUI ui;
    private InkDialogueController ink;
    private TMP_Text spokenText;

    [SetUp]
    public void SetUp()
    {
        canvasObject = new GameObject("Canvas", typeof(RectTransform),
            typeof(Canvas));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObject.GetComponent<RectTransform>().sizeDelta =
            new Vector2(640f, 360f);

        dialogueRoot = new GameObject("DialogueRoot", typeof(RectTransform));
        dialogueRoot.transform.SetParent(canvasObject.transform, false);
        dialogueRoot.SetActive(false);
        RectTransform conversation = Rect(dialogueRoot.transform, "DialogueBox");
        conversation.gameObject.AddComponent<Image>();
        RectTransform viewport = Rect(conversation, "DialogueViewport");
        spokenText = Text(viewport, "DialogueText");
        spokenText.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Nytrock/Global Nytrock Font/TMP/GNF.asset");
        spokenText.alignment = TextAlignmentOptions.TopLeft;
        TMP_Text hint = Text(conversation, "KeyHint");
        RectTransform portrait = Rect(dialogueRoot.transform, "PortraitBox");
        RectTransform interior = Rect(portrait, "PortraitInterior");
        TMP_Text label = Text(interior, "Speaker_Name");

        ui = dialogueRoot.AddComponent<DialogueBoxUI>();
        SetField(ui, "dialoguePanel", conversation.gameObject);
        SetField(ui, "dialogueText", spokenText);
        SetField(ui, "portraitPanel", portrait.gameObject);
        SetField(ui, "portraitLabel", label);
        SetField(ui, "dialogueViewport", viewport);
        SetField(ui, "dialogueHint", hint);
        SetField(ui, "playerPortrait", Portrait("mcNeutral.png"));
        SetField(ui, "mentorPortrait", Portrait("mentorNeutral.png"));
        SetFieldIfPresent(ui, "playerThinkingPortrait", Portrait("mcThinking.png"));
        SetFieldIfPresent(ui, "playerHappyPortrait", Portrait("mcHappy.png"));
        SetFieldIfPresent(ui, "mentorThinkingPortrait", Portrait("mentorThinking.png"));
        SetFieldIfPresent(ui, "mentorHappyPortrait", Portrait("mentorHappy.png"));
        SetField(ui, "labmatePortrait", Portrait("labmateNeutral.png"));
        SetFieldIfPresent(ui, "labmateThinkingPortrait", Portrait("labmateThinking.png"));
        SetFieldIfPresent(ui, "labmateHappyPortrait", Portrait("labmateHappy.png"));
        SetField(ui, "seniorChemistCPortrait", Portrait("seniorChemistCNeutral.png"));
        SetFieldIfPresent(ui, "seniorChemistCHappyPortrait", Portrait("seniorChemistCHappy.png"));
        SetFieldIfPresent(ui, "seniorChemistDPortrait", Portrait("SeniorChemistDNeutral.png"));
        SetFieldIfPresent(ui, "seniorChemistDHappyPortrait", Portrait("SeniorChemistDHappy.png"));
        dialogueRoot.SetActive(true);
        if (DialogueBoxUI.Instance != ui) Invoke(ui, "Awake");

        inkObject = new GameObject("InkDialogueController");
        inkObject.SetActive(false);
        ink = inkObject.AddComponent<InkDialogueController>();
        SetField(ink, "inkJsonAsset", new TextAsset(File.ReadAllText(
            "Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.json")));
        inkObject.SetActive(true);
        if (InkDialogueController.Instance != ink) Invoke(ink, "Awake");
    }

    [TearDown]
    public void TearDown()
    {
        if (inkObject != null) UnityEngine.Object.DestroyImmediate(inkObject);
        if (canvasObject != null) UnityEngine.Object.DestroyImmediate(canvasObject);
    }

    [Test]
    public void MenuAppearsOnlyForAChoiceAndSelectedLineIsSpokenBeforeReply()
    {
        Assert.That(ink.StartDialogue("Mentor", "mentor_intro"), Is.True);

        Transform menu = dialogueRoot.transform.Find("ChoicePanel");
        Assert.That(menu, Is.Not.Null);
        Assert.That(menu.gameObject.activeSelf, Is.True);
        Assert.That(menu.Find("ChoiceText").GetComponent<TMP_Text>().text,
            Does.Contain("1. What should I do first?"));
        Assert.That(spokenText.text, Does.Not.Contain("1. What should I do first?"));

        Invoke(ink, "HandleChoiceSelected", 0);
        Assert.That(menu.gameObject.activeSelf, Is.False);
        Assert.That(spokenText.text, Does.Contain("Player"));
        Assert.That(spokenText.text, Does.Contain("What should I do first?"));

        Invoke(ink, "HandleChoiceSelected", 1);
        Assert.That(spokenText.text, Does.Contain("What should I do first?"),
            "A second number press must not replace the selected player line.");

        ink.AdvanceDialogue();
        Assert.That(spokenText.text, Does.Contain("The first station"));
        Assert.That(spokenText.text, Does.Not.Contain("Player"));
        Assert.That(menu.gameObject.activeSelf, Is.True,
            "The returning Ink menu should appear only with the NPC reply.");
        string remainingChoices = menu.Find("ChoiceText").GetComponent<TMP_Text>().text;
        Assert.That(remainingChoices, Does.Contain("1. How do I interact with things?"));
        Assert.That(remainingChoices, Does.Not.Contain("What should I do first?"));

        ink.EndDialogue();
        Assert.That(menu.gameObject.activeSelf, Is.False);

        ui.ShowControlledDialogue("Just a line.", "Mentor");
        Assert.That(menu.gameObject.activeSelf, Is.False);
        ui.HideDialogue();
    }

    [Test]
    public void SpeakerPortraitSwitchesBetweenThePlayerAndChemistD()
    {
        ui.ShowControlledDialogue("Welcome", "Mentor");
        Transform artwork = dialogueRoot.transform.Find(
            "PortraitBox/PortraitInterior/PortraitArtwork");
        Assert.That(artwork, Is.Not.Null);
        Assert.That(artwork.GetComponent<RectTransform>().offsetMin,
            Is.EqualTo(Vector2.zero),
            "A 96-pixel portrait should fill the 96-pixel frame opening.");
        Assert.That(artwork.GetComponent<RectTransform>().offsetMax,
            Is.EqualTo(Vector2.zero));
        Assert.That(artwork.GetComponent<Image>().sprite,
            Is.EqualTo(Portrait("mentorNeutral.png")));

        ui.ShowControlledDialogue("What should I do first?", "Player");
        Assert.That(artwork.GetComponent<Image>().sprite,
            Is.EqualTo(Portrait("mcNeutral.png")));

        ui.ShowControlledDialogue("Let me check that.", "Senior Chemist D");
        Assert.That(artwork.gameObject.activeSelf, Is.True);
        Assert.That(artwork.GetComponent<Image>().sprite, Is.EqualTo(Portrait("SeniorChemistDNeutral.png")));

        ui.ShowControlledDialogue("That's the one.", "Senior Chemist D", portraitMood: DialoguePortraitMood.Happy);
        Assert.That(artwork.GetComponent<Image>().sprite, Is.EqualTo(Portrait("SeniorChemistDHappy.png")));

        ui.ShowControlledDialogue("This way.", "Visitor");
        Assert.That(artwork.gameObject.activeSelf, Is.False);
        Assert.That(dialogueRoot.transform.Find(
            "PortraitBox/PortraitInterior/Speaker_Name").gameObject.activeSelf,
            Is.True);
        ui.HideDialogue();
    }

    [Test]
    public void ChoicesFitInACompactOpaqueFullWidthFrame()
    {
        ui.ShowControlledDialogue("What do you want to say?", "Mentor",
            "Press 1-3 to choose",
            new[] { "Talk it through.", "Ask another question.", "I'll keep exploring." });

        RectTransform menu = dialogueRoot.transform.Find("ChoicePanel")
            .GetComponent<RectTransform>();
        RectTransform conversation = dialogueRoot.transform.Find("DialogueBox")
            .GetComponent<RectTransform>();
        Transform interior = menu.Find("ChoiceInterior");
        Assert.That(interior, Is.Not.Null,
            "The frame's transparent opening must block the world behind it.");
        Assert.That(interior.GetComponent<Image>().color.a, Is.EqualTo(1f));
        Assert.That(menu.rect.width,
            Is.EqualTo(conversation.rect.width).Within(1f),
            "The shared choice frame should use the full dialogue text width.");
        TMP_Text options = menu.Find("ChoiceText").GetComponent<TMP_Text>();
        Assert.That(options.text.Split('\n').Length, Is.EqualTo(3));
        Assert.That(options.text, Does.Contain("1. Talk it through."));
        Assert.That(options.text, Does.Contain("3. I'll keep exploring."));
        Assert.That(options.font, Is.EqualTo(spokenText.font));
        Assert.That(options.fontSize, Is.GreaterThanOrEqualTo(11f));
        Assert.That(options.lineSpacing, Is.GreaterThanOrEqualTo(6f),
            "The numbered choices need breathing room inside the frame.");
        RectTransform root = dialogueRoot.GetComponent<RectTransform>();
        Assert.That(root.anchoredPosition.y + menu.anchoredPosition.y + menu.rect.height,
            Is.LessThanOrEqualTo(148f),
            "A three-choice conversation should cover about 40% of the reference view.");

        ui.ShowControlledDialogue("Choose a topic.", "Mentor",
            "Press 1-5 to choose",
            new[] { "First question", "Second question", "Third question",
                "Fourth question", "Fifth question" });
        Assert.That(options.text, Does.Contain("5. Fifth question"));
        Assert.That(root.anchoredPosition.y + menu.anchoredPosition.y + menu.rect.height,
            Is.LessThanOrEqualTo(180f),
            "Five choices should fit in the lower half of the reference view.");
        float preferredHeight = options.GetPreferredValues(
            options.text, options.rectTransform.rect.width, 1000f).y;
        Assert.That(menu.rect.height,
            Is.GreaterThanOrEqualTo(preferredHeight + 12f));
        ui.HideDialogue();
        Assert.That(menu.gameObject.activeSelf, Is.False);
    }

    [Test]
    public void MentorGreetingFitsAboveTheHintAtReferenceResolution()
    {
        Assert.That(ink.StartDialogue("Mentor", "mentor_intro"), Is.True);
        Assert.That(spokenText.text, Does.Contain("J opens your journal."));

        spokenText.ForceMeshUpdate();
        RectTransform viewport = (RectTransform)spokenText.transform.parent;
        TMP_LineInfo lastLine = spokenText.textInfo.lineInfo[
            spokenText.textInfo.lineCount - 1];
        float lastLineBottom = viewport.InverseTransformPoint(
            spokenText.rectTransform.TransformPoint(
                new Vector3(0f, lastLine.descender))).y;
        Assert.That(lastLineBottom,
            Is.GreaterThanOrEqualTo(viewport.rect.yMin - 0.05f));
        Assert.That(dialogueRoot.transform.Find("DialogueBox/KeyHint")
            .GetComponent<TMP_Text>().text, Is.EqualTo("Press 1-3 to choose"));
    }

    [Test]
    public void PlayerQuestionAndMentorAnswerUseThinkingPortraitThenCloseWarmly()
    {
        Assert.That(ink.StartDialogue("Mentor", "mentor_intro"), Is.True);
        Transform artwork = dialogueRoot.transform.Find(
            "PortraitBox/PortraitInterior/PortraitArtwork");

        Invoke(ink, "HandleChoiceSelected", 0);
        Assert.That(artwork.GetComponent<Image>().sprite,
            Is.EqualTo(Portrait("mcThinking.png")));

        ink.AdvanceDialogue();
        Assert.That(artwork.GetComponent<Image>().sprite,
            Is.EqualTo(Portrait("mentorThinking.png")));

        Invoke(ink, "HandleChoiceSelected", 1);
        Assert.That(artwork.GetComponent<Image>().sprite,
            Is.EqualTo(Portrait("mcHappy.png")));

        ink.AdvanceDialogue();
        Assert.That(artwork.GetComponent<Image>().sprite,
            Is.EqualTo(Portrait("mentorHappy.png")));
    }

    [Test]
    public void LabmateChoiceAsksForObservationAndExitKeepsHerNearby()
    {
        Assert.That(ink.StartDialogue("Fellow Labmate", "fellow_labmate"),
            Is.True);
        TMP_Text options = dialogueRoot.transform
            .Find("ChoicePanel/ChoiceText")
            .GetComponent<TMP_Text>();
        Assert.That(options.text, Does.Contain("What did you notice?"));
        Assert.That(options.text, Does.Contain("Let's keep looking."));

        Invoke(ink, "HandleChoiceSelected", 1);
        Transform artwork = dialogueRoot.transform.Find(
            "PortraitBox/PortraitInterior/PortraitArtwork");
        Assert.That(artwork.GetComponent<Image>().sprite,
            Is.EqualTo(Portrait("mcNeutral.png")),
            "A routine exit should not use the celebratory expression.");
        ink.AdvanceDialogue();
        Assert.That(spokenText.text, Does.Contain("I'll keep an eye on the samples"));
    }

    [Test]
    public void ChemistAcceptanceUsesAvailableHappyPortrait()
    {
        Assert.That(ink.StartDialogue("Senior Chemist C",
            "senior_chemist_c_room4_aspirin"), Is.True);
        Transform artwork = dialogueRoot.transform.Find(
            "PortraitBox/PortraitInterior/PortraitArtwork");
        Assert.That(artwork.GetComponent<Image>().sprite,
            Is.EqualTo(Portrait("seniorChemistCHappy.png")));
    }

    [Test]
    public void LabmateReactionChangesFromThinkingAfterMistakeToHappyAfterSuccess()
    {
        Assert.That(ink.StartDialogue("Fellow Labmate", "fellow_labmate"),
            Is.True);
        Story story = (Story)ink.GetType().GetField("story",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ink);
        story.variablesState["current_level"] = "room2_level1";
        story.variablesState["last_mistake"] = "room2_l1_acid:ethanol";
        story.variablesState["mistake_count"] = 1;
        Transform artwork = dialogueRoot.transform.Find(
            "PortraitBox/PortraitInterior/PortraitArtwork");

        Invoke(ink, "HandleChoiceSelected", 0);
        ink.AdvanceDialogue();
        Assert.That(artwork.GetComponent<Image>().sprite,
            Is.EqualTo(Portrait("labmateThinking.png")));

        ink.EndDialogue();
        Assert.That(ink.StartDialogue("Fellow Labmate", "fellow_labmate"),
            Is.True);
        story.variablesState["objective_complete"] = true;
        story.variablesState["mistake_count"] = 0;
        Invoke(ink, "HandleChoiceSelected", 0);
        ink.AdvanceDialogue();
        Assert.That(artwork.GetComponent<Image>().sprite,
            Is.EqualTo(Portrait("labmateHappy.png")));
    }

    [Test]
    public void MentorFinalCheckUsesThinkingForAProblemAndHappyForSuccess()
    {
        Transform artwork = dialogueRoot.transform.Find(
            "PortraitBox/PortraitInterior/PortraitArtwork");
        Assert.That(ink.StartDialogue("Mentor", "mentor_room6_wrong_starter"),
            Is.True);
        Assert.That(artwork.GetComponent<Image>().sprite,
            Is.EqualTo(Portrait("mentorThinking.png")));

        ink.EndDialogue();
        Assert.That(ink.StartDialogue("Mentor", "mentor_room6_success"),
            Is.True);
        Assert.That(artwork.GetComponent<Image>().sprite,
            Is.EqualTo(Portrait("mentorHappy.png")));
    }

    private static Sprite Portrait(string fileName) =>
        AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/EsterQuest/OwnAssets/Portraits/" + fileName);

    private static RectTransform Rect(Transform parent, string name)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        return child.GetComponent<RectTransform>();
    }

    private static TMP_Text Text(Transform parent, string name)
    {
        GameObject child = new GameObject(name, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        child.transform.SetParent(parent, false);
        return child.GetComponent<TMP_Text>();
    }

    private static void SetField(object target, string name, object value) =>
        target.GetType().GetField(name,
            BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(target, value);

    private static void SetFieldIfPresent(object target, string name, object value) =>
        target.GetType().GetField(name,
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(target, value);

    private static void Invoke(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name,
            BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(target, args);
}
