using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// This reads the existing route and its evaluated streams. It never changes a result.
internal sealed partial class PurificationStationPlayback
{
    private const float FrameSeconds = 1f / 12f;
    internal const float FeedDeckLift = 0.5f;
    private const float Pixel = 0.030f;
    private const float MountFront = -4f * Pixel;
    internal const float CoolingGapHalfWidth = 0.58f;
    internal const float CoolingPickupX = -0.90f;
    private const float CoolingDropoffX = 0.91f;
    private const float CoolingBathBottom = -0.245f;
    private const float RearRailMountLift = 10f * Pixel;
    private const float DistillationScale = 1.3f;
    private static readonly (string Anchor, float Offset, float Width) DryerInsert =
        ("WorkupDryer", 0f, 1.56f);
    private static readonly (string Anchor, float Offset, float Width) DistillationInsert =
        ("WorkupDistillation", 0.09f, 2.10f);
    internal static readonly Color CrudeTint = new Color32(150, 222, 227, 255);
    internal static readonly Color OrganicTint = new Color32(232, 177, 87, 255);
    private static readonly Color CrystalTint = new Color32(245, 241, 249, 255);
    private readonly Dictionary<PurificationStation, SpriteRenderer> stations = new();
    private readonly Dictionary<SpriteRenderer, Sprite> idle = new();
    private readonly List<(Vector2 Center, float Width, SpriteRenderer[] Tiles)> insertTreads = new();
    private readonly PurificationAnimationArt art;
    private readonly Material material;
    private readonly Transform sourceStation;
    private readonly bool isWorkup;
    private readonly SpriteRenderer solidCollector;
    private readonly SpriteRenderer collectorLid;
    private readonly SpriteRenderer collectorCatch;
    private bool receiverFilled;

    internal PurificationStationPlayback(Transform bay, PurificationAnimationArt art,
        Material material, bool workup)
    {
        this.art = art;
        this.material = material;
        isWorkup = workup;
        sourceStation = bay.Find("SourceStation");
        HideArt(sourceStation, "EquipmentArtSlot", "EquipmentLabel");
        HideArt(bay, "SampleArtSlot");
        if (art.HasConveyorArtwork) HideArt(bay, "BenchArtSlot");

        if (workup)
        {
            Add(bay, PurificationStation.WorkupPreFilter, "WorkupPreFilter",
                PurificationClip.PreFilter);
            Add(bay, PurificationStation.WorkupWash, "WorkupFunnel",
                PurificationClip.WashWater, 4, "UpperLayer", "LowerLayer", "Tap");
            Add(bay, PurificationStation.WorkupDrying, "WorkupDryer",
                PurificationClip.Drying, 0, "DryingMediumArtSlot");
            Add(bay, PurificationStation.WorkupFinalDistillation, "WorkupDistillation",
                PurificationClip.DistillAmber, 0, "CondenserArtSlot");
            Transform waste = bay.Find("AqueousWasteReceiver");
            InstallWasteReceiver(waste);
            InstallWashBottles(bay.Find("WashLever"));
            InstallResultJar(bay.Find("WorkupResultShelf"));
        }
        else
        {
            Add(bay, PurificationStation.Cooling, "CoolingStation",
                PurificationClip.Cooling, 0, "Water", "Beaker");
            Add(bay, PurificationStation.Filtering, "FilterStation",
                PurificationClip.FilterEmpty, 0, "FunnelBowl", "FunnelStem");
            Transform receiver = bay.Find("DirectReceiver");
            if (receiver != null)
            {
                HideArt(receiver, "VesselArtSlot", "VesselNeck", "VesselLabel", "EquipmentLabel");
                stations[PurificationStation.DirectReceiver] = Place(receiver,
                    Frame(PurificationClip.LiquidReceiver, 0), MountFront);
            }
            Transform collector = bay.Find("ProductCollectionSlot");
            solidCollector = Place(collector, art.EmptyJar, MountFront);
            if (solidCollector != null && art.Lid != null)
            {
                collectorLid = Draw(collector, "Collector lid", art.Lid,
                    Vector3.up * (MountFront + JarLidOffset), 11f * Pixel, material, 7);
                collectorCatch = Part(collector, "Collector lid catch",
                    Vector2.zero, 0.15f, 0.075f, Steel);
                collectorCatch.enabled = false;
            }
            InstallResultJar(collector);
        }
        InstallHandoffs();
    }

