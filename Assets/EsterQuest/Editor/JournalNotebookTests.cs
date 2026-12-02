using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class JournalNotebookTests
{
    private const string DataPath = "Assets/EsterQuest/Data/";
    private GameObject host;
    private GameObject panel;
    private JournalUI journal;
    private JournalManager entries;
    private LevelProgressionManager progression;

    [SetUp]
    public void SetUp()
    {
        host = new GameObject("Journal test", typeof(RectTransform), typeof(Canvas));
        progression = host.AddComponent<LevelProgressionManager>();
        entries = host.AddComponent<JournalManager>();
        ActivateSingleton(progression);
        ActivateSingleton(entries);

        SetField(progression, "gameProgressionData",
            AssetDatabase.LoadAssetAtPath<GameProgressionData>(DataPath + "GameProgressionData.asset"));
        SetField(entries, "journalEntryData",
            AssetDatabase.LoadAssetAtPath<JournalEntryData>(DataPath + "JournalEntryData.asset"));
        entries.GetType().GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(entries, null);

        panel = new GameObject("Journal panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(host.transform, false);
        journal = host.AddComponent<JournalUI>();
        SetField(journal, "journalPanel", panel);
        SetField(journal, "sectionTitleText", MakeLegacyLabel());
        SetField(journal, "entryListText", MakeLegacyLabel());
        SetField(journal, "entryDetailText", MakeLegacyLabel());
    }

    [TearDown]
    public void TearDown()
    {
        InvokeLifecycle(journal, "OnDestroy");
        InvokeLifecycle(entries, "OnDestroy");
        InvokeLifecycle(progression, "OnDestroy");
        Object.DestroyImmediate(host);
    }

    [Test]
    public void OpeningShowsCurrentProgressWithTheLiveObjectiveAndRoute()
    {
        entries.SetObjective("Bring the sample to Senior Chemist B.");
        progression.CompleteLevel("room1_level1");
        entries.SetObjective("Bring the sample to Senior Chemist B.");
        progression.SetCurrentLocation("room2", "room2_level1");

        journal.OpenJournal();
        Assert.That(VisibleText(), Does.Contain("Route so far"));
        Assert.That(VisibleText(), Does.Contain("Bring the sample to Senior Chemist B."));
        Assert.That(VisibleText(), Does.Contain("Functional Group Hall"));
        Assert.That(VisibleText(), Does.Contain("1 of 12 levels cleared"));
        Assert.That(panel.GetComponentsInChildren<RawImage>()
            .Any(image => image.texture != null && image.texture.name == "red bookmark"), Is.True);
        Assert.That(panel.GetComponentsInChildren<RectTransform>()
            .Any(child => child.name == "Locked marker"), Is.True);
        Assert.That(VisibleText(), Does.Contain("Next stop").And.Not.Contain("Aspirin Application Chamber"));

        entries.SetObjective("Show B the analyzer result.");
        Assert.That(VisibleText(), Does.Contain("Show B the analyzer result."));

        journal.CloseJournal();
        Assert.That(panel.activeSelf, Is.False);
    }

    [Test]
    public void OnlyTheSelectedBookmarkShowsItsSectionName()
    {
        var sections = new[] { "Progress", "Notes", "Discoveries", "Hints" };
        var headings = new[] { "Route so far", "No notes yet", "No discoveries yet", "No clues or feedback yet" };

        panel.SetActive(false);
        journal.OpenJournal();
        Button[] buttons = panel.GetComponentsInChildren<Button>();
        Button[] bookmarks = sections.Select(section =>
            buttons.Single(button => button.name == section + " bookmark")).ToArray();

        for (int i = 0; i < bookmarks.Length; i++)
        {
            if (i > 0) bookmarks[i].onClick.Invoke();

            TMP_Text label = bookmarks[i].GetComponentsInChildren<TMP_Text>().Single();
            Assert.That(label.text, Is.EqualTo(sections[i]));
            Assert.That(label.rectTransform.rect.width, Is.GreaterThanOrEqualTo(label.GetPreferredValues().x),
                sections[i] + " should fit on its bookmark");
            Assert.That(bookmarks.Sum(bookmark => bookmark.GetComponentsInChildren<TMP_Text>().Length), Is.EqualTo(1));
            Assert.That(VisibleText(), Does.Contain(headings[i]));
        }

        Assert.That(buttons.Select(button => button.name).Intersect(sections), Is.Empty);
    }

    [Test]
    public void CornerTabsTurnThroughAllSectionsAndStayVisibleAtBothEnds()
    {
        journal.OpenJournal();
        Button previous = panel.GetComponentsInChildren<Button>()
            .SingleOrDefault(button => button.name == "Previous Page");
        Button next = panel.GetComponentsInChildren<Button>()
            .SingleOrDefault(button => button.name == "Next Page");
        Assert.That(previous, Is.Not.Null, "Previous Page should be on the book cover.");
        Assert.That(next, Is.Not.Null, "Next Page should be on the book cover.");
        Vector2 left = ((RectTransform)previous.transform).anchoredPosition;
        Vector2 right = ((RectTransform)next.transform).anchoredPosition;
        Assert.That(left.x, Is.LessThan(100));
        Assert.That(right.x, Is.GreaterThan(680));
        Assert.That(left.y, Is.LessThan(-530));
        Assert.That(right.y, Is.EqualTo(left.y));
        Assert.That(previous.interactable, Is.False);
        Assert.That(next.interactable, Is.True);
        Assert.That(VisibleText(), Does.Contain("1 / 4"));

        entries.AddDiscovery("disc_lesson_table");
        entries.AddDiscovery("disc_room6_reaction");
        Assert.That(VisibleText(), Does.Contain("1 / 5"), "An unlock updates the page count from another section.");

        foreach (string title in new[]
            { "No notes yet", "Research Wing Map", "Trial observation", "No clues or feedback yet" })
        {
            next.onClick.Invoke();
            Assert.That(VisibleText(), Does.Contain(title));
        }
        Assert.That(VisibleText(), Does.Contain("5 / 5"));
        Assert.That(next.gameObject.activeInHierarchy, Is.True);
        Assert.That(next.interactable, Is.False);
        next.onClick.Invoke();
        Assert.That(VisibleText(), Does.Contain("5 / 5"));

        previous.onClick.Invoke();
        Assert.That(VisibleText(), Does.Contain("Trial observation"));
        Assert.That(VisibleText(), Does.Contain("4 / 5"));

        panel.GetComponentsInChildren<Button>().Single(button => button.name == "Notes bookmark").onClick.Invoke();
        panel.GetComponentsInChildren<Button>().Single(button => button.name == "Discoveries bookmark").onClick.Invoke();
        Assert.That(VisibleText(), Does.Contain("Trial observation"), "Bookmarks remember the last open record.");
    }

    [Test]
    public void UnlockedSalicylicNoteUsesAnOriginalNotebookSketch()
    {
        journal.OpenJournal();
        journal.ShowSection(JournalSection.ChemistryNotes);
        Assert.That(VisibleText(), Does.Contain("No notes yet"));

        progression.CompleteLevel("room2_level3");
        Assert.That(VisibleText(), Does.Contain("Salicylic Acid"));
        Assert.That(VisibleText(), Does.Contain("What I found"));
        Assert.That(VisibleText(), Does.Contain("Key clue"));
        Assert.That(panel.GetComponentsInChildren<RawImage>()
            .Any(image => image.texture != null && image.texture.name == "SalicylicAcidSketch"), Is.True);

        TMP_Text[] atomLabels = panel.GetComponentsInChildren<TMP_Text>()
            .Where(label => label.text is "C" or "O" or "OH").ToArray();
        Assert.That(atomLabels.Select(label => label.text), Is.EquivalentTo(new[] { "C", "O", "OH", "OH" }));
        TMP_Text carbon = atomLabels.Single(label => label.text == "C");
        foreach (TMP_Text label in atomLabels)
        {
            Assert.That(label.font, Is.EqualTo(carbon.font));
            Assert.That(label.fontSize, Is.EqualTo(carbon.fontSize));
            Assert.That(label.color, Is.EqualTo(carbon.color));
        }
        Assert.That(panel.GetComponentsInChildren<Image>().Any(image => image.name == "Sketch annotation"), Is.False);
        Assert.That(VisibleText(), Does.Contain("Salicylic acid  C7H6O3"));
    }

    [Test]
    public void SalicylicNoteAddsEachTrialOnlyAfterItIsRecorded()
    {
        progression.CompleteLevel("room2_level3");
        journal.OpenJournal();
        journal.ShowSection(JournalSection.ChemistryNotes);
        Assert.That(VisibleText(), Does.Contain("Salicylic Acid"));
        Assert.That(VisibleText(), Does.Contain("Use still undiscovered"));
        Assert.That(VisibleText(), Does.Not.Contain("Salicylate trial").And.Not.Contain("Aspirin trial"));

        progression.CompleteLevel("room3_level3");
        Assert.That(VisibleText(), Does.Contain("Salicylate trial").And.Contain("The ring OH stays."));
        Assert.That(VisibleText(), Does.Not.Contain("Aspirin trial"));

        progression.CompleteLevel("room4_level2");
        Assert.That(VisibleText(), Does.Contain("Salicylate trial").And.Contain("Aspirin trial").And.Contain("COOH stays."));
        Assert.That(VisibleText(), Does.Not.Contain("Use still undiscovered"));
    }

    [TestCase("methyl_ethanoate", "Apple", "Fruity", "printing inks")]
    [TestCase("ethyl_ethanoate", "Citrus slice", "Fruity or sharp", "adhesives")]
    [TestCase("propyl_ethanoate", "Pear", "Pear-like", "packaging")]
    [TestCase("ethyl_propanoate", "Pineapple", "Pineapple-like", "fruit flavorings")]
    [TestCase("propyl_propanoate", "Grapes", "Fruity", "coatings")]
    [TestCase("methyl_benzoate", "Daisy", "Floral and fruity", "fragrances")]
    [TestCase("ethyl_benzoate", "Blossom and fruit", "Floral and fruity", "food flavorings")]
    [TestCase("benzyl_benzoate", "Resin and needles", "Faint and sweet", "fragrance blends")]
    [TestCase("methyl_salicylate", "Wintergreen sprig", "Wintergreen-like", "wintergreen flavorings")]
    [TestCase("ethyl_salicylate", "Star anise", "Spicy, wintergreen-like", "flavorings")]
    [TestCase("benzyl_salicylate", "Bellflowers", "Sweet and floral", "perfumes")]
    public void NamedEsterPageShowsItsOwnSketchAndUseAfterDiscovery(
        string compound, string drawing, string scent, string use)
    {
        string sketchName = "Reference scent sketch: " + drawing;
        journal.OpenJournal();
        journal.ShowSection(JournalSection.ChemistryNotes);
        Assert.That(VisibleText(), Does.Not.Contain("Reference scent").And.Not.Contain(use));
        Assert.That(panel.GetComponentsInChildren<RectTransform>()
            .Any(item => item.name == sketchName), Is.False);

        entries.AddDiscovery("disc_" + compound);

        Assert.That(VisibleText(), Does.Contain("Product structure").And.Contain("Reference scent")
            .And.Contain(scent).And.Contain("Outside the lab").And.Contain(use));
        Assert.That(panel.GetComponentsInChildren<RectTransform>()
            .Where(item => item.name.StartsWith("Reference scent sketch: "))
            .Select(item => item.name).Distinct(), Is.EqualTo(new[] { sketchName }));
    }

    [TestCase("room2_level1", "sour taste of vinegar")]
    [TestCase("room2_level3", "acne washes")]
    [TestCase("room3_level1", "blended into gasoline")]
    [TestCase("room3_level2", "help slow mold growth")]
    [TestCase("room3_level3", "sodium benzoate")]
    public void CompletionNoteShowsItsUseAfterTheLevelIsCleared(string levelId, string use)
    {
        journal.OpenJournal();
        journal.ShowSection(JournalSection.ChemistryNotes);
        Assert.That(VisibleText(), Does.Not.Contain(use));

        progression.CompleteLevel(levelId);

        Assert.That(VisibleText(), Does.Contain("Outside the lab").And.Contain(use));
    }

    [Test]
    public void HydroxylRecallHidesTheAnswersUntilRevealed()
    {
        entries.AddDiscovery("ResearchNote_FunctionGroups");
        journal.OpenJournal();
        journal.ShowSection(JournalSection.FeedbackAndHints);
        Assert.That(VisibleText(), Does.Contain("Chain carbon").And.Contain("Ring carbon"));
        Assert.That(VisibleText(), Does.Contain("end or a middle carbon"));

        Button recall = panel.GetComponentsInChildren<Button>().Single(button => button.name == "OH recall");
        recall.onClick.Invoke();
        Assert.That(VisibleText(), Does.Contain("What is each OH attached to?"));
        Assert.That(VisibleText(), Does.Contain("Show answer"));
        Assert.That(VisibleText(), Does.Not.Contain("Chain carbon").And.Not.Contain("Ring carbon"));
        Assert.That(VisibleText(), Does.Not.Contain("end or a middle carbon"));

        recall.onClick.Invoke();
        Assert.That(VisibleText(), Does.Contain("Chain carbon").And.Contain("Ring carbon"));

        recall.onClick.Invoke();
        journal.ShowSection(JournalSection.Discoveries);
        journal.ShowSection(JournalSection.FeedbackAndHints);
        Assert.That(VisibleText(), Does.Contain("Chain carbon").And.Contain("Ring carbon"));
    }

    [Test]
    public void SalicylicAcidHintDistinguishesTheReferenceBeforeAnalysis()
    {
        entries.AddDiscovery("ResearchNote_ComplexStructures");
        journal.OpenJournal();
        journal.ShowSection(JournalSection.FeedbackAndHints);

        Assert.That(progression.IsLevelCleared("room2_level3"), Is.False);
        Assert.That(VisibleText(), Does.Contain("chain alcohol as the OH reference")
            .And.Contain("OH bonds directly to the aromatic ring"));
    }

    [Test]
    public void NotesPagerFollowsRoomOrderWhenPagesAreEarnedOutOfOrder()
    {
        JournalEntryData catalog = AssetDatabase.LoadAssetAtPath<JournalEntryData>(DataPath + "JournalEntryData.asset");
        var data = ScriptableObject.CreateInstance<JournalEntryData>();
        data.entries = new[]
        {
            catalog.GetEntry("note_room5_aspirin_chain"),
            catalog.GetEntry("disc_room2_intro"),
            catalog.GetEntry("room3_aspirin_as_ester"),
            catalog.GetEntry("salicylic_acid"),
            catalog.GetEntry("note_room1_complete")
        };
        SetField(entries, "journalEntryData", data);

        try
        {
            progression.CompleteLevel("room5_level1");
            progression.CompleteLevel("room3_level3");
            progression.CompleteLevel("room2_level3");
            entries.AddDiscovery("disc_room2_intro");
            progression.CompleteLevel("room1_level1");
            journal.OpenJournal();
            journal.ShowSection(JournalSection.ChemistryNotes);

            string[] titles =
            {
                "Introduction Hub Note", "Reading Functional Groups", "Salicylic Acid",
                "Salicylate Esters", "Cooling and Filtering Crude Aspirin"
            };
            for (int i = 0; i < titles.Length; i++)
            {
                if (i > 0)
                {
                    panel.GetComponentsInChildren<Button>()
                        .Single(button => button.name == "Next Page").onClick.Invoke();
                }
                Assert.That(VisibleText(), Does.Contain(titles[i]));
            }
        }
        finally
        {
            Object.DestroyImmediate(data);
        }
    }

    [Test]
    public void FunctionalGroupNoteFilesItsExampleOnlyAfterTheRelatedDiscovery()
    {
        entries.AddDiscovery("disc_room2_intro");
        journal.OpenJournal();
        journal.ShowSection(JournalSection.ChemistryNotes);

        Assert.That(VisibleText(), Does.Contain("Reading Functional Groups"));
        Assert.That(VisibleText(), Does.Contain("Structure sketch"));
        Assert.That(VisibleText(), Does.Contain("Unidentified"));
        Assert.That(VisibleText(), Does.Not.Contain("Carboxylic acid example"));

        progression.CompleteLevel("room2_level1");

        Assert.That(VisibleText(), Does.Contain("Reading Functional Groups"));
        Assert.That(VisibleText(), Does.Contain("Carboxylic acid example"));
        Assert.That(VisibleText(), Does.Not.Contain("Unidentified"));
        Assert.That(panel.GetComponentsInChildren<RawImage>()
            .Any(image => image.texture != null && image.texture.name == "CarboxylicAcidSketch"), Is.True);
    }

    [TestCase(JournalSection.Progress, "Undiscovered milestones")]
    [TestCase(JournalSection.ChemistryNotes, "Undiscovered pages")]
    [TestCase(JournalSection.Discoveries, "Undiscovered pages")]
    [TestCase(JournalSection.FeedbackAndHints, "Undiscovered pages")]
    public void UnseenEntriesReserveAnAnonymousSpaceUntilTheyAreEarned(JournalSection section, string caption)
    {
        var data = ScriptableObject.CreateInstance<JournalEntryData>();
        data.entries = new[]
        {
            new JournalEntryDefinition
            {
                entryId = "first_record", title = "Recorded observation", section = section,
                unlockType = JournalUnlockType.ManualDiscovery
            },
            new JournalEntryDefinition
            {
                entryId = "hidden_record", title = "Hidden future entry", section = section,
                unlockType = JournalUnlockType.LevelCompleted, unlockId = "room6_level1"
            }
        };
        SetField(entries, "journalEntryData", data);
        try
        {
            journal.OpenJournal();
            journal.ShowSection(section);
            Assert.That(VisibleText(), Does.Contain(caption));
            Assert.That(VisibleText(), Does.Not.Contain("Hidden future entry"));
            Assert.That(VisibleText(), Does.Not.Contain("room6_level1"));

            entries.AddDiscovery("first_record");
            Assert.That(VisibleText(), Does.Contain(caption));
            Assert.That(VisibleText(), Does.Not.Contain("Hidden future entry"));

            progression.CompleteLevel("room6_level1");
            Assert.That(VisibleText(), Does.Not.Contain(caption));
        }
        finally
        {
            Object.DestroyImmediate(data);
        }
    }

    [Test]
    public void UnlockedDiscoveriesKeepBothTheSketchAndTheMapReference()
    {
        entries.AddDiscovery("disc_lesson_table");
        entries.AddDiscovery("disc_room6_reaction");

        journal.OpenJournal();
        journal.ShowSection(JournalSection.Discoveries);

        Assert.That(VisibleText(), Does.Contain("Research Wing Map"));
        Assert.That(VisibleText(), Does.Contain("Reaction Vial Observed"));
        Assert.That(VisibleText(), Does.Contain("Aspirin Application Chamber"));
        Assert.That(VisibleText(), Does.Contain("View full map"));
        for (int room = 1; room <= 6; room++)
        {
            RawImage illustration = panel.GetComponentsInChildren<RawImage>()
                .SingleOrDefault(image => image.name == $"Room {room} map illustration");
            Assert.That(illustration, Is.Not.Null, $"Room {room} should have a map illustration.");
            Assert.That(illustration.texture?.name, Is.EqualTo("ResearchWingRouteIllustrations"));
            Assert.That(illustration.uvRect.x, Is.EqualTo((room - 1) / 6f).Within(0.001f));
        }
        Assert.That(VisibleText(), Does.Contain("Filed from").And.Contain("Lesson Table"));
        Assert.That(VisibleText(), Does.Not.Contain("Arrows show the order"));
        Assert.That(panel.GetComponentsInChildren<RawImage>()
            .Any(image => image.texture != null && image.texture.name == "ResearchWingRouteSketch"), Is.True);

        panel.GetComponentsInChildren<Button>().Single(button => button.name == "View full map")
            .onClick.Invoke();
        RoomHintImageUI viewer = Object.FindAnyObjectByType<RoomHintImageUI>();
        try
        {
            Assert.That(viewer, Is.Not.Null);
            Assert.That(viewer.CurrentImage, Is.EqualTo(RoomHintCatalog.Load().Find("disc_lesson_table")));
            viewer.Close();
            Assert.That(panel.activeSelf, Is.True);
        }
        finally
        {
            if (viewer != null) Object.DestroyImmediate(viewer.gameObject);
        }

        Button observation = panel.GetComponentsInChildren<Button>()
            .Single(button => button.name == "Entry disc_room6_reaction");
        observation.onClick.Invoke();

        Assert.That(VisibleText(), Does.Contain("Trial observation"));
        Assert.That(VisibleText(), Does.Contain("The loaded flask received a measured liquid partner"));
        Assert.That(VisibleText(), Does.Not.Contain("View full map"));
    }

    [Test]
    public void MeltingRangesAreIllustratedAfterTheComparisonIsRecorded()
    {
        journal.OpenJournal();
        journal.ShowSection(JournalSection.Discoveries);
        Assert.That(VisibleText(), Does.Not.Contain("Range sketches"));

        entries.AddDiscovery("disc_room6_quality");

        Assert.That(VisibleText(), Does.Contain("Range sketches"));
        Assert.That(VisibleText(), Does.Contain("Reference").And.Contain("Similar")
            .And.Contain("Shifted").And.Contain("Broad"));
        Assert.That(panel.GetComponentsInChildren<Image>().Count(image => image.name == "Illustrated range"),
            Is.EqualTo(4));
    }

    [Test]
    public void PurificationFollowUpAppearsOnlyAfterReadingTheLaterClue()
    {
        entries.AddDiscovery("hint_room5_aspirin_chain");
        journal.OpenJournal();
        journal.ShowSection(JournalSection.FeedbackAndHints);
        Assert.That(VisibleText(), Does.Contain("What the filter keeps"));
        Assert.That(VisibleText(), Does.Not.Contain("Cool, then filter"));
        Assert.That(VisibleText(), Does.Not.Contain("The filter caught no crystals."));

        entries.MarkFollowUpSeen("hint_room5_aspirin_chain");
        journal.ShowSection(JournalSection.FeedbackAndHints);
        Assert.That(VisibleText(), Does.Contain("Cool, then filter"));
        Assert.That(VisibleText(), Does.Not.Contain("The filter caught no crystals."));

        entries.AddHint("feedback_room5_empty_filter");
        Assert.That(VisibleText(), Does.Contain("The filter caught no crystals."));
        Assert.That(VisibleText(), Does.Contain("Next try"));
        Assert.That(VisibleText(), Does.Not.Contain("Crystals isolated."));

        progression.CompleteLevel("room5_level1");
        journal.ShowSection(JournalSection.FeedbackAndHints);
        Assert.That(VisibleText(), Does.Contain("Crystals isolated. Purity untested."));
    }

    [Test]
    public void ProgressMilestonesReadEarnedProgressEntries()
    {
        journal.OpenJournal();
        Assert.That(VisibleText(), Does.Not.Contain("Milestones"));

        entries.AddDiscovery("progress_room4_sample_collected");
        Button milestones = panel.GetComponentsInChildren<Button>()
            .Single(button => button.name == "Open milestones");
        milestones.onClick.Invoke();
        Assert.That(VisibleText(), Does.Contain("Crude Aspirin Collected"));
        Assert.That(VisibleText(), Does.Contain("Collected the crude aspirin vial"));

        panel.GetComponentsInChildren<Button>().Single(button => button.name == "Back to route")
            .onClick.Invoke();
        Assert.That(VisibleText(), Does.Contain("Route so far"));
    }

    private string VisibleText() =>
        string.Join("\n", panel.GetComponentsInChildren<TMP_Text>().Select(label => label.text));

    private TMP_Text MakeLegacyLabel()
    {
        GameObject label = new GameObject("Legacy journal label", typeof(RectTransform));
        label.transform.SetParent(panel.transform, false);
        return label.AddComponent<TextMeshProUGUI>();
    }

    private static void ActivateSingleton<T>(T instance) where T : Component
    {
        PropertyInfo property = typeof(T).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
        if ((T)property.GetValue(null) == null) InvokeLifecycle(instance, "Awake");
        Assert.That(property.GetValue(null), Is.SameAs(instance));
    }

    private static void InvokeLifecycle(Component component, string method)
    {
        if (component != null)
            component.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(component, null);
    }

    private static void SetField(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, name);
        field.SetValue(target, value);
    }
}

