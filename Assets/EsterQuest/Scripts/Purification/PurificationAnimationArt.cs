using System.Collections.Generic;
using UnityEngine;

internal enum PurificationClip
{
    Cooling, FilterEmpty, FilterCrystals, PreFilter, WashNone, WashWater,
    WashBicarbonate, WashHydroxide, Drying, DistillAmber, DistillBlue, DistillCyan,
    DistillMint, LiquidReceiver, SlurryReceiver, SolidCollector, BeltSide,
    BeltSideLeft, BeltSideMiddle, BeltSideRight,
    BeltFrontTop, BeltFrontMiddle, BeltFrontBottom, BeltCorner, BeltInsertTread
}

public sealed class PurificationAnimationArt : ScriptableObject
{
    [SerializeField] private Texture2D coolingBath;
    [SerializeField] private Texture2D coolingBathBrass;
    [SerializeField] private Texture2D coolingCrane;
    [SerializeField] private Texture2D filterWithoutCrystal;
    [SerializeField] private Texture2D filterWithCrystal;
    [SerializeField] private Texture2D filterAmber;
    [SerializeField] private Texture2D washfunnelOne;
    [SerializeField] private Texture2D washfunnelTwo;
    [SerializeField] private Texture2D washfunnelThree;
    [SerializeField] private Texture2D dryingCartridge;
    [SerializeField] private Texture2D distillationAmber;
    [SerializeField] private Texture2D distillationBlue;
    [SerializeField] private Texture2D distillationCyan;
    [SerializeField] private Texture2D distillationMint;
    [SerializeField] private Texture2D liquidReceiver;
    [SerializeField] private Texture2D slurryReceiver;
    [SerializeField] private Texture2D solidCollector;
    [SerializeField] private Texture2D conveyorSide;
    [SerializeField] private Texture2D conveyorFront;
    [SerializeField] private Texture2D conveyorCorner;
    [SerializeField] private Texture2D conveyorJoins;
    [SerializeField] private Texture2D handoffLayers;
    [SerializeField] private Sprite leverDefault;
    [SerializeField] private Sprite leverAlternate;
    [SerializeField] private Texture2D leverDetents;
    [SerializeField] private Sprite sendIdle;
    [SerializeField] private Sprite sendPressed;
    [SerializeField] private Sprite lookIdle;
    [SerializeField] private Sprite lookPressed;
    [SerializeField] private Sprite resetIdle;
    [SerializeField] private Sprite resetPressed;
    [SerializeField] private Sprite checkingTable;
    [SerializeField] private Sprite pickupTable;
    [SerializeField] private Sprite receiverFlask;

    internal Sprite CheckingTable => checkingTable;
    internal Sprite PickupTable => pickupTable;
    internal Sprite ReceiverFlask => receiverFlask;

    internal static PurificationAnimationArt Load() =>
        Resources.Load<PurificationAnimationArt>("PurificationAnimationArt");

    internal Sprite Lever(bool alternate) => alternate ? leverAlternate : leverDefault;

    private readonly Sprite[] leverPoses = new Sprite[6];

    internal static int LeverFrame(int choice, int count) =>
        choice <= 0 ? 5 : count <= 1 ? 2 :
        Mathf.RoundToInt(4f * (Mathf.Clamp(choice, 1, count) - 1) / (count - 1));

    internal Sprite LeverAt(int choice, int count)
    {
        int frame = LeverFrame(choice, count);
        if (leverDetents == null) return frame < 2 ? leverAlternate : leverDefault;
        return leverPoses[frame] != null ? leverPoses[frame] :
            leverPoses[frame] = Crop(leverDetents, frame * 19, 0, 19, 25,
                $"Room5Lever_{frame}", new Vector2(0.5f, 0.5f));
    }

    internal (Sprite idle, Sprite pressed) Button(PurificationActionButtonKind kind) => kind switch
    {
        PurificationActionButtonKind.Send => (sendIdle, sendPressed),
        PurificationActionButtonKind.Look => (lookIdle, lookPressed),
        _ => (resetIdle, resetPressed)
    };

    private readonly Dictionary<PurificationClip, Sprite[]> clips = new();
    private readonly Dictionary<PurificationClip, Sprite[]> mountedClips = new();
    private readonly Dictionary<PurificationClip, (Sprite station, Sprite vessel)> handoffs = new();
    private readonly Dictionary<PurificationClip, Sprite[]> directFilterClips = new();
    private readonly Dictionary<PurificationClip, (Sprite body, Sprite condenserTip, Sprite baseRight, Sprite flask)>
        distillationHandoffs = new();
    private readonly Sprite[] collectorContents = new Sprite[20];
    private readonly Dictionary<PurificationClip, Sprite> bottles = new();
    private Sprite emptyJar;
    private Sprite lid;
    private Sprite fill;
    private Sprite idleBath;
    private readonly Sprite[] beltJoins = new Sprite[16];
    private Sprite coolingEntry;
    private Sprite coolingExit;
    private Sprite cooledBath;
    private (Sprite Beam, Sprite Upright, Sprite Foot, Sprite Joint, Sprite Trolley, Sprite Clamp) craneParts;

