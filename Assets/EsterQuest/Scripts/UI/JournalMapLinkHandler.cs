using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class JournalMapLinkHandler : MonoBehaviour, IPointerClickHandler
{
    private const string ResearchWingMapId = "disc_lesson_table";

    private TMP_Text source;
    private Func<bool> openMap;

    public void Configure(TMP_Text text, Func<bool> callback)
    {
        source = text;
        openMap = callback;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (source == null || openMap == null || RoomHintImageUI.IsShowing)
            return;

        int linkIndex = TMP_TextUtilities.FindIntersectingLink(
            source, eventData.position, eventData.pressEventCamera);
        if (linkIndex >= 0 &&
            source.textInfo.linkInfo[linkIndex].GetLinkID() == ResearchWingMapId)
            openMap();
    }
}
