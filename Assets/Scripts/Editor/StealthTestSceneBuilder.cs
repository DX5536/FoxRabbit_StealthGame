using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > FoxRabbit > Build Stealth Test Scene
/// Creates Assets/Scenes/StealthTestLevel.unity (TestLevel is kept): patrolling guards, a rotating ceiling camera,
/// cover that blocks vision, parkour sections, a goal, and the game over popup (R to restart).
/// </summary>
public static partial class TestSceneBuilder
{
    const string StealthScenePath = "Assets/Scenes/StealthTestLevel.unity";

    static EnemyVisionProfile guardVision, cameraVision, sentryVision;
    static EnemyMovementProfile guardMove, cameraMove, stationMove;

    [MenuItem("Tools/FoxRabbit/Build Stealth Test Scene")]
    public static void BuildStealth()
    {
        BuildScene(StealthScenePath, BuildStealthLevel, AddStealthExtras, new Vector2(-9f, 1f), new Vector2(-7.5f, 1f));
    }

    static void BuildStealthLevel()
    {
        CreateProfiles();

        var level = new GameObject("> Level").transform;
        var enemies = new GameObject("> Enemies").transform;
        Color ground = new Color(0.3f, 0.36f, 0.42f);
        Color platform = new Color(0.45f, 0.52f, 0.58f);
        Color wall = new Color(0.22f, 0.26f, 0.3f);
        Color cover = new Color(0.4f, 0.33f, 0.28f);

        // ===== A: Start (safe) =====
        Solid("Ground_A", level, new Vector2(-2f, -1f), new Vector2(24f, 2f), ground);
        Solid("Wall_Left", level, new Vector2(-12.5f, 6f), new Vector2(1f, 16f), wall);
        Label("Sign_Start", level, new Vector2(-6f, 4.5f),
            "Stay out of the vision cones!\nCover blocks sight. Both characters can be spotted.\nTetra F = stop time (enemies blind & frozen)\nC = put down / pick up a suitcase, Pricilla F in one = teleport");

        // ===== B: Guard patrol under platforms =====
        Solid("Ground_B", level, new Vector2(18f, -1f), new Vector2(16f, 2f), ground);
        Solid("Plat_B1", level, new Vector2(10.5f, 0.8f), new Vector2(2.5f, 1.6f), platform); // box, top 1.6 (hop over or climb)
        Solid("Plat_B2", level, new Vector2(14f, 3.2f), new Vector2(3f, 0.5f), platform);    // top 3.45, 2.95 headroom below
        Solid("Plat_B3", level, new Vector2(18.5f, 3.8f), new Vector2(3f, 0.5f), platform);  // top 4.05
        Solid("Plat_B4", level, new Vector2(23f, 3.2f), new Vector2(3f, 0.5f), platform);    // top 3.45
        Solid("Cover_B", level, new Vector2(12f, 0.9f), new Vector2(0.8f, 1.8f), cover); // low cover, hide behind it
        Label("Sign_B", level, new Vector2(18.5f, 7.2f), "Go over the guard - or stop time and walk past");

        var guard1 = CreateGuard("Guard_1", enemies, new Vector2(19f, 1f), new[] { 13.5f, 24f }, guardVision, -8f);

        // ===== C: Camera hall with pillars =====
        Solid("Ground_C", level, new Vector2(35f, -1f), new Vector2(18f, 2f), ground);
        Solid("Ceiling_C", level, new Vector2(35f, 8.25f), new Vector2(18f, 0.5f), wall);
        Solid("Pillar_C1", level, new Vector2(31.5f, 0.8f), new Vector2(1f, 1.6f), cover);
        Solid("Pillar_C2", level, new Vector2(38.5f, 0.8f), new Vector2(1f, 1.6f), cover);
        Solid("Plat_C", level, new Vector2(35f, 3.6f), new Vector2(2.5f, 0.4f), platform); // shadow right under the camera
        Label("Sign_C", level, new Vector2(35f, 6.5f), "Camera: wait for it to look away.\nThe platform right below it is a safe spot.");
        CreateCamera("SecurityCamera_1", enemies, new Vector2(35f, 7.7f), new List<float> { -50f, -130f }, cameraVision);

        // ===== D: Parkour + sentry on a ledge =====
        // 4.5 gap (sprint jump), pit with two steps back up if you miss
        Solid("Pit_Floor_D", level, new Vector2(46.25f, -6f), new Vector2(4.5f, 2f), ground);
        Solid("Pit_Step_D", level, new Vector2(45f, -3.5f), new Vector2(1.6f, 0.4f), platform);    // top -3.3
        Solid("Pit_Step_D2", level, new Vector2(47.4f, -1.7f), new Vector2(1.4f, 0.4f), platform); // top -1.5
        Solid("Ground_D", level, new Vector2(58.75f, -1f), new Vector2(20.5f, 2f), ground);
        Solid("Tall_Wall_D", level, new Vector2(56f, 1.75f), new Vector2(1.5f, 3.5f), wall);      // top 3.5
        Solid("Step_D1", level, new Vector2(53f, 1.6f), new Vector2(2f, 0.4f), platform);         // top 1.8
        Solid("Ledge_D", level, new Vector2(62f, 4.8f), new Vector2(10f, 0.5f), platform);        // top 5.05, 4.55 headroom below
        Solid("Ledge_Cover_D", level, new Vector2(59.2f, 5.75f), new Vector2(0.6f, 1.4f), cover);
        Label("Sign_D", level, new Vector2(48f, 3f), "Sprint-jump the gap (Shift)");

        CreateGuard("Sentry_Ledge", enemies, new Vector2(64f, 6.05f), new[] { 60.5f, 66f }, sentryVision, -25f);
        Label("Sign_D2", level, new Vector2(61f, 8f), "Climb the wall, or drop under the ledge\nand sneak past the sentry above");

        // ===== E: Station guard (looks left / right) + dozing guard, then the goal =====
        Solid("Ground_E", level, new Vector2(84f, -1f), new Vector2(30f, 2f), ground);
        Solid("Step_E", level, new Vector2(71.5f, 1.6f), new Vector2(1.6f, 0.4f), platform);   // top 1.8
        Solid("Roof_E", level, new Vector2(76f, 3.2f), new Vector2(5f, 0.5f), platform);      // top 3.45, 2.95 headroom: blocks the guard's view of anyone on top
        Label("Sign_E", level, new Vector2(76f, 6.5f), "Standing guard: it looks left and right.\nCross on the roof, drop down when it looks away.");
        CreateStationGuard("StationGuard_E", enemies, new Vector2(76f, 1f), guardVision, -8f, false);

        Label("Sign_E2", level, new Vector2(87f, 5f), "Dozing guard: sneak past while it sleeps (Zzz).\nRed ! = it is about to wake up.");
        CreateDozingGuard("DozingGuard_E", enemies, new Vector2(88f, 1f), guardVision, -8f, false, new Vector2(4f, 6f), new Vector2(2.5f, 3.5f), 7);

        Solid("Wall_Right", level, new Vector2(99.5f, 6f), new Vector2(1f, 16f), wall);
        var goal = new GameObject("Goal");
        goal.transform.SetParent(level);
        goal.transform.position = new Vector2(95f, 1.5f);
        goal.transform.localScale = new Vector3(1.5f, 3f, 1f);
        var goalSr = goal.AddComponent<SpriteRenderer>();
        goalSr.sprite = square;
        goalSr.color = new Color(0.4f, 1f, 0.55f, 0.35f);
        goalSr.sortingOrder = 2;
        goal.AddComponent<BoxCollider2D>().isTrigger = true;
        goal.AddComponent<LevelGoal>();
        Label("Sign_Goal", level, new Vector2(95f, 4f), "EXIT");
    }

