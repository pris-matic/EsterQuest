using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

// Shared by the scene migration and a runtime fallback for older saved Room 6 scenes.
public static class AspirinTrialRoomBuilder2D
{
    public const float West = -44f, East = 40f, South = -32f, North = 22f;
    private const float BeltFootprintWidth = 0.78f;
    private static readonly Color[] StationAccent = {
        Color.clear,
        new Color(0.19f, 0.47f, 0.67f),
        new Color(0.35f, 0.38f, 0.69f),
        new Color(0.66f, 0.35f, 0.17f),
        new Color(0.12f, 0.50f, 0.42f),
        new Color(0.55f, 0.28f, 0.55f),
        new Color(0.51f, 0.40f, 0.13f)
    };
    private static Sprite square;
    private static Material material;

    public static AspirinTrialController2D Build(Transform room)
    {
        if (room == null || room.name != "Room6-AspirinApplicationChamber")
            throw new ArgumentException("Room 6 root is required.");
        Transform existing = room.Find("Room6_ConnectedTrial");
        if (existing != null)
        {
            if (existing.Find("PreparationBalance") == null)
            {
                // Saved older trials have analyzer wiring that cannot feed a
                // prepared flask. Replace the subtree when entering that room.
                Transform canvas = existing.Find("EndingCanvas");
                if (canvas != null) canvas.SetParent(room, true);
                existing.name = "Room6_PreviousTrial";
                existing.gameObject.SetActive(false);
                if (Application.isPlaying) UnityEngine.Object.Destroy(existing.gameObject);
                else UnityEngine.Object.DestroyImmediate(existing.gameObject);
                return Build(room);
            }
            Transform oldTitle = room.Find("ArrivalTitle");
            if (oldTitle != null) oldTitle.gameObject.SetActive(false);
            EnsureWarmBathControls(room, existing);
            RefreshExistingWayfinding(room, existing);
            foreach (string name in new[] { "QualityCheck", "QualityCheckLabel",
                "QualityAnalyzerArtSlot", "QualityReferenceLabel" })
            {
                Transform legacy = existing.Find(name);
                if (legacy != null) legacy.gameObject.SetActive(false);
            }
            Transform mentor = existing.Find("Mentor_Aspirin_Trial");
            if (mentor != null) mentor.position = new Vector3(-31f, -19.5f);
            Transform mentorName = existing.Find("MentorName");
            if (mentorName != null) mentorName.position = new Vector3(-31f, -20.6f);
            return existing.GetComponent<AspirinTrialController2D>();
        }
        Transform floor = room.Find("Floor/Visual");
        SpriteRenderer floorArt = floor != null ? floor.GetComponent<SpriteRenderer>() : null;
        if (floorArt == null || floorArt.sprite == null)
            throw new InvalidOperationException("Room 6 floor sprite is missing.");
        square = floorArt.sprite;
        material = floorArt.sharedMaterial;
        ExpandRoom(room);

        Transform old = room.Find("Room6_Capstone");
        if (old != null) old.gameObject.SetActive(false);
        Transform root = New(room, "Room6_ConnectedTrial", Vector2.zero);
        AspirinTrialController2D controller = root.gameObject.AddComponent<AspirinTrialController2D>();
        BuildWorld(root, controller, out AspirinTrialSample2D vial,
            out AspirinTrialSample2D jar, out AspirinTrialSample2D polished,
            out AspirinTrialConveyor2D conveyor,
            out AspirinTrialDock2D starterDock, out AspirinTrialDock2D partnerDock,
            out AspirinTrialHeater2D heater, out AspirinTrialNarrative2D narrative);
        controller.Configure(vial, jar, conveyor, starterDock, partnerDock, heater,
            polished);
        MoveEnding(old, root, narrative);
        if (old != null)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(old.gameObject);
            else UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        LevelManager manager = room.GetComponent<LevelManager>();
        LevelEntryTrigger arrival = room.Find("ArrivalTrigger")?.GetComponent<LevelEntryTrigger>();
        if (manager != null) SetObjective(manager, controller);
        if (arrival != null) SetObjective(arrival, controller);
        return controller;
    }

    // Existing saved scenes also receive the new world controls at runtime.
    // The editor migration then persists the same arrangement to the scene.
    private static void EnsureWarmBathControls(Transform room, Transform root)
    {
        AspirinTrialController2D owner = root.GetComponent<AspirinTrialController2D>();
        AspirinTrialHeater2D heater = root.Find("Push_Heater")
            ?.GetComponent<AspirinTrialHeater2D>();
        if (owner == null || heater == null) return;
        SpriteRenderer floorArt = room.Find("Floor/Visual")
            ?.GetComponent<SpriteRenderer>();
        if (floorArt == null || floorArt.sprite == null) return;
        square = floorArt.sprite;
        material = floorArt.sharedMaterial;

        Transform parked = root.Find("HeaterParked");
        if (parked == null)
        {
            Vector2 parkPosition = heater.transform.position;
            parked = New(root, "HeaterParked", parkPosition);
            Box(parked, "ParkedArtSlot", parkPosition, new Vector2(1.7f, 1.25f),
                new Color(0.54f, 0.7f, 0.72f, 0.55f), 3);
            Label(root, "HeaterParkedLabel", "PARK HEATER",
                parkPosition + Vector2.down * 1.1f, 0.44f,
                new Vector2(4f, 0.65f));
        }
        heater.ConfigureParked(parked);

        Transform bath = root.Find("BathArtSlot");
        if (bath == null) return;
        if (root.Find("VesselLift") == null)
            Control(root, owner, root.Find("OneSampleConveyor")
                    ?.GetComponent<AspirinTrialConveyor2D>(),
                "VesselLift", (Vector2)bath.position + new Vector2(4f, 2f),
                AspirinTrialControlKind.LiftVessel);
        Transform status = root.Find("RigWarmStatus");
        if (status == null)
            status = Label(root, "RigWarmStatus", "BATH IDLE · LOAD REAGENTS",
                (Vector2)bath.position + new Vector2(1f, 3.1f),
                0.44f, new Vector2(9f, 0.8f)).transform;
        owner.ConfigureWarmStatus(status.GetComponent<TMP_Text>());
    }

    // Let an older saved scene show the new placeholders immediately during
    // play; the editor migration persists the same arrangement on its next run.
    public static void RefreshExistingWayfinding(Transform room, Transform root)
    {
        if (room == null || room.name != "Room6-AspirinApplicationChamber" ||
            root == null || root.Find("Station1Area") == null) return;
        SpriteRenderer floorArt = room.Find("Floor/Visual")
            ?.GetComponent<SpriteRenderer>();
        if (floorArt == null || floorArt.sprite == null) return;
        square = floorArt.sprite;
        material = floorArt.sharedMaterial;
        if (root.Find("PreparationBalance") == null) return;
        EnsureWarmBathControls(room, root);
        Transform oldLabel = root.Find("PolishApparatusLabels");
        if (oldLabel != null) oldLabel.gameObject.SetActive(false);
        TMP_Text distillation = root.Find("OneSampleConveyor/DistillationLabel")
            ?.GetComponent<TMP_Text>();
        if (distillation != null) distillation.text = "DISTILLATION BRANCH";
        if (root.Find("Station1Header") == null) AddStationWayfinding(root);
        ArrangeStation2And3Footprints(root);
        ApplyLighterControls(root);
        EnsureCatalystSourceControls(root, root.GetComponent<AspirinTrialController2D>());
        EnsureInteriorViewportLimit(room, root);
        RemoveObsoleteCrudeRinseControls(root);
        ArrangeReactionStation(root);
        EnsurePourVisual(root);
        ReplaceLegacyWorkup(root);
        ArrangeWorkupWaterSources(root);
        ArrangeIsolationAccess(root);
        MirrorIsolationRouteIfNeeded(root);
        EnsureIceWaterStations(root, root.GetComponent<AspirinTrialController2D>());
        EnsureIsolationProcessGuard(root);
        EnsureFirstFilterSetup(root, root.GetComponent<AspirinTrialController2D>());
        BuildLateHandoffs(root, root.GetComponent<AspirinTrialController2D>());
        AlignStationPalette(root);
        EnsureRoomHintBoards(root);
        ApplyStationRoomPresentation(room, root);
        if (Application.isPlaying && room.Find("Room6StationRooms") != null)
            AspirinTrialBeltArtwork2D.Build(root);
    }

    // Editor-only layout refresh while retaining the one-time ending canvas.
    public static AspirinTrialController2D Rebuild(Transform room)
    {
        if (Application.isPlaying)
            throw new InvalidOperationException("Do not rebuild the trial during play.");
        Transform existing = room?.Find("Room6_ConnectedTrial");
        if (existing != null)
        {
            Transform canvas = existing.Find("EndingCanvas");
            if (canvas != null) canvas.SetParent(room, true);
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }
        return Build(room);
    }

    private static void BuildWorld(Transform root, AspirinTrialController2D owner,
        out AspirinTrialSample2D vial, out AspirinTrialSample2D jar,
        out AspirinTrialSample2D polished,
        out AspirinTrialConveyor2D conveyor, out AspirinTrialDock2D starterDock,
        out AspirinTrialDock2D partnerDock, out AspirinTrialHeater2D heater,
        out AspirinTrialNarrative2D narrative)
    {
        Label(root, "Title", "ASPIRIN: ONE CONNECTED TRIAL",
            new Vector2(-2f, 20.7f), 1.05f, new Vector2(23f, 1.2f));
        Box(root, "Station1Area", new Vector2(-31f, 10f),
            new Vector2(22f, 18f), new Color(0.37f, 0.7f, 0.8f, 0.18f), -10);
        Box(root, "Station2Area", new Vector2(-6.75f, 10f),
            new Vector2(18.5f, 18f), new Color(0.38f, 0.65f, 0.82f, 0.18f), -10);
        Box(root, "Station3Area", new Vector2(22.25f, 10f),
            new Vector2(31.5f, 18f), new Color(0.88f, 0.67f, 0.38f, 0.18f), -10);
        Box(root, "Station4Area", new Vector2(24f, -16f),
            new Vector2(28f, 24f), new Color(0.43f, 0.75f, 0.65f, 0.18f), -10);
        Box(root, "Station5Area", new Vector2(-5.5f, -18f),
            new Vector2(24f, 22f), new Color(0.72f, 0.58f, 0.82f, 0.18f), -10);
        Box(root, "Station6Area", new Vector2(-31f, -18f),
            new Vector2(22f, 20f), new Color(0.62f, 0.74f, 0.57f, 0.18f), -10);
        // One low partition guides the clockwise path without turning it into
        // separate rooms; the player and labmate round its open east end.
        Transform guideWall = New(root, "Room6GuideWall", new Vector2(-7.5f, -1.5f));
        Box(guideWall, "Visual", guideWall.position, new Vector2(73f, 0.8f),
            new Color(0.19f, 0.3f, 0.35f), 3);
        guideWall.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(73f, 0.8f);
        Label(root, "MoveTitle", "1  INSPECT + CARRY",
            new Vector2(-37f, 13.4f), 0.7f, new Vector2(11f, 0.8f));
        Label(root, "InspectTitle", "2  TARE + WEIGH + LOAD",
            new Vector2(-23f, 13.4f), 0.66f, new Vector2(10f, 0.8f));
        Label(root, "RigTitle", "3  DOSE + WARM",
            new Vector2(-5f, 11.6f), 0.7f, new Vector2(13f, 0.8f));
        Label(root, "RouteTitle", "4  ISOLATE CRUDE SOLID",
            new Vector2(17f, 10.7f), 0.73f, new Vector2(16f, 0.8f));
        Label(root, "PolishTitle", "5  RECRYSTALLIZE + DRY",
            new Vector2(-3f, -13.8f), 0.73f, new Vector2(15f, 0.8f));
        Label(root, "ReviewTitle", "6  MENTOR CHECK",
            new Vector2(17f, -13.6f), 0.73f, new Vector2(15f, 0.8f));
        Label(root, "ToAnalyze", "NEXT  →", new Vector2(-18f, 5f),
            0.64f, new Vector2(3f, 0.8f));
        Label(root, "ToRig", "NEXT  →", new Vector2(7f, 5f),
            0.64f, new Vector2(3f, 0.8f));
        Label(root, "ToRoute", "NEXT  ↓", new Vector2(35f, -1.5f),
            0.64f, new Vector2(3f, 0.8f));
        Label(root, "ToPolish", "NEXT  ←  TAKE JAR TO POLISHING",
            new Vector2(7f, -19f), 0.5f, new Vector2(5.5f, 1.4f));
        Label(root, "ToMentor", "NEXT  ←", new Vector2(-18f, -19f),
            0.64f, new Vector2(3f, 0.8f));
        Label(root, "Hint", "One batch: each station's result becomes the next station's input.",
            new Vector2(-6f, -4.6f), 0.48f, new Vector2(18f, 1.2f));

        Transform rigMovement = New(root, "RigPushBounds", new Vector2(-5f, 3f));
        BoxCollider2D rigBounds = rigMovement.gameObject.AddComponent<BoxCollider2D>();
        rigBounds.isTrigger = true;
        rigBounds.size = new Vector2(13f, 14.8f);

        var starters = new[] {
            (AspirinTrialStarter.SalicylicAcid, "SALICYLIC ACID", "Phenolic ring OH and free COOH", new Vector2(-41f, 7f)),
            (AspirinTrialStarter.BenzoicAcid, "BENZOIC ACID", "Free COOH; no phenolic ring OH", new Vector2(-38f, 7f)),
            (AspirinTrialStarter.MethylSalicylate, "METHYL SALICYLATE", "Phenolic OH; COOH is a methyl ester", new Vector2(-35f, 7f)),
            (AspirinTrialStarter.Phenol, "PHENOL", "Phenolic ring OH; no COOH", new Vector2(-32f, 7f))
        };
        foreach (var item in starters)
            StarterRack(root, owner, item.Item2, item.Item1, item.Item3, item.Item4);
        var partners = new[] {
            (AspirinTrialPartner.EthanoicAnhydride, "ETHANOIC ANHYDRIDE", "CH3CO–O–COCH3; acetyl donor", new Vector2(-10f, 8f)),
            (AspirinTrialPartner.PropanoicAnhydride, "PROPANOIC ANHYDRIDE", "CH3CH2CO–O–COCH2CH3; longer acyl donor", new Vector2(-7f, 8f)),
            (AspirinTrialPartner.EthanoicAcid, "ETHANOIC ACID", "CH3COOH; acid, not the target acetyl donor here", new Vector2(-4f, 8f)),
            (AspirinTrialPartner.Ethanol, "ETHANOL", "CH3CH2OH; alcohol in an earlier ester route", new Vector2(-1f, 8f))
        };
        foreach (var item in partners)
        {
            Model(root, owner, item.Item2, AspirinTrialStarter.None, item.Item1,
                item.Item3, item.Item4, rigBounds, new Color(0.87f, 0.66f, 0.42f));
            Label(root, "PartnerFragment_" + item.Item1,
                item.Item1 == AspirinTrialPartner.EthanoicAnhydride ? "CH3CO–O–COCH3" :
                item.Item1 == AspirinTrialPartner.PropanoicAnhydride ? "C2H5CO–O–COC2H5" :
                item.Item1 == AspirinTrialPartner.EthanoicAcid ? "CH3COOH" : "CH3CH2OH",
                item.Item4 + Vector2.down * 1.4f, 0.29f,
                new Vector2(2.9f, 0.7f));
        }
        starterDock = null;
        partnerDock = Dock(root, owner, "PartnerDock", new Vector2(1f, 8f), false);
        Control(root, owner, null, "StarterDispatchPad", new Vector2(-34f, -1f),
            AspirinTrialControlKind.DispatchHeldStarter);
        Control(root, owner, null, "StarterReset", new Vector2(-40f, 11f),
            AspirinTrialControlKind.ResetDispatch);

        // Mounted bath and vessel, with one pushable heater and one catalyst switch.
        Box(root, "BathArtSlot", new Vector2(-4f, 4f), new Vector2(2.5f, 2.1f),
            new Color(0.37f, 0.68f, 0.8f), 4);
        Box(root, "VesselArtSlot", new Vector2(-4f, 4f), new Vector2(0.9f, 1.1f),
            new Color(0.92f, 0.89f, 0.66f), 5);
        Label(root, "BathLabel", "CONTROLLED WATER BATH", new Vector2(-4f, 5.4f),
            0.49f, new Vector2(6f, 0.9f));
        Transform stop = New(root, "HeaterStop", new Vector2(-4f, 1f));
        Box(stop, "StopArtSlot", stop.position, new Vector2(1.5f, 1.1f),
            new Color(0.91f, 0.75f, 0.35f, 0.55f), 3);
        Label(root, "HeaterStopLabel", "WARMING STOP", new Vector2(-4f, -0.1f),
            0.44f, new Vector2(4f, 0.65f));
        Transform parked = New(root, "HeaterParked", new Vector2(-8f, 1f));
        Box(parked, "ParkedArtSlot", parked.position, new Vector2(1.7f, 1.25f),
            new Color(0.54f, 0.7f, 0.72f, 0.55f), 3);
        Label(root, "HeaterParkedLabel", "PARK HEATER", new Vector2(-8f, -0.1f),
            0.44f, new Vector2(4f, 0.65f));
        Transform heaterRoot = New(root, "Push_Heater", new Vector2(-8f, 1f));
        heaterRoot.gameObject.layer = 3;
        heaterRoot.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.2f, 1.1f);
        Rigidbody2D heaterBody = heaterRoot.gameObject.AddComponent<Rigidbody2D>();
        heaterBody.bodyType = RigidbodyType2D.Dynamic;
        heaterBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        Box(heaterRoot, "HeaterArtSlot", heaterRoot.position, new Vector2(1.2f, 1.1f),
            new Color(0.9f, 0.46f, 0.27f), 5);
        heaterRoot.gameObject.AddComponent<PushableObject>();
        heater = heaterRoot.gameObject.AddComponent<AspirinTrialHeater2D>();
        heater.Configure(owner, stop, parked, rigBounds);

