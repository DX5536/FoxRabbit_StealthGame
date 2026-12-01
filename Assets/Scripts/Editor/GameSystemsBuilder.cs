using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Adds SoundManager (with gameplay sounds wired) and the Pause menu to a built level. (The Yarn intro is gone: a comic replaces it.)</summary>
public static partial class TestSceneBuilder
{
    internal static void AddGameSystems(Context ctx)
    {
        var sound = AddSoundManager("bgm_game");
        WireSounds(sound, ctx);
        BuildPauseMenu();
    }

    static void WireSounds(SoundManager sound, Context ctx)
    {
        var play = new UnityAction<string>(sound.PlaySFX);
        void Hook(UnityEventBase e, string soundName)
        {
            if (e == null) { Debug.LogWarning($"[TestSceneBuilder] Event for '{soundName}' is null, sound not wired."); return; }
            UnityEventTools.AddStringPersistentListener(e, play, soundName);
        }

        foreach (var c in new[] { ctx.tetra, ctx.pricilla })
        {
            Hook(c.onJump, "jump");
            Hook(c.onSelected, "switch");
        }
        if (ctx.tetra.TryGetComponent(out TimeStop_Manager timeStop))
        {
            Hook(timeStop.onTimeStopStarted, "ability_timestop");
            Hook(timeStop.onReady, "timestop_ready");
        }
        if (ctx.pricilla.TryGetComponent(out Teleportation_Manager teleport))
        {
            Hook(teleport.onAbilityUsed, "portal");
            Hook(teleport.onTeleported, "teleport");
        }
        foreach (var door in Object.FindObjectsByType<DoorBase>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Hook(door.onOpen, "door_open");
            Hook(door.onClose, "door_close");
        }
        foreach (var console in Object.FindObjectsByType<SecurityConsole>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Hook(console.onInteract, "console");
        foreach (var vision in Object.FindObjectsByType<EnemyVision_Manager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Hook(vision.onPlayerSpotted, "spotted");
        foreach (var cp in Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Hook(cp.onActivated, "checkpoint");
            PrefabUtility.RecordPrefabInstancePropertyModifications(cp);
        }
        foreach (var goal in Object.FindObjectsByType<LevelGoal>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Hook(goal.onReached, "level_complete"); // the goal now loads the ending directly, so the popup's sound never plays
        var gameOver = Object.FindFirstObjectByType<GameOver_Manager>();
        if (gameOver != null)
        {
            Hook(gameOver.onCaught, "caught");
            Hook(gameOver.onLevelComplete, "level_complete");
        }
    }

    static void BuildPauseMenu()
    {
        var canvas = UICanvas("Pause_Canvas", 500).transform;
        var pause = canvas.gameObject.AddComponent<PauseMenu>();
        // Slightly dark full-screen layer over the game, two buttons in the middle.
        var panel = UIPanel("PausePanel", canvas, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.55f));
        Stretch(panel.rectTransform);
        UIButton("Resume", panel.transform, "Resume", new Vector2(0, 50), new Vector2(360, 80), pause.Resume);
        UIButton("Restart", panel.transform, "Restart", new Vector2(0, -50), new Vector2(360, 80), pause.Restart);

        // Exit to menu: icon button in the top-left corner.
        var exitRt = UIRect("ExitToMenu", panel.transform, new Vector2(80f, -80f), new Vector2(100f, 100f));
        exitRt.anchorMin = exitRt.anchorMax = new Vector2(0f, 1f);
        var exitImg = exitRt.gameObject.AddComponent<Image>();
        exitImg.sprite = LoadFirstSprite("Assets/Art/UI_Asset/ExitGame.png");
        exitImg.preserveAspect = true;
        var exitButton = exitRt.gameObject.AddComponent<Button>();
        UnityEventTools.AddPersistentListener(exitButton.onClick, pause.AskExit);

        // "Are you sure?" prompt. The dark full-screen backing blocks clicks on the buttons behind it.
        var confirm = UIPanel("ExitConfirm", panel.transform, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.45f));
        Stretch(confirm.rectTransform);
        var box = UIPanel("Box", confirm.transform, Vector2.zero, new Vector2(560, 260), PanelColor);
        UIText("Question", box.transform, "Exit to the main menu?\n<size=70%>Progress in this level is lost.</size>", new Vector2(0, 55), new Vector2(500, 110), 36);
        UIButton("Exit", box.transform, "Exit", new Vector2(-120, -70), new Vector2(200, 70), pause.MainMenu);
        UIButton("Cancel", box.transform, "Cancel", new Vector2(120, -70), new Vector2(200, 70), pause.CancelExit);

        Set(pause, "pausePanel", panel.gameObject);
        Set(pause, "exitConfirm", confirm.gameObject);
    }
}
