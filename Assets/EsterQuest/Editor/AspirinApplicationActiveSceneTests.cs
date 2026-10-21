using System.Collections;
using NUnit.Framework;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class AspirinApplicationActiveSceneTests
{
    [UnityTest]
    public IEnumerator PreloadedFinalChamberWaitsForActiveSceneBeforeIntroOrTrialInput()
    {
        yield return new EnterPlayMode();
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);

        int remaining = 300;
        while (SceneManager.GetActiveScene().name != "IntroductionHub" &&
               remaining-- > 0)
            yield return null;
        Assert.That(SceneManager.GetActiveScene().name,
            Is.EqualTo("IntroductionHub"));
        InkDialogueController dialogue = InkDialogueController.Instance;
        Assert.That(dialogue, Is.Not.Null);
        dialogue.EndDialogue();

        AsyncOperation load = SceneManager.LoadSceneAsync(
            "AspirinApplicationChamber", LoadSceneMode.Additive);
        while (!load.isDone) yield return null;
        Scene final = SceneManager.GetSceneByName("AspirinApplicationChamber");
        Assert.That(final.isLoaded, Is.True);
        Assert.That(SceneManager.GetActiveScene().name,
            Is.EqualTo("IntroductionHub"));

        AspirinTrialController2D controller = null;
        foreach (GameObject sceneRoot in final.GetRootGameObjects())
        {
            controller ??= sceneRoot.GetComponentInChildren<AspirinTrialController2D>(true);
        }
        Assert.That(controller, Is.Not.Null);
        for (int frame = 0; frame < 4; frame++) yield return null;
        Assert.That(dialogue.HasPlayedAutomaticDialogue("mentor_room6_intro_once"),
            Is.False, "Mentor must not introduce a preloaded inactive room.");
        Assert.That(controller.SetStarter(AspirinTrialStarter.SalicylicAcid), Is.False);
        Assert.That(controller.Run(), Is.False);
        Assert.That(controller.State.Starter, Is.EqualTo(AspirinTrialStarter.None),
            "A preloaded room cannot accept trial inputs before entry.");

        AsyncOperation unload = SceneManager.UnloadSceneAsync(final);
        while (!unload.isDone) yield return null;
        yield return new ExitPlayMode();
    }
}
