using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameFontBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void UseGnfForGameText()
    {
        TMP_FontAsset font = RoomHintCatalog.Load()?.GameFont;
        if (font == null)
        {
            Debug.LogError("GNF game font is missing from RoomHintCatalog.");
            return;
        }
        TMP_Settings.defaultFontAsset = font;
        SceneManager.sceneLoaded -= ApplyToScene;
        SceneManager.sceneLoaded += ApplyToScene;
        SceneManager.activeSceneChanged -= UpdateCompanionCaption;
        SceneManager.activeSceneChanged += UpdateCompanionCaption;
    }

    private static void ApplyToScene(Scene scene, LoadSceneMode mode)
    {
        ApplySceneTextStyle(scene);
    }

    private static void UpdateCompanionCaption(Scene previous, Scene active)
    {
        bool hide = IsResearchWing(active.name);
        if (!hide && !IsResearchWing(previous.name)) return;
        var companion = Object.FindAnyObjectByType<FellowLabmateDirector2D>();
        TMP_Text caption = companion?.transform.Find("NPC_Label")?.GetComponent<TMP_Text>();
        if (caption != null) caption.enabled = !hide;
    }

    public static void ApplySceneTextStyle(Scene scene)
    {
        TMP_FontAsset font = RoomHintCatalog.Load()?.GameFont;
        if (font == null) return;
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label.font != font) label.font = font;
            if (IsFloorCaption(scene.name, label)) label.enabled = false;
        }
    }

    private static bool IsFloorCaption(string room, TMP_Text label)
    {
        if (IsResearchWing(room) && (label.name is "NPC_Label" or "NameLabel") &&
            label.GetComponentInParent<NpcInkInteractable>(true) != null)
            return true;
        return room switch
        {
            "IntroductionHub" => label.text == "Hydroxyl Analyzer",
            "FunctionalGroupHall" => label.name is "SampleName",
            "EsterificationChambers" => label.name is "BenchTitle" or "WholeAcid" or "WholeAlcohol",
            "ReactionSetupWing" => label.name is "BathLabel" or "BathSocketLabel" or "VesselSocketLabel" or
                "VesselLabel" or "DockLabel" or "ParkedLabel" or "ShelfLabel" or "TableLabel" or "StandCaption",
            "PurificationLab" => label.name is "EquipmentLabel" or "FunnelLabel" or "StageLabel" or
                "VesselLabel" or "LeverName",
            _ => false
        };
    }

    private static bool IsResearchWing(string room) => room is
        "IntroductionHub" or "FunctionalGroupHall" or "EsterificationChambers" or
        "ReactionSetupWing" or "PurificationLab";
}
