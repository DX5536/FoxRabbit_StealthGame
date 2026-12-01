using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// The level's teamwork rules, checked in the real 02_GameLevel: one character alone must not save a checkpoint
/// or finish the level. (Window > General > Test Runner > EditMode; it enters Play mode by itself.)
/// </summary>
public class CoopRulesTests
{
    const string LevelPath = "Assets/Scenes/02_GameLevel.unity";
    bool runInBackground;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        if (EditorSceneManager.GetActiveScene().isDirty) Assert.Inconclusive("Save the open scene first.");
        // Play mode freezes while the editor is unfocused (e.g. tests started from a script); keep it running.
        runInBackground = PlayerSettings.runInBackground;
        PlayerSettings.runInBackground = true;
        EditorSceneManager.OpenScene(LevelPath);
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
    public IEnumerator OneCharacterAlone_DoesNotSaveCheckpointOrFinish()
    {
        yield return Physics(3); // let Start() run
        Checkpoint.Clear();
        var characters = PlayerController.Instance.Characters;
        PlayerCharacter tetra = characters[0], pricilla = characters[1];
        // The checkpoint on the first vault: only reachable with the suitcase hand-off.
        var vaultCheckpoint = Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None)
            .OrderBy(c => Vector2.Distance(c.transform.position, new Vector2(181f, 6.6f))).First();
        int frameBefore = Time.frameCount;

        tetra.TeleportTo((Vector2)vaultCheckpoint.transform.position + Vector2.up);
        yield return Physics(10);
        Assert.Greater(Time.frameCount, frameBefore, "The game did not run (frames stuck), so nothing was tested.");
        Assert.IsFalse(Checkpoint.TryGetSpawns(out _), "Tetra alone saved the checkpoint.");

        pricilla.TeleportTo((Vector2)vaultCheckpoint.transform.position + Vector2.up);
        yield return Physics(10);
        Assert.IsTrue(Checkpoint.TryGetSpawns(out _), "Both characters reached the checkpoint but it did not save.");

        var goal = Object.FindFirstObjectByType<LevelGoal>();
        tetra.TeleportTo(goal.transform.position);
        yield return Physics(10);
        yield return new WaitForSecondsRealtime(1f); // longer than the scene fade
        Assert.AreEqual(LevelPath, SceneManager.GetActiveScene().path, "Tetra alone finished the level.");
    }

    static IEnumerator Physics(int steps)
    {
        for (int i = 0; i < steps; i++) yield return new WaitForFixedUpdate();
    }
}