    private void Add(Transform bay, PurificationStation station, string path, PurificationClip clip,
        int idleFrame = 0, params string[] details)
    {
        Transform point = bay.Find(path);
        if (point == null) return;
        Sprite firstFrame = clip == PurificationClip.Cooling ? art.IdleBath : Frame(clip, idleFrame);
        if (firstFrame == null) return;
        HideArt(point, "EquipmentArtSlot", "EquipmentLabel", "FunnelLabel");
        HideArt(point, details);
        bool wash = station == PurificationStation.WorkupWash;
        float scale = station == PurificationStation.WorkupFinalDistillation ? DistillationScale : 1f;
        float bottom = station switch
        {
            PurificationStation.WorkupWash => 4f * Pixel,
            PurificationStation.WorkupDrying or PurificationStation.WorkupFinalDistillation =>
                MountFront + RearRailMountLift,
            PurificationStation.Cooling => CoolingBathBottom,
            _ => MountFront
        };
        SpriteRenderer renderer = Place(point, firstFrame, bottom, scale);
        if (wash) renderer.transform.localPosition += Vector3.left * (8f * Pixel);
        if (wash)
        {
            InstallRailShoe(point, "Separator left rail shoe", -0.465f, 0.27f);
            InstallRailShoe(point, "Separator right rail shoe", 0.465f, 0.27f);
        }
        if (station == PurificationStation.WorkupDrying)
            InstallConveyorHousing(renderer, "Dryer conveyor housing", DryerInsert.Offset, DryerInsert.Width);
        if (station == PurificationStation.WorkupFinalDistillation)
            InstallConveyorHousing(renderer, "Distillation conveyor housing",
                DistillationInsert.Offset, DistillationInsert.Width);
        stations.Add(station, renderer);
    }