    static void AddStealthExtras(Context ctx)
    {
        new GameObject("GameOver_Manager").AddComponent<GameOver_Manager>();
    }

    #region Enemies

    /// <summary>
    /// Enemy root with its drawing on a paper "Visual" child: Assets/Art/{artName}Stand.png and {artName}Action.png
    /// (Action = walking for MovingEnemy, awake for DozingEnemy). Until that art exists, a coloured capsule stands in.
    /// The root sits 1 unit above the feet, like the old capsule guards. top = head height (root-local).
    /// </summary>
    static GameObject CreateEnemyBody(string name, Transform parent, Vector2 pos, string artName, Color placeholder, out SpriteRenderer sr, out float top)
        => CreateEnemyBody(name, parent, pos, Art(artName + "Stand"), Art(artName + "Action"), Color.white, placeholder, out sr, out top);

    /// <summary>Same, with explicit sprites and a tint (e.g. a recoloured Tetra as a stand-in). stand = null: coloured capsule.</summary>
    static GameObject CreateEnemyBody(string name, Transform parent, Vector2 pos, Sprite stand, Sprite action, Color tint, Color placeholder,
        out SpriteRenderer sr, out float top)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;
        if (stand != null) sr = AddPaperVisual(go.transform, stand, action, CharacterHeight, -1f, 90, tint, out _);
        else sr = AddPaperVisual(go.transform, capsule, null, capsule.bounds.size.y, -1f, 90, placeholder, out _);
        top = -1f + (stand != null ? CharacterHeight : capsule.bounds.size.y);
        return go;
    }

    static EnemyVision_Manager AddVision(GameObject go, float top, EnemyVisionProfile vision, float lookAngle)
    {
        var eye = new GameObject("Eye").transform;
        eye.SetParent(go.transform, false);
        eye.localPosition = new Vector3(0f, top * 0.7f, 0f);
        var alert = AlertIcon(go.transform, top + 0.5f);
        var visionComp = go.AddComponent<EnemyVision_Manager>();
        Set(visionComp, "profile", vision);
        Set(visionComp, "eye", eye);
        Set(visionComp, "lookAngle", lookAngle);
        Set(visionComp, "alertIcon", alert);
        return visionComp;
    }

    /// <summary>MovingEnemy: walks between patrol points. Until MovingEnemyStand/Action art exists, a red-tinted Tetra stands in.</summary>
    static GameObject CreateGuard(string name, Transform parent, Vector2 pos, float[] patrolX, EnemyVisionProfile vision, float lookAngle)
    {
        // Helix walks like the players: Stand / Walk swap per step. Red-tinted Tetra if Helix's art is missing.
        Sprite stand = Art("HelixStand"), action = Art("HelixWalk");
        Color tint = Color.white;
        if (stand == null) { stand = Art("TetraStand"); action = Art("TetraWalk"); tint = new Color(1f, 0.45f, 0.45f); }
        var go = CreateEnemyBody(name, parent, pos, stand, action, tint, new Color(0.75f, 0.3f, 0.3f), out var sr, out float top);
        AddVision(go, top, vision, lookAngle);

        var points = new List<Object>();
        for (int i = 0; i < patrolX.Length; i++)
        {
            var p = new GameObject($"{name}_Point_{i}");
            p.transform.SetParent(parent);
            p.transform.position = new Vector2(patrolX[i], pos.y);
            points.Add(p.transform);
        }

        var move = go.AddComponent<EnemyMovement_Manager>();
        Set(move, "movementType", (int)EnemyMovement_Manager.MovementType.Patrol);
        Set(move, "profile", guardMove);
        Set(move, "patrolLookAngle", lookAngle);
        Set(move, "body", sr);
        SetArray(move, "patrolPoints", points.ToArray());
        return go;
    }

    /// <summary>StationEnemy: stands still and turns left / right (paper flip), its cone sweeping with it.</summary>
    static GameObject CreateStationGuard(string name, Transform parent, Vector2 pos, EnemyVisionProfile vision, float lookAngle, bool startRight)
    {
        // Eirene: only a Stand drawing - she never walks or dozes, she just turns (paper flip).
        var go = CreateEnemyBody(name, parent, pos, Art("EireneStand"), null, Color.white, new Color(0.85f, 0.5f, 0.25f), out var sr, out float top);
        AddVision(go, top, vision, startRight ? lookAngle : 180f - lookAngle);
        var move = go.AddComponent<EnemyMovement_Manager>();
        Set(move, "movementType", (int)EnemyMovement_Manager.MovementType.LookAround);
        Set(move, "profile", stationMove);
        Set(move, "patrolLookAngle", lookAngle);
        Set(move, "startFacingRight", startRight);
        Set(move, "body", sr);
        return go;
    }

    /// <summary>
    /// DozingEnemy: stays put, sleeps (no cone, Zzz) and wakes (red ! first) in the rhythm you set.
    /// asleep / awake: this guard's own drawings (e.g. RequiemDoze / RequiemStand); empty = DozingEnemyStand / Action art or a capsule.
    /// </summary>
    static GameObject CreateDozingGuard(string name, Transform parent, Vector2 pos, EnemyVisionProfile vision, float lookAngle, bool startRight,
        Vector2 sleepTime, Vector2 awakeTime, int seed, Sprite asleep = null, Sprite awake = null, bool showZzz = true)
    {
        SpriteRenderer sr;
        float top;
        GameObject go;
        if (awake != null)
        {
            // Sized by the awake (standing) drawing; asleep shows by default, awake = the paper's Action sprite.
            go = CreateEnemyBody(name, parent, pos, awake, null, Color.white, Color.white, out sr, out top);
            var paper = sr.GetComponent<PaperSpriteAnimator>();
            Set(paper, "standSprite", asleep != null ? asleep : awake);
            Set(paper, "actionSprite", awake);
            if (asleep != null) sr.sprite = asleep;
        }
        else go = CreateEnemyBody(name, parent, pos, "DozingEnemy", new Color(0.55f, 0.4f, 0.8f), out sr, out top);
        AddVision(go, top, vision, startRight ? lookAngle : 180f - lookAngle);
        var move = go.AddComponent<EnemyMovement_Manager>();
        Set(move, "movementType", (int)EnemyMovement_Manager.MovementType.Stationary);
        Set(move, "startFacingRight", startRight);
        Set(move, "body", sr);

        var anchor = new GameObject("IconAnchor").transform;
        anchor.SetParent(go.transform, false);
        anchor.localPosition = new Vector3(0f, top + 0.3f, 0f);
        var doze = go.AddComponent<EnemyDoze>();
        Set(doze, "iconAnchor", anchor);
        Set(doze, "paper", sr.GetComponent<PaperSpriteAnimator>());
        Set(doze, "sleepTime", sleepTime);
        Set(doze, "awakeTime", awakeTime);
        Set(doze, "seed", seed);
        Set(doze, "showZzz", showZzz);
        return go;
    }

    static GameObject CreateCamera(string name, Transform parent, Vector2 pos, List<float> angles, EnemyVisionProfile vision)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;
        var mountVisual = new GameObject("Mount");
        mountVisual.transform.SetParent(go.transform, false);
        mountVisual.transform.localScale = new Vector3(0.6f, 0.3f, 1f);
        var mountSr = mountVisual.AddComponent<SpriteRenderer>();
        mountSr.sprite = square;
        mountSr.color = new Color(0.2f, 0.2f, 0.22f);
        mountSr.sortingOrder = 90;

        var head = new GameObject("Head").transform;
        head.SetParent(go.transform, false);
        head.localPosition = new Vector3(0f, -0.2f, 0f);
        var lensGo = new GameObject("Lens");
        lensGo.transform.SetParent(head, false);
        lensGo.transform.localPosition = new Vector3(0.3f, 0f, 0f);
        lensGo.transform.localScale = new Vector3(0.6f, 0.3f, 1f);
        var lensSr = lensGo.AddComponent<SpriteRenderer>();
        lensSr.sprite = square;
        lensSr.color = new Color(0.55f, 0.55f, 0.6f);
        lensSr.sortingOrder = 91;

        var eye = new GameObject("Eye").transform;
        eye.SetParent(head, false);
        eye.localPosition = new Vector3(0.6f, 0f, 0f);

        var alert = AlertIcon(go.transform, 0.6f);

        var visionComp = go.AddComponent<EnemyVision_Manager>();
        Set(visionComp, "profile", vision);
        Set(visionComp, "eye", eye);
        Set(visionComp, "lookAngle", angles[0]);
        Set(visionComp, "alertIcon", alert);

        var move = go.AddComponent<EnemyMovement_Manager>();
        Set(move, "movementType", (int)EnemyMovement_Manager.MovementType.RotateInPlace);
        Set(move, "profile", cameraMove);
        Set(move, "rotatingVisual", head);
        var so = new SerializedObject(move);
        var list = so.FindProperty("lookAngles");
        list.arraySize = angles.Count;
        for (int i = 0; i < angles.Count; i++) list.GetArrayElementAtIndex(i).floatValue = angles[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        head.rotation = Quaternion.Euler(0f, 0f, angles[0]);
        return go;
    }

    static GameObject AlertIcon(Transform parent, float height)
    {
        var go = new GameObject("AlertIcon");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, height, 0f);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = "!";
        tmp.fontSize = 6f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(1f, 0.85f, 0.2f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(1f, 1f);
        tmp.sortingOrder = 95;
        go.SetActive(false);
        return go;
    }

    #endregion

    static void CreateProfiles()
    {
        int obstacles = (1 << groundLayer) | 1; // Ground + Default

        // Starting values only: once an asset exists, your tuning is kept on rebuild.
        guardVision = Profile<EnemyVisionProfile>("Vision_Guard", p =>
            { p.radius = 6f; p.visionAngle = 60f; p.timeToDetect = 0.35f; p.obstacleMask = obstacles; });
        sentryVision = Profile<EnemyVisionProfile>("Vision_Sentry", p =>
            { p.radius = 8f; p.visionAngle = 45f; p.timeToDetect = 0.5f; p.obstacleMask = obstacles; });
        cameraVision = Profile<EnemyVisionProfile>("Vision_Camera", p =>
        {
            p.radius = 8.5f; p.visionAngle = 35f; p.proximityRadius = 0f; p.timeToDetect = 0.2f;
            p.obstacleMask = obstacles; p.idleColor = new Color(0.6f, 0.9f, 1f, 0.18f);
        });
        guardMove = Profile<EnemyMovementProfile>("Movement_Guard", p =>
            { p.moveSpeed = 2f; p.waitDuration = 1.5f; p.turnDuration = 0.3f; p.moveEase = Ease.InOutSine; });
        cameraMove = Profile<EnemyMovementProfile>("Movement_Camera", p =>
            { p.rotateDuration = 1.6f; p.rotateWaitDuration = 1.2f; });
        stationMove = Profile<EnemyMovementProfile>("Movement_Station", p =>
            { p.waitDuration = 2.5f; p.turnDuration = 0.35f; });
    }

    /// <summary>Load the profile asset, or create it with the given starting values.</summary>
    static T Profile<T>(string name, System.Action<T> init = null) where T : ScriptableObject
    {
        string path = $"{AssetFolder}/{name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null) return existing;
        var asset = ScriptableObject.CreateInstance<T>();
        init?.Invoke(asset);
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }
}
