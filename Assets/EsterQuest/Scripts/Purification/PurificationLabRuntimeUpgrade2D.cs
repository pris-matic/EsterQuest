using TMPro;
using UnityEngine;

// Keeps previously saved Room 5 scenes playable when an editor-side rebuild
// has not yet been saved. The editor builder creates the same named layout.
public static class PurificationLabRuntimeUpgrade2D
{
    public static void Upgrade(PurificationBenchController2D bench)
    {
        if (bench == null) return;
        if (PuzzleSelectionManager.Instance == null &&
            bench.transform.parent != null &&
            bench.transform.parent.GetComponent<PuzzleSelectionManager>() == null)
            bench.transform.parent.gameObject.AddComponent<PuzzleSelectionManager>();
        bool esterBay = bench.Route.Stage == PurificationChainStage.Extraction;
        Transform bay = bench.transform;
        Transform monitor = bay.Find("InspectResult");
        if (monitor != null) monitor.gameObject.SetActive(false);
        Room5ChemistDDirector2D director = Object.FindAnyObjectByType<Room5ChemistDDirector2D>();
        if (director != null && bay.Find("ChemistDInspectionTable") == null)
            Table(bay, bench, director, esterBay ? new Vector2(23.5f, -11.5f) :
                new Vector2(-4.2f, -11f));
        if (!esterBay)
        {
            Transform aspirinProduct = bay.Find("ProductCollectionSlot");
            if (aspirinProduct != null && aspirinProduct.GetComponent<PurificationResultSample2D>() == null)
            {
                PurificationProductCollector2D old = aspirinProduct.GetComponent<PurificationProductCollector2D>();
                if (old != null) { old.enabled = false; Object.Destroy(old); }
                var visual = aspirinProduct.Find("VesselArtSlot")?.GetComponentInChildren<SpriteRenderer>();
                var label = aspirinProduct.Find("VesselLabel")?.GetComponent<TextMeshPro>();
                aspirinProduct.gameObject.AddComponent<PurificationResultSample2D>().Configure(bench, visual, label);
            }
            return;
        }
        if (bay.Find("WorkupPreFilter") != null) return;

        SpriteRenderer sourceSprite = bay.Find("SourceStation")?.GetComponentInChildren<SpriteRenderer>();
        if (sourceSprite == null || sourceSprite.sprite == null) return;
        Sprite sprite = sourceSprite.sprite;
        Material material = sourceSprite.sharedMaterial;
        TextMeshPro status = bay.Find("SendStatus")?.GetComponent<TextMeshPro>();
        TextMeshPro observation = bay.Find("ObservationCaption")?.GetComponent<TextMeshPro>();
        PurificationWorldRoute2D world = bay.GetComponent<PurificationWorldRoute2D>();
        PurificationConveyorPresenter2D presenter = bay.GetComponentInChildren<PurificationConveyorPresenter2D>();
        if (world == null || presenter == null) return;

        string[] obsolete = { "ExtractionPass1", "ExtractionPass2", "FractionDiverters",
            "BenzoateReceiverArtSlot", "PhenoxideReceiverArtSlot", "OrganicReceiverArtSlot",
            "OtherMethodsControl", "ConveyorSegments" };
        foreach (string name in obsolete)
        {
            Transform item = bay.Find(name);
            if (item != null) { item.gameObject.SetActive(false); Object.Destroy(item.gameObject); }
        }
        PurificationConveyorController2D previous = bay.GetComponent<PurificationConveyorController2D>();
        if (previous != null) { previous.enabled = false; Object.Destroy(previous); }
        world.Configure(bench, sprite, material, status);
        presenter.Configure(bench, null, world, observation);
        presenter.ConfigureWorldScreen(null);
        TextMeshPro stageLabel = bay.Find("StageLabel")?.GetComponent<TextMeshPro>();
        if (stageLabel != null) stageLabel.text = "5-2  ESTER WORKUP";
        TextMeshPro sourceLabel = bay.Find("SourceStation/EquipmentLabel")?.GetComponent<TextMeshPro>();
        if (sourceLabel != null) sourceLabel.text = "PREPARED ESTER";
        Transform send = bay.Find("SendSampleControl");
        if (send != null)
        {
            send.position = new Vector3(42f, -11.5f);
            send.GetComponent<PurificationWorldSend2D>()?.Configure(bench,
                (PurificationConveyorController2D)null, world);
        }
        Transform reset = bay.Find("ResetTrial");
        if (reset != null)
        {
            reset.position = new Vector3(37f, -11.5f);
            reset.GetComponent<PurificationResetControl2D>()?.Configure(bench, world,
                null);
        }

        Vector2 filter = new Vector2(27f, -3f);
        Vector2 funnel = new Vector2(32f, -3f);
        Vector2 dryer = new Vector2(37f, -3f);
        Vector2 distill = new Vector2(42f, -3f);
        Vector2 waste = new Vector2(27f, 4.5f);
        Vector2 productPoint = new Vector2(43f, 4.5f);
        Station(bay, "WorkupPreFilter", filter, "PRE-FILTER", sprite, material,
            new Color(0.68f, 0.64f, 0.45f));
        Station(bay, "WorkupFunnel", funnel, "SEPARATING FUNNEL", sprite, material,
            new Color(0.42f, 0.68f, 0.79f));
        Station(bay, "WorkupDryer", dryer, "DRYING CARTRIDGE", sprite, material,
            new Color(0.42f, 0.71f, 0.67f));
        Station(bay, "WorkupDistillation", distill, "DISTILLATION", sprite, material,
            new Color(0.55f, 0.65f, 0.79f));
        Lever(bay, bench, world, PurificationEsterControlId.PreFilter, new Vector2(27f, -7.4f), sprite, material);
        Lever(bay, bench, world, PurificationEsterControlId.Wash, new Vector2(32f, -7.4f), sprite, material);
        Lever(bay, bench, world, PurificationEsterControlId.Outlet, new Vector2(33.5f, 4.5f), sprite, material);
        Lever(bay, bench, world, PurificationEsterControlId.Drying, new Vector2(37f, -7.4f), sprite, material);
        Lever(bay, bench, world, PurificationEsterControlId.Distillation, new Vector2(42f, -7.4f), sprite, material);
        Station(bay, "AqueousWasteReceiver", waste, "AQUEOUS FRACTION", sprite, material,
            new Color(0.49f, 0.77f, 0.83f), false);
        Transform product = Station(bay, "WorkupResultShelf", productPoint, "RESULT SHELF",
            sprite, material, new Color(0.81f, 0.66f, 0.4f), false);
        product.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.8f, 1.7f);
        product.GetComponent<BoxCollider2D>().isTrigger = true;
        product.gameObject.AddComponent<PurificationResultSample2D>().Configure(bench,
            product.Find("EquipmentArtSlot").GetComponent<SpriteRenderer>(),
            product.Find("EquipmentLabel").GetComponent<TextMeshPro>());

