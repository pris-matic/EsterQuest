using UnityEngine;

// Room 5 uses the same station ports for recipes and for conveyor playback.
// A branch can join a shared straight before the station without drawing an
// extra belt on top of that straight. Only motion follows the shared tail.
internal static class PurificationConveyorClearance
{
    internal static bool TryFit(Transform bay, PurificationPortId output, PurificationPortId input,
        out Vector2[] bed, out Vector2[] travel)
    {
        bed = travel = null;
        Transform source = bay.Find("SourceStation");
        if (source == null) return false;
        Vector2 origin = source.position;
        bool aspirin = IsAt(bay, "CoolingStation", origin, 7f, 0.5f) &&
            IsAt(bay, "FilterStation", origin, 14f, 0.5f) &&
            IsAt(bay, "DirectReceiver", origin, 8f, 7.5f) &&
            IsAt(bay, "ProductCollectionSlot", origin, 18f, 7.5f);
        bool ester = IsAt(bay, "WorkupPreFilter", origin, 6f, 0.5f) &&
            IsAt(bay, "WorkupFunnel", origin, 12f, 0.5f) &&
            IsAt(bay, "WorkupDryer", origin, 18f, 0.5f) &&
            IsAt(bay, "WorkupDistillation", origin, 24f, 0.5f) &&
            IsAt(bay, "WorkupResultShelf", origin, 28f, 8f) &&
            IsAt(bay, "AqueousWasteReceiver", origin, 7f, 8f);

        Vector2? sharedDestination = null;
        if (aspirin)
        {
            bed = (output, input) switch
            {
                (PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn)
                    => Points(-5,-3, -8,-3, -8,6.45, 3,6.45, 3,4),
                (PurificationPortId.SourceOut, PurificationPortId.FilterIn)
                    => Points(-3.5,-3, -3.5,-8.2, 8.2,-8.2, 8.2,-3),
                (PurificationPortId.CoolOut, PurificationPortId.DirectReceiverIn)
                    => Points(3.9,-3, 3.9,1.9, 3,1.9, 3,4),
                (PurificationPortId.FilterLiquidOut, PurificationPortId.DirectReceiverIn)
                    => Points(7,-3, 7,4, 3,4),
                (PurificationPortId.FilterLiquidOut, PurificationPortId.AspirinProductIn)
                    => Points(10.85,-3, 10.85,2.1, 13,2.1, 13,4),
                (PurificationPortId.FilterLiquidOut, PurificationPortId.CoolIn)
                    => Points(5.75,-3, 5.75,-5.8, 0.4,-5.8, 0.4,-3),
                _ => null
            };
            if (output == PurificationPortId.SourceOut && input == PurificationPortId.FilterIn)
                sharedDestination = new Vector2(9f, -3f);
            if (output == PurificationPortId.FilterLiquidOut && input == PurificationPortId.CoolIn)
                sharedDestination = new Vector2(2f, -3f);
            return SetOffset(bed, sharedDestination, origin - new Vector2(-5f, -3.5f), out travel);
        }
        if (!ester) return false;

        bed = (output, input) switch
        {
            (PurificationPortId.WorkupPreFilterBypassOut, PurificationPortId.WorkupWashIn)
                => Points(30.85,-3, 30.85,-6.25, 34.45,-6.25, 34.45,-3),
            (PurificationPortId.WorkupOrganicOut, PurificationPortId.WorkupWasteIn)
                => Points(35.6,-3, 35.6,4.5, 34,4.5),
            (PurificationPortId.WorkupAqueousOut, PurificationPortId.WorkupWasteIn)
                => Points(37.55,-3, 37.55,6.5, 34,6.5, 34,4.5),
            (PurificationPortId.WorkupAqueousOut, PurificationPortId.WorkupDryerIn)
                => Points(41.2,-3, 41.2,0.9, 43.55,0.9, 43.55,-3),
            (PurificationPortId.WorkupDryerBypassOut, PurificationPortId.WorkupDistillIn)
                => Points(42.2,-3, 42.2,-6.0, 47.95,-6.0, 47.95,-3),
            (PurificationPortId.WorkupDistillOut, PurificationPortId.WorkupProductIn)
                => Points(51,-3, 52.95,-3, 52.95,2.3, 55,2.3, 55,4.5),
            (PurificationPortId.WorkupDistillBypassOut, PurificationPortId.WorkupProductIn)
                => Points(49.55,-3, 49.55,-5.65, 56.8,-5.65, 56.8,4.5, 55,4.5),
            _ => null
        };
        if (output is PurificationPortId.WorkupPreFilterBypassOut or PurificationPortId.WorkupDryerBypassOut ||
            output == PurificationPortId.WorkupAqueousOut && input == PurificationPortId.WorkupDryerIn)
            sharedDestination = new Vector2(input == PurificationPortId.WorkupWashIn ? 39f :
                input == PurificationPortId.WorkupDryerIn ? 45f : 51f, -3f);
        return SetOffset(bed, sharedDestination, origin - new Vector2(27f, -3.5f), out travel);
    }

    private static bool IsAt(Transform bay, string name, Vector2 origin, float x, float y)
    {
        Transform station = bay.Find(name);
        return station != null &&
            ((Vector2)station.position - origin - new Vector2(x, y)).sqrMagnitude < 0.01f;
    }

    private static Vector2[] Points(params double[] pairs)
    {
        var points = new Vector2[pairs.Length / 2];
        for (int i = 0; i < points.Length; i++)
            points[i] = new Vector2((float)pairs[2 * i], (float)pairs[2 * i + 1]);
        return points;
    }

    private static bool SetOffset(Vector2[] bed, Vector2? sharedDestination, Vector2 offset, out Vector2[] travel)
    {
        travel = bed;
        if (bed == null) return false;
        for (int i = 0; i < bed.Length; i++) bed[i] += offset;
        if (sharedDestination.HasValue)
        {
            travel = new Vector2[bed.Length + 1];
            bed.CopyTo(travel, 0);
            travel[^1] = sharedDestination.Value + offset;
        }
        return true;
    }
}
