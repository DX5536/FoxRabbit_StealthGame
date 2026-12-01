using System.IO;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Tools > FoxRabbit > Build Test Scene
/// Creates Assets/Scenes/TestLevel.unity with a small test level, both characters fully wired
/// (movement, switching, time stop, portals), Cinemachine follow camera, screen filters and a controls overlay.
/// Placeholder art only - swap sprites afterwards.
/// </summary>
public static partial class TestSceneBuilder
{
    const string ScenePath = "Assets/Scenes/TestLevel.unity";
    internal const string AssetFolder = "Assets/Scenes/TestLevel_Assets";
    const string GroundLayer = "Ground";
    /// <summary>Gameplay camera half-height (units): 10 units tall, so a 1.9-unit character fills about a fifth of the screen.</summary>
    internal const float CameraSize = 5f;

    internal static Sprite square;
    internal static Sprite capsule;
    internal static Sprite greyTile, whiteTile;
    /// <summary>9-slice tiles are drawn at this scale, so their 125 px border is 0.25 units thick at any size (blocks must be at least 0.5).</summary>
    const float TileScale = 0.2f;
    internal static int groundLayer;

    internal class Context
    {
        public Camera camera;
        public CinemachineCamera vcam;
        public TimeStopFilter_Manager filter;
        public GlassBreakFilter glass;
        public PlayerCharacter tetra;
        public PlayerCharacter pricilla;
    }

    [MenuItem("Tools/FoxRabbit/Build Test Scene")]
    public static void Build() => BuildScene(ScenePath, BuildLevel, null, new Vector2(-2f, 1f), new Vector2(-0.8f, 1f));