    private void InstallConveyorHousing(SpriteRenderer equipment, string name, float offset, float width)
    {
        var housing = new GameObject(name).transform;
        housing.SetParent(equipment.transform.parent, false);
        housing.localPosition = Vector2.right * offset;
        equipment.sortingOrder = 7;

        // As on the bath, a single chassis fills the opening. This one carries a short belt.
        Color casing = new Color32(41, 58, 68, 255);
        Color enamel = new Color32(99, 125, 134, 255);
        Color bevel = new Color32(143, 168, 176, 255);
        Band("Insert chassis", 0f, -0.45f, width, 0.87f, casing, 3);
        Band("Rear deck", 0f, 0.18f, width, 0.24f, casing, 5);
        Band("Rear deck top", 0f, 0.24f, width - 0.12f, 0.15f, enamel, 6);
        Band("Rear deck bevel", 0f, 0.36f, width - 0.12f, 0.03f, bevel, 6);
        Band("Rear guide edge", 0f, 0.21f, width, 0.03f, Brass, 8);

        Band("Front casing", 0f, -0.42f, width, 0.24f, casing, 5);
        Band("Front casing panel", 0f, -0.39f, width - 0.12f, 0.15f, enamel, 6);
        Band("Front casing bevel", 0f, -0.27f, width - 0.12f, 0.03f, bevel, 6);
        Band("Front guide edge", 0f, -0.24f, width, 0.03f, Brass, 7);
        float seam = width * 0.5f - 0.03f;
        Band("Front infeed flange", -seam, -0.42f, 0.06f, 0.18f, bevel, 7);
        Band("Front outfeed flange", seam, -0.42f, 0.06f, 0.18f, bevel, 7);
        Band("Rear infeed flange", -seam, 0.24f, 0.06f, 0.12f, bevel, 7);
        Band("Rear outfeed flange", seam, 0.24f, 0.06f, 0.12f, bevel, 7);

        Sprite[] frames = art.Clip(PurificationClip.BeltInsertTread);
        if (frames.Length > 0)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(width / (frames[0].rect.width * Pixel)));
            float tileWidth = width / count;
            var tiles = new SpriteRenderer[count];
            Color treadTint = new Color32(173, 191, 206, 255);
            for (int i = 0; i < count; i++)
            {
                float x = -width * 0.5f + tileWidth * (i + 0.5f);
                tiles[i] = Draw(housing, "Insert tread", frames[0], new Vector2(x, 0f),
                    tileWidth, material, 4, treadTint, 12f * Pixel);
            }
            insertTreads.Add((housing.position, width, tiles));
        }

        void Band(string part, float x, float y, float w, float h, Color color, int order) =>
            Draw(housing, part, art.Fill, new Vector2(x, y), w, material, order, color, h);
    }

    internal static (float Left, float Right, float Y)[] FindConveyorOpenings(Transform bay)
    {
        var openings = new List<(float Left, float Right, float Y)>(2);
        Add(DryerInsert);
        Add(DistillationInsert);
        openings.Sort((a, b) => a.Left.CompareTo(b.Left));
        return openings.ToArray();

        void Add((string Anchor, float Offset, float Width) insert)
        {
            Transform station = bay.Find(insert.Anchor);
            if (station == null) return;
            float center = station.position.x + insert.Offset;
            openings.Add((center - insert.Width * 0.5f, center + insert.Width * 0.5f, station.position.y));
        }
    }

    internal void ParkInsertTreads()
    {
        if (insertTreads.Count == 0) return;
        Sprite idleFrame = art.Clip(PurificationClip.BeltInsertTread)[0];
        foreach (var insert in insertTreads)
        foreach (SpriteRenderer tile in insert.Tiles)
            if (tile != null && tile.sprite != idleFrame) tile.sprite = idleFrame;
    }

    internal void AnimateInsertTread(Vector3 position, Vector3 previous, float travelTime)
    {
        float dx = position.x - previous.x;
        if (insertTreads.Count == 0 || Mathf.Abs(dx) < 0.0001f ||
            Mathf.Abs(position.y - previous.y) > 0.001f) return;
        Sprite[] frames = art.Clip(PurificationClip.BeltInsertTread);
        if (frames.Length < 2) return;
        // Even a brief approach needs a moving frame before the tread parks again.
        int frame = 1 + Mathf.FloorToInt(travelTime * 12f) % (frames.Length - 1);
        if (dx < 0f) frame = frames.Length - frame;
        foreach (var insert in insertTreads)
        {
            if (Mathf.Abs(position.y - insert.Center.y) > 0.03f ||
                Mathf.Abs(position.x - insert.Center.x) > insert.Width * 0.5f + 0.17f) continue;
            foreach (SpriteRenderer tile in insert.Tiles)
                if (tile != null) tile.sprite = frames[frame];
        }
    }

    private void InstallRailShoe(Transform station, string name, float x, float width)
    {
        // The front lip wraps the inside edge of the fixed rear rail.
        Part(station, name, new Vector2(x, 0.225f), width - 2f * Pixel, 7f * Pixel, Outline);
        Part(station, name + " lip", new Vector2(x, 0.165f), width, 3f * Pixel, Outline);
        Part(station, name + " face", new Vector2(x, 0.225f),
            width - 4f * Pixel, 3f * Pixel, Brass).sortingOrder = 8;
    }

    private void InstallWashBottles(Transform control)
    {
        if (control == null) return;
        PurificationClip[] washes = { PurificationClip.WashWater, PurificationClip.WashBicarbonate,
            PurificationClip.WashHydroxide };
        string[] names = { "Water", "Bicarbonate", "Hydroxide" };
        for (int i = 0; i < washes.Length; i++)
        {
            Sprite sprite = art.WashBottle(washes[i]);
            if (sprite != null)
                Draw(control, names[i] + " bottle", sprite,
                    new Vector3(0.52f * (i - 1), 0.83f), 0.43f, material, 8);
        }
    }

    private void InstallResultJar(Transform shelf)
    {
        if (shelf == null) return;
        HideArt(shelf, "VesselNeck", "EquipmentLabel", "VesselLabel");
        Vector3? pickupPosition = null;
        if (isWorkup && art.PickupTable != null)
        {
            InstallTransferShelf(shelf);
            pickupPosition = WorkupPickupPosition;
        }
        shelf.GetComponent<PurificationResultSample2D>()?.UseArtwork(art, material, pickupPosition);
    }

    internal void Reset()
    {
        foreach (var (renderer, sprite) in idle)
            if (renderer != null)
            {
                renderer.sprite = sprite;
                renderer.enabled = true;
                renderer.gameObject.SetActive(true);
            }
        ResetHandoffs();
        ResetCollection();
        if (collectorLid != null)
        {
            collectorLid.transform.localPosition = Vector3.up * (MountFront + JarLidOffset);
            collectorLid.enabled = true;
        }
        if (collectorCatch != null) collectorCatch.enabled = false;
        receiverFilled = false;
    }

    internal IEnumerator Animate(PurificationStep step, WorkupWashChoice wash, GameObject carrier)
    {
        if (!stations.TryGetValue(step.Station, out SpriteRenderer renderer)) yield break;
        PurificationClip? clip = ClipFor(step, wash);
        if (!clip.HasValue || (step.Station == PurificationStation.DirectReceiver && receiverFilled))
            yield break;
        Sprite[] frames = art.MountedClip(clip.Value);
        if (frames.Length == 0) yield break;
        if (step.Station == PurificationStation.Cooling)
            yield return Cool(renderer, frames, carrier);
        else if (step.Station is PurificationStation.WorkupDrying or PurificationStation.WorkupFinalDistillation)
        {
            yield return RunWorkupPour(step, wash, clip.Value, renderer, frames, carrier);
        }
        else if (step.Station is PurificationStation.Filtering or PurificationStation.WorkupPreFilter)
        {
            Sprite[] pourFrames = art.DirectFilterClip(clip.Value);
            Vector3 mouth = renderer.transform.parent.TransformPoint(new Vector2(0f, 0.94f));
            Color tint = isWorkup ? OrganicTint : CrudeTint;
            yield return PourCarrier(carrier, mouth, tint, fillReceiver: t =>
            {
                int index = Mathf.RoundToInt(t * (pourFrames.Length - 1));
                renderer.sprite = pourFrames[index];
                AnimateHandoffs(step, wash, clip.Value, carrier, index, pourFrames.Length);
            });
            yield return PourFilterOutput(step, wash, clip.Value, renderer);
        }
        else if (step.Station == PurificationStation.WorkupWash)
        {
            SetCarrierLid(carrier, false);
            yield return Play(renderer, frames,
                index => AnimateHandoffs(step, wash, clip.Value, carrier, index, frames.Length));
            washPour.enabled = false;
            SetCarrierLid(carrier, true);
            ParkOutletFittings();
        }
        else yield return Play(renderer, frames);
        if (step.Station == PurificationStation.DirectReceiver) receiverFilled = true;
    }

    internal IEnumerator Receive(PurificationStream stream, WorkupWashChoice wash, GameObject carrier)
    {
        if (stream.Components == PurificationComponent.None) yield break;
        switch (stream.Destination)
        {
            case PurificationPortId.DirectReceiverIn:
                if (receiverFilled ||
                    !stations.TryGetValue(PurificationStation.DirectReceiver, out SpriteRenderer receiver))
                    yield break;
                receiverFilled = true;
                PurificationClip receiverClip = stream.Phase == PurificationPhase.CrystalSlurry
                    ? PurificationClip.SlurryReceiver : PurificationClip.LiquidReceiver;
                yield return Play(receiver, art.MountedClip(receiverClip));
                break;
            case PurificationPortId.AspirinProductIn when stream.Phase == PurificationPhase.RetainedSolid:
                yield return LiftCollectorLid();
                if (solidCollector == null) yield break;
                Bounds jar = solidCollector.bounds;
                Vector3 opening = new(jar.center.x, jar.max.y - Pixel, jar.center.z);
                Sprite[] collection = art.Clip(PurificationClip.SolidCollector);
                yield return PourCarrier(carrier, opening, CrystalTint, solid: true, fillReceiver: t =>
                {
                    // The collection sprites include their own falling crystals, so their jar
                    // region alone supplies the visible fill during the direct pour.
                    solidCollector.sprite = art.CollectorContents(Mathf.RoundToInt(t * 19f));
                });
                if (collection.Length > 0) solidCollector.sprite = collection[^1];
                if (collectorLid != null) collectorLid.enabled = false;
                if (collectorCatch != null) collectorCatch.enabled = false;
                break;
        }
    }

    private IEnumerator LiftCollectorLid()
    {
        if (collectorLid == null || collectorCatch == null) yield break;
        Vector3 seated = Vector3.up * (MountFront + JarLidOffset);
        Vector3 open = new(-0.39f, MountFront + 12f * Pixel);
        collectorCatch.enabled = true;
        yield return Tween(0.24f, t =>
        {
            Vector3 point = Vector3.Lerp(seated, open, t) + Vector3.up * (0.14f * Mathf.Sin(Mathf.PI * t));
            collectorLid.transform.localPosition = point;
            collectorCatch.transform.localPosition = point + new Vector3(-0.21f, Pixel);
        });
    }

    internal void HideCollectorJar()
    {
        if (solidCollector != null) solidCollector.gameObject.SetActive(false);
        if (collectorLid != null) collectorLid.enabled = false;
    }

    internal void DrawCarrier(Transform marker, PurificationPhase phase, Color tint)
    {
        CreateTray(marker, Vector2.zero, "Carrier tray");
        DrawVial(marker, art, material, new Vector3(0f, -0.07f), 0.43f,
            tint, phase == PurificationPhase.RetainedSolid, 13, slurry: phase == PurificationPhase.CrystalSlurry);
    }

    internal static Color Tint(PurificationPhase phase, WorkupWashChoice wash) =>
        phase switch
        {
            PurificationPhase.Organic => OrganicTint,
            PurificationPhase.RetainedSolid => CrystalTint,
            PurificationPhase.Aqueous => wash switch
            {
                WorkupWashChoice.Bicarbonate => new Color32(82, 204, 198, 255),
                WorkupWashChoice.Hydroxide => new Color32(122, 217, 146, 255),
                _ => new Color32(148, 197, 238, 255)
            },
            _ => CrudeTint
        };

    private static PurificationClip? ClipFor(PurificationStep step, WorkupWashChoice wash)
    {
        if (step.StreamsAfterStep.Count == 0) return null;
        PurificationStream current = step.StreamsAfterStep[0];
        return step.Station switch
        {
            PurificationStation.Cooling => PurificationClip.Cooling,
            PurificationStation.Filtering =>
                current.Phase == PurificationPhase.RetainedSolid && current.Components != PurificationComponent.None
                    ? PurificationClip.FilterCrystals : PurificationClip.FilterEmpty,
            PurificationStation.DirectReceiver => current.Phase == PurificationPhase.CrystalSlurry
                ? PurificationClip.SlurryReceiver : PurificationClip.LiquidReceiver,
            PurificationStation.WorkupPreFilter when current.Outlet != PurificationPortId.WorkupPreFilterBypassOut
                => PurificationClip.PreFilter,
            PurificationStation.WorkupWash => wash switch
            {
                WorkupWashChoice.Bicarbonate => PurificationClip.WashBicarbonate,
                WorkupWashChoice.Hydroxide => PurificationClip.WashHydroxide,
                WorkupWashChoice.Water => PurificationClip.WashWater,
                _ => PurificationClip.WashNone
            },
            PurificationStation.WorkupDrying when current.Outlet != PurificationPortId.WorkupDryerBypassOut
                => PurificationClip.Drying,
            PurificationStation.WorkupFinalDistillation when current.Outlet != PurificationPortId.WorkupDistillBypassOut
                => current.Phase == PurificationPhase.Organic ? PurificationClip.DistillAmber : wash switch
                {
                    WorkupWashChoice.Bicarbonate => PurificationClip.DistillCyan,
                    WorkupWashChoice.Hydroxide => PurificationClip.DistillMint,
                    _ => PurificationClip.DistillBlue
                },
            _ => null
        };
    }

    private static IEnumerator Play(SpriteRenderer renderer, Sprite[] frames, System.Action<int> update = null)
    {
        if (renderer == null || frames.Length == 0) yield break;
        float elapsed = 0;
        int previous = -1;
        while (elapsed < frames.Length * FrameSeconds && renderer != null)
        {
            int index = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(elapsed / FrameSeconds));
            if (index != previous)
            {
                renderer.sprite = frames[index];
                update?.Invoke(index);
                previous = index;
            }
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        if (renderer != null)
        {
            renderer.sprite = frames[^1];
            update?.Invoke(frames.Length - 1);
        }
    }

    private Sprite Frame(PurificationClip clip, int frame)
    {
        Sprite[] frames = art.MountedClip(clip);
        return frame < frames.Length ? frames[frame] : null;
    }

    private SpriteRenderer Place(Transform parent, Sprite sprite, float y, float scale = 1f)
    {
        if (parent == null || sprite == null) return null;
        SpriteRenderer renderer = Draw(parent, "StationArtwork", sprite, new Vector3(0f, y),
            sprite.rect.width * Pixel * scale, material, 6);
        idle.Add(renderer, sprite);
        return renderer;
    }

    private static void HideArt(Transform parent, params string[] paths)
    {
        if (parent == null) return;
        foreach (string path in paths)
        {
            Transform placeholder = parent.Find(path);
            if (placeholder == null) continue;
            foreach (Renderer renderer in placeholder.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
        }
    }

    internal static Transform DrawVial(Transform parent, PurificationAnimationArt art, Material material,
        Vector3 position, float width, Color? tint, bool solid, int layer, bool open = false, bool slurry = false)
    {
        var vial = new GameObject("Vial").transform;
        vial.SetParent(parent, false);
        vial.localPosition = position;
        Sprite[] collector = art.Clip(PurificationClip.SolidCollector);
        if (solid && collector.Length > 0)
        {
            Draw(vial, "Crystal jar", collector[^1], new Vector3(0f, -width * 0.06f),
                width * 1.4f, material, layer);
            return vial;
        }
        Draw(vial, "Glass", art.EmptyJar, Vector3.zero, width, material, layer);
        if (tint.HasValue)
        {
            Draw(vial, "Liquid fill", art.Fill, new Vector3(0f, width * 0.18f),
                width * 0.67f, material, layer + 1, tint, width * 0.36f);
            if (slurry)
            {
                Draw(vial, "Crystal fleck left", art.Fill, new Vector3(-width * 0.15f, width * 0.26f),
                    width * 0.13f, material, layer + 2, CrystalTint).transform.localEulerAngles =
                    new Vector3(0f, 0f, 45f);
                Draw(vial, "Crystal fleck right", art.Fill, new Vector3(width * 0.15f, width * 0.34f),
                    width * 0.10f, material, layer + 2, CrystalTint).transform.localEulerAngles =
                    new Vector3(0f, 0f, 45f);
            }
        }
        if (!open)
            Draw(vial, "Lid", art.Lid, new Vector3(0f, width * 0.76f), width * 0.74f, material, layer + 2);
        return vial;
    }

    private static SpriteRenderer Draw(Transform parent, string name, Sprite sprite,
        Vector3 position, float width, Material material, int order, Color? tint = null, float? height = null)
    {
        var item = new GameObject(name).transform;
        item.SetParent(parent, false);
        item.localPosition = position;
        var renderer = item.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        if (material != null) renderer.sharedMaterial = material;
        renderer.sortingOrder = order;
        if (tint.HasValue) renderer.color = tint.Value;
        if (sprite != null)
        {
            float scale = width / sprite.bounds.size.x;
            item.localScale = new Vector3(scale, height.HasValue ? height.Value / sprite.bounds.size.y : scale, 1f);
        }
        return renderer;
    }
}