    internal bool HasConveyorArtwork =>
        conveyorSide != null && conveyorFront != null && conveyorCorner != null;

    internal Sprite EmptyJar => emptyJar != null ? emptyJar :
        emptyJar = Crop(solidCollector, 3, 20, 15, 15, "Room5EmptyVial");
    internal Sprite Lid => lid != null ? lid :
        lid = Crop(solidCollector, 5, 3, 11, 6, "Room5VialLid");
    internal Sprite CollectorContents(int frame) => collectorContents[frame] != null
        ? collectorContents[frame]
        : collectorContents[frame] = Slice(Clip(PurificationClip.SolidCollector)[frame],
            0, 20, 21, 15, "Crystals in collector");
    internal Sprite Fill => fill != null ? fill :
        fill = Crop(Texture2D.whiteTexture, 0, 0, 1, 1, "Room5VialFill");
    internal Sprite IdleBath => idleBath != null ? idleBath :
        idleBath = coolingBathBrass != null
            ? Crop(coolingBathBrass, 0, 300, 46, 17, "cooling_bath_brass_idle")
            : Crop(coolingBath, 0, 45, 46, 17, "cooling_bath_idle");
    internal Sprite CooledBath => cooledBath != null ? cooledBath :
        cooledBath = coolingBathBrass != null
            ? Crop(coolingBathBrass, 46, 300, 46, 17, "cooling_bath_brass_cooled")
            : Slice(Clip(PurificationClip.Cooling)[^1], 0, 45, 46, 15, "Cooling bath after lift");

    internal (Sprite Beam, Sprite Upright, Sprite Foot, Sprite Joint, Sprite Trolley, Sprite Clamp) CoolingCrane()
    {
        if (coolingCrane != null && (craneParts.Beam == null || craneParts.Upright == null ||
            craneParts.Foot == null || craneParts.Joint == null || craneParts.Trolley == null ||
            craneParts.Clamp == null))
            craneParts = (Part(0, 83, 6, "Beam"), Part(83, 6, 39, "Upright"),
                Part(89, 14, 9, "Foot"), Part(103, 10, 6, "Joint"),
                Part(113, 12, 6, "Trolley"), Part(125, 9, 5, "Clamp"));
        return craneParts;

        Sprite Part(int x, int width, int height, string name) =>
            Crop(coolingCrane, x, 0, width, height, "Cooling crane " + name);
    }
    internal Sprite CoolingVessel(bool cooled) => cooled
        ? coolingExit != null ? coolingExit :
            coolingExit = Slice(Clip(PurificationClip.Cooling)[^1], 14, 27, 18, 18, "Cooled artist beaker")
        : coolingEntry != null ? coolingEntry :
            coolingEntry = Slice(Clip(PurificationClip.Cooling)[0], 14, 12, 18, 18, "Artist beaker");

    // Leave the shared belt's rim visible while retaining every apparatus frame.
    internal Sprite[] MountedClip(PurificationClip clip)
    {
        if (mountedClips.TryGetValue(clip, out Sprite[] result) && FramesAreAlive(result)) return result;
        if (clip == PurificationClip.Cooling && coolingBathBrass != null)
        {
            result = Grid(coolingBathBrass, 46, 60, 6, 28, 0);
            mountedClips[clip] = result;
            return result;
        }
        Sprite[] original = Clip(clip);
        int height = clip switch
        {
            PurificationClip.Cooling => 60,
            PurificationClip.FilterEmpty or PurificationClip.FilterCrystals or PurificationClip.PreFilter => 55,
            PurificationClip.WashNone or PurificationClip.WashWater or PurificationClip.WashBicarbonate or
                PurificationClip.WashHydroxide => 82,
            PurificationClip.Drying => 50,
            PurificationClip.DistillAmber or PurificationClip.DistillBlue or PurificationClip.DistillCyan or
                PurificationClip.DistillMint => 41,
            PurificationClip.LiquidReceiver or PurificationClip.SlurryReceiver => 43,
            _ => 0
        };
        result = original;
        if (height > 0)
        {
            result = new Sprite[original.Length];
            for (int i = 0; i < result.Length; i++)
                result[i] = Slice(original[i], 0, 0, (int)original[i].rect.width, height, original[i].name);
        }
        mountedClips[clip] = result;
        return result;
    }