    internal static void BuildScene(string scenePath, System.Action buildLevel, System.Action<Context> extras, Vector2 tetraPos, Vector2 pricillaPos, bool debugButtons = true)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(scenePath) &&
            !EditorUtility.DisplayDialog("Build Test Scene", $"{scenePath} already exists. Overwrite it?", "Overwrite", "Cancel"))
            return;

        ScreenFilterEditorTools.CreateTagsAndLayer();
        groundLayer = ScreenFilterEditorTools.EnsureLayer(GroundLayer);
        if (groundLayer < 0) return;

        Directory.CreateDirectory(AssetFolder);
        square = CreateSquareSprite();
        greyTile = SlicedTile("Tileset_Grey_9Splice");
        whiteTile = SlicedTile("Tileset_White_9Splice");
        capsule = LoadPackageSprite("Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Capsule.png") ?? square;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- Camera & light ----------
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = CameraSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.2f, 0.27f);
        camGo.transform.position = new Vector3(0, 2, -10);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CinemachineBrain>();
        AddBackground(camGo.transform);
        cam.GetUniversalAdditionalCameraData();

        var lightGo = new GameObject("Global Light 2D");
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1f;

        var vcamGo = new GameObject("CM Follow Camera");
        vcamGo.transform.position = new Vector3(0, 2, -10);
        var vcam = vcamGo.AddComponent<CinemachineCamera>();
        var lens = vcam.Lens;
        lens.OrthographicSize = CameraSize;
        vcam.Lens = lens;
        var composer = vcamGo.AddComponent<CinemachinePositionComposer>();
        composer.CameraDistance = 10f;
        composer.Damping = new Vector3(0.5f, 0.7f, 0f);
        composer.Lookahead.Enabled = true;
        composer.Lookahead.Time = 0.25f;
        composer.Lookahead.Smoothing = 8f;
        composer.Lookahead.IgnoreY = true;
        var comp = composer.Composition;
        comp.ScreenPosition = new Vector2(0f, -0.1f);
        comp.DeadZone.Enabled = true;
        comp.DeadZone.Size = new Vector2(0.1f, 0.15f);
        composer.Composition = comp;

        // ---------- Level ----------
        buildLevel();

        // ---------- Managers ----------
        var managers = new GameObject("> GameManager");
        var filterGo = new GameObject("TimeStopFilter_Manager");
        filterGo.transform.SetParent(managers.transform);
        var filter = filterGo.AddComponent<TimeStopFilter_Manager>();
        Set(filter, "mainCamera", cam);

        var glassGo = new GameObject("GlassBreak");
        glassGo.transform.SetParent(managers.transform);
        var glass = glassGo.AddComponent<GlassBreakFilter>();
        Set(glass, "crackTexture", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/ScreenFilter_2DSprites/GlassBreak_1920x1080px_Shader.png"));
        Set(glass, "directionMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/ScreenFilter_2DSprites/GlassBreak_1920x1080px_Shader_DirectionMap.png"));

        // ---------- Players ----------
        var playerRoot = new GameObject("> Player");
        var portal0 = CreatePortalPrefab("Portal_0", new Color(0.35f, 0.75f, 1f), Art("PricillaPortal_Blue"));
        var portal1 = CreatePortalPrefab("Portal_1", new Color(1f, 0.6f, 0.25f), Art("PricillaPortal_Orange"));

        var tetra = CreateCharacter("Player_Tetra", "Tetra", new Color(0.4f, 0.45f, 1f), tetraPos, playerRoot.transform, out float tetraHalf);
        var pricilla = CreateCharacter("Player_Pricilla", "Pricilla", new Color(0.9f, 0.35f, 0.45f), pricillaPos, playerRoot.transform, out float pricillaHalf);

        // Tetra: hourglass + time stop
        var hourglassSprite = LoadFirstSprite("Assets/UI/Hourglass_350x500.png");
        var hgGo = new GameObject("Hourglass");
        hgGo.transform.SetParent(tetra.transform, false);
        hgGo.transform.localPosition = new Vector3(tetraHalf + 0.3f, 0.7f, 0); // just outside the drawing
        var hgSr = hgGo.AddComponent<SpriteRenderer>();
        hgSr.sprite = hourglassSprite != null ? hourglassSprite : square;
        hgSr.color = new Color(0.75f, 0.85f, 1f, 0.9f);
        hgSr.sortingOrder = 5;
        float hgHeight = hgSr.sprite.bounds.size.y;
        hgGo.transform.localScale = Vector3.one * (0.6f / Mathf.Max(hgHeight, 0.01f));
        var hourglass = hgGo.AddComponent<HourglassFill>();

        var timeStop = tetra.gameObject.AddComponent<TimeStop_Manager>();
        Set(timeStop, "filter", filter);
        Set(timeStop, "hourglass", hourglass);
        Set(timeStop, "cooldownDuration", 6f);
        Set(timeStop, "timeStopDuration", 4f);
        Set(tetra, "ability", timeStop);

        // Pricilla: 2 charge bars + teleport
        var bar0 = CreateBlockSprite("PortalBar_0", pricilla.transform, new Vector2(pricillaHalf + 0.15f, 0.55f), new Vector2(0.12f, 0.45f), new Color(0.35f, 0.75f, 1f), 5);
        var bar1 = CreateBlockSprite("PortalBar_1", pricilla.transform, new Vector2(pricillaHalf + 0.35f, 0.55f), new Vector2(0.12f, 0.45f), new Color(1f, 0.6f, 0.25f), 5);

        var teleport = pricilla.gameObject.AddComponent<Teleportation_Manager>();
        SetArray(teleport, "portalPrefabs", portal0, portal1);
        SetArray(teleport, "chargeBars", bar0, bar1);
        Set(pricilla, "ability", teleport);

        // Controller
        var controller = playerRoot.AddComponent<PlayerController>();
        SetArray(controller, "characters", tetra, pricilla);
        Set(controller, "followCamera", vcam);
        vcam.Follow = tetra.transform;
        vcamGo.transform.position = new Vector3(tetraPos.x, tetraPos.y, -10f);

        // ---------- UI ----------
        BuildUI(glass, filter, debugButtons);

        extras?.Invoke(new Context { camera = cam, vcam = vcam, filter = filter, glass = glass, tetra = tetra, pricilla = pricilla });

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
        AddToBuildSettings(scenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"[TestSceneBuilder] Built {scenePath}. Press Play to test.");
    }

    static void AddToBuildSettings(string path)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, false)); // listed but unticked: test levels never ship
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    #region Level

    static void BuildLevel()
    {
        var level = new GameObject("> Level").transform;
        Color ground = new Color(0.32f, 0.42f, 0.36f);
        Color platform = new Color(0.45f, 0.55f, 0.5f);
        Color wall = new Color(0.25f, 0.3f, 0.33f);

        // Start area
        Solid("Ground_Start", level, new Vector2(4f, -1f), new Vector2(32f, 2f), ground);
        Solid("Wall_Left", level, new Vector2(-12.5f, 5f), new Vector2(1f, 14f), wall);

        // Staircase of platforms (jump test)
        // Rules used for every test level: max step up 1.9 (jump is 2.6), walk-jump gap <= 2.5, 2.5+ headroom under platforms.
        Solid("Platform_1", level, new Vector2(5f, 0.8f), new Vector2(3f, 1.6f), platform);   // box, top 1.6
        Solid("Platform_2", level, new Vector2(9f, 3.2f), new Vector2(3f, 0.5f), platform);   // top 3.45
        Solid("Platform_3", level, new Vector2(13f, 4.8f), new Vector2(3f, 0.5f), platform);  // top 5.05

        // Sprint gap (4.5 units: walking jump ~3.7, sprint jump ~5.5) with a safe pit and steps back up
        Solid("Pit_Floor", level, new Vector2(22.25f, -6f), new Vector2(4.5f, 2f), ground);
        Solid("Pit_Step_1", level, new Vector2(21f, -3.5f), new Vector2(1.6f, 0.5f), platform);   // top -3.25
        Solid("Pit_Step_2", level, new Vector2(23.3f, -1.6f), new Vector2(1.4f, 0.5f), platform); // top -1.35
        Solid("Ground_AfterGap", level, new Vector2(36.25f, -1f), new Vector2(23.5f, 2f), ground);

        // Tall wall + ledge: the long way round, a good spot to test portals as a shortcut back
        Solid("Tall_Wall", level, new Vector2(44f, 2f), new Vector2(2f, 4f), wall);                 // top 4
        Solid("Ledge_Step_1", level, new Vector2(39.5f, 0.8f), new Vector2(2f, 1.6f), platform);    // box, top 1.6
        Solid("Ledge_Step_2", level, new Vector2(42f, 2.8f), new Vector2(1.6f, 0.5f), platform);    // top 3.05
        Solid("Ground_Far", level, new Vector2(54f, -1f), new Vector2(20f, 2f), ground);
        Solid("Wall_Right", level, new Vector2(64.5f, 5f), new Vector2(1f, 14f), wall);

        // Time stop test: moving crushers that freeze while time is stopped
        for (int i = 0; i < 3; i++)
        {
            var crusher = Solid($"TimeStop_Crusher_{i}", level, new Vector2(50f + i * 4f, 4.5f), new Vector2(1.5f, 1.5f), new Color(0.85f, 0.3f, 0.3f));
            var mover = crusher.AddComponent<TimeStopMover>();
            Set(mover, "moveOffset", new Vector2(0f, -4f));
            Set(mover, "period", 1.4f + i * 0.35f);
            var rb = crusher.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        // Signs
        Label("Sign_Jump", level, new Vector2(5f, 6f), "Jump: Space / W");
        Label("Sign_Sprint", level, new Vector2(21f, 3f), "Sprint: Shift\nto clear the gap");
        Label("Sign_Portal", level, new Vector2(38f, 7.5f), "C = put down / pick up a suitcase (Tetra can carry one too)\nPricilla: F in a suitcase = teleport to the other");
        Label("Sign_TimeStop", level, new Vector2(54f, 8f), "Tetra: F = stop time\n(crushers freeze)");
    }

    /// <summary>
    /// Solid level block (ground layer, box collider). Drawn with the 9-slice tiles from Assets/Art:
    /// grey = Tileset_Grey (floors, ceilings, walls) untinted; otherwise Tileset_White tinted with color
    /// (platforms, stairs, cover, traps). Falls back to a plain coloured square if the tiles are missing.
    /// </summary>
    internal static GameObject Solid(string name, Transform parent, Vector2 center, Vector2 size, Color color, bool grey = false)
    {
        var go = new GameObject(name) { layer = groundLayer };
        go.transform.SetParent(parent);
        go.transform.position = center;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 0;
        var box = go.AddComponent<BoxCollider2D>();
        Sprite tile = grey ? greyTile : whiteTile;
        if (tile != null)
        {
            go.transform.localScale = new Vector3(TileScale, TileScale, 1f);
            sr.sprite = tile;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size / TileScale;
            sr.color = grey ? Color.white : color;
            box.size = sr.size;
        }
        else
        {
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            sr.sprite = square;
            sr.color = color;
            box.size = Vector2.one;
        }
        return go;
    }

    /// <summary>
    /// A 9-slice tile from Assets/Art, with its import settings fixed so slicing works:
    ///   - Mesh Type Full Rect (Tight draws scattered pieces).
    ///   - Borders must leave a middle to stretch: borders of exactly half the image (250 of 500 px) leave a zero-wide
    ///     middle and only the four corners draw. Such borders are set to a quarter of the image instead.
    /// </summary>
    static Sprite SlicedTile(string file)
    {
        string path = $"{ArtFolder}/{file}.png";
        if (AssetImporter.GetAtPath(path) is TextureImporter importer)
        {
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            importer.GetSourceTextureWidthAndHeight(out int w, out int h);
            Vector4 b = settings.spriteBorder; // x left, y bottom, z right, w top
            bool noMiddle = b.x + b.z >= w - 1 || b.y + b.w >= h - 1;
            if (settings.spriteMeshType != SpriteMeshType.FullRect || noMiddle)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                if (noMiddle) settings.spriteBorder = new Vector4(w * 0.25f, h * 0.25f, w * 0.25f, h * 0.25f);
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
                Debug.Log($"[TestSceneBuilder] Fixed 9-slice import of {path}: Full Rect mesh{(noMiddle ? ", borders = a quarter of the image" : "")}.");
            }
        }
        return Art(file);
    }

    /// <summary>BG1 fills the camera view and moves with it (child of the camera, drawn behind everything).</summary>
    static void AddBackground(Transform camera)
    {
        var bg = Art("BG1_1920x1080");
        if (bg == null) return;
        var go = new GameObject("Background");
        go.transform.SetParent(camera, false);
        go.transform.localPosition = new Vector3(0f, 0f, 20f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = bg;
        sr.sortingOrder = -1000;
        // Cover the view up to 21:9 (2.4:1) with a little margin, so the edges never show on wide screens either.
        float scale = Mathf.Max(CameraSize * 2f / bg.bounds.size.y, CameraSize * 2f * 2.4f / bg.bounds.size.x) * 1.05f;
        go.transform.localScale = new Vector3(scale, scale, 1f);
    }

    internal static void Label(string name, Transform parent, Vector2 pos, string text)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 3f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 1f, 1f, 0.8f);
        tmp.rectTransform.sizeDelta = new Vector2(10f, 3f);
        tmp.sortingOrder = 1;
    }

    #endregion

    #region Characters & portals

    /// <summary>Character with its Assets/Art/{displayName}Stand / {displayName}Walk drawing (capsule placeholder if missing).
    /// halfWidth = half the visible width, to place side UI (hourglass, portal bars) just outside the drawing.</summary>
    static PlayerCharacter CreateCharacter(string objName, string displayName, Color color, Vector2 pos, Transform parent, out float halfWidth)
    {
        var go = new GameObject(objName) { tag = "Tetra" }; // both excluded from the time stop filter, like your scene
        go.transform.SetParent(parent);
        go.transform.position = pos;

        Sprite stand = Art(displayName + "Stand"), walk = Art(displayName + "Walk");
        Vector2 visible;
        float colHeight;
        SpriteRenderer sr;
        if (stand != null)
        {
            colHeight = CharacterHeight * 0.97f;
            sr = AddPaperVisual(go.transform, stand, walk, CharacterHeight, -colHeight * 0.5f, 100, Color.white, out visible);
        }
        else
        {
            colHeight = capsule.bounds.size.y * 0.98f;
            sr = AddPaperVisual(go.transform, capsule, null, capsule.bounds.size.y, -capsule.bounds.size.y * 0.5f, 100, color, out visible);
        }
        halfWidth = visible.x * 0.5f;

        var character = go.AddComponent<PlayerCharacter>(); // adds Rigidbody2D + CapsuleCollider2D
        Set(character, "body", sr);
        var col = go.GetComponent<CapsuleCollider2D>();
        // Collider hugs the drawing (a bit narrower), so the art only overhangs a door or wall by a thin margin.
        col.size = new Vector2(visible.x * ColliderWidthShare, colHeight);
        col.offset = Vector2.zero;
        col.direction = CapsuleDirection2D.Vertical;
        Bounds b = new Bounds(Vector3.zero, new Vector3(visible.x, CharacterHeight, 0f));
        var rb = go.GetComponent<Rigidbody2D>();
        rb.gravityScale = 3f;

        character.characterName = displayName;
        Set(character, "groundLayers", (LayerMask)(1 << groundLayer));
        Set(character, "jumpHeight", 2.6f);

        // Selection arrow
        var arrow = new GameObject("SelectionIndicator");
        arrow.transform.SetParent(go.transform, false);
        arrow.transform.localPosition = new Vector3(0f, b.max.y + 0.45f, 0f);
        var diamond = new GameObject("Diamond");
        diamond.transform.SetParent(arrow.transform, false);
        diamond.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        diamond.transform.localScale = new Vector3(0.25f, 0.25f, 1f);
        var arrowSr = diamond.AddComponent<SpriteRenderer>();
        arrowSr.sprite = square;
        arrowSr.color = Color.Lerp(color, Color.white, 0.4f);
        arrowSr.sortingOrder = 6;
        Set(character, "selectionIndicator", arrow.transform);
        return character;
    }

    /// <summary>Portal prefab with Pricilla's portal drawing (capsule placeholder if missing).
    /// The portal is placed half a unit above the feet (Teleportation_Manager.placeOffset), so its drawing starts 0.5 below the pivot.</summary>
    static GameObject CreatePortalPrefab(string name, Color color, Sprite art)
    {
        const float portalHeight = CharacterHeight * 0.75f, feetY = -0.5f; // about 3/4 of Pricilla
        var go = new GameObject(name);
        float top;
        if (art != null)
        {
            AddPaperVisual(go.transform, art, null, portalHeight, feetY, 50, Color.white, out _);
            Object.DestroyImmediate(go.GetComponentInChildren<PaperSpriteAnimator>()); // portals don't walk
            top = feetY + portalHeight;
        }
        else
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = capsule;
            sr.color = new Color(color.r, color.g, color.b, 0.75f);
            sr.sortingOrder = 50;
            top = sr.sprite.bounds.max.y;
        }
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1.2f, 2f);  // about a character, standing in the portal
        box.offset = new Vector2(0f, feetY + 1f);
        var portal = go.AddComponent<Portal>();
        portal.exitOffset = Vector2.zero;

        portal.teleportPrompt = PromptText("Prompt_Teleport", go.transform, new Vector2(-0.35f, top + 0.4f), "[F]");
        portal.recallPrompt = PromptText("Prompt_PickUp", go.transform, new Vector2(0.35f, top + 0.4f), "[C]");

        string path = $"{AssetFolder}/{name}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject PromptText(string name, Transform parent, Vector2 pos, string text)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 3f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(1f, 0.6f);
        tmp.sortingOrder = 60;
        go.SetActive(false);
        return go;
    }

    static SpriteRenderer CreateBlockSprite(string name, Transform parent, Vector2 localPos, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = square;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    #endregion

    #region UI

    /// <summary>debugButtons: the Glass Break / Filter test buttons (off for shippable levels).</summary>
    static void BuildUI(GlassBreakFilter glass, TimeStopFilter_Manager filter, bool debugButtons)
    {
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        var canvasGo = new GameObject("UI_Canvas (Overlay - not filtered)");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGo.AddComponent<GraphicRaycaster>();

        var help = new GameObject("Controls");
        help.transform.SetParent(canvasGo.transform, false);
        var text = help.AddComponent<TextMeshProUGUI>();
        text.text = "<b>Controls</b>\nA/D move   Space jump   Shift sprint\nTab switch   F ability   E interact   C suitcase\nEsc pause / restart from checkpoint";
        text.fontSize = 28;
        text.color = new Color(1, 1, 1, 0.85f);
        var rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(30, -30);
        rt.sizeDelta = new Vector2(700, 140);

        // Speedrun timer (top right), shown only when Options > Timer is on.
        var timerGo = new GameObject("SpeedrunTimer", typeof(RectTransform));
        timerGo.transform.SetParent(canvasGo.transform, false);
        var timerRt = (RectTransform)timerGo.transform;
        timerRt.anchorMin = Vector2.zero; timerRt.anchorMax = Vector2.one; timerRt.offsetMin = timerRt.offsetMax = Vector2.zero;
        var time = new GameObject("Time").AddComponent<TextMeshProUGUI>();
        time.transform.SetParent(timerGo.transform, false);
        time.rectTransform.anchorMin = time.rectTransform.anchorMax = time.rectTransform.pivot = new Vector2(1f, 1f);
        time.rectTransform.anchoredPosition = new Vector2(-30, -26);
        time.rectTransform.sizeDelta = new Vector2(320, 64);
        time.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/Quicksand-Bold SDF.asset") ?? time.font;
        time.fontSize = 44; time.alignment = TextAlignmentOptions.TopRight; time.color = new Color(1, 1, 1, 0.9f);
        time.text = "00:00.00"; time.raycastTarget = false;
        time.gameObject.SetActive(false);
        Set(timerGo.AddComponent<SpeedrunTimer>(), "label", time);

        if (!debugButtons) return;
        CreateButton(canvasGo.transform, "DEBUG_GlassBreak", "Glass Break (2s)", new Vector2(-30, -30), b =>
            UnityEventTools.AddFloatPersistentListener(b.onClick, glass.BreakFor, 2f));
        CreateButton(canvasGo.transform, "DEBUG_TimeStopFilter", "Filter Only (3s)", new Vector2(-30, -110), b =>
            UnityEventTools.AddFloatPersistentListener(b.onClick, filter.ActivateFor, 3f));
    }

    static void CreateButton(Transform parent, string name, string label, Vector2 pos, System.Action<Button> wire)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(1, 1, 1, 0.9f);
        var button = go.AddComponent<Button>();
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(280, 60);

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 26;
        tmp.color = Color.black;
        tmp.alignment = TextAlignmentOptions.Center;
        var trt = tmp.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;

        wire(button);
    }

    #endregion

    #region Helpers

    static Sprite CreateSquareSprite()
    {
        string path = $"{AssetFolder}/WhiteSquare.png";
        if (!File.Exists(path))
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 4;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite LoadPackageSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    internal static Sprite LoadFirstSprite(string path)
    {
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
            if (obj is Sprite s) return s;
        return null;
    }

    internal static void Set(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null)
        {
            Debug.LogWarning($"[TestSceneBuilder] Field '{field}' not found on {target.GetType().Name}.");
            return;
        }

        switch (value)
        {
            case Object o: prop.objectReferenceValue = o; break;
            case float f: prop.floatValue = f; break;
            case int i when prop.propertyType == SerializedPropertyType.Enum: prop.enumValueIndex = i; break;
            case int i: prop.intValue = i; break;
            case Color col: prop.colorValue = col; break;
            case bool b: prop.boolValue = b; break;
            case string str: prop.stringValue = str; break;
            case Vector2 v: prop.vector2Value = v; break;
            case LayerMask m: prop.intValue = m.value; break;
            default: Debug.LogWarning($"[TestSceneBuilder] Unsupported type for '{field}'."); break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void SetArray(Object target, string field, params Object[] values)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null || !prop.isArray)
        {
            Debug.LogWarning($"[TestSceneBuilder] Array '{field}' not found on {target.GetType().Name}.");
            return;
        }
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    #endregion
}
