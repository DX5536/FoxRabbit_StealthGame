using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Both characters reach the goal: the iris closes, 02_Ending loads, the iris opens, and only then does the present drop.
/// </summary>
public class EndingTransitionTests
{
    bool runInBackground;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        if (EditorSceneManager.GetActiveScene().isDirty) Assert.Inconclusive("Save the open scene first.");
        runInBackground = PlayerSettings.runInBackground;
        PlayerSettings.runInBackground = true;
        EditorSceneManager.OpenScene("Assets/Scenes/01_GameLevel.unity");
        yield return new EnterPlayMode();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Checkpoint.Clear();
        if (Application.isPlaying) yield return new ExitPlayMode();
        PlayerSettings.runInBackground = runInBackground;
    }

    [UnityTest]
    public IEnumerator Goal_IrisToEnding_PresentDropsAfterwards()
    {
        yield return null;
        var goal = Object.FindFirstObjectByType<LevelGoal>();
        foreach (var c in PlayerController.Instance.Characters) c.TeleportTo(goal.transform.position);
        for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
        Assert.IsTrue(SceneLoader.Busy, "Reaching the goal with both did not start the transition.");

        yield return new WaitForSecondsRealtime(0.5f);
        float waited = 0f;
        while (SceneManager.GetActiveScene().name != "02_Ending" && waited < 5f) { waited += Time.unscaledDeltaTime; yield return null; }
        Assert.AreEqual("02_Ending", SceneManager.GetActiveScene().name);

        var present = GameObject.Find("EndingPresent").GetComponent<Renderer>();
        yield return null;
        Assert.IsFalse(present.enabled, "The present showed before the iris opened.");
        yield return new WaitForSecondsRealtime(0.5f);
        while (SceneLoader.Busy) yield return null;
        yield return null;
        Assert.IsTrue(present.enabled, "The present stayed hidden after the iris opened.");
        yield return new WaitForSecondsRealtime(3.5f);
        Assert.Less(present.transform.position.y, -4f, "The present did not land on the desk.");
    }
}
