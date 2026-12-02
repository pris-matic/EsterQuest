using System.Collections;
using System.Collections.Generic;
using UnityEngine;

internal sealed partial class PurificationStationPlayback
{
    private static readonly Color Outline = new Color32(49, 40, 33, 255);
    private static readonly Color Brass = new Color32(206, 157, 93, 255);
    private static readonly Color Steel = new Color32(127, 146, 150, 255);
    private const float CraneCableTop = 1.70f;
    private const float CraneParkedJaw = 1.585f;
    private const float GripperRimInset = 0.025f;
    private const float JarLidOffset = 12f * Pixel;

    private readonly Dictionary<PurificationPortId, Dock> receiving = new();
    private readonly Dictionary<PurificationPortId, Transform> outletFittings = new();
    private SpriteRenderer directPourStream;
    private readonly SpriteRenderer[] crystalPour = new SpriteRenderer[5];
    private Transform decantArtwork;
    private Dock feed;
    private SpriteRenderer craneTrolley;
    private SpriteRenderer craneCable;
    private SpriteRenderer craneJaw;
    private SpriteRenderer washPour;
    private Transform coolingWaitingTray;
    private Transform coolingParkedInputTray;

    private void InstallHandoffs()
    {
        if (stations.TryGetValue(PurificationStation.Cooling, out var bath))
            InstallCoolingHandoff(bath.transform.parent);
        if (stations.TryGetValue(PurificationStation.WorkupWash, out var funnel))
            washPour = Draw(funnel.transform.parent, "Wash tap stream", art.Fill, Vector2.zero,
                Pixel, material, 12, OrganicTint, Pixel);
        Transform bay = sourceStation != null ? sourceStation.parent : null;
        if (bay != null && art.HasConveyorArtwork)
        {
            directPourStream = Draw(bay, "Direct pour stream", art.Fill, Vector3.zero,
                Pixel, material, 12, CrudeTint, Pixel);
            if (!isWorkup)
                for (int i = 0; i < crystalPour.Length; i++)
                    crystalPour[i] = Draw(bay, "Crystal pour fleck", art.Fill, Vector3.zero,
                        Pixel, material, 12, CrystalTint, Pixel);
        }
        InstallOutletPipe(PurificationStation.WorkupWash, PurificationPortId.WorkupAqueousOut,
            new Vector2(0.04f, 0.60f), new Vector2(0.82f, 0.40f));
        ResetHandoffs();
    }

    private void InstallCoolingHandoff(Transform mount)
    {
        float width = 2f * CoolingGapHalfWidth;
        Draw(mount, "Cooling bath housing", art.Fill, new Vector2(0f, -0.39f),
            width, material, 3, new Color32(41, 58, 68, 255), 0.57f);
        Draw(mount, "Cooling bath housing panel", art.Fill, new Vector2(0f, -0.19f),
            width - 0.04f, material, 4, new Color32(99, 125, 134, 255), 0.37f);
        Draw(mount, "Cooling bath housing base", art.Fill, new Vector2(0f, -0.37f),
            width - 0.04f, material, 4, new Color32(67, 87, 97, 255), 0.13f);
        Draw(mount, "Cooling bath housing rim", art.Fill, new Vector2(0f, -0.23f),
            width - 0.04f, material, 5, new Color32(143, 168, 176, 255), 0.04f);

        var crane = art.CoolingCrane();
        if (crane.Beam == null) return;
        Piece("Crane upright", crane.Upright, new Vector2(-1.175f, 0.715f), 7);
        Piece("Crane beam", crane.Beam, new Vector2(-0.11f, 1.785f), 7);
        Piece("Crane pedestal", crane.Foot, new Vector2(-1.175f, 0.515f), 7);
        Piece("Crane joint", crane.Joint, new Vector2(-1.175f, 1.758f), 8);
        craneTrolley = Piece("Crane carriage", crane.Trolley, Vector2.zero, 9);
        craneCable = Draw(mount, "Crane cable", art.Fill, Vector2.zero, 0.032f,
            material, 9, new Color32(45, 56, 62, 255), 0.3f);
        craneJaw = Piece("Crane gripper", crane.Clamp, Vector2.zero, 15);

        SpriteRenderer Piece(string name, Sprite sprite, Vector2 position, int order) =>
            Draw(mount, name, sprite, position, sprite.rect.width * Pixel, material, order);
    }