        vial = Sample(root, owner, "ReactionVialShelf", new Vector2(1f, 3f), true);
        jar = Sample(root, owner, "ResultJarShelf", new Vector2(25f, 3f), false);

        Transform routeRoot = New(root, "OneSampleConveyor", Vector2.zero);
        var rails = new[] {
            Rail(routeRoot, AspirinTrialRailKind.Feed, new Vector2(9f, 4f), new Vector2(11f, 4f)),
            Rail(routeRoot, AspirinTrialRailKind.Aqueous, new Vector2(11f, 4f), new Vector2(13f, 4f)),
            Rail(routeRoot, AspirinTrialRailKind.Cooling, new Vector2(13f, 4f), new Vector2(13f, 7f), new Vector2(16f, 7f), new Vector2(16f, 4f)),
            Rail(routeRoot, AspirinTrialRailKind.BypassCooling, new Vector2(13f, 4f), new Vector2(16f, 4f)),
            Rail(routeRoot, AspirinTrialRailKind.FilterAfterCooling, new Vector2(16f, 4f), new Vector2(19f, 4f)),
            Rail(routeRoot, AspirinTrialRailKind.FilterBeforeCooling, new Vector2(13f, 4f), new Vector2(15f, 4f), new Vector2(15f, 1f), new Vector2(19f, 1f), new Vector2(19f, 4f)),
            Rail(routeRoot, AspirinTrialRailKind.Distillation, new Vector2(13f, 4f), new Vector2(13f, -4f), new Vector2(25f, -4f), new Vector2(25f, 4f)),
            Rail(routeRoot, AspirinTrialRailKind.RetainedSolid, new Vector2(19f, 4f), new Vector2(19f, 7f), new Vector2(25f, 7f), new Vector2(25f, 4f)),
            Rail(routeRoot, AspirinTrialRailKind.Filtrate, new Vector2(19f, 4f), new Vector2(25f, 4f)),
            Rail(routeRoot, AspirinTrialRailKind.Distillate, new Vector2(25f, 4f), new Vector2(25.5f, 4f))
        };
        Box(routeRoot, "AqueousStepArtSlot", new Vector2(11f, 4f),
            new Vector2(1.25f, 1.25f), new Color(0.44f, 0.75f, 0.82f), 5);
        Label(routeRoot, "AqueousStepLabel", "WATER ADDED", new Vector2(11f, 5.2f),
            0.44f, new Vector2(3.4f, 0.75f));
        Box(routeRoot, "CoolingArtSlot", new Vector2(15f, 7f),
            new Vector2(1.2f, 1.2f), new Color(0.49f, 0.7f, 0.88f), 5);
        Box(routeRoot, "FilterArtSlot", new Vector2(18f, 4f),
            new Vector2(1.2f, 1.2f), new Color(0.75f, 0.69f, 0.49f), 5);
        Box(routeRoot, "EarlyFilterArtSlot", new Vector2(16f, 1f),
            new Vector2(1f, 1f), new Color(0.65f, 0.58f, 0.47f), 5);
        Label(routeRoot, "EarlyFilterLabel", "FILTER FIRST",
            new Vector2(16f, 0.1f), 0.4f, new Vector2(3f, 0.7f));
        Box(routeRoot, "LateCoolingArtSlot", new Vector2(18f, 1f),
            new Vector2(1f, 1f), new Color(0.49f, 0.7f, 0.88f), 5);
        Box(routeRoot, "DistillationArtSlot", new Vector2(19f, -4f),
            new Vector2(1.3f, 1.3f), new Color(0.71f, 0.6f, 0.84f), 5);
        Label(routeRoot, "DistillationLabel", "DISTILLATION BRANCH",
            new Vector2(19f, -5.1f), 0.44f, new Vector2(7f, 0.8f));
        Transform marker = New(routeRoot, "MovingTrialSample", new Vector2(9f, 4f));
        Box(marker, "SampleArtSlot", marker.position, new Vector2(0.55f, 0.55f),
            new Color(1f, 0.82f, 0.3f), 8);
        TMP_Text status = Label(root, "ConveyorStatus", "TAKE VIAL TO FEED",
            new Vector2(18f, -6.5f), 0.58f, new Vector2(15f, 1.4f));
        AspirinTrialProcessCamera2D camera =
            routeRoot.gameObject.AddComponent<AspirinTrialProcessCamera2D>();
        camera.Configure(new Vector2(17f, 1.5f), new Vector2(18f, 12.5f));
        conveyor = routeRoot.gameObject.AddComponent<AspirinTrialConveyor2D>();
        conveyor.Configure(owner, camera, rails, marker, status);

        Control(root, owner, conveyor, "RunButton", new Vector2(-3f, -3f),
            AspirinTrialControlKind.Run);
        Control(root, owner, conveyor, "VesselLift", new Vector2(-1f, 6f),
            AspirinTrialControlKind.LiftVessel);
        TMP_Text warmStatus = Label(root, "RigWarmStatus", "BATH IDLE · LOAD REAGENTS",
            new Vector2(-4f, 7.1f), 0.44f, new Vector2(9f, 0.8f));
        owner.ConfigureWarmStatus(warmStatus);
        Control(root, owner, conveyor, "RigReset", new Vector2(1f, -3f),
            AspirinTrialControlKind.ResetRig);
        Control(root, owner, conveyor, "FeedLever", new Vector2(9f, 1f),
            AspirinTrialControlKind.Feed);
        Control(root, owner, conveyor, "CoolingLever", new Vector2(11f, -1f),
            AspirinTrialControlKind.Cooling);
        Control(root, owner, conveyor, "SeparationLever", new Vector2(15f, -1f),
            AspirinTrialControlKind.Separation);
        Control(root, owner, conveyor, "OutletLever", new Vector2(19f, -1f),
            AspirinTrialControlKind.Outlet);
        Control(root, owner, conveyor, "RouteReset", new Vector2(18f, -7.5f),
            AspirinTrialControlKind.ResetRoute);
        Control(root, owner, conveyor, "ViewButton", new Vector2(21f, -7.5f),
            AspirinTrialControlKind.View);
        Control(root, owner, conveyor, "SendButton", new Vector2(24f, -7.5f),
            AspirinTrialControlKind.Send);

        // The connected workup below replaces these temporary scene slots.
        Box(root, "PolishingBenchArtSlot", new Vector2(-3f, -16.7f),
            new Vector2(13.4f, 0.95f), new Color(0.57f, 0.43f, 0.31f), 3);
        Box(root, "PolishFeedArtSlot", new Vector2(-9f, -16.1f),
            new Vector2(1.1f, 1.2f), new Color(0.45f, 0.7f, 0.75f), 5);
        Box(root, "RinseBathArtSlot", new Vector2(-5f, -16.1f),
            new Vector2(1.3f, 0.95f), new Color(0.4f, 0.7f, 0.88f), 5);
        Box(root, "WarmSolventArtSlot", new Vector2(-1f, -16.1f),
            new Vector2(1f, 1.2f), new Color(0.89f, 0.72f, 0.44f), 5);
        Box(root, "RecrystallizationArtSlot", new Vector2(3f, -16.1f),
            new Vector2(1.2f, 1.2f), new Color(0.58f, 0.79f, 0.7f), 5);
        Control(root, owner, conveyor, "PolishFeed", new Vector2(-9f, -18.7f),
            AspirinTrialControlKind.PolishFeed);
        Control(root, owner, conveyor, "RinseChoice", new Vector2(-5f, -18.7f),
            AspirinTrialControlKind.Rinse);
        Control(root, owner, conveyor, "SolventChoice", new Vector2(-1f, -18.7f),
            AspirinTrialControlKind.Solvent);
        Control(root, owner, conveyor, "RecollectChoice", new Vector2(3f, -18.7f),
            AspirinTrialControlKind.Recollection);
        Control(root, owner, conveyor, "PolishRun", new Vector2(-9f, -21.5f),
            AspirinTrialControlKind.PolishRun);
        Box(root, "DryingRackArtSlot", new Vector2(-5f, -20.8f),
            new Vector2(1.55f, 0.45f), new Color(0.72f, 0.66f, 0.46f), 5);
        Control(root, owner, conveyor, "DryingRack", new Vector2(-5f, -21.5f),
            AspirinTrialControlKind.Dry);
        polished = PolishedSample(root, owner, new Vector2(0f, -22.2f));

