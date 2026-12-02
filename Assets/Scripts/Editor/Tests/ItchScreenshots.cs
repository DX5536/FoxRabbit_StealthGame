using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Store-page screenshots (1920x1080, Game view must be set to Full HD). Not a real test: [Explicit], run it by hand from
/// the Test Runner. Plays menu intro, Options, Credits glass, then a few gameplay moments; never the ending.
/// Files land in ItchScreenshots/ next to Assets.
/// </summary>
[Explicit("Takes store screenshots; run by hand.")]
public class ItchScreenshots
{
    bool runInBackground;
    static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "../ItchScreenshots"));

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        if (EditorSceneManager.GetActiveScene().isDirty) Assert.Inconclusive("Save the open scene first.");
        runInBackground = PlayerSettings.runInBackground;
        PlayerSettings.runInBackground = true;
        Directory.CreateDirectory(Folder);
        EditorSceneManager.OpenScene("Assets/Scenes/00_Menu.unity");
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
    public IEnumerator TakeScreenshots()
    {
        // --- Main menu --- (warm up first: the editor can stall before the first frames are drawn)
        int start = Time.frameCount;
        while (Time.frameCount < start + 20) yield return null;
        yield return Wait(1.1f);                       // art slammed in, petals pouring, letter mid-air
        yield return Shot("01_menu_intro");
        yield return Wait(4.5f);                       // letter landed, petals drifting
        yield return Shot("02_menu");

        // Like a player: peel the heart sticker off, the letter opens and shows Start / Option / Credits.
        var sticker = Object.FindFirstObjectByType<StickerPeelManager>();
        var stickerRt = (RectTransform)sticker.transform;
        Vector2 release = RectTransformUtility.WorldToScreenPoint(null, stickerRt.position) + new Vector2(220f, 160f);
        typeof(StickerPeelManager).GetMethod("FinishPeel", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(sticker, new object[] { release });
        yield return Wait(3f);
        yield return Shot("03_letter_open");

        var menu = Object.FindFirstObjectByType<MenuController>();
        menu.OpenOptions();
        yield return Wait(1.6f); // claws rake in one by one, then the panel jolts
        yield return Shot("04_options");

        menu.ShowMain();
        yield return Wait(1.6f);
        menu.OpenCredits();
        yield return Wait(1.8f);
        yield return Shot("05_credits_glass");

        // --- Gameplay (guards can't end the run while posing) ---
        SceneManager.LoadScene("Assets/Scenes/02_GameLevel.unity");
        yield return Wait(0.5f);
        foreach (var v in Object.FindObjectsByType<EnemyVision_Manager>(FindObjectsSortMode.None))
            typeof(EnemyVision_Manager).GetField("triggerGameOver", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(v, false);
        var help = GameObject.Find("Controls"); // keyboard help text: clutter on a store page
        if (help != null) help.SetActive(false);
        var chars = PlayerController.Instance.Characters;
        PlayerCharacter tetra = chars[0], pricilla = chars[1];

        // Section 2: hiding on the platforms above Helix's patrol.
        tetra.TeleportTo(new Vector2(59.5f, 4.4f));     // right above Helix: her cone sweeps underneath
        pricilla.TeleportTo(new Vector2(54.5f, 4.2f));
        yield return Wait(2.5f);
        yield return Shot("06_stealth_platforms");

        // Tetra stops time: the screen filter kicks in, guards freeze.
        var timeStop = tetra.GetComponent<TimeStop_Manager>();
        timeStop.RefillInstant();
        yield return null;
        timeStop.Trigger();
        yield return Wait(0.7f);
        yield return Shot("07_time_stop");
        yield return Wait(5f);

        // Section 3: crossing Eirene's roof while she looks around.
        tetra.TeleportTo(new Vector2(118.5f, 4.45f));
        pricilla.TeleportTo(new Vector2(113f, 4.2f));
        yield return Wait(2.5f);
        yield return Shot("08_rooftop");

        // Pricilla in control: one suitcase on Eirene's roof, one on the far side, ready to teleport.
        var suitcases = pricilla.GetComponent<Teleportation_Manager>();
        tetra.TeleportTo(new Vector2(113f, 4.2f));
        pricilla.TeleportTo(new Vector2(117.5f, 4.45f));
        yield return Wait(0.3f);
        suitcases.UseSuitcase(pricilla);
        pricilla.TeleportTo(new Vector2(125.5f, 1f));
        yield return Wait(0.3f);
        suitcases.UseSuitcase(pricilla);
        PlayerController.Instance.Select(pricilla);
        yield return Wait(2.5f);
        yield return Shot("09_pricilla_suitcases");
        PlayerController.Instance.Select(tetra);

        // Section 4: the pink 1-second door and the vault.
        tetra.TeleportTo(new Vector2(172f, 5.8f));      // on the shelf at the pink door
        pricilla.TeleportTo(new Vector2(169.6f, 4.2f));
        yield return Wait(2.5f);
        yield return Shot("10_teamwork_vault");

        // The pause menu sliding in over the level.
        Object.FindFirstObjectByType<PauseMenu>().Pause();
        yield return new WaitForSecondsRealtime(0.9f); // the game clock is frozen while paused
        yield return Shot("11_pause_menu");
        Object.FindFirstObjectByType<PauseMenu>().Resume();
    }

    static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }

    // World first (main camera), then the overlay UI on its own transparent layer, composited on top - the same order
    // the game draws them. Doesn't depend on the Game view being drawn, so it works with the editor in the background.
    internal static IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        const int W = 1920, H = 1080;
        var world = Render(Camera.main, W, H, false);

        var overlays = new System.Collections.Generic.List<Canvas>();
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.isActiveAndEnabled) overlays.Add(c);
        overlays.Sort((x, y) => x.sortingOrder.CompareTo(y.sortingOrder));
        var uiCamGo = new GameObject("ShotUICamera");
        uiCamGo.transform.position = new Vector3(100000f, 100000f, -10f); // far from the level: sees only the UI
        var uiCam = uiCamGo.AddComponent<Camera>();
        uiCam.orthographic = true;
        uiCam.clearFlags = CameraClearFlags.SolidColor;
        uiCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        for (int i = 0; i < overlays.Count; i++)
        {
            overlays[i].renderMode = RenderMode.ScreenSpaceCamera;
            overlays[i].worldCamera = uiCam;
            overlays[i].planeDistance = 1f + (overlays.Count - i) * 0.01f; // later = closer = on top
        }
        var ui = Render(uiCam, W, H, true);
        foreach (var c in overlays) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.worldCamera = null; }
        Object.Destroy(uiCamGo);

        // UI blending leaves alpha = a*a in the target, so sqrt gives back the coverage.
        var w = world.GetPixels(); var u = ui.GetPixels();
        for (int i = 0; i < w.Length; i++)
        {
            float a = Mathf.Sqrt(Mathf.Clamp01(u[i].a));
            w[i] = new Color(u[i].r + w[i].r * (1f - a), u[i].g + w[i].g * (1f - a), u[i].b + w[i].b * (1f - a), 1f);
        }
        world.SetPixels(w);
        world.Apply();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), world.EncodeToPNG());
        Object.Destroy(world);
        Object.Destroy(ui);
    }

    static Texture2D Render(Camera cam, int w, int h, bool alpha)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var oldTarget = cam.targetTexture;
        cam.targetTexture = rt;
        cam.aspect = (float)w / h;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = oldTarget;
        cam.ResetAspect();
        rt.Release();
        Object.Destroy(rt);
        return tex;
    }
}
