using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>Menu Start Game -> intro comic: panels appear in reading order, then Start Game loads the level.</summary>
public class IntroComicTests
{
    bool runInBackground;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        if (EditorSceneManager.GetActiveScene().isDirty) Assert.Inconclusive("Save the open scene first.");
        runInBackground = PlayerSettings.runInBackground;
        PlayerSettings.runInBackground = true;
        EditorSceneManager.OpenScene("Assets/Scenes/00_Menu.unity");
        yield return new EnterPlayMode();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
        PlayerSettings.runInBackground = runInBackground;
    }

    [UnityTest]
    public IEnumerator Menu_Intro_Level()
    {
        yield return null;
        Object.FindFirstObjectByType<MenuController>().StartGame();
        yield return WaitForScene("01_Intro");

        var panels = new GameObject[3];
        var stage = GameObject.Find("Stage").transform; // panels start hidden, so find them through their parent
        for (int i = 0; i < 3; i++) panels[i] = stage.Find("Panel_" + i).gameObject;
        var start = GameObject.Find("StartGame_Button").GetComponent<CanvasGroup>();
        Assert.IsFalse(start.interactable, "Start Game is usable before the comic has played.");

        // Panels appear one after another, never out of order.
        float t = 0f;
        while (!start.interactable && t < 12f)
        {
            for (int i = 1; i < 3; i++)
                if (panels[i].activeSelf) Assert.IsTrue(panels[i - 1].activeSelf, $"Panel {i} showed before panel {i - 1}.");
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        Assert.IsTrue(start.interactable, "Start Game never became usable.");
        foreach (var p in panels) Assert.IsTrue(p.activeSelf);
        yield return new WaitForSecondsRealtime(0.6f);
        yield return ItchScreenshots.Shot("00_intro_comic"); // also a store screenshot

        start.GetComponent<Button>().onClick.Invoke();
        yield return WaitForScene("02_GameLevel");
    }

    static IEnumerator WaitForScene(string name)
    {
        float t = 0f;
        while (SceneManager.GetActiveScene().name != name && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
        Assert.AreEqual(name, SceneManager.GetActiveScene().name);
    }
}