    internal (Sprite station, Sprite vessel) Handoff(PurificationClip clip)
    {
        if (handoffs.TryGetValue(clip, out var sprites) && sprites.station != null && sprites.vessel != null)
            return sprites;
        int column = clip switch
        {
            PurificationClip.FilterEmpty => 0,
            PurificationClip.FilterCrystals => 1,
            PurificationClip.PreFilter => 2,
            _ => -1
        };
        if (column < 0 || handoffLayers == null) return default;
        int left = 68 * column;
        string originalName = Clip(clip)[^1].name;
        sprites = (
            Crop(handoffLayers, left, 0, 48, 55, originalName + "_handoff"),
            Crop(handoffLayers, left, 84, 16, 16, "Artist receiving vessel"));
        handoffs[clip] = sprites;
        return sprites;
    }

    internal Sprite[] DirectFilterClip(PurificationClip clip)
    {
        if (directFilterClips.TryGetValue(clip, out Sprite[] result) && FramesAreAlive(result)) return result;
        Sprite[] source = MountedClip(clip);
        result = new Sprite[source.Length];
        for (int i = 0; i < result.Length; i++)
        {
            // The upper 18 rows contain the old free-standing feed stream.
            result[i] = Slice(source[i], 0, 18, 48, 37, source[i].name);
        }
        directFilterClips[clip] = result;
        return result;
    }

    internal (Sprite body, Sprite condenserTip, Sprite baseRight, Sprite flask) DistillationHandoff(PurificationClip clip)
    {
        if (distillationHandoffs.TryGetValue(clip, out var result) && result.body != null &&
            result.condenserTip != null && result.baseRight != null && result.flask != null)
            return result;
        Sprite[] source = MountedClip(clip);
        if (source.Length == 0) return default;
        Sprite final = source[^1];
        result = (Slice(final, 0, 0, 34, 41, "Distillation rig"),
            Slice(final, 34, 0, 14, 30, "Condenser tip"),
            Slice(final, 34, 39, 14, 2, "Fixed receiver platform"),
            Slice(final, 35, 30, 12, 9, "Distillation receiving flask"));
        distillationHandoffs[clip] = result;
        return result;
    }

    internal Sprite BeltJoin(int ports)
    {
        if (beltJoins[ports] != null) return beltJoins[ports];
        return beltJoins[ports] = Crop(conveyorJoins, (ports % 4) * 32, (ports / 4) * 32,
            28, 28, $"conveyor_joins_{ports}", new Vector2(0.5f, 17f / 28f));
    }

    internal Sprite WashBottle(PurificationClip clip)
    {
        if (bottles.TryGetValue(clip, out Sprite sprite) && sprite != null) return sprite;
        Texture2D sheet = clip switch
        {
            PurificationClip.WashWater => washfunnelThree,
            PurificationClip.WashBicarbonate => washfunnelOne,
            _ => washfunnelTwo
        };
        if (sheet == null) return null;
        sprite = Crop(sheet, clip == PurificationClip.WashWater ? 9 : 8, 34, 11, 14,
            sheet.name + " bottle");
        bottles[clip] = sprite;
        return sprite;
    }

