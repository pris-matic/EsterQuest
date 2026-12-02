using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class NpcSpriteArtSetup
{
    private static readonly string[] ScenePaths =
    {
        "Assets/EsterQuest/Scenes/Bootstrap.unity",
        "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity",
        "Assets/EsterQuest/Scenes/Rooms/FunctionalGroupHall.unity",
        "Assets/EsterQuest/Scenes/Rooms/EsterificationChambers.unity",
        "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity",
        "Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity",
        "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity"
    };

    [MenuItem("Tools/EsterQuest/Art/Apply NPC Sprites")]
    public static void ApplyAll()
    {
        foreach (string path in ScenePaths)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (openedHere)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                if (!openedHere && scene.isDirty)
                    throw new InvalidOperationException(
                        "Save " + path + " before applying NPC art.");
                ApplyScene(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save " + path);
            }
            finally
            {
                if (openedHere && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }
        Debug.Log("NPC sprite art applied in Bootstrap and all six rooms.");
    }

    public static void ApplyScene(Scene scene, string onlySpeaker = null)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            throw new ArgumentException("NPC art needs a loaded scene.");

        foreach (NpcInkInteractable npc in scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<NpcInkInteractable>(true)))
        {
            string speaker = new SerializedObject(npc)
                .FindProperty("speakerName").stringValue;
            if (onlySpeaker != null && speaker != onlySpeaker) continue;
            string sheet = speaker switch
            {
                "Fellow Labmate" => "revamped sprites/labmateSprite",
                "Mentor" => "revamped sprites/mentorSprite",
                "Senior Chemist A" => "revamped sprites/seniorChemistASPrite",
                "Senior Chemist B" => "revamped sprites/seniorChemistBSPrite",
                "Senior Chemist C" => "revamped sprites/seniorChemistCSprite",
                "Senior Chemist D" => "revamped sprites/seniorChemistD",
                _ => null
            };
            if (sheet == null) continue;

            string path = "Assets/EsterQuest/OwnAssets/Characters/" + sheet + ".png";
            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderBy(sprite => int.Parse(sprite.name.Split('_').Last()))
                .ToArray();
            if (frames.Length != 12)
                throw new InvalidOperationException(path + " needs 12 directional frames.");

            Transform art = npc.transform.Find("Body_Box") ??
                npc.transform.Find("BodyBox") ??
                npc.transform.Find("MentorArtSlot") ??
                npc.transform.Find("ChemistDArtSlot");
            if (art == null)
                throw new InvalidOperationException(npc.name + " has no NPC art slot.");
            SpriteRenderer renderer = art.GetComponentInChildren<SpriteRenderer>(true);
            if (renderer == null)
                throw new InvalidOperationException(npc.name + " has no sprite renderer.");

            renderer.sprite = frames[0];
            renderer.color = Color.white;
            renderer.drawMode = SpriteDrawMode.Simple;
            renderer.enabled = true;
            renderer.transform.localPosition = Vector3.zero;
            renderer.transform.localScale = new Vector3(6f, 6f, 1f);

            NpcSpriteAnimator2D animator = npc.GetComponent<NpcSpriteAnimator2D>();
            if (animator == null)
                animator = npc.gameObject.AddComponent<NpcSpriteAnimator2D>();
            animator.Configure(renderer, frames);
            EditorUtility.SetDirty(renderer.transform);
            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(animator);
        }
    }
}
