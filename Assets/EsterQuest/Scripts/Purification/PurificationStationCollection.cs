using System.Collections;
using UnityEngine;

internal sealed partial class PurificationStationPlayback
{
    internal static readonly Vector3 WorkupPickupPosition = new(-1.42f, -0.08f);
    private static readonly Vector2 ReceiverPosition = new(-1.35f, -0.08f);
    private SpriteRenderer receiverFlask;
    private SpriteRenderer transferGuide;
    private readonly SpriteRenderer[] receiverFill = new SpriteRenderer[4];

    private void InstallWasteReceiver(Transform waste)
    {
        if (waste == null || art.ReceiverFlask == null) return;
        HideArt(waste, "VesselArtSlot", "VesselNeck", "VesselLabel");
        receiverFlask = Draw(waste, "Receiver flask", art.ReceiverFlask, ReceiverPosition, 0.48f, material, 7);
        Part(waste, "Receiver post foot", new Vector2(-0.88f, -0.21f), 0.29f, 0.15f, Outline);
        Part(waste, "Receiver post foot facing", new Vector2(-0.88f, -0.15f),
            0.23f, 0.06f, Steel).sortingOrder = 8;
        Part(waste, "Receiver upright", new Vector2(-0.88f, ReceiverPosition.y), 0.13f, 0.94f, Outline);
        Part(waste, "Receiver clamp arm", new Vector2(-1.08f, 0.30f),
            0.38f, 0.085f, Outline);
        Part(waste, "Receiver neck clamp", new Vector2(ReceiverPosition.x, 0.29f),
            0.23f, 0.09f, Steel).sortingOrder = 8;
        for (int i = 0; i < receiverFill.Length; i++)
        {
            receiverFill[i] = Draw(waste, "Receiver liquid", art.Fill,
                ReceiverPosition + Vector2.up * (0.06f + i * 0.055f),
                0.32f - i * 0.047f, material, 8, CrudeTint, 0.055f);
            receiverFill[i].gameObject.SetActive(false);
        }
    }

    private void InstallTransferShelf(Transform shelf)
    {
        Sprite sprite = art.PickupTable;
        const float width = 3.2f;
        float scale = width / sprite.bounds.size.x;
        var stand = new GameObject("Off-belt pickup shelf").transform;
        stand.SetParent(shelf, false);
        stand.localPosition = new Vector2(-2.15f, WorkupPickupPosition.y + 0.31f);
        Draw(stand, "Bench", sprite, Vector2.down * (sprite.bounds.max.y * scale), width, material, 6);
        var footprint = stand.gameObject.AddComponent<BoxCollider2D>();
        footprint.size = new Vector2(width - 0.16f, 0.40f);
        footprint.offset = new Vector2(0f, -0.48f);
        stand.gameObject.AddComponent<FurnitureOccluder2D>();

        // Seat the landing tray inside the worktop at the vial's existing drop-off point.
        Vector3 landing = WorkupPickupPosition - stand.localPosition - Vector3.up * 0.055f;
        Part(stand, "Pickup landing tray", landing, 0.66f, 0.22f, Outline);
        Part(stand, "Pickup landing tray inset", landing, 0.56f, 0.13f, Steel).sortingOrder = 8;
        transferGuide = Part(shelf, "Transfer guide", Vector2.zero, 0.25f, 0.07f, Brass);
        transferGuide.gameObject.SetActive(false);
    }

    private void ResetCollection()
    {
        if (transferGuide != null) transferGuide.gameObject.SetActive(false);
        foreach (SpriteRenderer band in receiverFill)
            if (band != null) band.gameObject.SetActive(false);
    }

    internal IEnumerator FillSideReceiver(GameObject carrier, PurificationPhase phase, WorkupWashChoice wash)
    {
        if (receiverFlask == null) yield break;
        Bounds flask = receiverFlask.bounds;
        Vector3 mouth = new(flask.center.x, flask.max.y - Pixel, flask.center.z);
        Color tint = Tint(phase, wash);
        yield return PourCarrier(carrier, mouth, tint, fillReceiver: t =>
        {
            for (int i = 0; i < receiverFill.Length; i++)
            {
                SpriteRenderer band = receiverFill[i];
                float portion = Mathf.Clamp01(t * receiverFill.Length - i);
                Vector3 scale = band.transform.localScale;
                scale.y = portion * 0.055f / band.sprite.bounds.size.y;
                band.transform.localScale = scale;
                band.color = tint;
                band.gameObject.SetActive(portion > 0f);
            }
        });
    }

    internal IEnumerator TransferResult(GameObject carrier, PurificationResultSample2D result)
    {
        if (carrier == null || result == null || transferGuide == null) yield break;
        Transform vial = carrier.transform.Find("Vial");
        if (vial == null)
        {
            Transform glass = carrier.transform.Find("Carrier glass");
            if (glass == null) yield break;
            vial = new GameObject("Vial").transform;
            vial.SetParent(carrier.transform, false);
            vial.position = glass.position;
            glass.SetParent(vial, true);
            carrier.transform.Find("Carrier fill")?.SetParent(vial, true);
            SpriteRenderer lid = carrier.transform.Find("Carrier lid")?.GetComponent<SpriteRenderer>();
            if (lid != null)
                lid.transform.SetParent(vial, true);
            if (lid == null || !lid.enabled)
            {
                Bounds vessel = glass.GetComponent<SpriteRenderer>().bounds;
                float rim = vessel.max.y - vial.position.y - Pixel;
                Draw(vial, "Lid", art.Lid, Vector3.up * rim, vessel.size.x * 0.74f, material, 15);
            }
        }

        Vector3 start = vial.position;
        Vector3 end = result.transform.TransformPoint(WorkupPickupPosition);
        Vector3 startGuide = new(start.x, start.y - 0.055f, start.z);
        Vector3 endGuide = new(end.x, end.y - 0.055f, end.z);
        transferGuide.gameObject.SetActive(true);
        yield return Tween(0.13f, t => FitGuide(endGuide, Vector3.Lerp(endGuide, startGuide, t)));
        yield return Tween(0.44f, t => vial.position = Vector3.Lerp(start, end, t));
        result.StageTransferredVial(vial);
        yield return Tween(0.12f, t => FitGuide(endGuide, Vector3.Lerp(startGuide, endGuide, t)));
        transferGuide.gameObject.SetActive(false);
    }

    private void FitGuide(Vector3 from, Vector3 to)
    {
        Vector3 span = to - from;
        Transform guide = transferGuide.transform;
        guide.position = (from + to) * 0.5f;
        guide.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg);
        Vector3 scale = guide.localScale;
        scale.x = Mathf.Max(0.02f, span.magnitude) / transferGuide.sprite.bounds.size.x;
        guide.localScale = scale;
    }

    internal static IEnumerator Tween(float seconds, System.Action<float> apply)
    {
        for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
        {
            apply(Mathf.SmoothStep(0f, 1f, elapsed / seconds));
            yield return null;
        }
        apply(1f);
    }
}