public sealed class JournalNotebookPlayModeTests
{
    [UnityTest]
    public IEnumerator JournalPlaysCoverAndTurnFramesInThreeHundredMilliseconds()
    {
        yield return new EnterPlayMode();
        yield return VerifyTurnsInTheHub();
        yield return new ExitPlayMode();
    }

    private static IEnumerator VerifyTurnsInTheHub()
    {
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitFor(() => SceneManager.GetActiveScene().name == "IntroductionHub");
        InkDialogueController.Instance?.EndDialogue();
        yield return WaitFor(() => DialogueBoxUI.Instance == null || !DialogueBoxUI.Instance.IsOpen);

        JournalUI journal = Object.FindAnyObjectByType<JournalUI>();
        Assert.That(journal, Is.Not.Null);
        var panel = (GameObject)typeof(JournalUI).GetField("journalPanel", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(journal);
        journal.OpenJournal();
        double animationStart = Time.realtimeSinceStartupAsDouble;
        Assert.That(panel.activeInHierarchy, Is.True, "The bootstrap journal should open from the hub.");
        RawImage art = panel.GetComponentsInChildren<RawImage>().Single(image => image.name == "Journal book art");
        CanvasGroup contents = panel.GetComponentsInChildren<CanvasGroup>()
            .Single(group => group.name == "Notebook content");
        Button previous = panel.GetComponentsInChildren<Button>().Single(button => button.name == "Previous Page");
        Button next = panel.GetComponentsInChildren<Button>().Single(button => button.name == "Next Page");
        CanvasGroup navigation = panel.GetComponentsInChildren<CanvasGroup>()
            .Single(group => group.name == "Notebook controls");
        Assert.That(navigation.alpha, Is.Zero, "Page tabs appear once the cover opens.");
        yield return WaitFor(() => art.texture.name == "red bookmark");
        AssertBookTiming(animationStart, "Opening the journal");
        Assert.That(contents.alpha, Is.EqualTo(1));
        Assert.That(navigation.alpha, Is.EqualTo(1));

        next.onClick.Invoke();
        animationStart = Time.realtimeSinceStartupAsDouble;
        Assert.That(art.texture.name, Is.EqualTo("orangeflip1"));
        Assert.That(contents.alpha, Is.Zero);
        Assert.That(next.IsInteractable(), Is.False);
        next.onClick.Invoke();
        yield return WaitFor(() => art.texture.name == "orangeflip2");
        Assert.That(contents.alpha, Is.Zero);
        yield return WaitFor(() => art.texture.name == "orange bookmark");
        AssertBookTiming(animationStart, "Turning forward");
        Assert.That(contents.alpha, Is.EqualTo(1));

        previous.onClick.Invoke();
        animationStart = Time.realtimeSinceStartupAsDouble;
        Assert.That(art.texture.name, Is.EqualTo("redflip2"));
        yield return WaitFor(() => art.texture.name == "redflip1");
        Assert.That(contents.alpha, Is.Zero);
        yield return WaitFor(() => art.texture.name == "red bookmark");
        AssertBookTiming(animationStart, "Turning backward");
        Assert.That(contents.alpha, Is.EqualTo(1));
        Assert.That(previous.IsInteractable(), Is.False);
        Assert.That(next.IsInteractable(), Is.True);

        JournalManager.Instance.AddDiscovery("disc_lesson_table");
        JournalManager.Instance.AddDiscovery("disc_room6_reaction");
        animationStart = Time.realtimeSinceStartupAsDouble;
        panel.GetComponentsInChildren<Button>()
            .Single(button => button.name == "Discoveries bookmark").onClick.Invoke();
        yield return WaitFor(() => art.texture.name == "green bookmark");
        AssertBookTiming(animationStart, "Switching bookmarks");

        float timeScale = Time.timeScale;
        try
        {
            Time.timeScale = 0f;
            animationStart = Time.realtimeSinceStartupAsDouble;
            next.onClick.Invoke();
            Assert.That(art.texture.name, Is.EqualTo("greenflip1"));
            Assert.That(contents.alpha, Is.Zero);
            yield return WaitFor(() => art.texture.name == "greenflip2");
            yield return WaitFor(() => art.texture.name == "green bookmark");
            AssertBookTiming(animationStart, "Turning a page while paused");
            Assert.That(panel.GetComponentsInChildren<TMP_Text>().Any(label => label.text == "Trial observation"), Is.True);
        }
        finally
        {
            Time.timeScale = timeScale;
        }

        journal.CloseJournal();
        animationStart = Time.realtimeSinceStartupAsDouble;
        Assert.That(navigation.alpha, Is.Zero);
        yield return WaitFor(() => !art.gameObject.activeInHierarchy);
        AssertBookTiming(animationStart, "Closing the journal");
    }

    private static void AssertBookTiming(double start, string animation)
    {
        double elapsed = Time.realtimeSinceStartupAsDouble - start;
        TestContext.WriteLine($"{animation} took {elapsed * 1000:F0} ms.");
        Assert.That(elapsed, Is.InRange(0.29, 0.50),
            animation + " should take 300 ms plus frame and test-runner overhead.");
    }

    [UnityTearDown]
    public IEnumerator ExitPlayModeAfterFailure()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    private static IEnumerator WaitFor(System.Func<bool> condition)
    {
        float timeout = Time.realtimeSinceStartup + 8f;
        while (!condition() && Time.realtimeSinceStartup < timeout)
            yield return null;
        Assert.That(condition(), Is.True, "The journal did not reach the expected state.");
    }
}