        // Mentor remains south of the wide table, matching the previous rooms.
        Transform table = New(root, "MentorCheckingTable", new Vector2(17f, -17f));
        Box(table, "TableArtSlot", table.position, new Vector2(7.2f, 1.3f),
            new Color(0.57f, 0.43f, 0.31f), 5);
        Transform obstacle = New(root, "MentorTableObstacle", table.position);
        obstacle.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(7.2f, 1.3f);
        SpriteRenderer focus = Box(table, "FocusArtSlot", table.position,
            new Vector2(7.5f, 1.55f), new Color(1f, 0.93f, 0.38f, 0.45f), 6);
        table.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(8f, 2.6f);
        Label(root, "MentorTableLabel", "6  PRESENT TO MENTOR",
            new Vector2(17.5f, -15.75f), 0.59f, new Vector2(8f, 0.8f));
        NpcInkInteractable mentor = Mentor(root, new Vector2(17f, -20f));
        narrative = root.gameObject.AddComponent<AspirinTrialNarrative2D>();
        narrative.Configure(owner, mentor);
        table.gameObject.AddComponent<AspirinTrialReviewTable2D>()
            .Configure(narrative, focus);
        TMP_Text notice = Label(root, "LocalNotice",
            "Dispatch a starter, measure it at the balance, then send its loaded flask to the rig.",
            new Vector2(-7f, -8f), 0.52f, new Vector2(20f, 1.4f));
        owner.ConfigureNotice(notice);
        TMP_Text polishingNotice = Label(root, "PolishingNotice",
            "Take the first-pass jar to this bench.",
            new Vector2(-3f, -12.2f), 0.35f, new Vector2(15f, 0.7f));
        polishingNotice.enableAutoSizing = true;
        polishingNotice.fontSizeMin = 0.27f;
        polishingNotice.fontSizeMax = 0.35f;
        TMP_Text qualityNotice = Label(root, "QualityNotice",
            "Bring the dry sample to Mentor for her check.",
            new Vector2(17f, -22.55f), 0.37f, new Vector2(16f, 1.1f));
        qualityNotice.enableAutoSizing = true;
        qualityNotice.fontSizeMin = 0.29f;
        qualityNotice.fontSizeMax = 0.37f;
        owner.ConfigureWorkupNotices(polishingNotice, qualityNotice);
        Transform carry = New(root, "PlayerHeldTrialSample", Vector2.zero);
        SpriteRenderer carryArt = Box(carry, "HeldSampleArtSlot", Vector2.zero,
            new Vector2(0.72f, 0.72f), new Color(0.55f, 0.74f, 0.88f), 12);
        TMP_Text carryLabel = Label(carry, "HeldSampleLabel", string.Empty,
            new Vector2(0f, 0.68f), 0.35f, new Vector2(2.7f, 0.7f));
        carry.gameObject.AddComponent<AspirinTrialCarryVisual2D>()
            .Configure(owner, null, carryArt, carryLabel);
        RelayoutEquipment(root, routeRoot, camera, rigBounds);
        ReplaceLegacyWorkup(root);
        ArrangeWorkupWaterSources(root);
        BuildAuthenticStations(root, owner);
        AddStationWayfinding(root);
        ArrangeStation2And3Footprints(root);
        ApplyLighterControls(root);
        EnsureInteriorViewportLimit(root.parent, root);
        ArrangeReactionStation(root);
        EnsurePourVisual(root);
        ArrangeIsolationAccess(root);
        MirrorIsolationRouteIfNeeded(root);
        EnsureIceWaterStations(root, owner);
        EnsureIsolationProcessGuard(root);
        EnsureFirstFilterSetup(root, owner);
        BuildLateHandoffs(root, owner);
        AlignStationPalette(root);
        EnsureRoomHintBoards(root);
        ApplyStationRoomPresentation(root.parent, root);
        if (Application.isPlaying && root.parent.Find("Room6StationRooms") != null)
            AspirinTrialBeltArtwork2D.Build(root);
        owner.Notice("Inspect a rack sample and dispatch it to the preparation intake.");
    }

    public static void ApplyStationRoomPresentation(Transform room, Transform trial)
    {
        if (room == null || trial == null || room.Find("Room6StationRooms") == null) return;
        Color heading = new Color32(65, 86, 73, 255);
        string[] titles = { "MoveTitle", "InspectTitle", "RigTitle", "RouteTitle", "PolishTitle", "ReviewTitle" };
        for (int station = 1; station <= 6; station++)
        {
            SpriteRenderer pad = trial.Find("Station" + station + "Area")?.GetComponent<SpriteRenderer>();
            if (pad != null) pad.enabled = false;
            SpriteRenderer header = trial.Find("Station" + station + "Header")?.GetComponent<SpriteRenderer>();
            if (header != null && header.sprite != null)
            {
                header.color = heading;
                Vector3 scale = header.transform.localScale;
                scale.x = 14.5f / header.sprite.bounds.size.x;
                header.transform.localScale = scale;
            }
            TMP_Text stationTitle = trial.Find(titles[station - 1])?.GetComponent<TMP_Text>();
            if (stationTitle != null) stationTitle.rectTransform.sizeDelta = new Vector2(14.3f, 1.2f);
        }
        SpriteRenderer guide = trial.Find("Room6GuideWall/Visual")?.GetComponent<SpriteRenderer>();
        if (guide != null) guide.enabled = false;
        foreach (string name in new[] { "Title", "PreparationServiceArea", "ToAnalyze", "ToRig",
            "ToRoute", "ToPolish", "ToMentor", "ToAnalyzeMarker", "ToRigMarker", "ToRouteMarker",
            "ToPolishMarker", "ToMentorMarker" })
        {
            Transform marker = trial.Find(name);
            if (marker != null) marker.gameObject.SetActive(false);
        }
    }

    private static void BuildAuthenticStations(Transform root,
        AspirinTrialController2D owner)
    {
        // The short belts carry the actual current artifact; their endpoints
        // are separated from the player's walking controls.
        AspirinTrialHandoffBelt2D starterBelt = HandoffBelt(root, owner,
            "StarterToPreparationBelt", AspirinTrialHandoffBeltKind.StarterToPreparation,
            root.Find("StarterDispatchPad"), new Vector2(-14f, 4f),
            new Color(0.29f, 0.67f, 0.83f));
        AspirinTrialHandoffBelt2D flaskBelt = HandoffBelt(root, owner,
            "PreparedFlaskBelt", AspirinTrialHandoffBeltKind.PreparedChargeToSynthesis,
            new Vector2(1.5f, 4f), new Vector2(12f, 4f),
            new Color(0.78f, 0.64f, 0.39f));

        Box(root, "PreparationBalance", new Vector2(-9f, 11f),
            new Vector2(2.8f, 1.2f), new Color(0.43f, 0.53f, 0.74f), 4);
        TMP_Text balance = Label(root, "PreparationMassReadout",
            "BALANCE 0.00 g / POSTED 1.00 g", new Vector2(-9f, 13f),
            0.47f, new Vector2(11f, 1.1f));
        Box(root, "PreparationFlask", new Vector2(-2f, 11f),
            new Vector2(1.7f, 2.1f), new Color(0.66f, 0.83f, 0.9f), 4);
        Label(root, "PreparationRecipe", "1.00 g SOLID · CLEAN, DRY FLASK",
            new Vector2(-6f, 16f), 0.49f, new Vector2(16f, 1f));
        PreparationControl(root, owner, "PreparationIntake", new Vector2(-14f, 4f),
            AspirinTrialPreparationAction.ReceiveStarter, starterBelt, null, balance);
        PreparationControl(root, owner, "PreparationAddStarter", new Vector2(-9f, 8f),
            AspirinTrialPreparationAction.AddStarter, null, null, balance);
        PreparationControl(root, owner, "PreparationRemoveStarter", new Vector2(-5f, 8f),
            AspirinTrialPreparationAction.RemoveStarter, null, null, balance);
        PreparationControl(root, owner, "PreparationWetFlask", new Vector2(-14f, 16f),
            AspirinTrialPreparationAction.MarkFlaskWet);
        PreparationControl(root, owner, "PreparationDryFlask", new Vector2(-2f, 16f),
            AspirinTrialPreparationAction.DryFlask);
        PreparationControl(root, owner, "PreparationLoad", new Vector2(1.5f, 4f),
            AspirinTrialPreparationAction.SealAndDispatch, null, flaskBelt);
        PreparationControl(root, owner, "PreparationReset", new Vector2(-14f, 12f),
            AspirinTrialPreparationAction.ResetPreparation, starterBelt, flaskBelt);
        PreparationControl(root, owner, "ReactionFlaskIntake", new Vector2(12f, 4f),
            AspirinTrialPreparationAction.LoadSynthesis, null, flaskBelt);

        // The dock must sit beside the vessel, rather than across the bay.
        SetPosition(root, "PartnerDock", new Vector2(28f, 10f));
        SetPosition(root, "PartnerDockLabel", new Vector2(28f, 11.6f));
        Label(root, "DosingRecipe", "2.00 mL LIQUID · 5 CATALYST DROPS",
            new Vector2(24f, 17.9f), 0.44f, new Vector2(19f, 0.9f));
        SpriteRenderer cylinderFill = Box(root, "CylinderLiquidFill",
            new Vector2(15f, 10.4f), new Vector2(0.42f, 1.2f),
            new Color(0.35f, 0.74f, 0.87f), 6);
        cylinderFill.enabled = false;
        DosingControl(root, owner, "LiquidGraduatedCylinder", new Vector2(15f, 8f),
            AspirinTrialDosingAction.MeasurePartner, cylinderFill);
        DosingControl(root, owner, "LiquidDiscard", new Vector2(19f, 4f),
            AspirinTrialDosingAction.DiscardMeasuredPartner);
        DosingControl(root, owner, "LiquidPour", new Vector2(20f, 8f),
            AspirinTrialDosingAction.PourPartner);
        DosingControl(root, owner, "CatalystDropper", new Vector2(32f, 8f),
            AspirinTrialDosingAction.AddCatalystDrop);
        EnsureCatalystSourceControls(root, owner);

        // Ice water is an explicit operation before the existing right-angle
        // conveyor can carry a vial toward its first filter.
        CrudeControl(root, owner, "IceWaterAddition", new Vector2(14f, -7f),
            AspirinTrialCrudeAction.AddIceWater);
        Label(root, "CrudeCollectorGuide", "FIRST FILTER → RETAINED SOLID → BRIEF COLD RINSE ON COLLECTION",
            new Vector2(30f, -15.5f), 0.42f, new Vector2(14f, 0.9f));
        TMP_Text water = root.Find("OneSampleConveyor/AqueousStepLabel")
            ?.GetComponent<TMP_Text>();
        if (water != null) water.text = "ICE-WATER QUENCH";
    }

    private static void RemoveObsoleteCrudeRinseControls(Transform root)
    {
        foreach (string name in new[] { "CrudeColdRinse", "CrudeColdRinseLabel",
            "CrudeHotRinse", "CrudeHotRinseLabel" })
        {
            Transform obsolete = root.Find(name);
            if (obsolete == null) continue;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obsolete.gameObject);
            else UnityEngine.Object.DestroyImmediate(obsolete.gameObject);
        }
        TMP_Text guide = root.Find("CrudeCollectorGuide")?.GetComponent<TMP_Text>();
        if (guide != null)
            guide.text = "FIRST FILTER → RETAINED SOLID → BRIEF COLD RINSE ON COLLECTION";
    }

    // Apply the same hierarchy to a freshly built trial and a saved older
    // trial that enters play before the Editor has persisted its rebuild.
    private static void ApplyLighterControls(Transform root)
    {
        if (root == null || root.Find("PreparationAddStarter") == null) return;
        foreach (string name in new[] { "PreparationTare", "PreparationTareLabel",
            "PreparationRecipe" })
        {
            Transform redundant = root.Find(name);
            if (redundant != null) redundant.gameObject.SetActive(false);
        }
        TMP_Text stationTitle = root.Find("InspectTitle")?.GetComponent<TMP_Text>();
        if (stationTitle != null) stationTitle.text = "2  PREPARE · WEIGH + LOAD";

        MoveControlWithLabel(root, "PreparationRemoveStarter",
            new Vector2(-13.5f, 15.5f));
        MoveControlWithLabel(root, "PreparationWetFlask",
            new Vector2(-9f, 15.5f));
        MoveControlWithLabel(root, "PreparationDryFlask",
            new Vector2(-4.5f, 15.5f));
        MoveControlWithLabel(root, "PreparationReset",
            new Vector2(0f, 15.5f));
        MoveControlWithLabel(root, "LiquidDiscard",
            new Vector2(16f, 3f));
        MoveControlWithLabel(root, "RigReset",
            new Vector2(34f, 3f));
        foreach (string name in new[] { "PreparationRemoveStarter",
            "PreparationWetFlask", "PreparationDryFlask", "PreparationReset" })
            root.Find(name)?.GetComponent<AspirinTrialPreparationBench2D>()
                ?.UseUtilityStyle();
        root.Find("LiquidDiscard")?.GetComponent<AspirinTrialDosingStand2D>()
            ?.UseUtilityStyle();
        root.Find("RigReset")?.GetComponent<AspirinTrialControl2D>()
            ?.SetStationColor(new Color(0.49f, 0.57f, 0.59f));

        if (root.Find("PreparationServiceArea") == null)
        {
            Box(root, "PreparationServiceArea", new Vector2(-6.75f, 15.5f),
                new Vector2(18.5f, 2.8f), new Color(0.73f, 0.78f, 0.81f, 0.36f), -6);
            Label(root, "PreparationServiceTitle", "RECOVERY / OPTIONAL",
                new Vector2(-6.75f, 16.8f), 0.34f,
                new Vector2(9f, 0.55f));
        }
        ResizeStationPad(root.Find("PreparationServiceArea"),
            new Vector2(-6.75f, 15.5f), new Vector2(18.5f, 2.8f));
    }

    private static void ArrangeStation2And3Footprints(Transform root)
    {
        // Preserve the four-unit walking gap and the existing belt ports.
        // Station 3 uses the reclaimed width for a clearer reagent rack.
        ResizeStationPad(root.Find("Station2Area"), new Vector2(-6.75f, 10f),
            new Vector2(18.5f, 18f));
        ResizeStationPad(root.Find("Station3Area"), new Vector2(22.25f, 10f),
            new Vector2(31.5f, 18f));
    }

    private static void ResizeStationPad(Transform pad, Vector2 position,
        Vector2 size)
    {
        if (pad == null || square == null) return;
        pad.position = position;
        pad.localScale = new Vector3(size.x / square.bounds.size.x,
            size.y / square.bounds.size.y, 1f);
    }

    private static void EnsureCatalystSourceControls(Transform root,
        AspirinTrialController2D owner)
    {
        if (root == null || owner == null ||
            root.Find("CatalystPhosphoricBottle") != null) return;
        Transform oldLever = root.Find("CatalystLever");
        if (oldLever != null) oldLever.gameObject.SetActive(false);
        Transform oldLabel = root.Find("CatalystLeverLabel");
        if (oldLabel != null) oldLabel.gameObject.SetActive(false);
        DosingControl(root, owner, "CatalystPhosphoricBottle",
            new Vector2(32f, 15f),
            AspirinTrialDosingAction.SelectPhosphoricSource);
        DosingControl(root, owner, "CatalystWaterBottle",
            new Vector2(36f, 15f),
            AspirinTrialDosingAction.SelectWaterSource);
        DosingControl(root, owner, "CatalystChargeTray",
            new Vector2(36f, 10.5f),
            AspirinTrialDosingAction.ChargeCatalystDropper);
    }

    private static void EnsureInteriorViewportLimit(Transform room, Transform root)
    {
        if (room == null || root == null || root.Find("Room6GuideWall") == null) return;
        Transform cover = root.Find("Room6LowerRowSightline");
        if (cover != null)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(cover.gameObject);
            else UnityEngine.Object.DestroyImmediate(cover.gameObject);
        }
        Room6InteriorViewportLimit2D limit =
            room.GetComponent<Room6InteriorViewportLimit2D>();
        if (limit == null)
            limit = room.gameObject.AddComponent<Room6InteriorViewportLimit2D>();
        limit.Configure(-1.1f, 24f, 33f);
    }

    private static void ArrangeReactionStation(Transform root)
    {
        if (root == null || root.Find("Push_Heater") == null) return;
        Transform pushArea = root.Find("RigPushBounds");
        if (pushArea != null)
        {
            pushArea.position = new Vector2(22.1f, 10f);
            BoxCollider2D bounds = pushArea.GetComponent<BoxCollider2D>();
            if (bounds != null) bounds.size = new Vector2(31f, 16.5f);
        }
        // Keep each operation together. The bath and vessel are loose pieces,
        // assembled on the central support before the heater warms it.
        SetPosition(root, "DosingRecipe", new Vector2(30f, 17.6f));
        TMP_Text doseRecipe = root.Find("DosingRecipe")?.GetComponent<TMP_Text>();
        if (doseRecipe != null)
            doseRecipe.rectTransform.sizeDelta = new Vector2(10f, 0.9f);
        SetPosition(root, "PartnerDock", new Vector2(28.5f, 11.5f));
        SetPosition(root, "PartnerDockLabel", new Vector2(28.5f, 13.1f));
        SetPosition(root, "BathLabel", new Vector2(23f, 13.2f));
        TMP_Text supportLabel = root.Find("BathLabel")?.GetComponent<TMP_Text>();
        if (supportLabel != null)
        {
            supportLabel.text = "BATH → VESSEL";
            supportLabel.rectTransform.sizeDelta = new Vector2(6f, 0.9f);
        }
        MoveControlWithLabel(root, "LiquidGraduatedCylinder", new Vector2(29f, 8f));
        SetPosition(root, "CylinderLiquidFill", new Vector2(29f, 9.6f));
        MoveControlWithLabel(root, "LiquidPour", new Vector2(32.5f, 8f));
        MoveControlWithLabel(root, "LiquidDiscard", new Vector2(29f, 5f));
        MoveControlWithLabel(root, "CatalystPhosphoricBottle", new Vector2(31.5f, 15f));
        MoveControlWithLabel(root, "CatalystWaterBottle", new Vector2(35.7f, 15f));
        MoveControlWithLabel(root, "CatalystChargeTray", new Vector2(31.5f, 11.3f));
        MoveControlWithLabel(root, "CatalystDropper", new Vector2(35.7f, 11.3f));
        foreach (string name in new[] { "CatalystPhosphoricBottle",
            "CatalystWaterBottle", "CatalystChargeTray", "CatalystDropper" })
        {
            TMP_Text label = root.Find(name + "Label")?.GetComponent<TMP_Text>();
            if (label != null) label.rectTransform.sizeDelta = new Vector2(3.8f, 1.1f);
        }
        MoveControlWithLabel(root, "VesselLift", new Vector2(19f, 7f));
        SetPosition(root, "ReactionVialShelf", new Vector2(36.5f, 6f));
        SetPosition(root, "ReactionVialShelfLabel", new Vector2(36.5f, 7.3f));
        SetPosition(root, "RigWarmStatus", new Vector2(25f, 3.2f));
        TMP_Text warmStatus = root.Find("RigWarmStatus")?.GetComponent<TMP_Text>();
        if (warmStatus != null)
            warmStatus.rectTransform.sizeDelta = new Vector2(7.4f, 0.8f);

        SetPosition(root, "HeaterParked", new Vector2(20f, 8.5f));
        SetPosition(root, "HeaterParkedLabel", new Vector2(20f, 7.35f));
        SetPosition(root, "HeaterStop", new Vector2(24f, 8.5f));
        SetPosition(root, "HeaterStopLabel", new Vector2(24f, 7.35f));
        MoveControlWithLabel(root, "RigReset", new Vector2(16f, 3.5f));
        MoveControlWithLabel(root, "RunButton", new Vector2(34f, 3.5f));
        string[] modelNames = { "ETHANOIC_ANHYDRIDE", "PROPANOIC_ANHYDRIDE",
            "ETHANOIC_ACID", "ETHANOL" };
        string[] partnerKinds = { "EthanoicAnhydride", "PropanoicAnhydride",
            "EthanoicAcid", "Ethanol" };
        for (int index = 0; index < modelNames.Length; index++)
        {
            Vector2 spot = new Vector2(8f + index * 4f, 16f);
            Transform model = root.Find("Push_" + modelNames[index]);
            if (model == null) continue;
            model.position = spot;
            Rigidbody2D modelBody = model.GetComponent<Rigidbody2D>();
            if (modelBody != null) modelBody.position = spot;
            model.GetComponent<AspirinTrialModel2D>()?.CaptureHome();
            SetPosition(root, "PartnerFragment_" + partnerKinds[index],
                spot + Vector2.down * 1.5f);
        }
        Transform heater = root.Find("Push_Heater");
        heater.position = new Vector2(20f, 8.5f);
        if (heater.Find("HeaterName") == null)
            Label(heater, "HeaterName", "HEATER", heater.position,
                0.32f, new Vector2(1.3f, 0.5f));
        Rigidbody2D body = heater.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.position = heater.position;
        }
        heater.GetComponent<PushableObject>()?.RestrictToHorizontalRail();
        heater.GetComponent<AspirinTrialHeater2D>()?.CaptureHome();
        EnsureReactionApparatus(root);
    }

    private static void EnsurePourVisual(Transform root)
    {
        Transform vessel = root.Find("VesselArtSlot");
        AspirinTrialDosingStand2D pour = root.Find("LiquidPour")
            ?.GetComponent<AspirinTrialDosingStand2D>();
        if (vessel == null || pour == null) return;

        Transform fill = root.Find("ReactionFlaskFill");
        if (fill == null)
            fill = Box(root, "ReactionFlaskFill",
                (Vector2)vessel.position + Vector2.down * 0.16f,
                new Vector2(0.56f, 0.42f),
                new Color(0.35f, 0.74f, 0.87f), 7).transform;
        else
            fill.position = (Vector2)vessel.position + Vector2.down * 0.16f;

        Transform beat = root.Find("ReactionPourBeat");
        if (beat == null)
            beat = Box(root, "ReactionPourBeat",
                (Vector2)vessel.position + Vector2.up * 0.9f,
                new Vector2(0.2f, 0.42f),
                new Color(0.35f, 0.74f, 0.87f), 9).transform;
        else
            beat.position = (Vector2)vessel.position + Vector2.up * 0.9f;

        pour.BindPourVisual(fill.GetComponent<SpriteRenderer>(),
            beat.GetComponent<SpriteRenderer>());
    }

    private static void EnsureReactionApparatus(Transform root)
    {
        AspirinTrialController2D owner = root.GetComponent<AspirinTrialController2D>();
        Collider2D bounds = root.Find("RigPushBounds")?.GetComponent<Collider2D>();
        SpriteRenderer bathArt = root.Find("BathArtSlot")?.GetComponent<SpriteRenderer>();
        SpriteRenderer vesselArt = root.Find("VesselArtSlot")?.GetComponent<SpriteRenderer>();
        if (owner == null || bounds == null || bathArt == null || vesselArt == null)
            return;
        if (root.Find("RigSupportArt") == null)
            Box(root, "RigSupportArt", bathArt.transform.position,
                new Vector2(2.8f, 2.5f), new Color(0.41f, 0.51f, 0.52f), 3);
        EnsureLoosePiece(root, owner, "Push_WarmBath",
            AspirinTrialApparatusKind.Bath, new Vector2(16.5f, 11f),
            bathArt.transform, bounds, new Vector2(2.3f, 1.9f),
            new Color(0.28f, 0.66f, 0.8f), bathArt);
        EnsureLoosePiece(root, owner, "Push_ReactionVessel",
            AspirinTrialApparatusKind.Vessel, new Vector2(27f, 15.5f),
            vesselArt.transform, bounds, new Vector2(0.9f, 1.1f),
            new Color(0.96f, 0.86f, 0.55f), vesselArt);
    }

    private static void EnsureLoosePiece(Transform root,
        AspirinTrialController2D owner, string name,
        AspirinTrialApparatusKind kind, Vector2 home,
        Transform target, Collider2D bounds, Vector2 size,
        Color color, SpriteRenderer installedArt)
    {
        Transform piece = root.Find(name);
        if (piece == null)
        {
            piece = New(root, name, home);
            piece.gameObject.layer = 3;
            piece.gameObject.AddComponent<BoxCollider2D>().size = size;
            Rigidbody2D body = piece.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Box(piece, "LooseArt", home, size, color, 6);
            piece.gameObject.AddComponent<PushableObject>();
            piece.gameObject.AddComponent<AspirinTrialPushApparatus2D>();
        }
        piece.GetComponent<AspirinTrialPushApparatus2D>()
            ?.Configure(owner, kind, target, bounds, 0.72f, installedArt);
    }

    private static void MoveControlWithLabel(Transform root, string name,
        Vector2 position)
    {
        SetPosition(root, name, position);
        SetPosition(root, name + "Label", position + Vector2.down * 1.12f);
    }

    private static AspirinTrialHandoffBelt2D HandoffBelt(Transform root,
        AspirinTrialController2D owner, string name,
        AspirinTrialHandoffBeltKind kind, Transform input, Vector2 output,
        Color accent)
    {
        return HandoffBelt(root, owner, name, kind,
            (Vector2)input.position, output, accent);
    }

    private static AspirinTrialHandoffBelt2D HandoffBelt(Transform root,
        AspirinTrialController2D owner, string name,
        AspirinTrialHandoffBeltKind kind, Vector2 input, Vector2 output,
        Color accent)
    {
        Transform belt = New(root, name, (input + output) * 0.5f);
        Transform from = New(belt, "InputEnd", input);
        Transform to = New(belt, "ReceivingEnd", output);
        Box(belt, "RailTop", (input + output) * 0.5f + Vector2.up * 0.35f,
            new Vector2(output.x - input.x, 0.11f), accent, 3);
        Box(belt, "RailBottom", (input + output) * 0.5f + Vector2.down * 0.35f,
            new Vector2(output.x - input.x, 0.11f), accent, 3);
        for (float x = input.x + 0.5f; x < output.x; x += 1f)
            Box(belt, "Tie_" + Mathf.RoundToInt((x - input.x) * 10f),
                new Vector2(x, input.y), new Vector2(0.12f, 0.77f), accent, 3);
        SpriteRenderer moving = Box(belt, "MovingArtifact", input,
            new Vector2(0.68f, 0.68f), Color.white, 7);
        TMP_Text status = Label(root, name + "Status", "RECEIVING END EMPTY",
            new Vector2(output.x, output.y + 1.15f), 0.33f,
            new Vector2(4.1f, 0.95f));
        AspirinTrialHandoffBelt2D component =
            belt.gameObject.AddComponent<AspirinTrialHandoffBelt2D>();
        component.Configure(owner, kind, from, to, moving, status);
        component.ConfigureWaypoints(input, output);
        EnsureSolidBeltFootprint(belt, component.Waypoints);
        return component;
    }

    private static void ArrangeIsolationAccess(Transform root)
    {
        if (root.Find("Station4EastWestLayoutV2") == null)
            New(root, "Station4EastWestLayoutV2", Vector2.zero);
        // The process occupies the middle of Station 4. Every switch stays
        // on a walkable edge; the finished jar is reached from the west.
        Transform oldFeed = root.Find("FeedLever");
        if (oldFeed != null) oldFeed.gameObject.SetActive(false);
        Transform oldFeedLabel = root.Find("FeedLeverLabel");
        if (oldFeedLabel != null) oldFeedLabel.gameObject.SetActive(false);
        Transform oldWater = root.Find("IceWaterAddition");
        if (oldWater != null) oldWater.gameObject.SetActive(false);
        Transform oldWaterLabel = root.Find("IceWaterAdditionLabel");
        if (oldWaterLabel != null) oldWaterLabel.gameObject.SetActive(false);
        // One readable control row faces the route. The two transfer belts
        // travel farther south, leaving a full walking lane at the switches.
        MoveControlWithLabel(root, "CoolingLever", new Vector2(14f, -23.6f));
        MoveControlWithLabel(root, "SeparationLever", new Vector2(18.2f, -23.6f));
        MoveControlWithLabel(root, "OutletLever", new Vector2(22.4f, -23.6f));
        MoveControlWithLabel(root, "RouteReset", new Vector2(26.6f, -23.6f));
        MoveControlWithLabel(root, "ViewButton", new Vector2(30.8f, -23.6f));
        MoveControlWithLabel(root, "SendButton", new Vector2(35f, -23.6f));
        SetPosition(root, "ResultJarShelf", new Vector2(11.2f, -13f));
        SetPosition(root, "ResultJarShelfLabel", new Vector2(11.2f, -14.4f));
        TMP_Text status = root.Find("ConveyorStatus")?.GetComponent<TMP_Text>();
        if (status != null)
        {
            status.rectTransform.sizeDelta = new Vector2(8f, 2.2f);
            status.fontSize = 0.45f;
            status.transform.position = new Vector2(31.5f, -6.2f);
        }
    }

    private static void MirrorIsolationRouteIfNeeded(Transform root)
    {
        Transform route = root.Find("OneSampleConveyor");
        if (route == null) return;
        AspirinTrialRail2D feed = route.GetComponentsInChildren<AspirinTrialRail2D>(true)
            .FirstOrDefault(rail => rail.Kind == AspirinTrialRailKind.Feed);
        if (feed == null || feed.Waypoints == null || feed.Waypoints.Length < 2 ||
            feed.Waypoints[0].x > feed.Waypoints[feed.Waypoints.Length - 1].x)
            return;
        // Mirror the existing connected rail graph, not its chemistry state.
        // This also upgrades a previously saved west-to-east scene at runtime.
        foreach (AspirinTrialRail2D rail in
            route.GetComponentsInChildren<AspirinTrialRail2D>(true))
            for (int index = 0; index < rail.Waypoints.Length; index++)
                rail.Waypoints[index] = new Vector2(
                    48f - rail.Waypoints[index].x, rail.Waypoints[index].y);
        Transform[] pieces = route.GetComponentsInChildren<Transform>(true);
        Vector3[] originalPositions = new Vector3[pieces.Length];
        for (int index = 0; index < pieces.Length; index++)
            originalPositions[index] = pieces[index].position;
        for (int index = 0; index < pieces.Length; index++)
        {
            Transform piece = pieces[index];
            if (piece == route) continue;
            Vector3 point = originalPositions[index];
            piece.position = new Vector3(48f - point.x, point.y, point.z);
        }
    }

    private static void EnsureIceWaterStations(Transform root,
        AspirinTrialController2D owner)
    {
        if (root == null || owner == null) return;
        Vector2 vialInput = new Vector2(37.7f, -7.5f);
        Transform receiver = root.Find("Station4VialReceiver");
        if (receiver == null)
        {
            receiver = New(root, "Station4VialReceiver", vialInput);
            Box(receiver, "InputArtSlot", vialInput,
                new Vector2(1.3f, 1.3f), new Color(0.74f, 0.55f, 0.31f), 5);
            Label(root, "Station4VialReceiverLabel", "REACTION VIAL\nBELT INPUT",
                vialInput + Vector2.down * 1.25f, 0.37f,
                new Vector2(4.5f, 1.1f));
            receiver.gameObject.AddComponent<BoxCollider2D>().size =
                new Vector2(1.1f, 1.1f);
        }
        receiver.position = vialInput;
        Transform receiverArt = receiver.Find("InputArtSlot");
        if (receiverArt != null) receiverArt.position = vialInput;
        SetPosition(root, "Station4VialReceiverLabel",
            vialInput + Vector2.down * 1.25f);
        Transform existingSource = root.Find("Station4IceWaterSource");
        if (existingSource != null)
        {
            Vector2 sourcePoint = new Vector2(37.7f, -12.4f);
            Vector2 quenchPoint = new Vector2(37.7f, -17.3f);
            existingSource.position = sourcePoint;
            Transform existingSourceArt = existingSource.Find("ContainerArtSlot");
            if (existingSourceArt != null)
            {
                existingSourceArt.position = sourcePoint;
                RemoveLegacyChildCollider(existingSourceArt);
            }
            SetPosition(root, "Station4IceWaterSourceLabel",
                sourcePoint + Vector2.down * 1.2f);
            Transform existingQuench = root.Find("Station4QuenchReceiver");
            if (existingQuench != null)
            {
                existingQuench.position = quenchPoint;
                Transform existingQuenchArt = existingQuench.Find("QuenchArtSlot");
                if (existingQuenchArt != null)
                {
                    existingQuenchArt.position = quenchPoint;
                    RemoveLegacyChildCollider(existingQuenchArt);
                }
                SetPosition(root, "Station4QuenchReceiverLabel",
                    quenchPoint + Vector2.down * 1.15f);
            }
            return;
        }
        Vector2 sourcePosition = new Vector2(37.7f, -12.4f);
        Transform sourceObject = New(root, "Station4IceWaterSource",
            sourcePosition);
        SpriteRenderer sourceArt = Box(sourceObject, "ContainerArtSlot",
            sourcePosition, new Vector2(1.15f, 1.25f),
            new Color(0.34f, 0.77f, 0.96f), 6);
        TMP_Text sourceLabel = Label(root, "Station4IceWaterSourceLabel",
            "ICE WATER\nE TAKE", sourcePosition + Vector2.down * 1.2f,
            0.39f, new Vector2(3.6f, 1.1f));
        sourceObject.gameObject.AddComponent<BoxCollider2D>().size =
            new Vector2(1.5f, 1.5f);
        AspirinTrialIceWater2D source = sourceObject.gameObject
            .AddComponent<AspirinTrialIceWater2D>();
        source.Configure(owner, true, null, sourceArt, sourceLabel);

        Vector2 quenchPosition = new Vector2(37.7f, -17.3f);
        Transform quench = New(root, "Station4QuenchReceiver",
            quenchPosition);
        SpriteRenderer quenchArt = Box(quench, "QuenchArtSlot",
            quenchPosition, new Vector2(1.5f, 1.2f),
            new Color(0.58f, 0.82f, 0.89f), 6);
        TMP_Text quenchLabel = Label(root, "Station4QuenchReceiverLabel",
            "QUENCH RECEIVER\nNEEDS ICE WATER",
            quenchPosition + Vector2.down * 1.15f, 0.38f,
            new Vector2(4.5f, 1.1f));
        quench.gameObject.AddComponent<BoxCollider2D>().size =
            new Vector2(1.6f, 1.4f);
        quench.gameObject.AddComponent<AspirinTrialIceWater2D>()
            .Configure(owner, false, source, quenchArt, quenchLabel);
    }

    private static void RemoveLegacyChildCollider(Transform art)
    {
        Collider2D old = art.GetComponent<Collider2D>();
        if (old == null) return;
        old.enabled = false;
        if (Application.isPlaying) UnityEngine.Object.Destroy(old);
        else UnityEngine.Object.DestroyImmediate(old);
    }

    private static void EnsureIsolationProcessGuard(Transform root)
    {
        Vector2 position = new Vector2(24f, -14.5f);
        // Leave an actor-sized approach between this guard and the result
        // shelf's belt. Players reach the jar from the west end of the rig.
        Vector2 size = new Vector2(21.8f, 12f);
        Transform guard = root.Find("Station4ProcessGuard");
        if (guard == null)
        {
            guard = New(root, "Station4ProcessGuard", position);
            Box(guard, "ProcessFootprint", position, size,
                new Color(0.13f, 0.47f, 0.42f, 0.08f), 2);
        }
        guard.position = position;
        BoxCollider2D solid = guard.GetComponent<BoxCollider2D>();
        if (solid == null) solid = guard.gameObject.AddComponent<BoxCollider2D>();
        solid.size = size;
        Transform footprint = guard.Find("ProcessFootprint");
        SpriteRenderer art = footprint?.GetComponent<SpriteRenderer>();
        if (art != null && art.sprite != null)
        {
            footprint.position = position;
            footprint.localScale = new Vector3(
                size.x / art.sprite.bounds.size.x,
                size.y / art.sprite.bounds.size.y, 1f);
        }
    }

    private static void EnsureFirstFilterSetup(Transform root,
        AspirinTrialController2D owner)
    {
        if (root == null || owner == null) return;
        foreach (string name in new[] { "Station4MatchingPaper",
            "Station4UndersizedPaper", "Station4VacuumConnector",
            "Station4FilterSetupV2", "Station4PaperButton",
            "Station4VacuumButton", "Station4SetupButtonsV3",
            "Station4MatchingPaperSupply", "Station4SmallPaperSupply",
            "Station4FunnelService", "Station4FilterPreparationV4" })
        {
            Transform old = root.Find(name);
            if (old == null) continue;
            old.gameObject.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(old.gameObject);
            else UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        Transform filter = root.Find("OneSampleConveyor/FilterArtSlot");
        Transform earlyFilter = root.Find("OneSampleConveyor/EarlyFilterArtSlot");
        if (filter == null || earlyFilter == null) return;
        if (root.Find("Station4FilterFeedRouteV4") == null)
            New(root, "Station4FilterFeedRouteV4", Vector2.zero);
        // The apparatus stays inside the guarded process area. A paper-feed
        // route lever and vacuum coupler sit on its walkable north edge.
        Vector2 filterPoint = filter.position;
        Vector2 earlyPoint = earlyFilter.position;
        SpriteRenderer paper = root.Find("Station4FittedPaper")
            ?.GetComponent<SpriteRenderer>();
        if (paper == null)
        {
            paper = Box(root, "Station4FittedPaper",
                filterPoint + new Vector2(0f, 0.14f),
                new Vector2(0.91f, 0.34f),
                new Color(0.96f, 0.95f, 0.77f), 8);
            paper.enabled = false;
        }
        SpriteRenderer hose = root.Find("Station4VacuumHose")
            ?.GetComponent<SpriteRenderer>();
        if (root.Find("Station4ReceivingFlask") == null)
            Box(root, "Station4ReceivingFlask",
                filterPoint + new Vector2(1.8f, -0.6f),
                new Vector2(0.7f, 1.05f),
                new Color(0.62f, 0.79f, 0.86f), 7);
        if (root.Find("Station4EarlyReceivingFlask") == null)
            Box(root, "Station4EarlyReceivingFlask",
                earlyPoint + new Vector2(1.8f, -0.6f),
                new Vector2(0.7f, 1.05f),
                new Color(0.62f, 0.79f, 0.86f), 7);
        SpriteRenderer earlyPaper = root.Find("Station4EarlyFittedPaper")
            ?.GetComponent<SpriteRenderer>();
        if (earlyPaper == null)
        {
            earlyPaper = Box(root, "Station4EarlyFittedPaper",
                earlyPoint + new Vector2(0f, 0.14f),
                new Vector2(0.76f, 0.3f),
                new Color(0.96f, 0.95f, 0.77f), 8);
            earlyPaper.enabled = false;
        }
        if (hose == null)
        {
            hose = Box(root, "Station4VacuumHose",
                filterPoint + new Vector2(0.88f, -0.6f),
                new Vector2(1.45f, 0.16f),
                new Color(0.22f, 0.45f, 0.59f), 8);
            hose.enabled = false;
        }
        SpriteRenderer earlyHose = root.Find("Station4EarlyVacuumHose")
            ?.GetComponent<SpriteRenderer>();
        if (earlyHose == null)
        {
            earlyHose = Box(root, "Station4EarlyVacuumHose",
                earlyPoint + new Vector2(0.88f, -0.6f),
                new Vector2(1.45f, 0.16f),
                new Color(0.22f, 0.45f, 0.59f), 8);
            earlyHose.enabled = false;
        }
        PaperStock(root, "Station4MatchingPaperStock", new Vector2(12.3f, -6.3f),
            "FITTING SHEET", new Color(0.96f, 0.95f, 0.77f), 1.12f);
        PaperStock(root, "Station4SmallPaperStock", new Vector2(15.5f, -6.3f),
            "SMALL SHEET", new Color(1f, 0.65f, 0.36f), 0.69f);
        AspirinTrialRail2D matchingRail = PaperFeedRail(root,
            "Station4MatchingPaperFeedRail", AspirinTrialRailKind.PaperFeedMatching,
            new Vector2(12.3f, -5.3f), new Vector2(12.3f, -4.85f),
            new Vector2(19.2f, -4.85f), new Vector2(19.2f, -5.75f));
        AspirinTrialRail2D smallRail = PaperFeedRail(root,
            "Station4SmallPaperFeedRail", AspirinTrialRailKind.PaperFeedSmall,
            new Vector2(15.5f, -5.3f), new Vector2(15.5f, -5.52f),
            new Vector2(18.3f, -5.52f), new Vector2(18.3f, -5.75f));
        FilterSetupControl(root, owner, "Station4PaperFeedLever",
            new Vector2(20f, -6.3f),
            AspirinTrialFilterSetupAction.PaperFeedRoute,
            "PAPER FEED\nE CHOOSE", paper, hose, earlyPaper, earlyHose,
            matchingRail, smallRail);
        FilterSetupControl(root, owner, "Station4VacuumCoupler",
            new Vector2(24.5f, -6.3f),
            AspirinTrialFilterSetupAction.VacuumHose,
            "VACUUM COUPLER\nE CONNECT", paper, hose, earlyPaper, earlyHose);
        SetPosition(root, "RouteTitle", new Vector2(24f, -3.8f));
    }

    private static void PaperStock(Transform root, string name,
        Vector2 position, string caption, Color sheetColor, float sheetWidth)
    {
        if (root.Find(name) != null) return;
        Transform stock = New(root, name, position);
        Box(stock, "Tray", position, new Vector2(1.8f, 0.5f),
            new Color(0.37f, 0.31f, 0.24f), 5);
        Box(stock, "Sheet", position + Vector2.up * 0.13f,
            new Vector2(sheetWidth, 0.34f), sheetColor, 6);
        Label(stock, "Caption", caption, position + Vector2.down * 1.05f,
            0.34f, new Vector2(3f, 0.7f));
    }

    private static AspirinTrialRail2D PaperFeedRail(Transform root,
        string name, AspirinTrialRailKind kind, params Vector2[] points)
    {
        AspirinTrialRail2D existing = root.Find(name)
            ?.GetComponent<AspirinTrialRail2D>();
        if (existing != null) return existing;
        AspirinTrialRail2D built = Rail(root, kind, points);
        built.gameObject.name = name;
        return built;
    }

    private static void FilterSetupControl(Transform root,
        AspirinTrialController2D owner, string name, Vector2 position,
        AspirinTrialFilterSetupAction action, string words,
        SpriteRenderer paper, SpriteRenderer hose,
        SpriteRenderer earlyPaper, SpriteRenderer earlyHose,
        AspirinTrialRail2D matchingRail = null,
        AspirinTrialRail2D smallRail = null)
    {
        Transform control = root.Find(name);
        if (control == null)
        {
            control = New(root, name, position);
            BoxCollider2D solid = control.gameObject.AddComponent<BoxCollider2D>();
            solid.size = new Vector2(1.8f, 1.1f);
            solid.isTrigger = false;
            Box(control, "BaseArt", position + Vector2.down * 0.26f,
                new Vector2(1.75f, 0.34f),
                new Color(0.25f, 0.38f, 0.43f), 5);
            Box(control, "SwitchArt", position + Vector2.up * 0.12f,
                action == AspirinTrialFilterSetupAction.PaperFeedRoute
                    ? new Vector2(0.35f, 0.78f) : new Vector2(0.65f, 0.65f),
                new Color(0.34f, 0.66f, 0.74f), 6);
            Label(control, "StateLabel", words,
                position + Vector2.down * 1.05f,
                0.38f, new Vector2(3.6f, 1.1f));
            control.gameObject.AddComponent<AspirinTrialFilterSetup2D>();
        }
        control.position = position;
        BoxCollider2D button = control.GetComponent<BoxCollider2D>();
        if (button != null)
        {
            button.size = new Vector2(1.8f, 1.1f);
            button.isTrigger = false;
        }
        SpriteRenderer art = control.Find("SwitchArt")
            ?.GetComponent<SpriteRenderer>();
        TMP_Text label = control.Find("StateLabel")?.GetComponent<TMP_Text>();
        if (art != null) art.transform.position = position + Vector2.up * 0.12f;
        if (label != null) label.transform.position =
            position + Vector2.down * 1.05f;
        control.GetComponent<AspirinTrialFilterSetup2D>()
            ?.Configure(owner, action, art, label, paper, hose,
                earlyPaper, earlyHose, matchingRail, smallRail);
    }

    private static void BuildLateHandoffs(Transform root,
        AspirinTrialController2D owner)
    {
        if (root == null || owner == null || root.Find("PolishFeed") == null)
            return;
        // Station 6 is a person-to-person handoff. Remove the two older
        // receiver tracks when refreshing a saved scene from that design.
        foreach (string obsoleteName in new[] {
            "CrudeDiagnosticBelt", "CrudeDiagnosticBeltStatus",
            "PolishedToMentorBelt", "PolishedToMentorBeltStatus" })
        {
            Transform obsolete = root.Find(obsoleteName);
            if (obsolete == null) continue;
            obsolete.gameObject.SetActive(false);
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(obsolete.gameObject);
            else UnityEngine.Object.DestroyImmediate(obsolete.gameObject);
        }
        // The two early belts also publish waypoints and solid footprints,
        // matching the later interstation tracks.
        foreach (string early in new[] { "StarterToPreparationBelt",
            "PreparedFlaskBelt" })
        {
            Transform earlier = root.Find(early);
            AspirinTrialHandoffBelt2D belt = earlier
                ?.GetComponent<AspirinTrialHandoffBelt2D>();
            Transform input = earlier?.Find("InputEnd");
            Transform output = earlier?.Find("ReceivingEnd");
            if (belt != null && input != null && output != null &&
                (belt.Waypoints == null || belt.Waypoints.Length < 2))
                belt.ConfigureWaypoints(input.position, output.position);
            if (belt != null && belt.Waypoints != null)
                EnsureSolidBeltFootprint(earlier, belt.Waypoints);
        }

        Vector2 vial = root.Find("ReactionVialShelf").position;
        Vector2 feed = root.Find("Station4VialReceiver").position;
        Vector2 jar = root.Find("ResultJarShelf").position;
        Vector2 polishFeed = root.Find("PolishFeed").position;
        AspirinTrialSample2D polishedShelf = root.Find("PolishedSampleShelf")
            ?.GetComponent<AspirinTrialSample2D>();

        AspirinTrialHandoffBelt2D reaction = EnsureCorneredBelt(root, owner,
            "ReactionToIsolationBelt", AspirinTrialHandoffBeltKind.ReactionToIsolation,
            new Color(0.67f, 0.46f, 0.23f), vial,
            new Vector2(38.5f, vial.y),
            new Vector2(38.5f, feed.y), feed);
        AspirinTrialHandoffBelt2D crude = EnsureCorneredBelt(root, owner,
            "CrudeToWorkupBelt", AspirinTrialHandoffBeltKind.JarToPolishing,
            new Color(0.42f, 0.59f, 0.3f), jar,
            new Vector2(9.5f, jar.y), new Vector2(9.5f, -29f),
            new Vector2(polishFeed.x, -29f), polishFeed);
        root.Find("ReactionVialShelf")?.GetComponent<AspirinTrialSample2D>()
            ?.ConfigureHandoffs(reaction, null);
        root.Find("ResultJarShelf")?.GetComponent<AspirinTrialSample2D>()
            ?.ConfigureHandoffs(crude, null);
        polishedShelf?.ConfigureHandoffs(null, null);
        root.Find("PolishFeed")?.GetComponent<AspirinTrialControl2D>()
            ?.ConfigureIncomingBelt(crude);
        root.Find("MentorCheckingTable")?.GetComponent<AspirinTrialReviewTable2D>()
            ?.ConfigureManualHandoff(owner);
        owner.ConfigureHandoffs(
            root.Find("StarterToPreparationBelt")
                ?.GetComponent<AspirinTrialHandoffBelt2D>(),
            root.Find("PreparedFlaskBelt")
                ?.GetComponent<AspirinTrialHandoffBelt2D>(),
            reaction, crude, null, null);
    }

    private static AspirinTrialHandoffBelt2D EnsureCorneredBelt(Transform root,
        AspirinTrialController2D owner, string name,
        AspirinTrialHandoffBeltKind kind, Color color,
        params Vector2[] points)
    {
        Transform existing = root.Find(name);
        if (existing != null)
        {
            AspirinTrialHandoffBelt2D current =
                existing.GetComponent<AspirinTrialHandoffBelt2D>();
            if (current == null) return null;
            if (!SameTrack(current.Waypoints, points))
            {
                RemoveOldTrackArt(existing);
                DrawCorneredTrack(existing, color, points);
            }
            Transform existingInput = existing.Find("InputEnd");
            Transform existingOutput = existing.Find("ReceivingEnd");
            if (existingInput != null) existingInput.position = points[0];
            if (existingOutput != null)
                existingOutput.position = points[points.Length - 1];
            Transform existingStatus = root.Find(name + "Status");
            if (existingStatus != null)
                existingStatus.position = points[points.Length - 1] + StatusOffset(kind);
            current.ConfigureWaypoints(points);
            EnsureSolidBeltFootprint(existing, points);
            return current;
        }
        Transform track = New(root, name, points[0]);
        Transform input = New(track, "InputEnd", points[0]);
        Transform output = New(track, "ReceivingEnd", points[points.Length - 1]);
        DrawCorneredTrack(track, color, points);
        SpriteRenderer moving = Box(track, "MovingArtifact", points[0],
            new Vector2(0.72f, 0.72f), Color.white, 7);
        TMP_Text status = Label(root, name + "Status", "RECEIVER EMPTY",
            points[points.Length - 1] + StatusOffset(kind), 0.33f,
            new Vector2(4.1f, 0.9f));
        AspirinTrialHandoffBelt2D belt =
            track.gameObject.AddComponent<AspirinTrialHandoffBelt2D>();
        belt.Configure(owner, kind, input, output, moving, status,
            kind == AspirinTrialHandoffBeltKind.DiagnosticToMentor ? 2.3f : 1.8f);
        belt.ConfigureWaypoints(points);
        EnsureSolidBeltFootprint(track, points);
        return belt;
    }

    private static bool SameTrack(Vector2[] previous, Vector2[] next)
    {
        if (previous == null || previous.Length != next.Length) return false;
        for (int index = 0; index < next.Length; index++)
            if (Vector2.Distance(previous[index], next[index]) > 0.001f)
                return false;
        return true;
    }

    private static void RemoveOldTrackArt(Transform track)
    {
        var old = new List<Transform>();
        foreach (Transform child in track)
            if (child.name.StartsWith("Rail_") || child.name.StartsWith("Tie_"))
                old.Add(child);
        foreach (Transform child in old)
        {
            child.gameObject.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(child.gameObject);
            else UnityEngine.Object.DestroyImmediate(child.gameObject);
        }
    }

    private static void DrawCorneredTrack(Transform track, Color color,
        Vector2[] points)
    {
        for (int index = 1; index < points.Length; index++)
        {
            Vector2 a = points[index - 1];
            Vector2 b = points[index];
            bool horizontal = Mathf.Abs(a.y - b.y) < 0.001f;
            float length = Vector2.Distance(a, b);
            Vector2 center = (a + b) * 0.5f;
            Vector2 railSize = horizontal
                ? new Vector2(length, 0.09f) : new Vector2(0.09f, length);
            Vector2 separation = horizontal
                ? new Vector2(0f, 0.25f) : new Vector2(0.25f, 0f);
            Box(track, "Rail_" + index + "A", center + separation,
                railSize, color, 3);
            Box(track, "Rail_" + index + "B", center - separation,
                railSize, color, 3);
            for (float distance = 0.65f; distance < length - 0.2f;
                distance += 1.15f)
            {
                Vector2 point = Vector2.Lerp(a, b, distance / length);
                Box(track, "Tie_" + index + "_" + Mathf.RoundToInt(distance * 10f),
                    point, horizontal ? new Vector2(0.09f, 0.55f) :
                        new Vector2(0.55f, 0.09f), color, 3);
            }
        }
    }

    private static Vector2 StatusOffset(AspirinTrialHandoffBeltKind kind) =>
        kind == AspirinTrialHandoffBeltKind.ReactionToIsolation
            ? new Vector2(-2.2f, 1.45f) :
        kind == AspirinTrialHandoffBeltKind.JarToPolishing
                ? new Vector2(2.6f, 1.3f) :
        kind == AspirinTrialHandoffBeltKind.DiagnosticToMentor
                ? new Vector2(-2.2f, -1.35f) :
                new Vector2(2.3f, -1.35f);

    private static void EnsureSolidBeltFootprint(Transform track,
        Vector2[] points)
    {
        for (int index = 1; index < points.Length; index++)
        {
            Vector2 a = points[index - 1], b = points[index];
            bool horizontal = Mathf.Abs(a.y - b.y) < 0.001f;
            string name = "SolidTrackSegment_" + index;
            Transform segment = track.Find(name) ?? New(track, name, (a + b) * 0.5f);
            segment.position = (a + b) * 0.5f;
            BoxCollider2D solid = segment.GetComponent<BoxCollider2D>();
            if (solid == null) solid = segment.gameObject.AddComponent<BoxCollider2D>();
            solid.isTrigger = false;
            solid.size = horizontal
                ? new Vector2(Mathf.Abs(b.x - a.x), BeltFootprintWidth)
                : new Vector2(BeltFootprintWidth, Mathf.Abs(b.y - a.y));
        }
    }

    private static void PreparationControl(Transform root,
        AspirinTrialController2D owner, string name, Vector2 position,
        AspirinTrialPreparationAction action,
        AspirinTrialHandoffBelt2D inbound = null,
        AspirinTrialHandoffBelt2D outbound = null,
        TMP_Text readout = null)
    {
        Transform point = New(root, name, position);
        SpriteRenderer art = Box(point, "ControlArtSlot", position,
            new Vector2(1.05f, 0.76f), new Color(0.35f, 0.38f, 0.69f), 6);
        TMP_Text label = Label(root, name + "Label", name,
            position + Vector2.down * 1.12f, 0.42f, new Vector2(4.2f, 1.05f));
        label.enableAutoSizing = true;
        label.fontSizeMin = 0.31f;
        label.fontSizeMax = 0.42f;
        point.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.45f, 1.15f);
        point.gameObject.AddComponent<AspirinTrialPreparationBench2D>()
            .Configure(owner, action, art, label, inbound, outbound, readout);
    }

    private static void DosingControl(Transform root,
        AspirinTrialController2D owner, string name, Vector2 position,
        AspirinTrialDosingAction action, SpriteRenderer fill = null)
    {
        Transform point = New(root, name, position);
        SpriteRenderer art = Box(point, "ControlArtSlot", position,
            new Vector2(1.05f, 0.76f), new Color(0.66f, 0.35f, 0.17f), 6);
        TMP_Text label = Label(root, name + "Label", name,
            position + Vector2.down * 1.13f, 0.42f, new Vector2(4.4f, 1.1f));
        label.enableAutoSizing = true;
        label.fontSizeMin = 0.31f;
        label.fontSizeMax = 0.42f;
        point.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.45f, 1.15f);
        point.gameObject.AddComponent<AspirinTrialDosingStand2D>()
            .Configure(owner, action, art, label, fill);
    }

    private static void CrudeControl(Transform root,
        AspirinTrialController2D owner, string name, Vector2 position,
        AspirinTrialCrudeAction action)
    {
        Transform point = New(root, name, position);
        SpriteRenderer art = Box(point, "ControlArtSlot", position,
            new Vector2(1.05f, 0.76f), new Color(0.12f, 0.50f, 0.42f), 6);
        SpriteRenderer progress = Box(point, "ProgressFill",
            position + Vector2.up * 0.8f, new Vector2(1.4f, 0.16f),
            new Color(0.95f, 0.85f, 0.42f), 7);
        progress.enabled = false;
        TMP_Text label = Label(root, name + "Label", name,
            position + Vector2.down * 1.12f, 0.42f, new Vector2(4.8f, 1.1f));
        label.enableAutoSizing = true;
        label.fontSizeMin = 0.31f;
        label.fontSizeMax = 0.42f;
        point.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.45f, 1.15f);
        point.gameObject.AddComponent<AspirinTrialCrudeRinse2D>()
            .Configure(owner, action, art, label, progress);
    }

    private static AspirinTrialStarterRackItem2D StarterRack(Transform root,
        AspirinTrialController2D owner, string title, AspirinTrialStarter starter,
        string structure, Vector2 position)
    {
        Transform slot = New(root, "StarterRack_" + starter, position);
        SpriteRenderer art = Box(slot, "SampleArtSlot", position,
            new Vector2(1.35f, 1.35f), new Color(0.4f, 0.7f, 0.85f), 5);
        SpriteRenderer highlight = Box(slot, "FocusArtSlot", position,
            new Vector2(1.68f, 1.68f),
            new Color(1f, 0.91f, 0.36f, 0.45f), 6);
        highlight.enabled = false;
        TMP_Text label = Label(root, "StarterRackLabel_" + starter, title,
            position + Vector2.up * 1.2f, 0.4f, new Vector2(2.9f, 1.1f));
        Label(root, "StarterGroups_" + starter,
            starter == AspirinTrialStarter.SalicylicAcid ? "R–OH + COOH" :
            starter == AspirinTrialStarter.BenzoicAcid ? "COOH / no OH" :
            starter == AspirinTrialStarter.MethylSalicylate ? "R–OH + COOCH3" :
            "R–OH / no COOH",
            position + Vector2.down * 1.35f, 0.32f,
            new Vector2(2.9f, 0.65f));
        slot.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.75f, 1.75f);
        AspirinTrialStarterRackItem2D item =
            slot.gameObject.AddComponent<AspirinTrialStarterRackItem2D>();
        item.Configure(owner, starter, structure, art, label, highlight);
        return item;
    }

    private static AspirinTrialModel2D Model(Transform root,
        AspirinTrialController2D owner, string title, AspirinTrialStarter starter,
        AspirinTrialPartner partner, string formula, Vector2 position,
        Collider2D bounds, Color color)
    {
        Transform model = New(root, "Push_" + title.Replace(' ', '_'), position);
        model.gameObject.layer = 3;
        model.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.25f, 1.25f);
        Rigidbody2D body = model.gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        SpriteRenderer art = Box(model, "ModelArtSlot", position,
            new Vector2(1.25f, 1.25f), color, 5);
        SpriteRenderer focus = Box(model, "FocusArtSlot", position,
            new Vector2(1.42f, 1.42f), new Color(1f, 0.9f, 0.32f, 0.6f), 6);
        focus.enabled = false;
        Label(model, "NameLabel", title, position + Vector2.up * 1.15f,
            0.42f, new Vector2(2.8f, 1.1f));
        Transform reach = New(model, "InspectReach", position);
        BoxCollider2D trigger = reach.gameObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true; trigger.size = new Vector2(2f, 2f);
        model.gameObject.AddComponent<PushableObject>();
        AspirinTrialModel2D script = model.gameObject.AddComponent<AspirinTrialModel2D>();
        script.Configure(owner, starter, partner, formula, bounds, focus);
        return script;
    }

    private static AspirinTrialDock2D Dock(Transform root,
        AspirinTrialController2D owner, string name, Vector2 position, bool starter)
    {
        Transform dock = New(root, name, position);
        SpriteRenderer art = Box(dock, "DockArtSlot", position,
            new Vector2(1.65f, 1.65f), new Color(0.83f, 0.56f, 0.37f), 3);
        Label(root, name + "Label", starter ? "STARTER DOCK" : "PARTNER DOCK",
            position + Vector2.down * 1.35f, 0.48f, new Vector2(3.7f, 0.8f));
        dock.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.8f, 1.8f);
        AspirinTrialDock2D script = dock.gameObject.AddComponent<AspirinTrialDock2D>();
        script.Configure(owner, starter, art);
        return script;
    }

    private static AspirinTrialStarterHandoff2D Handoff(Transform root,
        AspirinTrialController2D owner, string name, Vector2 position,
        AspirinTrialStarterHandoffKind kind)
    {
        Transform shelf = New(root, name, position);
        SpriteRenderer art = Box(shelf, "HandoffArtSlot", position,
            new Vector2(1.25f, 1f), new Color(0.44f, 0.55f, 0.57f), 6);
        TMP_Text label = Label(root, name + "Label", name,
            position + Vector2.up * 1.25f, 0.43f, new Vector2(3.7f, 1.2f));
        shelf.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.9f, 1.7f);
        AspirinTrialStarterHandoff2D script =
            shelf.gameObject.AddComponent<AspirinTrialStarterHandoff2D>();
        script.Configure(owner, kind, label, art);
        return script;
    }

    private static AspirinTrialSample2D Sample(Transform root,
        AspirinTrialController2D owner, string name, Vector2 position, bool reaction)
    {
        Transform shelf = New(root, name, position);
        SpriteRenderer art = Box(shelf, "SampleArtSlot", position,
            new Vector2(1.3f, 1.2f), new Color(0.45f, 0.58f, 0.6f), 6);
        TMP_Text label = Label(root, name + "Label", reaction ? "TRIAL VIAL\nEMPTY" :
            "RESULT JAR\nEMPTY", reaction ? position + Vector2.up * 1.3f :
            position + new Vector2(-2.6f, -1f),
            0.48f, new Vector2(3.5f, 1.1f));
        shelf.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(2f, 2f);
        AspirinTrialSample2D script = shelf.gameObject.AddComponent<AspirinTrialSample2D>();
        script.Configure(owner, reaction, label, art);
        return script;
    }

    private static AspirinTrialSample2D PolishedSample(Transform root,
        AspirinTrialController2D owner, Vector2 position)
    {
        Transform shelf = New(root, "PolishedSampleShelf", position);
        SpriteRenderer art = Box(shelf, "SampleArtSlot", position,
            new Vector2(1.3f, 1.2f), new Color(0.45f, 0.58f, 0.6f), 6);
        TMP_Text label = Label(root, "PolishedSampleShelfLabel",
            "POLISHED SAMPLE\nEMPTY", position + Vector2.right * 2.8f,
            0.48f, new Vector2(4.1f, 1.1f));
        shelf.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(2f, 2f);
        AspirinTrialSample2D script = shelf.gameObject.AddComponent<AspirinTrialSample2D>();
        script.ConfigurePolished(owner, label, art);
        return script;
    }

    private static AspirinTrialControl2D Control(Transform root,
        AspirinTrialController2D owner, AspirinTrialConveyor2D conveyor,
        string name, Vector2 position, AspirinTrialControlKind kind)
    {
        Transform control = New(root, name, position);
        SpriteRenderer art = Box(control, "SwitchArtSlot", position,
            new Vector2(1.3f, 0.75f), new Color(0.2f, 0.68f, 0.83f), 6);
        TMP_Text label = Label(root, name + "Label", name,
            position + Vector2.down * 0.9f, 0.46f, new Vector2(3f, 1.1f));
        control.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.7f, 1.25f);
        AspirinTrialControl2D script = control.gameObject.AddComponent<AspirinTrialControl2D>();
        script.Configure(owner, conveyor, kind, label, art);
        return script;
    }

    private static AspirinTrialRail2D Rail(Transform root,
        AspirinTrialRailKind kind, params Vector2[] points)
    {
        Transform rail = New(root, "Track_" + kind, Vector2.zero);
        var pieces = new List<SpriteRenderer>();
        for (int i = 1; i < points.Length; i++)
        {
            Vector2 from = points[i - 1], to = points[i];
            bool horizontal = Mathf.Abs(from.y - to.y) < 0.001f;
            if (!horizontal && Mathf.Abs(from.x - to.x) > 0.001f)
                throw new InvalidOperationException("Conveyor corner must be orthogonal.");
            Vector2 center = (from + to) * 0.5f;
            float length = Vector2.Distance(from, to);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 railCenter = center + (horizontal
                    ? new Vector2(0f, side * 0.19f) : new Vector2(side * 0.19f, 0f));
                pieces.Add(Box(rail, "Rail_" + i + "_" + side,
                    railCenter, horizontal ? new Vector2(length, 0.09f) :
                    new Vector2(0.09f, length), Color.gray, 1));
            }
            int ties = Mathf.Max(1, Mathf.FloorToInt(length / 0.7f));
            for (int tie = 0; tie <= ties; tie++)
            {
                Vector2 spot = Vector2.Lerp(from, to, (float)tie / ties);
                pieces.Add(Box(rail, "Tie_" + i + "_" + tie,
                    spot, horizontal ? new Vector2(0.09f, 0.54f) :
                    new Vector2(0.54f, 0.09f), Color.gray, 1));
            }
        }
        AspirinTrialRail2D script = rail.gameObject.AddComponent<AspirinTrialRail2D>();
        script.Configure(kind, points, pieces.ToArray());
        return script;
    }

    private static NpcInkInteractable Mentor(Transform root, Vector2 position)
    {
        Transform mentor = New(root, "Mentor_Aspirin_Trial", position);
        mentor.gameObject.AddComponent<BoxCollider2D>().size = Vector2.one;
        Box(mentor, "MentorArtSlot", position, Vector2.one,
            new Color(0.94f, 0.62f, 0.29f), 7);
        Label(root, "MentorName", "MENTOR", position + Vector2.down * 1.1f,
            0.53f, new Vector2(3f, 0.7f));
        Transform reach = New(mentor, "Interaction_Zone", position);
        BoxCollider2D trigger = reach.gameObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true; trigger.size = new Vector2(2.2f, 2.2f);
        Transform indicator = New(mentor, "Interaction_Indicator", position + Vector2.up * 1f);
        Box(indicator, "IndicatorArtSlot", indicator.position, new Vector2(0.6f, 0.6f),
            new Color(0.2f, 0.8f, 1f), 8);
        Label(indicator, "E", "E", indicator.position, 0.6f, new Vector2(0.6f, 0.6f));
        indicator.gameObject.SetActive(false);
        NpcInkInteractable npc = mentor.gameObject.AddComponent<NpcInkInteractable>();
        npc.Configure("Mentor", "mentor_room6_intro", indicator.gameObject,
            true, "room6_level1", "mentor_room6_intro_once");
        return npc;
    }

    // Keep the existing puzzle wiring and lineage while giving every world
    // interaction its own work area. Names here are the builder's direct
    // children, so art slots and their colliders move together.
    private static void RelayoutEquipment(Transform root, Transform routeRoot,
        AspirinTrialProcessCamera2D camera, BoxCollider2D rigBounds)
    {
        Vector2 one = new Vector2(6f, 5f);
        ShiftPrefix(root, one, "StarterRack_", "StarterRackLabel_", "StarterGroups_");
        Shift(root, one, "MoveTitle", "StarterDispatchPad", "StarterDispatchPadLabel",
            "StarterCarrierShelf", "StarterCarrierShelfLabel", "StarterReset", "StarterResetLabel");
        AlignStarterCarrierHandoff(root);
        string[] starters = { "SalicylicAcid", "BenzoicAcid", "MethylSalicylate", "Phenol" };
        float[] rackSpread = { -4f, -2f, 0f, 2f };
        for (int i = 0; i < starters.Length; i++)
            Shift(root, new Vector2(rackSpread[i], 0f), "StarterRack_" + starters[i],
                "StarterRackLabel_" + starters[i], "StarterGroups_" + starters[i]);

        Vector2 two = new Vector2(17f, 5f);
        Shift(root, two, "InspectTitle", "AnalyzerCarrierFeed", "AnalyzerCarrierFeedLabel",
            "DiagnosedCarrierShelf", "DiagnosedCarrierShelfLabel", "AnalyzerPad",
            "StructureAnalyzer", "AnalyzerLabel", "SiteChoice", "SiteChoiceLabel");

        Vector2 three = new Vector2(29f, 7f);
        ShiftPrefix(root, three, "Push_", "PartnerFragment_");
        Shift(root, three, "RigTitle", "RigPushBounds", "SynthesisStarterLoad",
            "SynthesisStarterLoadLabel", "PartnerDock", "PartnerDockLabel",
            "BathArtSlot", "VesselArtSlot", "BathLabel", "HeaterStop",
            "HeaterStopLabel", "HeaterParked", "HeaterParkedLabel",
            "VesselLift", "VesselLiftLabel", "RigWarmStatus",
            "ReactionVialShelf", "ReactionVialShelfLabel",
            "CatalystLever", "CatalystLeverLabel", "RunButton", "RunButtonLabel",
            "RigReset", "RigResetLabel");
        string[] partners = { "ETHANOIC_ANHYDRIDE", "PROPANOIC_ANHYDRIDE",
            "ETHANOIC_ACID", "ETHANOL" };
        string[] partnerKinds = { "EthanoicAnhydride", "PropanoicAnhydride",
            "EthanoicAcid", "Ethanol" };
        float[] partnerSpread = { -5f, -3f, -1f, 1f };
        for (int i = 0; i < partners.Length; i++)
            Shift(root, new Vector2(partnerSpread[i], 0f), "Push_" + partners[i],
                "PartnerFragment_" + partnerKinds[i]);
        Shift(root, new Vector2(5f, 0f), "PartnerDock", "PartnerDockLabel");
        Shift(root, new Vector2(-4f, 0f), "SynthesisStarterLoad", "SynthesisStarterLoadLabel");
        Shift(root, new Vector2(-1f, 0f), "BathArtSlot", "VesselArtSlot",
            "BathLabel", "HeaterStop", "HeaterStopLabel",
            "HeaterParked", "HeaterParkedLabel", "Push_Heater");
        rigBounds.size = new Vector2(27f, 16.5f);
        foreach (AspirinTrialModel2D model in root.GetComponentsInChildren<AspirinTrialModel2D>(true))
        {
            model.GetComponent<Rigidbody2D>().position = model.transform.position;
            model.CaptureHome();
        }
        Transform movedHeater = root.Find("Push_Heater");
        if (movedHeater != null)
        {
            movedHeater.GetComponent<Rigidbody2D>().position = movedHeater.position;
            movedHeater.GetComponent<AspirinTrialHeater2D>()?.CaptureHome();
        }

        MoveRouteContents(routeRoot);
        camera.Configure(new Vector2(24f, -16f), new Vector2(28f, 24f));
        MapRouteNames(root, "RouteTitle", "ResultJarShelf", "ResultJarShelfLabel",
            "ConveyorStatus", "FeedLever", "FeedLeverLabel", "CoolingLever",
            "CoolingLeverLabel", "SeparationLever", "SeparationLeverLabel",
            "OutletLever", "OutletLeverLabel", "RouteReset", "RouteResetLabel",
            "ViewButton", "ViewButtonLabel", "SendButton", "SendButtonLabel");
        SetPosition(root, "ConveyorStatus", new Vector2(24f, -26.2f));

        Vector2 five = new Vector2(-3f, 0.2f);
        Shift(root, five, "PolishingBenchArtSlot", "PolishFeedArtSlot",
            "RinseBathArtSlot", "WarmSolventArtSlot", "RecrystallizationArtSlot",
            "PolishFeed", "PolishFeedLabel",
            "RinseChoice", "RinseChoiceLabel", "SolventChoice", "SolventChoiceLabel",
            "RecollectChoice", "RecollectChoiceLabel", "PolishRun", "PolishRunLabel",
            "DryingRackArtSlot", "DryingRack", "DryingRackLabel",
            "PolishedSampleShelf", "PolishedSampleShelfLabel");
        Shift(root, new Vector2(-1f, 0f), "PolishFeedArtSlot", "PolishFeed",
            "PolishFeedLabel", "PolishRun", "PolishRunLabel");
        Shift(root, new Vector2(1f, 0f), "WarmSolventArtSlot", "SolventChoice",
            "SolventChoiceLabel");
        Shift(root, new Vector2(2f, 0f), "RecrystallizationArtSlot",
            "RecollectChoice", "RecollectChoiceLabel");
        Transform bench = root.Find("PolishingBenchArtSlot");
        if (bench != null)
            bench.localScale = new Vector3(18f / square.bounds.size.x,
                0.95f / square.bounds.size.y, 1f);
        SetPosition(root, "PolishTitle", new Vector2(-6f, -9.5f));
        SetPosition(root, "PolishingNotice", new Vector2(-6f, -11.5f));
        ArrangePolishReturn(root);

        Vector2 six = new Vector2(-48f, 0.5f);
        Shift(root, six, "MentorCheckingTable",
            "MentorTableObstacle", "MentorTableLabel", "Mentor_Aspirin_Trial",
            "MentorName", "QualityNotice");
        SetPosition(root, "ReviewTitle", new Vector2(-31f, -9.5f));
        SetPosition(root, "LocalNotice", new Vector2(-6f, -6.7f));
    }

    private static void ArrangePolishReturn(Transform root)
    {
        // Choices run left to right; the lower handoff returns toward Mentor.
        SetPosition(root, "PolishRun", new Vector2(2f, -21.7f));
        SetPosition(root, "PolishRunLabel", new Vector2(2f, -22.6f));
        SetPosition(root, "DryingRackArtSlot", new Vector2(-3f, -21f));
        SetPosition(root, "DryingRack", new Vector2(-3f, -21.7f));
        SetPosition(root, "DryingRackLabel", new Vector2(-3f, -22.6f));
        SetPosition(root, "PolishedSampleShelf", new Vector2(-8f, -21.7f));
        SetPosition(root, "PolishedSampleShelfLabel", new Vector2(-8f, -23.2f));
    }

    private static void AlignStarterCarrierHandoff(Transform root)
    {
        // Older scene copies may still contain a shelf. The current trial
        // uses a visible belt from DISPATCH to the preparation intake.
        SetPosition(root, "StarterCarrierShelf", new Vector2(-24f, 4f));
        SetPosition(root, "StarterCarrierShelfLabel", new Vector2(-24f, 5.25f));
    }

    private static void ReplaceLegacyWorkup(Transform root)
    {
        AspirinTrialController2D owner = root.GetComponent<AspirinTrialController2D>();
        if (owner == null || root.Find("WorkupWarmEthanol") != null) return;
        foreach (string name in new[] { "RinseChoice", "RinseChoiceLabel",
            "SolventChoice", "SolventChoiceLabel", "RecollectChoice",
            "RecollectChoiceLabel", "PolishRun", "PolishRunLabel",
            "DryingRack", "DryingRackLabel", "RinseBathArtSlot",
            "DryingRackArtSlot", "WorkupModestSolvent",
            "WorkupModestSolventLabel", "WorkupExcessSolvent",
            "WorkupExcessSolventLabel", "WorkupCooling",
            "WorkupCoolingLabel", "WorkupCoolingVessel",
            "WorkupFilter", "WorkupFilterLabel", "WorkupFilterArtSlot",
            "WorkupFinalColdWash", "WorkupFinalColdWashLabel",
            "WorkupFinalHotWash", "WorkupFinalHotWashLabel",
            "WorkupFinalWashArtSlot", "WorkupDry", "WorkupDryLabel",
            "WorkupRestart", "WorkupRestartLabel", "WorkupRetrySign",
            "WorkupStep1", "WorkupStep2", "WorkupStep3",
            "WorkupStep4", "WorkupStep5", "WorkupStep6",
            "WorkupStep7", "WorkupStep8", "WorkupArrow1",
            "WorkupArrow2", "WorkupArrow3", "WorkupDownArrow1",
            "WorkupDownArrow2", "WorkupDownArrow3" })
        {
            Transform old = root.Find(name);
            if (old == null) continue;
            old.gameObject.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(old.gameObject);
            else UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        TMP_Text title = root.Find("PolishTitle")?.GetComponent<TMP_Text>();
        if (title != null) title.text = "5  RECRYSTALLIZE · WASH · DRY";
        SetPosition(root, "PolishFeed", new Vector2(5f, -18.7f));
        SetPosition(root, "PolishFeedLabel", new Vector2(5f, -19.75f));
        SetPosition(root, "PolishFeedArtSlot", new Vector2(5f, -16.1f));
        SetPosition(root, "WarmSolventArtSlot", new Vector2(0f, -16.1f));
        SetPosition(root, "RecrystallizationArtSlot", new Vector2(-6f, -16.1f));
        Transform bench = root.Find("PolishingBenchArtSlot");
        if (bench != null)
        {
            bench.position = new Vector2(-5.5f, -15.8f);
            bench.localScale = new Vector3(22f / square.bounds.size.x,
                0.7f / square.bounds.size.y, 1f);
        }
        SpriteRenderer coolingVessel = Box(root, "WorkupCoolingVessel",
            new Vector2(-6f, -16.1f), new Vector2(0.78f, 0.78f),
            new Color(0.69f, 0.82f, 0.9f), 7);
        coolingVessel.enabled = false;
        Box(root, "WorkupFilterArtSlot", new Vector2(-13f, -16.1f),
            new Vector2(1.6f, 1.2f), new Color(0.43f, 0.7f, 0.59f), 5);
        Box(root, "WorkupColdWaterArtSlot", new Vector2(-16f, -22.7f),
            new Vector2(1f, 1.25f), new Color(0.33f, 0.66f, 0.87f), 5);
        Box(root, "WorkupHotWaterArtSlot", new Vector2(-9f, -22.7f),
            new Vector2(1f, 1.25f), new Color(0.87f, 0.49f, 0.29f), 5);
        WorkupStation(root, owner, "WorkupWarmEthanol", new Vector2(0f, -18.7f),
            AspirinTrialWorkupAction.AddWarmEthanolPortion);
        WorkupStation(root, owner, "WorkupCooling", new Vector2(-6f, -18.7f),
            AspirinTrialWorkupAction.PlaceCooling, coolingVessel);
        WorkupStation(root, owner, "WorkupFilter", new Vector2(-13f, -18.7f),
            AspirinTrialWorkupAction.Filter);
        WorkupStation(root, owner, "WorkupColdRinseWater", new Vector2(-16f, -24.4f),
            AspirinTrialWorkupAction.SelectColdRinseWater);
        WorkupStation(root, owner, "WorkupHotRinseWater", new Vector2(-9f, -24.4f),
            AspirinTrialWorkupAction.SelectHotRinseWater);
        WorkupStation(root, owner, "WorkupRestart", new Vector2(5f, -26.8f),
            AspirinTrialWorkupAction.Restart);

        Transform specimenRoot = New(root, "WorkupSpecimenVisual", Vector2.zero);
        SpriteRenderer specimen = Box(specimenRoot, "Specimen",
            new Vector2(5f, -16.1f), new Vector2(0.86f, 0.78f),
            new Color(0.88f, 0.78f, 0.56f), 7);
        SpriteRenderer grains = Box(specimenRoot, "VisibleGrains",
            new Vector2(5f, -16f), new Vector2(0.24f, 0.24f),
            new Color(0.94f, 0.88f, 0.63f), 8);
        SpriteRenderer crystals = Box(specimenRoot, "ReformedCrystals",
            new Vector2(-6f, -16f), new Vector2(0.34f, 0.28f),
            new Color(0.97f, 0.96f, 0.88f), 8);
        SpriteRenderer bottle = Box(specimenRoot, "FilledWashBottle",
            new Vector2(-12.2f, -21.8f), new Vector2(0.35f, 0.7f),
            new Color(0.3f, 0.72f, 0.94f), 7);
        TMP_Text phase = Label(root, "WorkupSpecimenStatus",
            "AWAIT CURRENT CRUDE JAR", new Vector2(-5f, -21.25f),
            0.39f, new Vector2(18f, 0.8f));
        specimenRoot.gameObject.AddComponent<AspirinTrialWorkupVisual2D>()
            .Configure(owner, specimen, grains, crystals, bottle, phase,
                new Vector2(5f, -16.1f), new Vector2(0f, -16.1f),
                new Vector2(-6f, -16.1f), new Vector2(-13f, -16.1f));
        root.Find("PolishedSampleShelf")?.GetComponent<AspirinTrialSample2D>()
            ?.ConfigureWorkupPositions(new Vector2(-13f, -21.1f),
                new Vector2(-16f, -26.2f), new Vector2(-13f, -22.1f),
                new Vector2(-15f, -27.25f));
        TMP_Text output = root.Find("PolishedSampleShelfLabel")?.GetComponent<TMP_Text>();
        if (output != null) output.text = "DRY OUTPUT SHELF\nEMPTY";
        AddWorkupWayfinding(root);
    }

    private static void ArrangeWorkupWaterSources(Transform root)
    {
        // The two optional rinse sources sit under the center of the workup
        // bench, leaving the western filter and dry-output lane open.
        SetPosition(root, "WorkupColdWaterArtSlot", new Vector2(-4f, -22.7f));
        SetPosition(root, "WorkupHotWaterArtSlot", new Vector2(1.5f, -22.7f));
        MoveControlWithLabel(root, "WorkupColdRinseWater",
            new Vector2(-4f, -24.4f));
        MoveControlWithLabel(root, "WorkupHotRinseWater",
            new Vector2(1.5f, -24.4f));
    }

    // Kept only as a reference for older layouts; runtime migration rebuilds
    // their subtree rather than mixing controls from two process models.
    private static void ReplaceLegacyWorkupPrevious(Transform root)
    {
        if (root.Find("WorkupColdRinse") != null)
        {
            if (root.Find("WorkupRetrySign") == null)
                ReflowExistingWorkup(root);
            return;
        }
        AspirinTrialController2D owner = root.GetComponent<AspirinTrialController2D>();
        if (owner == null) return;
        foreach (string name in new[] { "PolishingBenchArtSlot",
            "RinseChoice", "RinseChoiceLabel", "SolventChoice",
            "SolventChoiceLabel", "RecollectChoice", "RecollectChoiceLabel",
            "PolishRun", "PolishRunLabel", "DryingRack", "DryingRackLabel" })
        {
            Transform legacy = root.Find(name);
            if (legacy != null) legacy.gameObject.SetActive(false);
        }
        for (int i = 1; i <= 4; i++)
        {
            Transform oldStep = root.Find("PolishStep" + i);
            if (oldStep != null) oldStep.gameObject.SetActive(false);
            Transform oldArrow = root.Find("PolishArrow" + i);
            if (oldArrow != null) oldArrow.gameObject.SetActive(false);
        }
        for (int i = 0; i <= 2; i++)
        {
            Transform oldArrow = root.Find("PolishFinishArrow" + i);
            if (oldArrow != null) oldArrow.gameObject.SetActive(false);
        }
        for (int i = 5; i <= 7; i++)
        {
            Transform oldFinish = root.Find("PolishFinish" + i);
            if (oldFinish != null) oldFinish.gameObject.SetActive(false);
        }

        TMP_Text title = root.Find("PolishTitle")?.GetComponent<TMP_Text>();
        if (title != null) title.text = "5  HANDS-ON WORKUP";
        // Stage 4 delivers its jar from the east. Work east-to-west across
        // the bench, then down its west edge to the output nearest Mentor.
        SetPosition(root, "PolishFeedArtSlot", new Vector2(2f, -16f));
        SetPosition(root, "PolishFeed", new Vector2(2f, -17.7f));
        SetPosition(root, "PolishFeedLabel", new Vector2(2f, -18.7f));
        SetPosition(root, "RinseBathArtSlot", new Vector2(-3f, -16f));
        SetPosition(root, "WarmSolventArtSlot", new Vector2(-8f, -16f));
        SetPosition(root, "RecrystallizationArtSlot", new Vector2(-13f, -16f));
        SetPosition(root, "DryingRackArtSlot", new Vector2(-13f, -22.8f));
        root.Find("PolishedSampleShelf")?.GetComponent<AspirinTrialSample2D>()
            ?.ConfigureWorkupPositions(new Vector2(-10f, -21f),
                new Vector2(-13f, -26.3f),
                new Vector2(-7.4f, -22.2f),
                new Vector2(-9.4f, -26.5f));
        WorkupStation(root, owner, "WorkupColdRinse", new Vector2(-4f, -17.7f),
            AspirinTrialWorkupAction.RinseCold);
        WorkupStation(root, owner, "WorkupHotRinse", new Vector2(-2f, -17.7f),
            AspirinTrialWorkupAction.RinseHot);
        WorkupStation(root, owner, "WorkupModestSolvent", new Vector2(-9f, -17.7f),
            AspirinTrialWorkupAction.DissolveModest);
        WorkupStation(root, owner, "WorkupExcessSolvent", new Vector2(-7f, -17.7f),
            AspirinTrialWorkupAction.DissolveExcess);
        SpriteRenderer trayVessel = Box(root, "WorkupCoolingVessel",
            new Vector2(-13f, -16f), new Vector2(0.68f, 0.68f),
            new Color(0.69f, 0.82f, 0.9f), 7);
        trayVessel.enabled = false;
        WorkupStation(root, owner, "WorkupCooling", new Vector2(-13f, -17.7f),
            AspirinTrialWorkupAction.PlaceCooling, trayVessel);
        Box(root, "WorkupFilterArtSlot", new Vector2(-13f, -20f),
            new Vector2(1.45f, 1.1f), new Color(0.69f, 0.78f, 0.82f), 5);
        WorkupStation(root, owner, "WorkupFilter", new Vector2(-13f, -21f),
            AspirinTrialWorkupAction.Filter);
        WorkupStation(root, owner, "WorkupDry", new Vector2(-13f, -23.7f),
            AspirinTrialWorkupAction.Dry);
        WorkupStation(root, owner, "WorkupRestart", new Vector2(5f, -26.8f),
            AspirinTrialWorkupAction.Restart);
        AddWorkupWayfinding(root);
    }

    private static void ReflowExistingWorkup(Transform root)
    {
        SetPosition(root, "PolishFeedArtSlot", new Vector2(2f, -16f));
        SetPosition(root, "PolishFeed", new Vector2(2f, -17.7f));
        SetPosition(root, "PolishFeedLabel", new Vector2(2f, -18.7f));
        SetPosition(root, "RinseBathArtSlot", new Vector2(-3f, -16f));
        SetPosition(root, "WarmSolventArtSlot", new Vector2(-8f, -16f));
        SetPosition(root, "RecrystallizationArtSlot", new Vector2(-13f, -16f));
        SetPosition(root, "DryingRackArtSlot", new Vector2(-13f, -22.8f));
        SetPosition(root, "WorkupCoolingVessel", new Vector2(-13f, -16f));
        SetPosition(root, "WorkupFilterArtSlot", new Vector2(-13f, -20f));
        string[] names = { "WorkupColdRinse", "WorkupHotRinse",
            "WorkupModestSolvent", "WorkupExcessSolvent", "WorkupCooling",
            "WorkupFilter", "WorkupDry", "WorkupRestart" };
        Vector2[] positions = { new Vector2(-4f, -17.7f),
            new Vector2(-2f, -17.7f), new Vector2(-9f, -17.7f),
            new Vector2(-7f, -17.7f), new Vector2(-13f, -17.7f),
            new Vector2(-13f, -21f), new Vector2(-13f, -23.7f),
            new Vector2(5f, -26.8f) };
        for (int i = 0; i < names.Length; i++)
        {
            SetPosition(root, names[i], positions[i]);
            SetPosition(root, names[i] + "Label",
                positions[i] + Vector2.down * 1.02f);
        }
        root.Find("PolishedSampleShelf")?.GetComponent<AspirinTrialSample2D>()
            ?.ConfigureWorkupPositions(new Vector2(-10f, -21f),
                new Vector2(-13f, -26.3f),
                new Vector2(-7.4f, -22.2f),
                new Vector2(-9.4f, -26.5f));

        float[] topX = { 2f, -3f, -8f, -13f };
        for (int i = 0; i < topX.Length; i++)
        {
            SetPosition(root, "WorkupStep" + (i + 1),
                new Vector2(topX[i], -14.6f));
            if (i == topX.Length - 1) continue;
            Transform arrow = root.Find("WorkupArrow" + (i + 1));
            if (arrow == null) continue;
            arrow.position = new Vector2(topX[i] - 2.5f, -15.7f);
            TMP_Text text = arrow.GetComponent<TMP_Text>();
            if (text != null) text.text = "←";
        }
        float[] finishY = { -20.4f, -23.1f, -26f };
        for (int i = 0; i < finishY.Length; i++)
        {
            Transform step = root.Find("WorkupStep" + (i + 5));
            if (step != null)
            {
                step.position = new Vector2(-15f, finishY[i]);
                TMP_Text text = step.GetComponent<TMP_Text>();
                if (text != null)
                {
                    text.text = i == 0 ? "5 FILTER" :
                        i == 1 ? "6 DRY" : "7 TAKE";
                    text.fontSize = 0.35f;
                    text.rectTransform.sizeDelta = new Vector2(1.9f, 0.7f);
                }
            }
            TMP_Text down = Label(root, "WorkupDownArrow" + (i + 1), "↓",
                new Vector2(-15f, i == 0 ? -19.3f :
                    i == 1 ? -22.1f : -25.2f), 0.58f,
                new Vector2(0.8f, 0.75f));
            down.color = new Color(0.55f, 0.28f, 0.55f);
        }
        Transform oldStep = root.Find("WorkupStep8");
        if (oldStep != null) oldStep.gameObject.SetActive(false);
        for (int i = 1; i <= 3; i++)
        {
            Transform oldArrow = root.Find("WorkupReturnArrow" + i);
            if (oldArrow != null) oldArrow.gameObject.SetActive(false);
        }
        TMP_Text retry = Label(root, "WorkupRetrySign", "RETRY CURRENT JAR",
            new Vector2(-3f, -27.7f), 0.38f, new Vector2(4f, 0.8f));
        retry.color = new Color(0.55f, 0.28f, 0.55f);
    }

    private static void WorkupStation(Transform root,
        AspirinTrialController2D owner, string name, Vector2 position,
        AspirinTrialWorkupAction action, SpriteRenderer vessel = null)
    {
        Transform point = New(root, name, position);
        SpriteRenderer art = Box(point, "HoldButtonArtSlot", position,
            new Vector2(0.95f, 0.64f), new Color(0.55f, 0.28f, 0.55f), 6);
        SpriteRenderer progress = Box(point, "LocalProgressFill",
            position + Vector2.up * 0.8f, new Vector2(1.42f, 0.16f),
            new Color(1f, 0.86f, 0.42f), 7);
        progress.enabled = false;
        TMP_Text label = Label(root, name + "Label", name,
            position + Vector2.down * 1.02f, 0.42f,
            new Vector2(3.6f, 1.05f));
        label.enableAutoSizing = true;
        label.fontSizeMin = 0.31f;
        label.fontSizeMax = 0.42f;
        point.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.5f, 1.2f);
        point.gameObject.AddComponent<AspirinTrialWorkupStation2D>()
            .Configure(owner, action, art, progress, label, vessel);
    }

    private static void AddWorkupWayfinding(Transform root)
    {
        if (root.Find("WorkupStep1") != null) return;
        Color plum = new Color(0.55f, 0.28f, 0.55f);
        string[] steps = { "1 FEED JAR", "2 WARM ETHANOL",
            "3 WATER + COOL", "4 FILTER · WASH · DRY" };
        float[] x = { 5f, 0f, -6f, -13f };
        for (int i = 0; i < steps.Length; i++)
        {
            TMP_Text step = Label(root, "WorkupStep" + (i + 1), steps[i],
                new Vector2(x[i], -13.65f), 0.41f,
                new Vector2(i == 3 ? 6f : 4.4f, 0.85f));
            step.color = plum;
            step.fontStyle = FontStyles.Bold;
            if (i == steps.Length - 1) continue;
            TMP_Text arrow = Label(root, "WorkupArrow" + (i + 1), "←",
                new Vector2((x[i] + x[i + 1]) * 0.5f, -15.1f), 0.6f,
                new Vector2(0.8f, 0.8f));
            arrow.color = plum;
        }
        TMP_Text retry = Label(root, "WorkupRetrySign", "RETRY CURRENT JAR",
            new Vector2(5f, -28.2f), 0.35f, new Vector2(4.3f, 0.7f));
        retry.color = plum;
    }

    private static void AddWorkupWayfindingPrevious(Transform root)
    {
        if (root.Find("WorkupStep1") != null) return;
        Color plum = new Color(0.55f, 0.28f, 0.55f);
        string[] top = { "1 FEED", "2 RINSE", "3 WARM SOLVENT", "4 COOL" };
        float[] topX = { 2f, -3f, -8f, -13f };
        for (int i = 0; i < top.Length; i++)
        {
            TMP_Text step = Label(root, "WorkupStep" + (i + 1), top[i],
                new Vector2(topX[i], -14.6f), 0.49f,
                new Vector2(4.4f, 0.7f));
            step.color = plum;
            step.fontStyle = FontStyles.Bold;
            if (i == top.Length - 1) continue;
            TMP_Text arrow = Label(root, "WorkupArrow" + (i + 1), "←",
                new Vector2(topX[i] - 2.5f, -15.7f), 0.7f,
                new Vector2(0.8f, 0.8f));
            arrow.color = plum;
        }
        string[] finish = { "5 FILTER", "6 DRY", "7 TAKE" };
        float[] finishY = { -20.4f, -23.1f, -26f };
        for (int i = 0; i < finish.Length; i++)
        {
            TMP_Text step = Label(root, "WorkupStep" + (i + 5), finish[i],
                new Vector2(-15f, finishY[i]), 0.35f,
                new Vector2(1.9f, 0.7f));
            step.color = plum;
            step.fontStyle = FontStyles.Bold;
            TMP_Text arrow = Label(root, "WorkupDownArrow" + (i + 1), "↓",
                new Vector2(-15f, i == 0 ? -19.3f :
                    i == 1 ? -22.1f : -25.2f), 0.58f,
                new Vector2(0.8f, 0.75f));
            arrow.color = plum;
        }
        TMP_Text retry = Label(root, "WorkupRetrySign", "RETRY CURRENT JAR",
            new Vector2(2f, -26.2f), 0.38f, new Vector2(4f, 0.8f));
        retry.color = plum;
    }

    private static void AddStationWayfinding(Transform root)
    {
        Color blue = StationAccent[1];
        Color indigo = StationAccent[2];
        Color copper = StationAccent[3];
        Color teal = StationAccent[4];
        Color plum = StationAccent[5];
        Color gold = StationAccent[6];

        StyleStation(root, 1, "MoveTitle", blue,
            "StarterDispatchPad", "StarterReset");
        StyleStation(root, 2, "InspectTitle", indigo,
            "PreparationIntake", "PreparationAddStarter",
            "PreparationRemoveStarter", "PreparationWetFlask",
            "PreparationDryFlask", "PreparationLoad", "PreparationReset");
        StyleStation(root, 3, "RigTitle", copper,
            "ReactionFlaskIntake", "LiquidGraduatedCylinder", "LiquidDiscard",
            "LiquidPour", "CatalystPhosphoricBottle", "CatalystWaterBottle",
            "CatalystChargeTray", "CatalystDropper", "RunButton", "VesselLift",
            "RigReset");
        StyleStation(root, 4, "RouteTitle", teal,
            "FeedLever", "IceWaterAddition", "CoolingLever",
            "SeparationLever", "OutletLever", "CrudeColdRinse",
            "CrudeHotRinse", "RouteReset", "ViewButton", "SendButton");
        StyleStation(root, 5, "PolishTitle", plum,
            "PolishFeed", "WorkupWarmEthanol", "WorkupCooling",
            "WorkupFilter", "WorkupColdRinseWater",
            "WorkupHotRinseWater", "WorkupRestart");
        StyleStation(root, 6, "ReviewTitle", gold);

        StyleTransfer(root, "ToAnalyze", "BELT TO 2  →", indigo, 4.8f);
        StyleTransfer(root, "ToRig", "BELT TO 3  →", copper, 4.8f);
        StyleTransfer(root, "ToRoute", "TO 4  ↓", teal, 3.8f);
        StyleTransfer(root, "ToPolish", "JAR  ←  TO 5", plum, 5.5f);
        StyleTransfer(root, "ToMentor", "TO 6  ←", gold, 3.8f);

        AddWorkupWayfinding(root);
    }

    private static void EnsureRoomHintBoards(Transform root)
    {
        Transform oldFlowCaption = root.Find("Hint");
        if (oldFlowCaption != null) oldFlowCaption.gameObject.SetActive(false);
        AddRoomHintBoard(root, 1, "FlowHintBoard", "hint_room6_general");
        AddRoomHintBoard(root, 3, "Station3HintBoard",
            "hint_room6_station3");
        AddRoomHintBoard(root, 4, "Station4HintBoard",
            "hint_room6_station4");
        AddRoomHintBoard(root, 5, "Station5HintBoard",
            "hint_room6_station5");
    }

    private static void AddRoomHintBoard(Transform root, int station,
        string name, string hintKey)
    {
        Transform area = root.Find("Station" + station + "Area");
        SpriteRenderer areaArt = area?.GetComponent<SpriteRenderer>();
        if (areaArt == null || areaArt.sprite == null) return;
        Bounds bounds = areaArt.bounds;
        // North-row hint on the outer wall; lower-row hints on the south
        // face of the single guide wall. Keep the trigger within reach of
        // the open walking aisle, away from station controls.
        Vector2 position = station == 3
            ? new Vector2(bounds.max.x - 3.6f, North - 0.15f)
            : new Vector2(bounds.min.x + 4f, -2.05f);
        Transform board = root.Find(name);
        if (board == null)
        {
            board = New(root, name, position);
            Box(board, "BoardArtSlot", position,
                new Vector2(1.8f, 0.9f), StationAccent[station], 7);
            TMP_Text label = Label(board, "BoardLabel", "HINT",
                position, 0.47f, new Vector2(1.6f, 0.75f));
            label.color = Color.white;
        }
        board.position = position;
        Transform art = board.Find("BoardArtSlot");
        if (art != null)
        {
            // Center the guide-wall plaques on the trim above their interaction anchors.
            art.localPosition = station == 3 ? Vector3.zero : Vector3.up * 0.55f;
            RoomHintBoard2D.ApplySharedArt(art.GetComponent<SpriteRenderer>(), board.Find("BoardLabel"));
        }
        BoxCollider2D trigger = board.GetComponent<BoxCollider2D>();
        if (trigger == null) trigger = board.gameObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(3.3f, 2.8f);
        RoomHintBoard2D interaction = board.GetComponent<RoomHintBoard2D>();
        if (interaction == null)
            interaction = board.gameObject.AddComponent<RoomHintBoard2D>();
        interaction.Configure(hintKey);
    }

    private static void AlignStationPalette(Transform root)
    {
        string[] titles = { "MoveTitle", "InspectTitle", "RigTitle",
            "RouteTitle", "PolishTitle", "ReviewTitle" };
        for (int station = 1; station <= 6; station++)
        {
            Transform area = root.Find("Station" + station + "Area");
            Transform header = root.Find("Station" + station + "Header");
            Transform title = root.Find(titles[station - 1]);
            SpriteRenderer areaArt = area?.GetComponent<SpriteRenderer>();
            SpriteRenderer headerArt = header?.GetComponent<SpriteRenderer>();
            if (areaArt == null || headerArt == null || title == null ||
                headerArt.sprite == null) continue;
            Color accent = StationAccent[station];
            Color wash = Color.Lerp(accent, Color.white, 0.52f);
            wash.a = 0.55f;
            areaArt.color = wash;
            headerArt.color = accent;
            header.position = new Vector3(area.position.x, title.position.y,
                header.position.z);
            header.localScale = new Vector3(
                (areaArt.bounds.size.x - 0.6f) / headerArt.sprite.bounds.size.x,
                1.6f / headerArt.sprite.bounds.size.y, 1f);
            title.position = new Vector3(area.position.x, header.position.y,
                title.position.z);
            TMP_Text heading = title.GetComponent<TMP_Text>();
            if (heading != null)
            {
                heading.color = Color.white;
                heading.rectTransform.sizeDelta = new Vector2(
                    areaArt.bounds.size.x - 0.6f, 1.2f);
            }
        }
        // Transfer rails use the receiving station's hue. The moving sample
        // retains its own color so the chemistry remains readable.
        TintHandoffRails(root, "StarterToPreparationBelt", StationAccent[2]);
        TintHandoffRails(root, "PreparedFlaskBelt", StationAccent[3]);
        TintHandoffRails(root, "ReactionToIsolationBelt", StationAccent[4]);
        TintHandoffRails(root, "CrudeToWorkupBelt", StationAccent[5]);
        root.Find("Station4PaperFeedLever")
            ?.GetComponent<AspirinTrialFilterSetup2D>()
            ?.SetStationColor(StationAccent[4]);
        root.Find("Station4VacuumCoupler")
            ?.GetComponent<AspirinTrialFilterSetup2D>()
            ?.SetStationColor(StationAccent[4]);
    }

    private static void TintHandoffRails(Transform root, string name, Color color)
    {
        Transform belt = root.Find(name);
        if (belt == null) return;
        foreach (SpriteRenderer art in belt.GetComponentsInChildren<SpriteRenderer>(true))
            if (art.name.StartsWith("Rail") || art.name.StartsWith("Tie_"))
                art.color = color;
    }

    private static void StyleStation(Transform root, int number,
        string titleName, Color accent, params string[] controlNames)
    {
        Transform area = root.Find("Station" + number + "Area");
        Transform title = root.Find(titleName);
        if (area == null || title == null) return;
        SpriteRenderer areaArt = area.GetComponent<SpriteRenderer>();
        if (areaArt == null) return;
        Color wash = Color.Lerp(accent, Color.white, 0.52f);
        wash.a = 0.55f;
        areaArt.color = wash;
        Box(root, "Station" + number + "Header", title.position,
            new Vector2(areaArt.bounds.size.x - 0.6f, 1.6f), accent, -5);
        TMP_Text heading = title.GetComponent<TMP_Text>();
        if (heading != null)
        {
            heading.color = Color.white;
            heading.fontStyle = FontStyles.Bold;
            heading.fontSize = Mathf.Max(heading.fontSize, 0.85f);
        }
        foreach (string name in controlNames)
        {
            root.Find(name)?.GetComponent<AspirinTrialControl2D>()
                ?.SetStationColor(accent);
            SpriteRenderer newArt = root.Find(name + "/ControlArtSlot")
                ?.GetComponent<SpriteRenderer>();
            if (newArt != null) newArt.color = accent;
            TMP_Text state = root.Find(name + "Label")?.GetComponent<TMP_Text>();
            if (state != null) state.color = Color.Lerp(accent, Color.black, 0.48f);
        }
    }

    private static void StyleTransfer(Transform root, string name,
        string words, Color accent, float width)
    {
        Transform target = root.Find(name);
        if (target == null) return;
        Box(root, name + "Marker", target.position,
            new Vector2(width, 1.2f), accent, -5);
        TMP_Text text = target.GetComponent<TMP_Text>();
        if (text == null) return;
        text.text = words;
        text.fontSize = name == "ToPolish" ? 0.58f : 0.69f;
        text.fontStyle = FontStyles.Bold;
        text.color = Color.white;
        text.rectTransform.sizeDelta = new Vector2(width, 1.2f);
    }

    private static void MoveRouteContents(Transform routeRoot)
    {
        Transform[] descendants = routeRoot.GetComponentsInChildren<Transform>(true);
        Vector3[] originals = new Vector3[descendants.Length];
        for (int i = 0; i < descendants.Length; i++) originals[i] = descendants[i].position;
        foreach (AspirinTrialRail2D rail in routeRoot.GetComponentsInChildren<AspirinTrialRail2D>(true))
            for (int i = 0; i < rail.Waypoints.Length; i++)
                rail.Waypoints[i] = MapRoute(rail.Waypoints[i]);
        for (int i = 1; i < descendants.Length; i++)
        {
            Transform item = descendants[i];
            item.position = MapRoute(originals[i]);
            if (item.name.StartsWith("Rail_") && item.localScale.x > item.localScale.y)
                item.localScale = new Vector3(item.localScale.x * 1.25f,
                    item.localScale.y, item.localScale.z);
        }
    }

    private static Vector2 MapRoute(Vector2 original) =>
        new Vector2(24f + (original.x - 17f) * 1.25f, original.y - 16f);

    private static void MapRouteNames(Transform root, params string[] names)
    {
        foreach (string name in names)
        {
            Transform item = root.Find(name);
            if (item != null) item.position = MapRoute(item.position);
        }
    }

    private static void Shift(Transform root, Vector2 amount, params string[] names)
    {
        foreach (string name in names)
        {
            Transform item = root.Find(name);
            if (item != null) item.position += (Vector3)amount;
        }
    }

    private static void ShiftPrefix(Transform root, Vector2 amount, params string[] prefixes)
    {
        foreach (Transform item in root)
            foreach (string prefix in prefixes)
                if (item.name.StartsWith(prefix))
                {
                    item.position += (Vector3)amount;
                    break;
                }
    }

    private static void SetPosition(Transform root, string name, Vector2 position)
    {
        Transform item = root.Find(name);
        if (item != null) item.position = position;
    }

    private static void ExpandRoom(Transform room)
    {
        Transform oldTitle = room.Find("ArrivalTitle");
        if (oldTitle != null) oldTitle.gameObject.SetActive(false);
        ResizeExisting(room.Find("Floor"),
            new Vector2((West + East) * 0.5f, (South + North) * 0.5f),
            new Vector2(East - West, North - South));
        float width = East - West;
        float height = North - South;
        Vector2 center = new Vector2((West + East) * 0.5f,
            (South + North) * 0.5f);
        Wall(room, "WallNorth", new Vector2(center.x, North),
            new Vector2(width + 1f, 1f));
        Wall(room, "WallSouth", new Vector2(center.x, South),
            new Vector2(width + 1f, 1f));
        Wall(room, "WallWest", new Vector2(West, center.y),
            new Vector2(1f, height + 1f));
        Wall(room, "WallEast", new Vector2(East, center.y),
            new Vector2(1f, height + 1f));
        Transform spawn = room.Find("PlayerSpawn");
        if (spawn != null) spawn.position = new Vector3(-39f, 3f);
        Transform arrival = room.Find("ArrivalTrigger");
        if (arrival != null) arrival.position = new Vector3(-39f, 3f);
        Transform route = room.Find("Route_room6_level1");
        if (route != null)
        {
            Transform companion = route.Find("CompanionEntry");
            if (companion != null) companion.position = new Vector3(-35f, 3f);
            Transform first = route.Find("Waypoint_1");
            Transform second = route.Find("Waypoint_2");
            if (first != null) first.position = new Vector3(-35f, 6f);
            if (second != null) second.position = new Vector3(-25f, 6f);
            Transform roam = route.Find("RoamingBounds");
            BoxCollider2D roamBounds = roam?.GetComponent<BoxCollider2D>();
            if (roamBounds != null)
            {
                roam.position = new Vector3(center.x, center.y);
                roamBounds.size = new Vector2(width - 2f, height - 2f);
                route.GetComponent<FellowLabmateRoute2D>()?.Configure("room6", "room6_level1",
                    companion, roamBounds, new[] { route.Find("Waypoint_1"), route.Find("Waypoint_2") });
            }
        }
        Transform navigation = room.Find("Room6_NavigationArea");
        BoxCollider2D nav = navigation?.GetComponent<BoxCollider2D>();
        if (nav != null)
        {
            navigation.position = new Vector3(center.x, center.y);
            nav.size = new Vector2(width - 2f, height - 2f);
            navigation.GetComponent<FellowLabmateNavigationArea2D>()
                ?.Configure(nav, 0.5f, (1 << 0) | (1 << 3));
        }
        // The saved scene migration recreates its camera zone. The runtime
        // fallback updates the pre-existing zone so VIEW can frame all tracks.
        foreach (RoomCameraZone2D zone in UnityEngine.Object.FindObjectsByType<RoomCameraZone2D>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (zone.gameObject.scene.handle != room.gameObject.scene.handle ||
                zone.ZoneId != "application") continue;
            BoxCollider2D activation = zone.ActivationRegion as BoxCollider2D;
            PolygonCollider2D visible = zone.VisibleWallBounds as PolygonCollider2D;
            if (activation == null || visible == null) continue;
            activation.offset = center;
            activation.size = new Vector2(width, height);
            visible.points = new[] { new Vector2(West, South), new Vector2(West, North),
                new Vector2(East, North), new Vector2(East, South) };
        }
    }

    private static void MoveEnding(Transform old, Transform root,
        AspirinTrialNarrative2D narrative)
    {
        Transform canvas = old?.Find("EndingCanvas") ??
            root.parent.Find("EndingCanvas");
        if (canvas == null) return;
        canvas.SetParent(root, true);
        canvas.gameObject.SetActive(true);
        Transform panel = canvas.Find("EndingPanel");
        TMP_Text label = panel?.Find("EndSummary")?.GetComponent<TMP_Text>();
        if (label != null)
            label.text = "CONNECTED ASPIRIN TRIAL COMPLETE\n\n12 / 12 LEVELS CLEARED\n\n" +
                "You followed one sample through reaction, first isolation, washing, " +
                "recrystallization, drying, and a basic quality check. Further assessment " +
                "is required before patient use.\n\nE or Esc · return to the chamber";
        AspirinCaseEndScreen2D ending = canvas.GetComponent<AspirinCaseEndScreen2D>();
        if (ending != null && panel != null)
            ending.Configure(narrative, panel.gameObject);
    }

    private static void SetObjective(Component target, AspirinTrialController2D controller)
    {
        // Both components already store private fields; this shared builder is
        // runtime-safe and cannot depend on UnityEditor.SerializedObject.
        var flags = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic;
        Type type = target.GetType();
        type.GetField("objectiveStateSource", flags)?.SetValue(target, controller);
        type.GetField(target is LevelManager ? "initialObjective" : "objectiveText", flags)
            ?.SetValue(target, controller.GetObjectiveOnEntry());
    }
    private static void Wall(Transform root, string name, Vector2 position, Vector2 size)
    {
        Transform wall = root.Find(name);
        if (wall == null) return;
        ResizeExisting(wall, position, size);
        BoxCollider2D solid = wall.GetComponent<BoxCollider2D>();
        if (solid != null) solid.size = size;
    }
    private static void ResizeExisting(Transform item, Vector2 position, Vector2 size)
    {
        if (item == null) return;
        item.position = position;
        Transform visual = item.Find("Visual");
        if (visual != null && square != null)
            visual.localScale = new Vector3(size.x / square.bounds.size.x,
                size.y / square.bounds.size.y, 1f);
    }
    private static Transform New(Transform parent, string name, Vector2 position)
    {
        var item = new GameObject(name);
        item.transform.SetParent(parent, false);
        item.transform.position = position;
        return item.transform;
    }
    private static SpriteRenderer Box(Transform parent, string name,
        Vector2 position, Vector2 size, Color color, int order)
    {
        Transform slot = New(parent, name, position);
        SpriteRenderer visual = slot.gameObject.AddComponent<SpriteRenderer>();
        visual.sprite = square;
        visual.sharedMaterial = material;
        visual.color = color;
        visual.sortingOrder = order;
        slot.localScale = new Vector3(size.x / square.bounds.size.x,
            size.y / square.bounds.size.y, 1f);
        return visual;
    }
    private static TextMeshPro Label(Transform parent, string name, string words,
        Vector2 position, float size, Vector2 bounds)
    {
        Transform slot = New(parent, name, position);
        TextMeshPro text = slot.gameObject.AddComponent<TextMeshPro>();
        text.text = words;
        text.isOrthographic = true;
        text.fontSize = size;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.08f, 0.19f, 0.22f);
        text.rectTransform.sizeDelta = bounds;
        if (TMP_Settings.defaultFontAsset != null)
            text.font = TMP_Settings.defaultFontAsset;
        MeshRenderer renderer = text.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sortingOrder = 9;
        return text;
    }
}