    private void InstallOutletPipe(PurificationStation station, PurificationPortId port, Vector2 from, Vector2 to)
    {
        if (!stations.TryGetValue(station, out SpriteRenderer renderer)) return;
        var mount = new GameObject("Retractable outlet").transform;
        mount.SetParent(renderer.transform.parent, false);
        outletFittings[port] = mount;
        Vector2 elbow = new(to.x - 0.10f, to.y + 0.08f);
        Pipe(mount, "Outlet tube", from, elbow);
        Pipe(mount, "Outlet nozzle", elbow, to);
    }

    private void Pipe(Transform mount, string name, Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        var pipe = Part(mount, name, from, 0.085f, delta.magnitude, Outline);
        pipe.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta);
        var lining = Part(mount, name + " lining", from, 0.037f, delta.magnitude, Steel);
        lining.transform.localRotation = pipe.transform.localRotation;
        lining.sortingOrder = pipe.sortingOrder + 1;
    }

    private SpriteRenderer Part(Transform mount, string name, Vector2 position, float width,
        float height, Color color) => Draw(mount, name, art.Fill, position,
            width, material, 7, color, height);

    private void ResetHandoffs()
    {
        if (sourceStation != null && feed == null)
        {
            var source = CreateDock(sourceStation, "Sample feed tray", Vector2.up * FeedDeckLift);
            if (!isWorkup && art.CoolingVessel(false) != null)
                SetVessel(source, art.CoolingVessel(false), new Vector2(0, -0.08f));
            else SetFill(source, 1f, isWorkup ? OrganicTint : CrudeTint);
            feed = source;
        }
        if (craneJaw != null)
        {
            if (coolingParkedInputTray != null)
            {
                coolingParkedInputTray.gameObject.SetActive(false);
                if (Application.isPlaying) Object.Destroy(coolingParkedInputTray.gameObject);
                else Object.DestroyImmediate(coolingParkedInputTray.gameObject);
                coolingParkedInputTray = null;
            }
            if (coolingWaitingTray == null)
                coolingWaitingTray = CreateTray(craneJaw.transform.parent, new Vector2(CoolingDropoffX, 0f),
                    "Cooling exit tray");
            coolingWaitingTray.gameObject.SetActive(false);
        }
        Stage(PurificationStation.Filtering, PurificationPortId.FilterSolidOut, new Vector2(0.88f, 0f));
        Stage(PurificationStation.WorkupWash, PurificationPortId.WorkupAqueousOut, new Vector2(0.82f, 0f));
        foreach (PurificationPortId transient in new[]
        {
            PurificationPortId.FilterLiquidOut, PurificationPortId.WorkupPreFilterOut,
            PurificationPortId.WorkupDryerOut, PurificationPortId.WorkupDistillOut
        })
            if (receiving.Remove(transient, out Dock previous))
            {
                previous.Root.SetActive(false);
                if (Application.isPlaying) Object.Destroy(previous.Root);
                else Object.DestroyImmediate(previous.Root);
            }
        foreach (var (port, dock) in receiving)
        {
            dock.Root.SetActive(true);
            dock.Root.transform.localPosition = dock.Park;
            PutJar(dock);
            SetFill(dock, 0f, Color.white);
            if (port != PurificationPortId.WorkupAqueousOut)
                dock.Root.SetActive(false);
        }
        HideDirectPour();
        ClearDecantArtwork();
        if (washPour != null) washPour.enabled = false;
        ParkOutletFittings();
        ParkCrane(CoolingPickupX);
    }

    private void ParkOutletFittings()
    {
        foreach (Transform fitting in outletFittings.Values)
            fitting.gameObject.SetActive(false);
    }

    private void Stage(PurificationStation station, PurificationPortId outlet, Vector2 position)
    {
        if (!stations.TryGetValue(station, out SpriteRenderer renderer)) return;
        if (!receiving.TryGetValue(outlet, out Dock dock) || dock.Root == null)
            receiving[outlet] = CreateDock(renderer.transform.parent, outlet + " receiving tray", position);
    }

    private Dock CreateDock(Transform parent, string name, Vector2 parking)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = parking;
        CreateTray(root.transform, Vector2.zero, "Carrier tray");
        SpriteRenderer glass = Draw(root.transform, "Carrier glass", art.EmptyJar,
            Vector3.up * -0.08f, 0.45f, material, 13);
        SpriteRenderer fill = Draw(root.transform, "Carrier fill", art.Fill,
            Vector3.up * -0.015f, 0.29f, material, 14, height: 0.16f);
        SpriteRenderer lid = Draw(root.transform, "Carrier lid", art.Lid,
            Vector3.up * (-0.08f + JarLidOffset), 0.33f, material, 15);
        var dock = new Dock(root, glass, fill, lid, parking);
        fill.enabled = false;
        lid.enabled = false;
        return dock;
    }

    private Transform CreateTray(Transform parent, Vector2 position, string name)
    {
        Transform tray = new GameObject(name).transform;
        tray.SetParent(parent, false);
        tray.localPosition = position;
        const int order = 11;
        // Leave a pixel between the tray and the rail on both belt views.
        Draw(tray, "Tray base", art.Fill, new Vector2(0f, -0.15f), 0.38f, material, order, Outline, 0.09f);
        Draw(tray, "Tray lip", art.Fill, new Vector2(0f, -0.095f), 0.31f, material, order + 1, Brass, 0.045f);
        Draw(tray, "Tray retainer left", art.Fill, new Vector2(-0.163f, -0.10f),
            0.055f, material, order + 2, Outline, 0.105f);
        Draw(tray, "Tray retainer right", art.Fill, new Vector2(0.163f, -0.10f),
            0.055f, material, order + 2, Outline, 0.105f);
        return tray;
    }

    private static void SetFill(Dock dock, float portion, Color color)
    {
        dock.Fill.enabled = portion > 0.01f;
        dock.Fill.color = color;
        var scale = dock.Fill.transform.localScale;
        scale.y = 32f * 0.16f * Mathf.Clamp01(portion);
        dock.Fill.transform.localScale = scale;
    }

    private void PutJar(Dock dock)
    {
        dock.Glass.sprite = art.EmptyJar;
        dock.Glass.transform.localPosition = Vector3.up * -0.08f;
        dock.Glass.transform.localScale = Vector3.one * (Pixel * art.EmptyJar.pixelsPerUnit);
        dock.Lid.enabled = false;
        dock.Root.transform.Find("Carrier tray").gameObject.SetActive(true);
    }

    private static void SetVessel(Dock dock, Sprite sprite, Vector2 bottom)
    {
        dock.Glass.sprite = sprite;
        dock.Glass.transform.localPosition = bottom;
        dock.Glass.transform.localScale = Vector3.one * (Pixel * sprite.pixelsPerUnit);
        dock.Fill.enabled = false;
        dock.Lid.enabled = false;
    }

    internal GameObject TakeFeed()
    {
        if (feed == null) return null;
        feed.Lid.enabled = feed.Glass.sprite == art.EmptyJar;
        GameObject result = feed.Root;
        feed = null;
        return result;
    }

    internal GameObject TakeOutlet(PurificationPortId outlet)
    {
        if (!receiving.Remove(outlet, out Dock dock)) return null;
        dock.Root.SetActive(true);
        dock.Lid.enabled = dock.Glass.sprite == art.EmptyJar;
        return dock.Root;
    }

    internal bool KeepsCarrier(PurificationStep step, WorkupWashChoice wash, PurificationPortId outlet) =>
        step.Station == PurificationStation.Cooling ||
        (step.Station == PurificationStation.WorkupWash && outlet == PurificationPortId.WorkupOrganicOut) ||
        !ClipFor(step, wash).HasValue;

    private IEnumerator PourCarrier(GameObject carrier, Vector3 target, Color tint,
        bool solid = false, System.Action<float> fillReceiver = null)
    {
        if (carrier == null) yield break;
        var glass = CarrierPart(carrier, "Carrier glass", "Vial/Glass");
        if (glass == null && solid)
            glass = CarrierPart(carrier, "Carrier glass", "Vial/Crystal jar");
        if (glass == null) yield break;
        var fill = CarrierPart(carrier, "Carrier fill", "Vial/Liquid fill");
        var lid = CarrierPart(carrier, "Carrier lid", "Vial/Lid");
        yield return TiltAndPour(glass, fill, lid, target, tint, solid, fillReceiver);
    }

    private static SpriteRenderer CarrierPart(GameObject carrier, string direct, string nested) =>
        (carrier.transform.Find(direct) ?? carrier.transform.Find(nested))?.GetComponent<SpriteRenderer>();

    private IEnumerator TiltAndPour(SpriteRenderer glass, SpriteRenderer fill, SpriteRenderer lid,
        Vector3 target, Color tint, bool solid = false, System.Action<float> fillReceiver = null)
    {
        Transform bottle = glass.transform;
        Vector3 upright = bottle.position;
        Quaternion uprightRotation = bottle.rotation;
        Vector3 rim = new(glass.bounds.center.x, glass.bounds.max.y - Pixel, upright.z);
        Vector3 fillStart = fill != null ? fill.transform.position : Vector3.zero;
        Quaternion fillRotation = fill != null ? fill.transform.rotation : Quaternion.identity;
        float originalAmount = fill != null ? fill.transform.localScale.y : 0f;
        bool capWasVisible = lid != null && lid.enabled;
        if (lid != null) lid.enabled = false;
        float tilt = target.x >= rim.x ? -108f : 108f;
        Vector3 mouth = new(target.x, target.y + 0.16f, rim.z);

        yield return Tween(0.30f, Pose);
        yield return Tween(0.56f, t =>
        {
            if (fill != null)
            {
                Vector3 scale = fill.transform.localScale;
                scale.y = originalAmount * (1f - t);
                fill.transform.localScale = scale;
                fill.enabled = scale.y > 0.01f;
            }
            ShowDirectPour(mouth, target, tint, solid, t);
            fillReceiver?.Invoke(t);
        });
        HideDirectPour();
        yield return Tween(0.28f, t => Pose(1f - t));
        if (capWasVisible) lid.enabled = true;

        void Pose(float t)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, tilt * t);
            Vector3 at = Vector3.Lerp(rim, mouth, t) + Vector3.up * (0.20f * Mathf.Sin(Mathf.PI * t));
            bottle.SetPositionAndRotation(at + turn * (upright - rim), turn * uprightRotation);
            if (fill != null)
                fill.transform.SetPositionAndRotation(at + turn * (fillStart - rim), turn * fillRotation);
        }
    }

    private void ShowDirectPour(Vector3 mouth, Vector3 target, Color tint, bool solid, float progress)
    {
        if (solid)
        {
            for (int i = 0; i < crystalPour.Length; i++)
            {
                SpriteRenderer fleck = crystalPour[i];
                if (fleck == null) continue;
                float fall = Mathf.Repeat(progress * 2.7f + i * 0.19f, 1f);
                fleck.enabled = true;
                fleck.transform.position = Vector3.Lerp(mouth, target, fall) +
                    Vector3.right * ((i % 3 - 1) * Pixel);
            }
        }
        else if (directPourStream != null)
        {
            directPourStream.color = tint;
            directPourStream.transform.position = target;
            Vector3 scale = directPourStream.transform.localScale;
            scale.y = Mathf.Max(Pixel, mouth.y - target.y) / art.Fill.bounds.size.y;
            directPourStream.transform.localScale = scale;
            directPourStream.enabled = true;
        }
    }

    private void HideDirectPour()
    {
        if (directPourStream != null) directPourStream.enabled = false;
        foreach (SpriteRenderer fleck in crystalPour)
            if (fleck != null) fleck.enabled = false;
    }

    private void ClearDecantArtwork()
    {
        if (decantArtwork == null) return;
        decantArtwork.gameObject.SetActive(false);
        if (Application.isPlaying) Object.Destroy(decantArtwork.gameObject);
        else Object.DestroyImmediate(decantArtwork.gameObject);
        decantArtwork = null;
    }

    private IEnumerator RunWorkupPour(PurificationStep step, WorkupWashChoice wash, PurificationClip clip,
        SpriteRenderer apparatus, Sprite[] frames, GameObject carrier)
    {
        PurificationStream output = step.StreamsAfterStep[0];
        Transform mount = apparatus.transform.parent;
        bool dryer = step.Station == PurificationStation.WorkupDrying;
        Color tint = Tint(output.Phase, wash);
        Vector2 opening = dryer ? new(0f, 1.18f) : new(-0.60f, 1.18f);
        yield return PourCarrier(carrier, mount.TransformPoint(opening), tint);
        yield return Play(apparatus, frames);

        Vector2 exit = dryer ? new(0.09f, 0f) : new(1.05f, 0f);
        Dock dock = CreateDock(mount, output.Outlet + " receiving tray", exit);
        receiving.Add(output.Outlet, dock);
        Vector3 target = new(dock.Glass.bounds.center.x, dock.Glass.bounds.max.y - Pixel,
            mount.position.z);
        if (dryer)
        {
            Vector3 mouth = target + Vector3.up * 0.14f;
            yield return Tween(0.46f, t =>
            {
                ShowDirectPour(mouth, target, tint, false, t);
                SetFill(dock, t, tint);
            });
            HideDirectPour();
        }
        else
        {
            yield return DecantDistillate(apparatus, clip, dock, target, tint);
        }
    }

    private IEnumerator DecantDistillate(SpriteRenderer apparatus, PurificationClip clip, Dock dock,
        Vector3 target, Color tint)
    {
        var (body, condenserTip, baseRight, flask) = art.DistillationHandoff(clip);
        if (flask == null)
        {
            SetFill(dock, 1f, tint);
            yield break;
        }

        var mount = apparatus.transform.parent;
        decantArtwork = new GameObject("Distillation decant artwork").transform;
        decantArtwork.SetParent(mount, false);
        Vector3 center = apparatus.transform.localPosition;
        float unit = Pixel * DistillationScale;
        Draw(decantArtwork, "Distillation body", body,
            center + Vector3.left * (7f * unit), 34f * unit, material, 7);
        Draw(decantArtwork, "Fixed condenser tip", condenserTip,
            center + new Vector3(17f * unit, 11f * unit), 14f * unit, material, 7);
        Draw(decantArtwork, "Distillation receiver platform", baseRight,
            center + Vector3.right * (17f * unit), 14f * unit, material, 7);
        SpriteRenderer receiver = Draw(decantArtwork, "Tipping distillation flask", flask,
            center + new Vector3(17f * unit, 2f * unit), 12f * unit, material, 13);
        SpriteRenderer liquid = Draw(decantArtwork, "Distillate in flask", art.Fill,
            receiver.transform.localPosition + new Vector3(0f, 2f * unit),
            5f * unit, material, 14, tint, 2f * unit);
        apparatus.enabled = false;
        yield return TiltAndPour(receiver, liquid, null, target, tint,
            fillReceiver: t => SetFill(dock, t, tint));
        apparatus.enabled = true;
        ClearDecantArtwork();
    }

    private void AnimateHandoffs(PurificationStep step, WorkupWashChoice wash,
        PurificationClip clip, GameObject carrier, int index, int length)
    {
        float progress = length <= 1 ? 1f : index / (float)(length - 1);
        if (step.Station == PurificationStation.WorkupWash)
            UpdateWashCarrier(carrier, clip, index, length, progress);
        foreach (var stream in step.StreamsAfterStep)
        {
            if (stream.Components == PurificationComponent.None ||
                !receiving.TryGetValue(stream.Outlet, out Dock dock)) continue;
            float portion = Mathf.InverseLerp(0.49f, 0.95f, progress);
            if (stream.Outlet == PurificationPortId.FilterSolidOut && portion > 0f)
                dock.Root.SetActive(true);
            if (outletFittings.TryGetValue(stream.Outlet, out Transform fitting))
                fitting.gameObject.SetActive(portion > 0f && dock.Root.activeSelf);
            SetFill(dock, portion, Tint(stream.Phase, wash));
        }
    }

    private void UpdateWashCarrier(GameObject carrier, PurificationClip clip, int index, int length, float progress)
    {
        if (carrier == null) return;
        Transform glass = carrier.transform.Find("Carrier glass") ?? carrier.transform.Find("Vial/Glass");
        Transform liquid = carrier.transform.Find("Carrier fill") ?? carrier.transform.Find("Vial/Liquid fill");
        if (glass == null || liquid == null) return;

        // Keep the artist's pour timing while the conveyor bottle supplies the glass and liquid.
        int tapOpens = clip switch
        {
            PurificationClip.WashBicarbonate => 40,
            PurificationClip.WashHydroxide => 30,
            PurificationClip.WashWater => 29,
            _ => 12
        };
        float height = index < tapOpens
            ? 1f - Mathf.InverseLerp(0.03f, 0.59f, progress)
            : Mathf.InverseLerp(tapOpens, length - 1, index);
        SetCarrierFill(liquid.GetComponent<SpriteRenderer>(), height);

        washPour.enabled = index > tapOpens && index < length - 1;
        if (!washPour.enabled) return;
        Bounds vessel = glass.GetComponent<SpriteRenderer>().bounds;
        Vector3 rim = washPour.transform.parent.InverseTransformPoint(
            new Vector3(vessel.center.x, vessel.max.y - Pixel, vessel.center.z));
        washPour.transform.localPosition = rim;
        Vector3 scale = washPour.transform.localScale;
        scale.y = Mathf.Max(Pixel, 0.57f - rim.y) * art.Fill.pixelsPerUnit;
        washPour.transform.localScale = scale;
    }

    private void SetCarrierFill(SpriteRenderer fill, float portion)
    {
        Vector3 scale = fill.transform.localScale;
        scale.y = portion * art.Fill.pixelsPerUnit * 0.16f;
        fill.transform.localScale = scale;
        fill.enabled = portion > 0.01f;
    }

    private static void SetCarrierLid(GameObject carrier, bool closed)
    {
        if (carrier == null) return;
        Transform lid = carrier.transform.Find("Carrier lid") ?? carrier.transform.Find("Vial/Lid");
        if (lid != null) lid.GetComponent<SpriteRenderer>().enabled = closed;
    }

    private IEnumerator PourFilterOutput(PurificationStep step, WorkupWashChoice wash,
        PurificationClip clip, SpriteRenderer renderer)
    {
        var (body, vessel) = art.Handoff(clip);
        if (body == null || vessel == null) yield break;
        bool preFilter = step.Station == PurificationStation.WorkupPreFilter;
        PurificationPortId port = preFilter ? PurificationPortId.WorkupPreFilterOut : PurificationPortId.FilterLiquidOut;
        PurificationStream? routed = null;
        foreach (var stream in step.StreamsAfterStep)
            if (stream.Outlet == port && stream.Components != PurificationComponent.None &&
                stream.Destination != PurificationPortId.DiagnosticIn) routed = stream;
        if (!routed.HasValue) yield break;
        Transform mount = renderer.transform.parent;
        Dock dock = CreateDock(mount, port + " receiving tray", new Vector2(0.65f, 0f));
        receiving.Add(port, dock);
        renderer.sprite = body;
        decantArtwork = new GameObject("Filter decant artwork").transform;
        decantArtwork.SetParent(mount, false);
        SpriteRenderer flask = Draw(decantArtwork, "Tipping filter flask", vessel,
            Vector2.up * MountFront, vessel.rect.width * Pixel, material, 13);
        Bounds glass = dock.Glass.bounds;
        Vector3 mouth = new(glass.center.x, glass.max.y - Pixel, glass.center.z);
        Color tint = Tint(routed.Value.Phase, wash);
        yield return TiltAndPour(flask, null, null, mouth, tint, fillReceiver: t => SetFill(dock, t, tint));
        ClearDecantArtwork();
    }

    private static readonly int[] CoolingRimRows =
        { 12, 19, 28, 29, 30, 31, 32, 33, 34, 35, 36, 36, 36, 36, 36, 36, 36, 36,
          35, 34, 33, 32, 31, 30, 31, 30, 28, 27 };

    private IEnumerator Cool(SpriteRenderer renderer, Sprite[] frames, GameObject carrier)
    {
        if (carrier == null || craneJaw == null)
        {
            yield return Play(renderer, frames);
            renderer.sprite = art.CooledBath;
            yield break;
        }
        Transform glass = carrier.transform.Find("Carrier glass");
        if (glass == null)
        {
            yield return Play(renderer, frames);
            renderer.sprite = art.CooledBath;
            yield break;
        }
        Transform mount = renderer.transform.parent;
        var vessel = glass.GetComponent<SpriteRenderer>();
        Transform overlay = carrier.transform.Find("Carrier fill");
        if (overlay != null) overlay.gameObject.SetActive(false);
        float gripHeight = vessel.bounds.size.y - GripperRimInset;
        Vector3 intake = glass.position;
        Vector3 first = mount.TransformPoint(new Vector2(0f, CoolingBathBottom + 30f * Pixel));
        Vector3 lift = new(intake.x, first.y, first.z);
        float intakeX = mount.InverseTransformPoint(intake).x;
        float intakeJaw = mount.InverseTransformPoint(intake).y + gripHeight;
        yield return Tween(0.18f, t => MoveCrane(intakeX, Mathf.Lerp(CraneParkedJaw, intakeJaw, t)));
        yield return Lift(glass, mount, intake, lift, gripHeight, 0.21f);
        yield return Lift(glass, mount, lift, first, gripHeight, 0.24f);
        glass.gameObject.SetActive(false);
        yield return Play(renderer, frames, index =>
        {
            int row = CoolingRimRows[Mathf.Min(index, CoolingRimRows.Length - 1)];
            MoveCrane(0f, CoolingBathBottom + (60f - row) * Pixel - GripperRimInset);
        });
        renderer.sprite = art.CooledBath;
        vessel.sprite = art.CoolingVessel(true);
        vessel.transform.localScale = Vector3.one * (Pixel * vessel.sprite.pixelsPerUnit);
        Vector3 last = mount.TransformPoint(new Vector2(0f, CoolingBathBottom + 15f * Pixel));
        glass.position = last;
        glass.gameObject.SetActive(true);
        gripHeight = vessel.bounds.size.y - GripperRimInset;
        Vector3 exit = mount.TransformPoint(new Vector2(CoolingDropoffX, -0.045f));
        yield return Lift(glass, mount, last, first, gripHeight, 0.21f);
        if (coolingWaitingTray != null)
            coolingWaitingTray.gameObject.SetActive(true);
        yield return Lift(glass, mount, first, new Vector3(exit.x, first.y, first.z), gripHeight, 0.24f);
        yield return Lift(glass, mount, glass.position, exit, gripHeight, 0.22f);
        Transform inputTray = carrier.transform.Find("Carrier tray");
        if (inputTray != null && coolingWaitingTray != null)
        {
            inputTray.SetParent(mount, true);
            coolingParkedInputTray = inputTray;
            coolingWaitingTray.SetParent(carrier.transform, false);
            coolingWaitingTray.localPosition = Vector3.zero;
            coolingWaitingTray.name = "Carrier tray";
            coolingWaitingTray = null;
        }
        carrier.transform.position = mount.TransformPoint(new Vector2(CoolingDropoffX, 0f));
        glass.position = exit;
        float releaseHeight = mount.InverseTransformPoint(exit).y + gripHeight;
        yield return Tween(0.15f, t => MoveCrane(CoolingDropoffX, Mathf.Lerp(releaseHeight, CraneParkedJaw, t)));
        ParkCrane(CoolingDropoffX);
    }

    private IEnumerator Lift(Transform glass, Transform mount, Vector3 from, Vector3 to,
        float height, float duration)
    {
        yield return Tween(duration, progress =>
        {
            glass.position = Vector3.Lerp(from, to, progress);
            Vector3 local = mount.InverseTransformPoint(glass.position);
            MoveCrane(local.x, local.y + height);
        });
    }

    private void MoveCrane(float x, float jawY)
    {
        if (craneJaw == null) return;
        craneTrolley.transform.localPosition = new Vector2(x, 1.689f);
        craneJaw.transform.localPosition = new Vector2(x + 0.015f, jawY - 0.055f);
        float cableLength = CraneCableTop - jawY;
        craneCable.enabled = jawY < CraneParkedJaw;
        craneCable.transform.localPosition = new Vector2(x, jawY);
        var scale = craneCable.transform.localScale;
        scale.y = Mathf.Max(0.02f, cableLength) * art.Fill.pixelsPerUnit;
        craneCable.transform.localScale = scale;
    }

    private void ParkCrane(float x) => MoveCrane(x, CraneParkedJaw);

    private sealed class Dock
    {
        public readonly GameObject Root;
        public readonly SpriteRenderer Glass;
        public readonly SpriteRenderer Fill;
        public readonly SpriteRenderer Lid;
        public readonly Vector2 Park;

        public Dock(GameObject root, SpriteRenderer glass, SpriteRenderer fill, SpriteRenderer lid, Vector2 park)
        {
            Root = root;
            Glass = glass;
            Fill = fill;
            Lid = lid;
            Park = park;
        }
    }
}