    internal Sprite[] Clip(PurificationClip clip)
    {
        if (clips.TryGetValue(clip, out Sprite[] frames) && FramesAreAlive(frames)) return frames;
        frames = clip switch
        {
            PurificationClip.Cooling => Grid(coolingBath, 46, 70, 6, 28, 2),
            PurificationClip.FilterEmpty => Grid(filterWithoutCrystal, 48, 64, 4, 15, 1),
            PurificationClip.FilterCrystals => Grid(filterWithCrystal, 48, 64, 4, 15, 1),
            PurificationClip.PreFilter => Grid(filterAmber, 48, 64, 4, 15, 1),
            PurificationClip.WashNone => WithoutWash(Clip(PurificationClip.WashWater)),
            PurificationClip.WashWater => Grid(washfunnelThree, 64, 96, 7, 34, 1),
            PurificationClip.WashBicarbonate => Grid(washfunnelOne, 64, 96, 7, 46, 1),
            PurificationClip.WashHydroxide => Grid(washfunnelTwo, 64, 96, 7, 36, 1),
            PurificationClip.Drying => Grid(dryingCartridge, 48, 64, 5, 20, 1),
            PurificationClip.DistillAmber => Grid(distillationAmber, 48, 48, 7, 38, 1),
            PurificationClip.DistillBlue => Grid(distillationBlue, 48, 48, 7, 38, 1),
            PurificationClip.DistillCyan => Grid(distillationCyan, 48, 48, 7, 38, 1),
            PurificationClip.DistillMint => Grid(distillationMint, 48, 48, 7, 38, 1),
            PurificationClip.LiquidReceiver => Grid(liquidReceiver, 41, 53, 5, 19, 1),
            PurificationClip.SlurryReceiver => Grid(slurryReceiver, 41, 53, 5, 19, 1),
            PurificationClip.SolidCollector => Grid(solidCollector, 21, 35, 5, 25, 0),
            PurificationClip.BeltSide => Grid(conveyorSide, 48, 32, 4, 16, 1),
            PurificationClip.BeltSideLeft => SideBelt(8, 8),
            PurificationClip.BeltSideMiddle => SideBelt(16, 16),
            PurificationClip.BeltSideRight => SideBelt(32, 8),
            PurificationClip.BeltFrontTop => FrontBelt(8, 8),
            PurificationClip.BeltFrontMiddle => FrontBelt(16, 16),
            PurificationClip.BeltFrontBottom => FrontBelt(32, 8),
            PurificationClip.BeltInsertTread => BeltFrames(conveyorSide, 48, 32, 16,
                new RectInt(16, 9, 16, 12), new Vector2(0.5f, 0.5f)),
            PurificationClip.BeltCorner => BeltFrames(conveyorCorner, 32, 32, 15,
                new RectInt(6, 4, 25, 28), new Vector2(12f / 25f, 17f / 28f)),
            _ => System.Array.Empty<Sprite>()
        };
        clips[clip] = frames;
        return frames;
    }

    // Unity can unload generated sprites while their managed cache entries survive.
    private static bool FramesAreAlive(Sprite[] frames) =>
        System.Array.TrueForAll(frames, frame => frame != null);

    // The source frames have posts at both ends. Crop those separately so only
    // the belt surface and side rails repeat. Align each slice to the belt center.
    private Sprite[] SideBelt(int x, int width) => BeltFrames(conveyorSide, 48, 32, 16,
        new RectInt(x, 4, width, 28), new Vector2(0.5f, 17f / 28f));

    private Sprite[] FrontBelt(int y, int height) => BeltFrames(conveyorFront, 32, 48, 16,
        new RectInt(2, y, 28, height), new Vector2(0.5f, 0.5f));

    private static Sprite[] BeltFrames(Texture2D sheet, int cellWidth, int cellHeight,
        int count, RectInt slice, Vector2 pivot)
    {
        if (sheet == null) return System.Array.Empty<Sprite>();
        var frames = new Sprite[count];
        for (int index = 0; index < count; index++)
        {
            int left = index % 4 * cellWidth + slice.x;
            int top = index / 4 * cellHeight + slice.y;
            frames[index] = Crop(sheet, left, top, slice.width, slice.height,
                $"{sheet.name}_{slice.x}_{slice.y}_{index}", pivot);
        }
        return frames;
    }

    private static Sprite[] WithoutWash(Sprite[] water)
    {
        // The feed already has water. Start after the bottle has left the shot.
        if (water.Length == 0) return water;
        var selected = new List<Sprite> { water[4], water[4], water[4] };
        for (int index = 20; index < water.Length; index++) selected.Add(water[index]);
        return selected.ToArray();
    }

    private static Sprite[] Grid(Texture2D sheet, int width, int height, int columns, int count, int offset)
    {
        if (sheet == null) return System.Array.Empty<Sprite>();
        var frames = new Sprite[count];
        for (int index = 0; index < count; index++)
        {
            int left = index % columns * width;
            int top = Mathf.Min(index / columns * height + offset, sheet.height - height);
            frames[index] = Crop(sheet, left, top, Mathf.Min(width, sheet.width - left), height,
                sheet.name + "_" + index);
        }
        return frames;
    }

    private static Sprite Crop(Texture2D sheet, int left, int top, int width, int height,
        string name, Vector2? pivot = null)
    {
        if (sheet == null) return null;
        Sprite frame = Sprite.Create(sheet, new Rect(left, sheet.height - top - height, width, height),
            pivot ?? new Vector2(0.5f, 0f), 32f, 0, SpriteMeshType.FullRect);
        frame.name = name;
        return frame;
    }

    private static Sprite Slice(Sprite original, int left, int top, int width, int height, string name)
    {
        Rect rect = original.rect;
        return Crop(original.texture, (int)rect.x + left,
            original.texture.height - (int)rect.yMax + top, width, height, name);
    }
}
