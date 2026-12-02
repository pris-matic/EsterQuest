using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class JournalNotebookView
{
    private const int Left = 72;
    private const int Right = 480;
    private const int Width = 319;
    private const float ReferenceAspect = 1280f / 720f;
    private const int BookWidth = 880;
    private const int BookHeight = 576;
    private const int BookmarkRibbonX = 796;
    private const int BookmarkTipX = 832;
    private const int BookmarkTipWidth = 37;
    private const int BookmarkHeight = 27;
    private const int BookmarkHitX = 827;
    private const int BookmarkHitWidth = 43;
    private const string MapEntry = "disc_lesson_table";
    private const string FunctionalGroupReading = "disc_room2_intro";
    private const string CarboxylicAcidEntry = "carboxylic_acid";
    private const string SalicylateTrial = "room3_aspirin_as_ester";
    private const string AspirinTrial = "note_room4_aspirin_reagents";
    private const string AspirinIsolation = "note_room5_aspirin_chain";
    internal const string AspirinClue = "hint_room5_aspirin_chain";
    internal const string EmptyFilter = "feedback_room5_empty_filter";

    internal static readonly Color32 Ink = new Color32(49, 39, 30, 255);
    internal static readonly Color32 Green = new Color32(61, 94, 48, 255);
    internal static readonly Color32 Blue = new Color32(37, 87, 107, 255);
    private static readonly Color32 Rust = new Color32(143, 53, 41, 255);
    private static readonly Color32 Ochre = new Color32(131, 81, 30, 255);
    private static readonly Color32 Rule = new Color32(168, 156, 121, 255);
    private static readonly Color32 Paper = new Color32(241, 236, 208, 255);
    private static readonly Color32 Highlight = new Color32(232, 213, 174, 255);
    private static readonly Color32 Muted = new Color32(87, 70, 54, 255);
    private static readonly Color32 RosePaper = new Color32(241, 223, 210, 255);
    private static readonly Color32 AmberPaper = new Color32(246, 230, 194, 255);
    private static readonly Color32 GreenPaper = new Color32(228, 234, 211, 255);
    private static readonly Color32 BluePaper = new Color32(222, 234, 230, 255);
    private static readonly Color32 LilacPaper = new Color32(233, 225, 234, 255);
    private static readonly Color32 Violet = new Color32(95, 65, 108, 255);
    private static readonly Color32 PaperShadow = new Color32(105, 81, 44, 73);

    internal static readonly JournalSection[] Sections =
    {
        JournalSection.Progress, JournalSection.ChemistryNotes,
        JournalSection.Discoveries, JournalSection.FeedbackAndHints
    };
    internal static readonly string[] TabLabels = { "Progress", "Notes", "Discoveries", "Hints" };

    private readonly JournalNotebookArt art;
    private readonly TMP_FontAsset font;
    private readonly RectTransform backdrop;
    private readonly RectTransform book;
    private readonly RawImage frame;
    private readonly CanvasGroup paperVisibility;
    private readonly CanvasGroup navigation;
    private readonly Button previousPage;
    private readonly Button nextPage;
    private readonly TMP_Text pageCount;
    private readonly RectTransform[] bookmarkRibbons = new RectTransform[Sections.Length];
    private readonly float bookmarkExtension;
    private readonly Action<string> selectEntry;
    private readonly Func<bool> openMap;
    private readonly Action<bool> showMilestones;
    private RectTransform page;
    private int selectedBookmark;

    internal static JournalNotebookView TryCreate(GameObject panel, TMP_FontAsset font,
        Action<JournalSection> selectSection, Action<string> selectEntry,
        Action<int> movePage, Func<bool> openMap, Action<bool> showMilestones, Action close)
    {
        JournalNotebookArt art = Resources.Load<JournalNotebookArt>("JournalNotebookArt");
        if (art == null || !art.IsReady || panel == null ||
            !(panel.transform is RectTransform rect) || panel.GetComponentInParent<Canvas>(true) == null)
            return null;

        return new JournalNotebookView(rect, art, font, selectSection, selectEntry, movePage, openMap, showMilestones, close);
    }

    private JournalNotebookView(RectTransform panel, JournalNotebookArt art, TMP_FontAsset font,
        Action<JournalSection> selectSection, Action<string> selectEntry, Action<int> movePage,
        Func<bool> openMap, Action<bool> showMilestones, Action close)
    {
        backdrop = panel;
        this.art = art;
        this.font = font;
        this.selectEntry = selectEntry;
        this.openMap = openMap;
        this.showMilestones = showMilestones;

        foreach (Transform child in panel)
            child.gameObject.SetActive(false);

        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        panel.localScale = Vector3.one;
        Image shade = panel.GetComponent<Image>();
        if (shade == null) shade = panel.gameObject.AddComponent<Image>();
        shade.sprite = null;
        shade.type = Image.Type.Simple;
        shade.color = new Color(0.08f, 0.11f, 0.08f, 0.70f);
        shade.raycastTarget = true;

        book = Rect(panel, "Field Notes Journal", 0, 0, BookWidth, BookHeight);
        book.anchorMin = book.anchorMax = book.pivot = new Vector2(0.5f, 0.5f);
        book.anchoredPosition = new Vector2(0, 18);
        frame = Rect(book, "Journal book art", 0, 0, BookWidth, BookHeight).gameObject.AddComponent<RawImage>();
        frame.raycastTarget = false;

        RectTransform controls = Rect(book, "Notebook controls", 0, 0, BookWidth, BookHeight);
        navigation = controls.gameObject.AddComponent<CanvasGroup>();
        for (int i = 0; i < Sections.Length; i++)
        {
            JournalSection section = Sections[i];
            int top = 128 + 34*i;
            Button bookmark = MakeButton(controls, TabLabels[i] + " bookmark", null, BookmarkHitX, top-2,
                BookmarkHitWidth, BookmarkHeight+4, () => selectSection(section));
            bookmark.image.color = Color.clear;
            RectTransform ribbon = CreateBookmarkRibbon(bookmark.transform, i, top);
            bookmarkRibbons[i] = ribbon;
            bookmarkExtension = Mathf.Max(bookmarkExtension,
                ribbon.sizeDelta.x - (BookmarkTipX + BookmarkTipWidth - BookmarkRibbonX));
        }
        previousPage = CreatePageTab(controls, "Previous Page", 50, 154, true, () => movePage(-1));
        nextPage = CreatePageTab(controls, "Next Page", 697, 137, false, () => movePage(1));
        pageCount = Label(string.Empty, 343, 573, 194, 23, 17, Paper, TextAlignmentOptions.Center, controls);
        pageCount.name = "Journal page count";
        paperVisibility = Rect(book, "Notebook content", 0, 0, BookWidth, BookHeight).gameObject.AddComponent<CanvasGroup>();
        controls.SetAsLastSibling();
        MakeButton(book, "Close journal", "Close", 710, 63, 111, 33, close);
        SetFrame(art.Bookmark(0), true);
    }

    private Button CreatePageTab(Transform parent, string caption, int x, int width, bool previous, Action click)
    {
        const int top = 550;
        const int height = 35;
        Fill(parent, caption + " shadow", x, top+4, width, height, new Color32(104, 70, 36, 255));
        Button tab = MakeButton(parent, caption, null, x, top, width, height, click);
        tab.image.color = new Color32(236, 218, 170, 255);
        Fill(tab.transform, "Fold", 0, height-2, width, 2, new Color32(206, 183, 128, 255));
        int captionX = previous ? 24 : 4;
        Label(caption, captionX, 0, width-28, height, 17, Ink, TextAlignmentOptions.Center, tab.transform);
        int arrowX = previous ? 11 : width-13;
        int direction = previous ? -1 : 1;
        InkLine("Chevron", new[] { new Vector2(arrowX-direction*5, 12), new Vector2(arrowX, 17),
            new Vector2(arrowX-direction*5, 22) }, Ink, 1.5f, tab.transform);
        return tab;
    }

    internal void UpdatePageNavigation(int index, int count)
    {
        previousPage.interactable = index > 0;
        nextPage.interactable = index >= 0 && index < count-1;
        pageCount.text = $"{index+1} / {count}";
    }

    private RectTransform CreateBookmarkRibbon(Transform button, int index, int top)
    {
        const int padding = 8;
        RectTransform ribbon = Rect(button, "Selected ribbon", 0, 2, 0, BookmarkHeight);
        TextMeshProUGUI label = Label(TabLabels[index], padding, 0, 0, BookmarkHeight, 20,
            index == 0 ? Paper : Ink, TextAlignmentOptions.Center, ribbon);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        int minimumBand = BookmarkTipX - BookmarkRibbonX + BookmarkTipWidth;
        int bandWidth = Mathf.Max(minimumBand, Mathf.CeilToInt(label.GetPreferredValues().x) + 2*padding);

        Texture2D texture = art.Bookmark(index);
        // Extend a flat column of the active ribbon and reuse its original icon and tip.
        DrawSlice("Bookmark band", 0, bandWidth, BookmarkTipX-1, 1);
        DrawSlice("Bookmark tip", bandWidth, BookmarkTipWidth, BookmarkTipX, BookmarkTipWidth);
        ribbon.sizeDelta = new Vector2(bandWidth + BookmarkTipWidth, BookmarkHeight);
        label.rectTransform.sizeDelta = new Vector2(bandWidth - 2*padding, BookmarkHeight);
        label.transform.SetAsLastSibling();
        return ribbon;

        void DrawSlice(string name, int x, int width, int sourceX, int sourceWidth)
        {
            RawImage slice = Rect(ribbon, name, x, 0, width, BookmarkHeight).gameObject.AddComponent<RawImage>();
            slice.texture = texture;
            slice.uvRect = new Rect(sourceX / (float)BookWidth, (BookHeight-top-BookmarkHeight) / (float)BookHeight,
                sourceWidth / (float)BookWidth, BookmarkHeight / (float)BookHeight);
            slice.raycastTarget = false;
        }
    }

    internal void FitToPanel()
    {
        Vector2 size = backdrop.rect.size;
        if (size.x <= 0 || size.y <= 0) return;
        float frameHeight = Mathf.Min(size.y, size.x / ReferenceAspect);
        float scale = Mathf.Min(frameHeight * ReferenceAspect / (915f + bookmarkExtension), frameHeight / 602f);
        book.localScale = new Vector3(scale, scale, 1);
        book.anchoredPosition = new Vector2(-bookmarkExtension / 2f, 18f) * scale;
    }

    internal int OpeningFrameCount => art.OpeningFrameCount;
    internal Texture2D OpeningFrame(int index) => art.OpeningFrame(index);
    internal Texture2D TurnFrame(JournalSection section, int index) => art.TurnFrame(TabIndex(section), index);

    internal void SetFrame(Texture2D texture, bool showPage, bool showNavigation = true)
    {
        if (texture != null) frame.texture = texture;
        paperVisibility.alpha = showPage ? 1f : 0f;
        paperVisibility.blocksRaycasts = paperVisibility.interactable = showPage;
        navigation.alpha = showNavigation ? 1f : 0f;
        navigation.blocksRaycasts = navigation.interactable = showPage;
        for (int i = 0; i < bookmarkRibbons.Length; i++)
        {
            bool selected = showPage && i == selectedBookmark;
            RectTransform ribbon = bookmarkRibbons[i];
            RectTransform target = (RectTransform)ribbon.parent;
            target.anchoredPosition = new Vector2(selected ? BookmarkRibbonX : BookmarkHitX, target.anchoredPosition.y);
            target.sizeDelta = new Vector2(selected ? ribbon.sizeDelta.x : BookmarkHitWidth, target.sizeDelta.y);
            ribbon.gameObject.SetActive(selected);
        }
    }

    internal void SelectTab(JournalSection section, bool showPage = true)
    {
        selectedBookmark = TabIndex(section);
        SetFrame(art.Bookmark(selectedBookmark), showPage);
    }

    private static int TabIndex(JournalSection section)
    {
        int index = Array.IndexOf(Sections, section);
        return index < 0 ? 0 : index;
    }

    private void BeginPage()
    {
        if (page != null)
        {
            page.gameObject.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(page.gameObject);
            else UnityEngine.Object.DestroyImmediate(page.gameObject);
        }
        page = Rect(paperVisibility.transform, "Open spread", 0, 0, BookWidth, BookHeight);
    }

    internal void ShowProgress(string objective, LevelProgressionManager progression, bool hasMilestones,
        bool hasUndiscoveredMilestones)
    {
        BeginPage();
        if (hasUndiscoveredMilestones)
            ReserveUndiscoveredSpace(JournalSection.Progress, empty: false);
        RoomDefinition[] rooms = progression?.GetGameProgressionData()?.rooms?.Where(room => room != null).ToArray() ?? Array.Empty<RoomDefinition>();
        ProgressionState state = progression?.State;
        RoomDefinition activeRoom = rooms.FirstOrDefault(room => room.roomId == state?.currentRoomId);
        LevelDefinition[] activeLevels = activeRoom?.levels?.Where(level => level != null).ToArray();
        int total = rooms.Sum(room => room.levels?.Count(level => level != null) ?? 0);
        int cleared = rooms.Sum(room => CountCleared(room, progression));
        bool complete = total > 0 && cleared == total;

        Heading(complete ? "Investigation complete" : "Current objective", Left);
        RuleAt(Left, 180, Width-24, Rust);
        RectTransform task = PaperInsert(Left+3, 198, Width-8, 154, Paper, tilt: 1.5f, alignContents: true);
        SpriteIcon(task, art.Accessory(26), "Objective tape", 236, -9, 54, 17, 10f);
        if (activeRoom != null)
        {
            Fill(task, "Location highlight", 23, 16, Width-76, 24, complete ? GreenPaper : RosePaper);
            ProgressMarker(task, complete ? 13 : 19, 13, 14, 23);
            Label(activeRoom.displayName, 43, 15, Width-66, 27, 19, complete ? Green : Rust,
                parent: task, shrink: true);
        }
        ScrollText(string.IsNullOrWhiteSpace(objective) ? "No active objective." : objective,
            17, 53, Width-42, 89, 22, showScrollCue: true, parent: task);
        if (activeLevels != null && activeLevels.Length > 0)
            RoomCheckpoints(activeLevels, progression);

        Heading("Route so far", Right);
        RuleAt(Right, 180, Width-24, Green);
        if (hasMilestones)
            MakeButton(page, "Open milestones", "Milestones", Right+205, 185, 114, 30,
                () => showMilestones(true));
        if (total == 0)
        {
            Label("Progress data is unavailable.", Right, 196, Width, 75, 20, Muted);
            return;
        }

        Label($"{cleared} of {total} levels cleared", Right, 188, hasMilestones ? 198 : Width,
            28, 20, Green, shrink: hasMilestones);

        RoomDefinition[] recordedRooms = rooms.Where(room =>
            room == activeRoom || CountCleared(room, progression) > 0).ToArray();
        bool hasNextStop = recordedRooms.Length < rooms.Length;
        const int step = 42;
        int nextStopY = recordedRooms.Length * step + (recordedRooms.Length < 3 ? 50 : 14);
        int routeHeight = hasNextStop ? nextStopY + 92 : recordedRooms.Length * step;
        RectTransform route = Scroll(Right, 219, Width, 318, routeHeight);
        Vector2 Position(int i) => new Vector2(i % 2 == 0 ? 23 : 38, i*step + 16);
        for (int i = 1; i < recordedRooms.Length; i++)
        {
            Vector2 from = Position(i-1);
            Vector2 to = Position(i);
            InkCurve("Route between stops", from, from+new Vector2(-5, 20),
                to+new Vector2(11, -20), to, Rule, parent: route);
        }
        for (int i = 0; i < recordedRooms.Length; i++)
        {
            RoomDefinition room = recordedRooms[i];
            int count = CountCleared(room, progression);
            int roomTotal = room.levels?.Count(level => level != null) ?? 0;
            bool here = room == activeRoom && !complete;
            bool roomCleared = count == roomTotal && roomTotal > 0;
            Vector2 pin = Position(i);
            int x = Mathf.RoundToInt(pin.x) + 19;
            int y = i * step;
            if (here)
                PaperInsert(x, y, Width-x-6, 33, Highlight, route, 0.7f);
            ProgressMarker(route, here ? 19 : roomCleared ? 13 : -1, pin.x-13, pin.y-13, 26);
            Label(room.displayName, x+8, y+1, Width-x-19, 31, 20, roomCleared && !here ? Green : Ink,
                TextAlignmentOptions.MidlineLeft, route, shrink: true);
        }

        if (hasNextStop)
        {
            if (recordedRooms.Length > 0)
            {
                Vector2 from = Position(recordedRooms.Length-1) + new Vector2(0, 14);
                Vector2 to = new Vector2(119, nextStopY-3);
                InkCurve("Route continues", from, from+new Vector2(11, 32), to+new Vector2(-32, -14),
                    to, Rust, arrow: true, parent: route);
            }
            RectTransform stop = PaperInsert(72, nextStopY, 173, 85, Paper, route, -1.2f, alignContents: true);
            ProgressMarker(stop, 15, 74, 9, 25);
            Label("Next stop", 9, 37, 155, 24, 20, Ink, TextAlignmentOptions.Center, stop);
            Label("Undiscovered", 9, 61, 155, 19, 16, Muted, TextAlignmentOptions.Center, stop);
        }
    }

    private static int CountCleared(RoomDefinition room, LevelProgressionManager progression) =>
        room.levels?.Count(level => level != null && progression.IsLevelCleared(level.levelId)) ?? 0;

    private void RoomCheckpoints(LevelDefinition[] levels, LevelProgressionManager progression)
    {
        Accessory(1, Left+4, 366, Width-8, 166);
        Accessory(30, Left+248, 357, 24, 28, -15f);
        Label("This room", Left+53, 379, Width-65, 29, 22);
        int step = Math.Max(80, 237 / levels.Length);
        RectTransform checks = Scroll(Left+46, 413, 247, 111, 111, step * levels.Length);
        for (int i = 0; i < levels.Length; i++)
        {
            LevelDefinition level = levels[i];
            bool cleared = progression.IsLevelCleared(level.levelId);
            bool here = progression.State.currentLevelId == level.levelId;
            bool open = progression.IsLevelAccessible(level.levelId);
            int marker = cleared ? 13 : here ? 19 : open ? 14 : 15;
            string status = cleared ? "Cleared" : here ? "Current" : open ? "Available" : "Undiscovered";
            float x = i * step;
            ProgressMarker(checks, marker, x+step/2-13, 0, 26);
            if (cleared || here || open)
                Label(level.displayName, x, 34, step, 23, 19, Ink, TextAlignmentOptions.Top, checks, true);
            Label(status, x, cleared || here || open ? 61 : 35, step, 23, 18,
                here ? Rust : Muted, TextAlignmentOptions.Top, checks, true);
        }
    }

    private void ProgressMarker(RectTransform parent, int index, float x, float y, int size)
    {
        if (index < 0) return;
        string name = index switch
        {
            13 => "Cleared marker",
            14 => "Available marker",
            15 => "Locked marker",
            _ => "Current marker"
        };
        SpriteIcon(parent, art.Accessory(index), name, x, y, size, size);
        if (index == 13)
            Label("✓", x, y+4, size, size, 18, Green, TextAlignmentOptions.Top, parent);
    }

    internal void ShowEntries(JournalSection section, IReadOnlyList<JournalEntryDefinition> entries,
        int selected, Func<string, bool> isNew, JournalManager manager, GameProgressionData route)
    {
        BeginPage();
        bool hasUndiscovered = manager?.HasUndiscoveredEntries(section) == true;
        if (hasUndiscovered)
            ReserveUndiscoveredSpace(section, entries.Count == 0);
        string tab = TabLabels[TabIndex(section)];
        if (entries.Count == 0)
        {
            Heading(tab, Left);
            string empty = section == JournalSection.ChemistryNotes ? "No notes yet" :
                section == JournalSection.Discoveries ? "No discoveries yet" : "No clues or feedback yet";
            string purpose = section switch
            {
                JournalSection.ChemistryNotes => "Notes on structures and lab observations go here.",
                JournalSection.Discoveries => "Maps, materials, and records you inspect are filed here.",
                _ => "Hints you read and feedback from trial runs are filed here."
            };
            RectTransform note = PaperInsert(Left+4, 216, Width-8, 141, PageTint(section),
                tilt: 2.3f, alignContents: true);
            SpriteIcon(note, art.Accessory(26), "Tape", 235, -12, 65, 18, 7f);
            Label(empty, 12, 16, Width-32, 32, 24, parent: note, shrink: true);
            ScrollText(purpose, 12, 62, Width-32, 66, 21, parent: note);
            return;
        }

        JournalEntryDefinition entry = entries[selected];
        if (section == JournalSection.Progress)
        {
            Heading("Milestones", Left);
            MakeButton(page, "Back to route", "Back to route", Left, 192, 158, 31,
                () => showMilestones(false));
            EntryIndex(entries, entry, isNew, 240, 276);
            Heading(entry.title, Right, 66);
            PaperInsert(Right+3, 210, Width-7, 309, RosePaper, tilt: 1.6f);
            Accessory(30, Right+274, 198, 27, 28, 12f);
            RuleAt(Right+15, 222, 124, Rust);
            ScrollText(entry.body, Right+16, 231, Width-32, 268, 22, showScrollCue: true);
            return;
        }

        if (section == JournalSection.Discoveries)
        {
            ShowDiscoveries(entries, entry, isNew, route, hasUndiscovered);
            return;
        }

        if (section == JournalSection.ChemistryNotes)
            ShowNotes(entry, route, manager, hasUndiscovered);
        else
            ShowHelp(entry, manager, hasUndiscovered);
    }

    private void ReserveUndiscoveredSpace(JournalSection section, bool empty)
    {
        string caption = section == JournalSection.Progress ? "Undiscovered milestones" : "Undiscovered pages";
        if (empty)
        {
            ReservedInsert(Right+16, 216, Width-30, 180, "Space for new entries",
                caption, PageTint(section));
            return;
        }

        PaperInsert(Left+1, 111, 245, 24, PageTint(section), tilt: 0.8f);
        Accessory(15, Left+7, 114, 17, 17);
        Label(caption, Left+31, 111, 215, 24, 16, Muted, TextAlignmentOptions.Left);
    }

    private static Color32 PageTint(JournalSection section) => section switch
    {
        JournalSection.ChemistryNotes => AmberPaper,
        JournalSection.Discoveries => GreenPaper,
        JournalSection.FeedbackAndHints => BluePaper,
        _ => RosePaper
    };

    private static Color32 RecordPaper(string roomId, Color32 fallback) => roomId switch
    {
        "room1" => AmberPaper,
        "room2" => BluePaper,
        "room3" => LilacPaper,
        "room4" => RosePaper,
        "room5" => GreenPaper,
        "room6" => Paper,
        _ => fallback
    };

    private static Color32 RecordPaper(JournalEntryDefinition entry) =>
        RecordPaper(string.IsNullOrEmpty(entry.sourceRoomId) && entry.unlockType == JournalUnlockType.LevelCompleted
            ? entry.unlockId?.Split('_')[0] : entry.sourceRoomId, PageTint(entry.section));

    private RectTransform PaperInsert(float x, float y, float width, float height, Color tint,
        Transform parent = null, float tilt = -1.2f, bool alignContents = false)
    {
        RectTransform insert = Rect(parent ?? page, "Notebook insert", x, y, width, height);
        RectTransform backing = Rect(insert, "Paper backing", 0, 0, width, height);
        Tilt(alignContents ? insert : backing, tilt);
        float cut = Mathf.Min(6f, height * 0.11f);
        Vector2[] edge =
        {
            new Vector2(0, cut), new Vector2(cut, 1),
            new Vector2(width * 0.4f, 0), new Vector2(width * 0.78f, 1.5f),
            new Vector2(width-cut, 0), new Vector2(width, cut),
            new Vector2(width-1, height*0.59f), new Vector2(width, height-cut),
            new Vector2(width-cut, height-1), new Vector2(width*0.77f, height),
            new Vector2(width*0.72f, height-2.5f), new Vector2(width*0.64f, height-1),
            new Vector2(width*0.49f, height-cut*0.6f), new Vector2(cut, height),
            new Vector2(0, height-cut), new Vector2(1, height*0.43f)
        };
        AddMark(backing, "Paper shadow", 1, 2.5f, width, height, PaperShadow).SetPath(edge);
        AddMark(backing, "Paper", 0, 0, width, height, tint).SetPath(edge);
        return insert;
    }

    private void ReservedInsert(float x, float y, int width, int height, string field, string status,
        Color tint, int? accessory = 15)
    {
        RectTransform card = PaperInsert(x+3, y, width-6, height, tint, tilt: -2.1f, alignContents: true);
        SpriteIcon(card, art.Accessory(26), "Tape", width-75, -9, 56, 17, 8f);
        Label(field, 12, 12, width-24, 24, 19, Muted, parent: card, shrink: true);
        int center = height / 2;
        if (accessory is int icon)
            SpriteIcon(card, art.Accessory(icon), "Record marker", (width-28)/2, center-31, 28, 28);
        else
            Label("?", (width-38)/2, center-38, 38, 37, 30, Ochre, TextAlignmentOptions.Center, card);
        Label(status, 10, center+3, width-20, 27, 21, Muted, TextAlignmentOptions.Center, card);
        RuleAt(34, height-30, width-68, parent: card);
        RuleAt(42, height-17, width-96, parent: card);
    }

    private void ShowDiscoveries(IReadOnlyList<JournalEntryDefinition> entries, JournalEntryDefinition entry,
        Func<string, bool> isNew, GameProgressionData route, bool hasUndiscovered)
    {
        Heading("Discoveries", Left);
        RuleAt(Left, 182, Width, Green);

        Heading(entry.title, Right, 64);
        if (entry.entryId == MapEntry)
        {
            bool hasIndex = entries.Count > 1;
            if (hasIndex) EntryIndex(entries, entry, isNew, 199, 123);
            int recordHeight = hasIndex ? 179 : 296;
            RectTransform record = Rect(page, "Filed map record", Left+18, hasIndex ? 344 : 209, Width-46, recordHeight);
            Tilt(record, 2f);
            SpriteIcon(record, art.Accessory(2), "Lined map record", 0, 0, Width-46, recordHeight);
            SpriteIcon(record, art.Accessory(25), "Map record tape", 181, -9, 61, 23, 4f);
            Label("Filed from", 41, 17, 201, 29, 22, Green, parent: record);
            SpriteIcon(record, art.Accessory(22), "Lesson table", 35, 60, 36, 23);
            Label("Lesson Table", 79, 56, 155, 28, 21, parent: record);
            SpriteIcon(record, art.Accessory(9), "Room pin", 44, 93, 18, 24);
            Label("Introduction Hub", 79, 88, 160, 34, 19, Muted, parent: record);
            SpriteIcon(record, art.Accessory(23), "Found stamp", 132, hasIndex ? 124 : 158, 87, 46, 10f);
            DrawRoute(route);
            MakeButton(page, "View full map", "View full map", Right+61, 505, 194, 29, () => openMap());
            return;
        }

        EntryIndex(entries, entry, isNew, 199, 153);
        if (entry.entryId == "disc_room6_quality")
        {
            ShowMeltingRanges(entry);
            return;
        }

        string filedAs = entry.entryId switch
        {
            "disc_room4_intro" => "Setup review",
            "disc_room4_jar_selected" => "Reagent selection",
            "disc_room4_jar_added" => "Vessel check",
            "note_room4_warm_control" => "Warm-bath observation",
            "disc_room6_case" => "Structure comparison",
            "disc_room6_dispatch" or "disc_room6_prepared_charge" => "Sample handoff",
            "disc_room6_reaction" or "disc_room6_isolation" or "disc_room6_polish" => "Trial observation",
            "disc_room6_quality" => "Identity and purity check",
            _ => "Lab observation"
        };
        PaperInsert(Right+4, 206, Width-8, 318, RecordPaper(entry), tilt: -1.3f);
        Accessory(30, Right+269, 194, 25, 30, 12f);
        Label(filedAs, Right+16, 216, Width-52, 27, 20, Green);
        RuleAt(Right+16, 245, Width-43, Green);
        ScrollText(entry.body, Right+16, 255, Width-32, 256, 22, showScrollCue: true);
        if (hasUndiscovered)
            ReservedInsert(Left, 370, Width, 144, "Another lab record", "Undiscovered", GreenPaper);
    }

    private void EntryIndex(IReadOnlyList<JournalEntryDefinition> entries,
        JournalEntryDefinition selected, Func<string, bool> isNew, int top, int height)
    {
        RectTransform list = Scroll(Left, top, Width, height, entries.Count * 42);
        int selectedIndex = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            JournalEntryDefinition item = entries[i];
            bool fresh = isNew(item.entryId);
            Button row = MakeButton(list, "Entry " + item.entryId, null, 0, i*42, Width, 39,
                () => selectEntry(item.entryId));
            if (item == selected) selectedIndex = i;
            row.image.color = item == selected ? RecordPaper(item) : Paper;
            if (item == selected)
                SpriteIcon(list, art.Accessory(19), "Selected record pin", 3, i*42+9, 17, 21, -10f);
            int indent = item == selected ? 25 : 9;
            Label(item.title, indent, i*42+4, Width-indent-(fresh ? 34 : 9), 32, 21, Ink,
                parent: list, shrink: true);
            if (fresh)
                SpriteIcon(list, art.Accessory(24), "New discovery", Width-32, i*42+7, 23, 23);
        }

        list.anchoredPosition = new Vector2(0, Mathf.Max(0, (selectedIndex+1)*42-height));
    }

    private void DrawRoute(GameProgressionData route)
    {
        RoomDefinition[] rooms = route?.rooms?.Where(room => room != null).ToArray();
        if (rooms == null || rooms.Length == 0)
        {
            Label("Route data is unavailable.", Right, 230, Width, 50, 20, Muted);
            return;
        }

        if (art.Sketch(JournalSketch.ResearchWingRoute) != null &&
            rooms.Select(room => room.roomId).SequenceEqual(new[] { "room1", "room2", "room3", "room4", "room5", "room6" }))
        {
            const int top = 189;
            DrawSketch(JournalSketch.ResearchWingRoute, Right, top, Width, 279);
            DrawRouteIllustrations(top);
            Vector2Int[] names =
            {
                new(71, 60), new(245, 67), new(246, 171),
                new(77, 167), new(83, 269), new(244, 273)
            };
            for (int i = 0; i < rooms.Length; i++)
            {
                int nameWidth = i == 1 ? 126 : 140;
                Label(rooms[i].displayName, Right+names[i].x-nameWidth/2, top+names[i].y, nameWidth, 42, 17, Ink,
                    TextAlignmentOptions.Top, shrink: true);
            }
            return;
        }

        const int cardWidth = 140;
        const int cardHeight = 77;
        const int rowStep = 94;
        RectTransform sheet = Scroll(Right, 201, Width, 298, 16 + ((rooms.Length+1)/2)*rowStep);
        var corners = new Vector2[rooms.Length];
        for (int i = 0; i < rooms.Length; i++)
        {
            int row = i / 2;
            int col = row % 2 == 0 ? i % 2 : 1 - i % 2;
            int x = col == 0 ? 4 + row%2*3 : 174;
            int y = 9 + row*rowStep + (col == 0 ? 0 : 5);
            corners[i] = new Vector2(x, y);
        }
        for (int i = 1; i < rooms.Length; i++)
        {
            Vector2 from = corners[i-1];
            Vector2 to = corners[i];
            if (i % 2 == 1)
            {
                int direction = from.x < to.x ? 1 : -1;
                Vector2 start = from + new Vector2(direction == 1 ? cardWidth+3 : -3, 33);
                Vector2 end = to + new Vector2(direction == 1 ? -5 : cardWidth+4, 40);
                InkCurve("Route arrow", start, start + new Vector2(8*direction, 9),
                    end - new Vector2(9*direction, 0), end, Blue, arrow: true, parent: sheet);
            }
            else
            {
                Vector2 start = from + new Vector2(68, cardHeight+2);
                Vector2 end = to + new Vector2(77, -4);
                InkCurve("Route arrow", start, start + new Vector2(8, 3),
                    end + new Vector2(0, -5), end, Blue, arrow: true, parent: sheet);
            }
        }
        for (int i = 0; i < rooms.Length; i++)
        {
            (int fastener, float tilt) = rooms[i].roomId switch
            {
                "room2" => (30, -2.8f),
                "room3" => (31, 2f),
                "room4" => (25, -1.3f),
                "room5" => (30, -2.3f),
                "room6" => (31, 1.2f),
                _ => (26, 2.4f)
            };
            RectTransform card = PaperInsert(corners[i].x, corners[i].y, cardWidth, cardHeight,
                RecordPaper(rooms[i].roomId, Paper), sheet, tilt, alignContents: true);
            bool tape = fastener == 25 || fastener == 26;
            SpriteIcon(card, art.Accessory(fastener), "Map note fastener",
                tape ? 12 : cardWidth-24, -8, tape ? 42 : 18, tape ? 14 : 22, tape ? -7f : 10f);
            Label(rooms[i].displayName, 7, 5, cardWidth-14, cardHeight-10, 18, Ink,
                TextAlignmentOptions.Center, card, true);
        }
    }

    private void DrawRouteIllustrations(int top)
    {
        if (art.MapIllustrations == null) return;

        // Keep the route outline and arrows while replacing the marks inside each stop.
        Fill(page, "Hub stop paper", Right+49, top+18, 44, 25, new Color32(242, 227, 183, 255));
        Fill(page, "Hall stop paper", Right+207, top+28, 68, 23, new Color32(222, 237, 233, 255));
        Fill(page, "Ester stop paper", Right+210, top+126, 61, 30, new Color32(234, 225, 238, 255));
        Fill(page, "Reaction stop paper", Right+43, top+128, 68, 20, new Color32(242, 221, 208, 255));
        Fill(page, "Purification stop paper", Right+48, top+228, 63, 23, new Color32(224, 232, 201, 255));
        Fill(page, "Aspirin stop paper", Right+214, top+232, 63, 26, new Color32(242, 227, 183, 255));

        Vector2Int[] positions =
        {
            new(50, 11), new(220, 19), new(222, 117),
            new(56, 114), new(61, 220), new(224, 225)
        };
        for (int index = 0; index < positions.Length; index++)
        {
            Vector2Int at = positions[index];
            RawImage image = Rect(page, $"Room {index + 1} map illustration",
                Right+at.x, top+at.y, 42, 38).gameObject.AddComponent<RawImage>();
            image.texture = art.MapIllustrations;
            image.uvRect = new Rect(index / 6f, 0f, 1f / 6f, 1f);
            image.raycastTarget = false;
        }
    }

    private void ShowMeltingRanges(JournalEntryDefinition entry)
    {
        RectTransform note = PaperInsert(Left+3, 367, Width-7, 157, GreenPaper, tilt: 1.5f, alignContents: true);
        SpriteIcon(note, art.Accessory(30), "Check note pin", 267, -13, 26, 30, 12f);
        Label("What was checked", 17, 10, Width-48, 29, 22, Green, parent: note);
        ScrollText(entry.body, 17, 48, Width-41, 96, 20, showScrollCue: true, parent: note);

        RectTransform sketch = PaperInsert(Right+6, 212, Width-12, 253, Paper,
            tilt: -1.5f, alignContents: true);
        SpriteIcon(sketch, art.Accessory(26), "Range sketch tape", 232, -10, 51, 17, 9f);
        Label("Range sketches", 15, 10, 260, 29, 22, Blue, parent: sketch);
        Label("Examples for comparison", 15, 42, 263, 26, 17, Muted, parent: sketch);
        Fill(sketch, "Reference band", 176, 80, 34, 132, GreenPaper);
        var ranges = new (string Label, int Start, int End, Color32 Color)[]
        {
            ("Reference", 179, 207, Green), ("Similar", 182, 212, Blue),
            ("Shifted", 237, 267, Violet), ("Broad", 132, 212, Rust)
        };
        for (int i = 0; i < ranges.Length; i++)
        {
            var range = ranges[i];
            int y = 96+32*i;
            Label(range.Label, 15, y-12, 102, 25, 18, parent: sketch);
            Fill(sketch, "Range guide", 120, y, 161, 1, Rule);
            Fill(sketch, "Illustrated range", range.Start, y-2, range.End-range.Start, 5, range.Color);
            Fill(sketch, "Low edge", range.Start, y-6, 2, 12, range.Color);
            Fill(sketch, "High edge", range.End, y-6, 2, 12, range.Color);
        }
        InkLine("Warmer direction", new[] { new Vector2(119, 221), new Vector2(281, 221) }, Blue, 1.5f, sketch, true);
        Label("Warmer", 162, 225, 75, 22, 16, Blue, TextAlignmentOptions.Center, sketch);
    }

    private void ShowNotes(JournalEntryDefinition entry, GameProgressionData route, JournalManager manager,
        bool hasUndiscovered)
    {
        string source = LevelSource(entry, route);
        if (entry.entryId == "salicylic_acid")
        {
            ShowSalicylicNote(source, manager, entry.usageFact);
            return;
        }

        Heading(entry.title, Left, entry.entryId == CarboxylicAcidEntry || entry.entryId == FunctionalGroupReading ? 47 : 76);
        RuleAt(Left, 220, 263, Ochre);
        if (entry.entryId != CarboxylicAcidEntry)
        {
            int height = entry.body?.Length <= 200 || !string.IsNullOrEmpty(entry.usageFact) ? 213 : 323;
            PaperInsert(Right+5, 197, Width-11, height, RecordPaper(entry), tilt: -1.7f);
            Field("What I found", 6, Right+5, 151, Ochre);
            Accessory(30, Right+265, 183, 28, 31, 12f);
            ScrollText(entry.body, Right+20, 215, Width-42, height-38, 22, showScrollCue: true);
            ShowUsageFact(entry.usageFact, Right, 429);
            if (entry.title?.StartsWith("Produced Ester:", StringComparison.Ordinal) == true)
            {
                ShowEsterLinkage(entry.entryId);
                return;
            }
            if (entry.entryId == FunctionalGroupReading)
            {
                Label("Structure sketch", Left, 189, Width, 26, 19, Ochre);
                if (manager?.IsEntryUnlocked(CarboxylicAcidEntry) == true)
                {
                    MountStructure(JournalSketch.CarboxylicAcid, "Carboxylic acid example");
                }
                else
                {
                    ReservedInsert(Left, 247, Width, 183, "Structure sketch", "Unidentified",
                        AmberPaper, accessory: null);
                    Label("A sketch goes here once an example is recorded.", Left+11, 447,
                        Width-22, 48, 19, Muted, shrink: true);
                }
                return;
            }

            bool hasSource = !string.IsNullOrEmpty(source);
            PaperInsert(Left+4, 241, Width-12, 93, hasSource ? BluePaper : GreenPaper, tilt: 2f);
            Field(hasSource ? "Where seen" : "What this records", hasSource ? 9 : 6, Left+10, 246,
                hasSource ? Blue : Green);
            ScrollText(hasSource ? source : NoteContext(entry), Left+52, 280, Width-62, 48, 19);
            if (hasUndiscovered)
                ReservedInsert(Left, 359, Width, 133, "Another field note", "Undiscovered", AmberPaper);
            return;
        }

        Label("Structure sketch", Left, 189, Width, 26, 19, Ochre);
        MountStructure(JournalSketch.CarboxylicAcid, "Example   CH3-COOH");
        ShowUsageFact(entry.usageFact, Left, 494);

        PaperInsert(Right+3, 145, Width-6, 104, AmberPaper, tilt: 1.4f);
        Field("What I found", 6, Right, 151, Ochre);
        Label("Carboxylic acids contain the -COOH group.", Right+45, 186, Width-56, 58, 21);
        PaperInsert(Right+9, 266, Width-13, 111, GreenPaper, tilt: -1.9f);
        Field("Key clue", 7, Right, 270, Green);
        Label("C=O and -OH attach to the same carbon.", Right+45, 304, Width-56, 65, 21);
        if (!string.IsNullOrEmpty(source))
        {
            PaperInsert(Right+3, 401, Width-6, 120, BluePaper, tilt: 1.7f);
            Field("Where seen", 9, Right, 408, Blue);
            Accessory(8, Right+6, 446, 31, 17);
            Label(source, Right+45, 444, Width-56, 65, 21, shrink: true);
        }
    }

    private void ShowSalicylicNote(string source, JournalManager manager, string usageFact)
    {
        Heading("Salicylic Acid", Left);
        RuleAt(Left, 184, 224, Ochre);
        Label(source, Left, 195, Width, 33, 19, Ochre, shrink: true);
        Accessory(4, Left+1, 237, Width-7, 217);
        Accessory(26, Left+20, 232, 56, 18, 11f);
        JournalNotebookSketches.Draw(this, JournalSketch.SalicylicAcid);
        Label("Phenolic OH", 248, 232, 140, 24, 20, Blue);
        InkCurve("Phenolic hydroxyl arrow", new Vector2(357, 255), new Vector2(375, 266),
            new Vector2(336, 275), new Vector2(298, 276), Blue, arrow: true);
        InkCurve("Upper carboxyl brace", new Vector2(328, 303), new Vector2(360, 301),
            new Vector2(342, 336), new Vector2(366, 350), Rust);
        InkCurve("Lower carboxyl brace", new Vector2(366, 350), new Vector2(342, 366),
            new Vector2(366, 400), new Vector2(330, 419), Rust);
        Label("Carboxylic acid", 219, 427, 174, 28, 19, Rust);
        Label("Salicylic acid  C7H6O3", Left+3, 469, Width-9, 27, 20, Ochre);
        ShowUsageFact(usageFact, Left, 494);

        Heading("What I found", Right);
        RuleAt(Right, 184, 225, Ochre);
        PaperInsert(Right+3, 207, Width-8, 96, AmberPaper, tilt: 1.7f);
        Field("Key clue", 7, Right+11, 213, Ochre);
        Label("OH and COOH sit next to each other on the ring.", Right+56, 249, Width-67, 50, 20);

        bool salicylateSeen = manager?.IsEntryUnlocked(SalicylateTrial) == true;
        bool aspirinSeen = manager?.IsEntryUnlocked(AspirinTrial) == true;
        int slipY = 324;
        if (salicylateSeen)
        {
            SpecimenSlip("Salicylate trial", "COOH forms the ester.\nThe ring OH stays.",
                slipY, BluePaper, Blue, 26, 2.5f);
            slipY += 105;
        }
        if (aspirinSeen)
        {
            SpecimenSlip("Aspirin trial", "Ring OH forms an ester.\nCOOH stays.",
                slipY, RosePaper, Rust, 30, -2.4f);
            slipY += 105;
        }
        if (!salicylateSeen || !aspirinSeen)
        {
            if (slipY == 324)
                ReservedInsert(Right+8, 342, Width-17, 150, "Later observations",
                    "Use still undiscovered", AmberPaper);
            else
                SpecimenSlip("Later observation", "Use still undiscovered", slipY, Paper, Muted, 15, -1.5f);
        }
    }

    private void ShowUsageFact(string fact, int x, int y)
    {
        if (string.IsNullOrEmpty(fact)) return;
        Label("Outside the lab", x+10, y, Width-20, 23, 19, Green);
        Label(fact, x+10, y+23, Width-20, 39, 18, Muted, shrink: true);
    }

    private void SpecimenSlip(string title, string body, int y, Color32 paper, Color32 ink, int fastener, float tilt)
    {
        int offset = tilt > 0 ? 5 : 14;
        RectTransform slip = PaperInsert(Right+offset, y, Width-offset-6, 91, paper,
            tilt: tilt, alignContents: true);
        SpriteIcon(slip, art.Accessory(fastener), "Specimen fastener", 259-offset, -9, 31, 25, 13f);
        Label(title, 15, 9, Width-offset-54, 28, 22, ink, parent: slip);
        Label(body, 15, 40, Width-offset-30, 48, 20, parent: slip);
    }

    private void MountStructure(JournalSketch sketch, string caption)
    {
        PaperInsert(Left+1, 238, Width-2, 203, Paper);
        Accessory(4, Left+1, 248, Width-2, 182);
        JournalNotebookSketches.Draw(this, sketch);
        Accessory(26, Left+26, 231, 65, 19, -8f);
        Accessory(30, Left+271, 229, 34, 34, 9f);
        PaperInsert(Left+18, 454, Width-36, 36, AmberPaper);
        Label(caption, Left+25, 455, Width-50, 34, 20, Muted, TextAlignmentOptions.Center, shrink: true);
    }

    private void ShowEsterLinkage(string entryId)
    {
        PaperInsert(Left+6, 247, Width-12, 176, LilacPaper, tilt: 1.6f);
        Accessory(26, Left+240, 235, 51, 15, 9f);
        bool named = JournalNotebookSketches.TryDrawNamedEster(this, entryId, Left+13, 287,
            out string scent);
        Label(named ? "Product structure" : "Ester linkage", Left+20, 255, 240, 29, 23, Violet);
        if (named)
        {
            Label("Acid side", Left+23, 387, 130, 27, 19, Rust);
            Label("Alcohol side", Left+178, 387, 128, 27, 19, Blue);
            PaperInsert(Left+11, 439, Width-22, 62, GreenPaper, tilt: -1.2f);
            JournalNotebookSketches.DrawScentSketch(this, entryId, Left+23, 447);
            Label("Reference scent", Left+77, 442, 213, 27, 19, Green);
            Label(scent, Left+77, 469, 212, 25, 18, Muted, shrink: true);
            return;
        }
        JournalNotebookSketches.DrawEsterLinkage(this, Left+13, 287);
        InkCurve("Acid fragment", new Vector2(140, 386), new Vector2(145, 368),
            new Vector2(166, 367), new Vector2(181, 352), Rust, arrow: true);
        InkCurve("Alcohol fragment", new Vector2(311, 386), new Vector2(292, 372),
            new Vector2(317, 371), new Vector2(326, 353), Blue, arrow: true);
        Label("Acid side", Left+21, 387, 130, 27, 19, Rust);
        Label("Alcohol side", Left+177, 387, 128, 27, 19, Blue);
        Label("Compare both fragments with the model’s inputs.", Left+17, 449, Width-34, 49, 20);
    }

    private static string NoteContext(JournalEntryDefinition entry) => entry.entryId switch
    {
        "disc_room3_esterification_pattern" => "How reactant structures shape the product.",
        "disc_room3_invalid_structure" => "Connections to check after a model run.",
        "disc_room4_inspection" => "Which outputs are ready for inspection.",
        "note_room4_aspirin_crude" => "What the reaction produced before purification.",
        "note_room5_arrival" => "The mixture received for purification.",
        _ => "An observation from the lab."
    };

    private static string LevelSource(JournalEntryDefinition entry, GameProgressionData route)
    {
        if (entry.unlockType != JournalUnlockType.LevelCompleted || route?.rooms == null) return string.Empty;
        foreach (RoomDefinition room in route.rooms)
        {
            LevelDefinition level = room?.levels?.FirstOrDefault(candidate => candidate?.levelId == entry.unlockId);
            if (level != null) return $"{room.displayName} / {level.displayName}";
        }
        return string.Empty;
    }

    private void ShowHelp(JournalEntryDefinition entry, JournalManager manager, bool hasUndiscovered)
    {
        if (entry.entryId == "ResearchNote_FunctionGroups")
        {
            ShowHydroxylComparison();
            return;
        }
        if (entry.entryId == AspirinClue || entry.entryId == EmptyFilter)
        {
            ShowFiltration(entry.entryId == EmptyFilter, manager);
            return;
        }

        bool labmate = entry.title?.StartsWith("Labmate Hint:", StringComparison.Ordinal) == true;
        bool feedback = entry.unlockType == JournalUnlockType.FeedbackEvent && !labmate;
        Color32 accent = feedback ? Rust : Blue;
        Color32 tint = feedback ? RosePaper : RecordPaper(entry);
        Label(entry.title, Left, 139, Width-5, 85, 29, Ink, shrink: true);
        RuleAt(Left, 229, 215, accent);
        Field(labmate ? "From your labmate" : feedback ? "Filed after a trial" : "Kept for reference",
            feedback || labmate ? 10 : 7,
            Left+6, 244, accent);

        Heading(feedback ? "Run record" : "Clue record", Right);
        PaperInsert(Right+5, 200, Width-11, 319, tint, tilt: feedback ? 1.6f : -1.5f);
        Accessory(feedback ? 30 : 26, Right+264, 190, 34, 26, 10f);
        ScrollText(entry.body, Right+21, 225, Width-43, 276, 22, showScrollCue: true);
        if (hasUndiscovered)
            ReservedInsert(Left+5, 320, Width-10, 161, "More clues and feedback", "Undiscovered", BluePaper);
    }

    private void ShowHydroxylComparison()
    {
        Heading("Follow the OH", Left);
        Label("Functional Group Hall", Left, 195, Width, 29, 20, Blue);
        RuleAt(Left, 184, 232, Blue);
        PaperInsert(Left+4, 250, Width-11, 128, Paper, tilt: 1.6f);
        PaperInsert(Right+5, 257, Width-12, 176, GreenPaper, tilt: -1.8f);
        JournalNotebookSketches.DrawHydroxylStructures(this);

        RectTransform prompt = PaperInsert(Right+7, 143, Width-15, 100, AmberPaper,
            tilt: -1.9f, alignContents: true);
        SpriteIcon(prompt, art.Accessory(7), "Recall clue", 9, 11, 28, 31, 8f);
        SpriteIcon(prompt, art.Accessory(30), "Recall clip", 247, -13, 27, 31, -10f);
        Label("What is each OH attached to?", 45, 8, Width-66, 55, 22, Ochre, parent: prompt);

        RectTransform answers = Rect(page, "Hydroxyl annotations", 0, 0, BookWidth, BookHeight);
        Label("Chain carbon", Left+10, 422, Width-20, 28, 22, Green, parent: answers);
        Label("OH can bond to an end or a middle carbon.", Left+10, 457, Width-20, 49, 20, parent: answers);
        InkCurve("Point to the chain carbon", new Vector2(230, 435), new Vector2(287, 416),
            new Vector2(262, 369), new Vector2(208, 349), Green, arrow: true, parent: answers);
        Label("Ring carbon", Right+10, 443, Width-20, 27, 22, Blue, parent: answers);
        Label("OH bonds directly to the ring.", Right+10, 478, Width-20, 48, 20, parent: answers);
        InkCurve("Point to the ring carbon", new Vector2(662, 455), new Vector2(753, 456),
            new Vector2(749, 389), new Vector2(645, 350), Blue, arrow: true, parent: answers);

        Button recall = MakeButton(prompt, "OH recall", "Try recall", 45, 68, 148, 27, null);
        TMP_Text recallLabel = recall.GetComponentInChildren<TMP_Text>();
        recall.onClick.AddListener(() =>
        {
            bool visible = !answers.gameObject.activeSelf;
            answers.gameObject.SetActive(visible);
            recallLabel.text = visible ? "Try recall" : "Show answer";
        });
    }

    private void ShowFiltration(bool report, JournalManager manager)
    {
        bool emptyFilter = manager.IsEntryUnlocked(EmptyFilter);
        bool followUp = manager.HasSeenFollowUp(AspirinClue);
        bool isolated = manager.IsEntryUnlocked(AspirinIsolation);

        Heading(report ? "Empty filter" : "Aspirin Separation Clue", Left);
        RuleAt(Left, 184, 230, emptyFilter ? Rust : Blue);
        Label("Purification Lab", Left, 195, Width, 29, 20, Blue);
        if (emptyFilter)
        {
            PaperInsert(Left+7, 234, 179, 146, Paper, tilt: 1.8f);
            JournalNotebookSketches.DrawEmptyFilter(this, Left+25, 245);
            PaperInsert(Left+87, 361, Width-96, 105, RosePaper, tilt: 3.1f);
            Accessory(26, Left+259, 353, 47, 14, 4f);
            Label("What I saw", Left+102, 370, 188, 29, 22, Rust);
            Label("The filter caught no crystals.", Left+102, 406, 196, 52, 20);
            InkCurve("Back to the empty paper", new Vector2(269, 361), new Vector2(276, 321),
                new Vector2(259, 274), new Vector2(215, 275), Rust, arrow: true);
        }
        else
        {
            PaperInsert(Left+6, 239, Width-12, 197, BluePaper, tilt: 1.4f);
            Accessory(30, Left+268, 224, 24, 30, 12f);
            Field("Key clue", 7, Left+15, 250, Blue);
            string clue = PurificationHintBoard2D.ConceptClueFor(PurificationChainStage.AspirinIsolation, followUp ? 2 : 0);
            ScrollText(clue, Left+21, 297, Width-44, 125, 20);
        }

        Heading(followUp ? "Cool, then filter" : emptyFilter ? "Why it happened" : "What the filter keeps", Right);
        RuleAt(Right, 184, 261, emptyFilter ? Rust : Blue);
        if (emptyFilter)
            Label("The aspirin was still dissolved when it reached the filter.",
                Right+3, 200, Width-8, 73, 21);

        if (followUp)
        {
            PaperInsert(Right+5, 278, Width-14, 213, LilacPaper, tilt: -1.9f);
            Accessory(30, Right+250, 264, 29, 31, -9f);
            Label(isolated ? "What I changed" : "Next try", Right+20, 292, Width-40, 33, 22, Violet);
            JournalNotebookSketches.DrawCoolingBath(this, Right+21, 352, 108, 59);
            JournalNotebookSketches.DrawFilter(this, Right+202, 357, 84, 81);
            InkCurve("Cooling to filtration", new Vector2(Right+128, 376), new Vector2(Right+149, 354),
                new Vector2(Right+152, 415), new Vector2(Right+192, 402), Violet, arrow: true);
            Label("Crystals form", Right+20, 424, 145, 32, 19);
            Label("Solids stay", Right+183, 455, 119, 32, 19);
        }
        else if (!emptyFilter)
        {
            PaperInsert(Right+5, 216, Width-14, 246, BluePaper, tilt: -2f);
            Accessory(26, Right+245, 207, 50, 17, 11f);
            Label("Paper filter", Right+21, 231, 160, 31, 22, Blue);
            JournalNotebookSketches.DrawFilter(this, Right+17, 277, 139, 133);
            Label("Solid stays on the paper.", Right+185, 267, 115, 70, 19, Green);
            Label("Liquid passes through.", Right+185, 369, 115, 78, 19, Blue);
            InkCurve("Solids on the paper", new Vector2(Right+174, 292), new Vector2(Right+153, 280),
                new Vector2(Right+139, 307), new Vector2(Right+109, 303), Green, arrow: true);
            InkCurve("Liquid in the receiver", new Vector2(Right+174, 392), new Vector2(Right+149, 379),
                new Vector2(Right+144, 413), new Vector2(Right+124, 401), Blue, arrow: true);
        }
        else if (!isolated)
            ReservedInsert(Right+9, 295, Width-19, 168, "Next observation", "Undiscovered", BluePaper);

        if (!isolated) return;
        int resultY = followUp || !emptyFilter ? 502 : 321;
        Accessory(13, Right+5, resultY, 24, 24, -8f);
        Label("✓", Right+5, resultY+1, 24, 24, 17, Green, TextAlignmentOptions.Center);
        Label("Crystals isolated. Purity untested.", Right+37, resultY+2, Width-43, 35, 18, Green, shrink: true);
    }

    private void Field(string caption, int icon, int x, int y, Color32 color)
    {
        Accessory(icon, x, y, icon == 9 ? 24 : 34, 33);
        Label(caption, x+45, y+2, Width-47, 31, 22, color);
    }

    private void Heading(string text, int x, int height = 46) => Label(text, x, 139, Width, height, 32, Ink, shrink: true);

    private void RuleAt(int x, int y, int width, Color? color = null, Transform parent = null) =>
        InkCurve("Ink rule", new Vector2(x, y), new Vector2(x+width*0.27f, y+4),
            new Vector2(x+width*0.7f, y-3), new Vector2(x+width, y),
            color ?? Rule, parent: parent, thickness: 1f);

    private void InkCurve(string name, Vector2 start, Vector2 firstControl, Vector2 secondControl, Vector2 end,
        Color color, bool arrow = false, Transform parent = null, float thickness = 1.65f)
    {
        const int steps = 24;
        var path = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector2 first = Vector2.Lerp(start, firstControl, t);
            Vector2 second = Vector2.Lerp(firstControl, secondControl, t);
            Vector2 third = Vector2.Lerp(secondControl, end, t);
            path[i] = Vector2.Lerp(Vector2.Lerp(first, second, t), Vector2.Lerp(second, third, t), t);
        }
        InkLine(name, path, color, thickness, parent, arrow);
    }

    internal void InkLine(string name, Vector2[] path, Color color, float thickness,
        Transform parent = null, bool arrow = false)
    {
        Vector2 padding = Vector2.one * 8;
        Vector2 min = path[0];
        Vector2 max = path[0];
        foreach (Vector2 point in path)
        {
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        min -= padding;
        max += padding;
        Vector2[] localPath = Array.ConvertAll(path, point => point - min);
        AddMark(parent ?? page, name, min.x, min.y, max.x-min.x, max.y-min.y, color)
            .SetPath(localPath, thickness, arrow);
    }

    private static JournalNotebookMark AddMark(Transform parent, string name, float x, float y,
        float width, float height, Color color)
    {
        JournalNotebookMark mark = Rect(parent, name, x, y, width, height).gameObject.AddComponent<JournalNotebookMark>();
        mark.color = color;
        return mark;
    }

    internal void DrawSketch(JournalSketch sketch, int x, int y, int width, int height, Rect? uv = null)
    {
        Texture2D texture = art.Sketch(sketch);
        if (texture == null) return;
        RawImage image = Rect(page, sketch + " drawing", x, y, width, height).gameObject.AddComponent<RawImage>();
        image.texture = texture;
        if (uv.HasValue) image.uvRect = uv.Value;
        image.raycastTarget = false;
    }

    private void Accessory(int index, float x, float y, float width, float height, float angle = 0f) =>
        SpriteIcon(page, art.Accessory(index), "Journal accessory " + index, x, y, width, height, angle);

    private static void SpriteIcon(Transform parent, Sprite sprite, string name, float x, float y,
        float width, float height, float angle = 0f)
    {
        if (sprite == null) return;
        Image image = Rect(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        Tilt(image.rectTransform, angle);
    }

    private static void Tilt(RectTransform element, float angle)
    {
        Vector2 center = element.anchoredPosition + Vector2.Scale(element.sizeDelta, new Vector2(0.5f, -0.5f));
        element.pivot = new Vector2(0.5f, 0.5f);
        element.anchoredPosition = center;
        element.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private Button MakeButton(Transform parent, string name, string caption, float x, float y,
        float width, float height, Action clicked)
    {
        Image image = Fill(parent, name, x, y, width, height, Paper);
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color32(255, 245, 214, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color32(201, 174, 128, 255);
        button.colors = colors;
        if (clicked != null)
            button.onClick.AddListener(() => clicked());
        if (!string.IsNullOrEmpty(caption))
            Label(caption, 3, 0, width-6, height, 20, Ink, TextAlignmentOptions.Center,
                image.rectTransform, true);
        return button;
    }

    internal TextMeshProUGUI Label(string value, float x, float y, float width, float height,
        float size, Color? color = null, TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft,
        Transform parent = null, bool shrink = false)
    {
        RectTransform rect = Rect(parent ?? page, value ?? "Text", x, y, width, height);
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = value ?? string.Empty;
        label.color = color ?? Ink;
        label.fontSize = size;
        label.alignment = alignment;
        label.enableAutoSizing = shrink;
        label.fontSizeMin = Mathf.Max(13, size - 7);
        label.fontSizeMax = size;
        label.richText = false;
        label.raycastTarget = false;
        return label;
    }

    private void ScrollText(string words, float x, float y, int width, int height, int size,
        bool showScrollCue = false, Transform parent = null)
    {
        TextMeshProUGUI label = Label(words, 0, 0, width-2, height, size);
        int contentHeight = Mathf.Max(height, Mathf.CeilToInt(label.GetPreferredValues(words, width-2, 0).y) + 3);
        if (showScrollCue && contentHeight > height)
        {
            height -= 22;
            Label("Scroll to read more", x, y+height+3, width, 20, 15, Muted, TextAlignmentOptions.TopRight, parent);
        }
        RectTransform content = Scroll(x, y, width, height, contentHeight, parent: parent);
        label.transform.SetParent(content, false);
        label.rectTransform.anchoredPosition = Vector2.zero;
        label.rectTransform.sizeDelta = new Vector2(width-2, contentHeight);
    }

    private RectTransform Scroll(float x, float y, int width, int height, int contentHeight, int contentWidth = 0,
        Transform parent = null)
    {
        contentWidth = Mathf.Max(width, contentWidth);
        RectTransform viewport = Rect(parent ?? page, "Notebook viewport", x, y, width, height);
        RectTransform content = Rect(viewport, "Notebook scroll content", 0, 0, contentWidth, Mathf.Max(height, contentHeight));
        if (contentHeight <= height && contentWidth <= width) return content;
        Image raycast = viewport.gameObject.AddComponent<Image>();
        raycast.color = Color.clear;
        raycast.raycastTarget = true;
        viewport.gameObject.AddComponent<RectMask2D>();
        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = contentWidth > width;
        scroll.vertical = contentHeight > height;
        scroll.scrollSensitivity = 28f;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        return content;
    }

    private static Image Fill(Transform parent, string name, float x, float y, float width, float height,
        Color color)
    {
        Image image = Rect(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
    {
        GameObject item = new GameObject(name, typeof(RectTransform));
        item.layer = parent.gameObject.layer;
        RectTransform rect = (RectTransform)item.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }
}