        Rail(bay, world, sprite, material, PurificationPortId.SourceOut, PurificationPortId.WorkupPreFilterIn,
            new Vector2(24.3f, -3.5f), new Vector2(25.7f, -3.5f));
        Rail(bay, world, sprite, material, PurificationPortId.WorkupPreFilterOut, PurificationPortId.WorkupWashIn,
            new Vector2(28.3f, -3f), new Vector2(30.7f, -3f));
        Rail(bay, world, sprite, material, PurificationPortId.WorkupPreFilterBypassOut, PurificationPortId.WorkupWashIn,
            new Vector2(27f, -4f), new Vector2(27f, -5.5f),
            new Vector2(32f, -5.5f), new Vector2(32f, -4f));
        Rail(bay, world, sprite, material, PurificationPortId.WorkupOrganicOut, PurificationPortId.WorkupDryerIn,
            new Vector2(33.3f, -3f), new Vector2(35.7f, -3f));
        Rail(bay, world, sprite, material, PurificationPortId.WorkupAqueousOut, PurificationPortId.WorkupDryerIn,
            new Vector2(33.2f, -2f), new Vector2(33.2f, 0.6f),
            new Vector2(36.4f, 0.6f), new Vector2(36.4f, -2f));
        Rail(bay, world, sprite, material, PurificationPortId.WorkupOrganicOut, PurificationPortId.WorkupWasteIn,
            new Vector2(30.7f, -2f), new Vector2(29.2f, -2f),
            new Vector2(29.2f, 4.5f), new Vector2(28.3f, 4.5f));
        Rail(bay, world, sprite, material, PurificationPortId.WorkupAqueousOut, PurificationPortId.WorkupWasteIn,
            new Vector2(31.7f, -2f), new Vector2(31.7f, 6.5f),
            new Vector2(27f, 6.5f), new Vector2(27f, 5.5f));
        Rail(bay, world, sprite, material, PurificationPortId.WorkupDryerOut, PurificationPortId.WorkupDistillIn,
            new Vector2(38.3f, -3f), new Vector2(40.7f, -3f));
        Rail(bay, world, sprite, material, PurificationPortId.WorkupDryerBypassOut, PurificationPortId.WorkupDistillIn,
            new Vector2(37f, -4f), new Vector2(37f, -5.5f),
            new Vector2(42f, -5.5f), new Vector2(42f, -4f));
        Rail(bay, world, sprite, material, PurificationPortId.WorkupDistillOut, PurificationPortId.WorkupProductIn,
            new Vector2(41.4f, -2f), new Vector2(41.4f, 2.4f),
            new Vector2(42.2f, 2.4f), new Vector2(42.2f, 3.5f));
        Rail(bay, world, sprite, material, PurificationPortId.WorkupDistillBypassOut, PurificationPortId.WorkupProductIn,
            new Vector2(43.3f, -3f), new Vector2(45.5f, -3f),
            new Vector2(45.5f, 4.5f), new Vector2(44.3f, 4.5f));
        world.RefreshRoute();
    }

    private static void Table(Transform bay, PurificationBenchController2D bench,
        Room5ChemistDDirector2D director, Vector2 position)
    {
        SpriteRenderer source = bay.Find("SourceStation")?.GetComponentInChildren<SpriteRenderer>();
        if (source == null) return;
        Transform table = New(bay, "ChemistDInspectionTable", position);
        Box(table, "TableArtSlot", position, new Vector2(1.6f, 2f), source.sprite,
            source.sharedMaterial, new Color(0.58f, 0.44f, 0.33f));
        Text(table, "TableLabel", "D: CHECK JAR", position + Vector2.up * 1.5f);
        table.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.9f, 2f);
        table.GetComponent<BoxCollider2D>().isTrigger = true;
        table.gameObject.AddComponent<Room5InspectionTable2D>().Configure(bench, director);
    }

    private static Transform Station(Transform parent, string name, Vector2 position,
        string title, Sprite sprite, Material material, Color color, bool solid = true)
    {
        Transform station = New(parent, name, position);
        Box(station, "EquipmentArtSlot", position,
            new Vector2(2.6f, 2f), sprite, material, color);
        if (solid) station.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(2.6f, 2f);
        Text(station, "EquipmentLabel", title, position + Vector2.up * 1.7f);
        return station;
    }

    private static void Lever(Transform bay, PurificationBenchController2D bench,
        PurificationWorldRoute2D world, PurificationEsterControlId id, Vector2 position,
        Sprite sprite, Material material)
    {
        Transform item = New(bay, id + "Lever", position);
        Box(item, "LeverArtSlot", position, new Vector2(1f, 1.2f), sprite, material,
            new Color(0.35f, 0.62f, 0.76f));
        Text(item, "LeverName", PurificationEsterWorkupControl2D.ControlName(id).ToUpperInvariant(),
            position + Vector2.up * 1.2f);
        TextMeshPro setting = Text(item, "ChoiceLabel", "CHOOSE", position + Vector2.down * 1.15f);
        item.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(2.2f, 1.5f);
        item.GetComponent<BoxCollider2D>().isTrigger = true;
        item.gameObject.AddComponent<PurificationEsterWorkupControl2D>().Configure(bench, world, id, setting);
    }

    private static void Rail(Transform bay, PurificationWorldRoute2D world, Sprite sprite,
        Material material, PurificationPortId from, PurificationPortId to, params Vector2[] points)
    {
        Transform root = bay.Find("WorkupTracks");
        if (root == null) root = New(bay, "WorkupTracks", Vector2.zero);
        Transform item = New(root, from + "_to_" + to, Vector2.zero);
        var segment = item.gameObject.AddComponent<PurificationConveyorSegment2D>();
        segment.Configure(from, to, points);
        segment.SetStyle(sprite, material);
        world.RegisterSegment(segment);
    }

    private static Transform New(Transform parent, string name, Vector2 position)
    {
        var item = new GameObject(name).transform;
        item.SetParent(parent, false);
        item.position = position;
        return item;
    }

    private static SpriteRenderer Box(Transform parent, string name, Vector2 position,
        Vector2 size, Sprite sprite, Material material, Color color)
    {
        Transform item = New(parent, name, position);
        var visual = item.gameObject.AddComponent<SpriteRenderer>();
        visual.sprite = sprite;
        visual.sharedMaterial = material;
        visual.color = color;
        visual.sortingOrder = 6;
        item.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
        return visual;
    }

    private static TextMeshPro Text(Transform parent, string name, string content, Vector2 position)
    {
        var labelObject = new GameObject(name, typeof(RectTransform));
        Transform item = labelObject.transform;
        item.SetParent(parent, false);
        item.position = position;
        var text = item.gameObject.AddComponent<TextMeshPro>();
        text.text = content;
        text.fontSize = 3.2f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.11f, 0.21f, 0.27f);
        text.rectTransform.sizeDelta = new Vector2(5f, 1f);
        return text;
    }
}
