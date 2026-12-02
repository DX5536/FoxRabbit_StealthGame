using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > FoxRabbit > Build Full Test Scene
/// Creates Assets/Scenes/02_GameLevel.unity: the shippable playtest level (x 0-301), both characters must reach the exit.
/// Each stage introduces one idea, then a harder use of it:
///   1  Tutorial, no enemies: Tetra (lower floor) and Pricilla (upper floor) start apart. Round 1: switches that open
///      the OTHER lane's grey door. Round 2: each lane's ability alone - Tetra's time stop past a 1s door, Pricilla's
///      suitcase teleport past a 1.2s door. They meet at Checkpoint 1.
///   2  Helix: one walker with platforms above her; a longer walk with a hiding closet; the orange terminal sits
///      before Helix, its door after her - one waits at the door, the other stops time or teleports. CP 2
///   3  Eirene: cross on her roof; then one in the open - Tetra stops time and both run past. CP 3
///   4  Teamwork vault: 1-second pink door only Tetra gets through; she carries Pricilla's suitcase up. CP 4
///   5  Requiem dozing on the platforms above Helix's walk; Helix patrols up to the green door. CP 5
///   6  Finale: Eirene guards the purple terminal (one time stop for her and the 1s door), second vault, CP 6,
///      lime terminal in front of the dozing Requiem with its door behind her, exit.
/// Layout rules (checked against the real jump, feet rise ~2.5): step up 1.2 - 1.8, gaps 0.5 - 2.5, headroom 2.5+;
/// vaults (top 6.6) are out of jumping reach from everything except their shelves.
/// </summary>
public static partial class TestSceneBuilder
{
    const string FullScenePath = "Assets/Scenes/02_GameLevel.unity";
    const float CeilingBottom = 9.8f;

    [MenuItem("Tools/FoxRabbit/Build Full Test Scene")]
    public static void BuildFull()
    {
        // Tetra on the lower floor, Pricilla on the upper floor: apart at the start, together from Checkpoint 1.
        BuildScene(FullScenePath, BuildFullLevel, AddFullExtras, new Vector2(3f, 1f), new Vector2(3f, 6f), debugButtons: false);
    }

    static void BuildFullLevel()
    {
        CreateProfiles();
        doorProfile = Profile<DoorProfile>("Door_Default", p => p.openTime = 5f);
        var oneSecond = Profile<DoorProfile>("Door_OneSecond", p => { p.openTime = 1f; p.warningTime = 0.5f; });
        // Pricilla's suitcase lesson: long enough to teleport back (~0.6s), too short to run the 16 units (~2s).
        var suitcaseDoor = Profile<DoorProfile>("Door_Suitcase", p => { p.openTime = 1.2f; p.warningTime = 0.5f; });

        var level = new GameObject("> Level").transform;
        var doors = new GameObject("> Doors & Switches").transform;
        var enemies = new GameObject("> Enemies").transform;
        var checkpoints = new GameObject("> Checkpoints").transform;
        Color step = new Color(0.62f, 0.72f, 0.8f);     // platforms / stairs (white tile tint)
        Color cover = new Color(0.75f, 0.62f, 0.5f);    // boxes
        Color grey = Color.white;                       // grey tiles ignore the tint

        // ===== Shell (grey tiles): floor top y = 0, ceiling bottom y = 9.8, level x -1 to 301 =====
        Solid("Ceiling", level, new Vector2(150f, CeilingBottom + 0.25f), new Vector2(303f, 0.5f), grey, true);
        Solid("Wall_Left", level, new Vector2(-1f, 4.5f), new Vector2(1f, 12f), grey, true);
        Solid("Wall_Right", level, new Vector2(301.5f, 4.5f), new Vector2(1f, 12f), grey, true);
        Solid("Ground_A", level, new Vector2(4f, -1f), new Vector2(10f, 2f), grey, true);             // x -1 to 9
        Solid("Pit1_Floor", level, new Vector2(10.25f, -2.6f), new Vector2(2.5f, 2f), grey, true);    // x 9-11.5, floor -1.6
        Solid("Ground_B", level, new Vector2(21.25f, -1f), new Vector2(19.5f, 2f), grey, true);       // x 11.5 to 31
        Solid("Pit2_Floor", level, new Vector2(32.25f, -2.6f), new Vector2(2.5f, 2f), grey, true);    // x 31-33.5, floor -1.6
        Solid("Ground_C", level, new Vector2(167.25f, -1f), new Vector2(267.5f, 2f), grey, true);     // x 33.5 to 301
        FloorSurface(level, -0.5f, 9f, 0f);
        FloorSurface(level, 11.5f, 31f, 0f);
        FloorSurface(level, 33.5f, 301f, 0f);

        // =====================================================================================
        // STAGE 1 (x 0-45): tutorial, no enemies. Two lanes; each switch opens the OTHER lane's grey door.
        // Tetra: lower floor (headroom 4.5). Pricilla: upper floor (top 5). They meet at Checkpoint 1.
        // =====================================================================================
        Solid("Floor_Upper", level, new Vector2(20.25f, 4.75f), new Vector2(42.5f, 0.5f), grey, true); // x -1 to 41.5, top 5
        FloorSurface(level, -0.5f, 41.5f, 5f);

        var upper1 = CreateRemoteDoor("RemoteDoor_U1", "Pricilla's Door 1", doors, new Vector2(18f, 5f), SecurityDoor_Manager.DoorType.Toggle, doorProfile);
        var lower1 = CreateRemoteDoor("RemoteDoor_L1", "Tetra's Door 1", doors, new Vector2(20f, 0f), SecurityDoor_Manager.DoorType.Toggle, doorProfile);
        // Round 2: each lane's own ability. Time-gated doors far from their terminals, no enemies.
        var upper2 = CreateRemoteDoor("TimedDoor_U2", "Pricilla's Practice Door", doors, new Vector2(38f, 5f), SecurityDoor_Manager.DoorType.Timed, suitcaseDoor, TerminalTint(0));
        var lower2 = CreateRemoteDoor("TimedDoor_L2", "Tetra's Practice Door", doors, new Vector2(38f, 0f), SecurityDoor_Manager.DoorType.Timed, oneSecond, TerminalTint(3));

        // Lower lane (Tetra)
        Label("Sign_Tetra", level, new Vector2(4f, 3.3f), "TETRA\nA/D move   Space jump   Tab switch to Pricilla");
        Solid("Box_L1", level, new Vector2(6.75f, 0.7f), new Vector2(1.5f, 1.4f), cover);              // x 6-7.5, top 1.4
        Label("Sign_Pit", level, new Vector2(10.25f, 2.2f), "Fell in? Jump back out.");
        CreateSwitch("Switch_L1", "Switch (Pricilla's door 1)", doors, new Vector2(14f, 0f), upper1);
        CreateSimpleDoor("Door_L1", doors, 16f);
        WallSegment(level, 16f, 3f, 4.5f);
        WallSegment(level, 20f, 3f, 4.5f);
        Label("Sign_Switch", level, new Vector2(15f, 3.9f), "[E] the switch opens Pricilla's grey door. Hold Shift to see the wire.");
        // Round 2 (Tetra): the door shuts 1s after its terminal, 14.5 units away (~1.9s sprint + box + pit) - only time stop works.
        CreateTerminal("Terminal_L2", "Tetra's Practice Terminal", doors, new Vector2(23.5f, 0f), 3, out _, lower2);
        Solid("Box_L3", level, new Vector2(28f, 0.9f), new Vector2(2f, 1.8f), cover);                  // x 27-29, top 1.8
        WallSegment(level, 38f, 3f, 4.5f);
        Label("Sign_TimeStop", level, new Vector2(31f, 3.6f), "This door shuts 1s after its terminal - too far to run.\n[F] stops time: the door's clock pauses. Press E, then F, then run!");

        // Upper lane (Pricilla)
        Label("Sign_Pricilla", level, new Vector2(4f, 8.3f), "PRICILLA\nTab switch to Tetra");
        Solid("Box_U1", level, new Vector2(7.75f, 5.75f), new Vector2(1.5f, 1.5f), cover);             // x 7-8.5, top 6.5
        CreateSimpleDoor("Door_U1", doors, 11f, 5f);
        WallSegment(level, 11f, 8f, CeilingBottom);
        CreateSwitch("Switch_U1", "Switch (Tetra's door 1)", doors, new Vector2(14f, 5f), lower1);
        WallSegment(level, 18f, 8f, CeilingBottom);
        // Round 2 (Pricilla): the door shuts 1.2s after its terminal, 16.5 units away (~2s sprint) - teleport back instead.
        CreateTerminal("Terminal_U2", "Pricilla's Practice Terminal", doors, new Vector2(21.5f, 5f), 0, out _, upper2);
        Solid("Box_U4", level, new Vector2(32.75f, 5.75f), new Vector2(1.5f, 1.5f), cover);            // x 32-33.5, top 6.5
        WallSegment(level, 38f, 8f, CeilingBottom);
        Label("Sign_Suitcase", level, new Vector2(30f, 9f), "Too far to run. [C] drop a suitcase by the door, walk back,\n[C] put the other at the terminal, [E] then [F] to teleport here.");
        Label("Sign_Drop", level, new Vector2(40f, 8.6f), "Drop down and meet Tetra");

        PlaceCheckpoint(checkpoints, new Vector2(45f, 0f));                                            // CHECKPOINT 1

        // =====================================================================================
        // STAGE 2 (x 45-106): Helix. A: one walker, cross on the platforms above her.
        // B: a longer walk with a hiding closet (a closed door blocks sight), then the orange time-gated door.
        // =====================================================================================
        Solid("Plat_2A", level, new Vector2(50.25f, 0.8f), new Vector2(2.5f, 1.6f), cover);           // x 49-51.5, top 1.6
        Solid("Plat_2B", level, new Vector2(54.5f, 2.95f), new Vector2(3f, 0.5f), step);              // x 53-56, top 3.2
        Solid("Plat_2C", level, new Vector2(59.5f, 3.15f), new Vector2(3f, 0.5f), step);              // x 58-61, top 3.4
        Solid("Plat_2D", level, new Vector2(66.5f, 3.15f), new Vector2(7f, 0.5f), step);              // x 63-70, top 3.4
        CreateGuard("Helix_2A", enemies, new Vector2(59.5f, 1f), new[] { 56f, 63f }, guardVision, -8f);
        Label("Sign_2A", level, new Vector2(59.5f, 7f), "Helix walks the same route every time.\nThe platforms above her block her view.");

        // 1.6 clear of the ledge: wider than a character, so one standing beside the crate is not under the ledge and can jump.
        Solid("Crate_2B", level, new Vector2(79.3f, 0.6f), new Vector2(1.2f, 1.2f), cover);           // x 78.7-79.9, top 1.2
        Solid("Closet_Ledge", level, new Vector2(84.5f, 2.5f), new Vector2(6f, 0.5f), step);          // x 81.5-87.5, top 2.75
        Solid("Closet_WallR", level, new Vector2(87.25f, 4.25f), new Vector2(0.5f, 3f), grey, true);  // y 2.75-5.75
        Solid("Closet_Roof", level, new Vector2(85.5f, 6f), new Vector2(4f, 0.5f), grey, true);       // x 83.5-87.5
        CreateSimpleDoor("Door_Closet", doors, 83.5f, 2.75f);
        WallSegment(level, 83.5f, 5.75f, CeilingBottom);
        CreateGuard("Helix_2B", enemies, new Vector2(85.5f, 1f), new[] { 79f, 92f }, guardVision, -5f);
        Label("Sign_2B", level, new Vector2(84f, 8.3f), "Hide in the closet and shut the door [E] - closed doors block sight.");

        var orange = CreateRemoteDoor("TimedDoor_2", "Orange Door", doors, new Vector2(103f, 0f), SecurityDoor_Manager.DoorType.Timed, doorProfile, TerminalTint(5));
        // The terminal sits BEFORE Helix_2B's walk (her left-end view reaches x 73), 27 units from the door: the presser
        // can't sneak past her in 5s. Park one character at the door (x 99+, out of her view), then either
        // Tetra: E + F (Helix freezes, the door clock pauses) and sprint, or Pricilla: suitcase at the door, E + F back.
        CreateTerminal("Terminal_2", "Orange Terminal", doors, new Vector2(76f, 0f), 5, out _, orange);
        WallSegment(level, 103f, 3f, CeilingBottom);
        Label("Sign_2C", level, new Vector2(75f, 6f), "The orange terminal opens the door past Helix for 5s.\nWait at the door with one, press with the other: stop time or teleport.");

        PlaceCheckpoint(checkpoints, new Vector2(106.5f, 0f));                                         // CHECKPOINT 2

        // =====================================================================================
        // STAGE 3 (x 106-157): Eirene. A: she looks left / right under a roof - cross on the roof.
        // B: Eirene in the open, nothing to hide behind - Tetra stops time (guards go blind) and both run past.
        // =====================================================================================
        Solid("Stair_3A", level, new Vector2(109.5f, 0.8f), new Vector2(2f, 1.6f), cover);           // x 108.5-110.5, top 1.6
        Solid("Stair_3B", level, new Vector2(113.5f, 2.95f), new Vector2(3f, 0.5f), step);            // x 112-115, top 3.2
        Solid("Roof_3", level, new Vector2(120f, 3.2f), new Vector2(7f, 0.5f), step);                 // x 116.5-123.5, top 3.45
        CreateStationGuard("Eirene_3A", enemies, new Vector2(120f, 1f), guardVision, -8f, false);
        Label("Sign_3A", level, new Vector2(118f, 7f), "Eirene looks left and right.\nCross on her roof, drop off when she looks away.");

        CreateStationGuard("Eirene_3B", enemies, new Vector2(141f, 1f), guardVision, -8f, false);
        Label("Sign_3B", level, new Vector2(140f, 6.5f), "Nowhere to hide. Tetra: F stops time - guards go blind.\nPricilla moves in stopped time too: run past together!");
        CreateSimpleDoor("Door_3", doors, 152f);
        WallSegment(level, 152f, 3f, CeilingBottom);

        PlaceCheckpoint(checkpoints, new Vector2(156f, 0f));                                           // CHECKPOINT 3

        // =====================================================================================
        // STAGE 4 (x 156-201): teamwork vault. The pink door stays open 1 second, 10 units from its terminal:
        // only Tetra gets through. Pricilla hands her a suitcase (C); Tetra drops it on the vault; Pricilla teleports (F).
        // The vault (top 6.6) can't be reached by jumping; the wall under its end stops anyone walking around it.
        // =====================================================================================
        var pink = CreateRemoteDoor("TimedDoor_4", "Pink Door", doors, new Vector2(173.5f, 4.8f), SecurityDoor_Manager.DoorType.Timed, oneSecond, TerminalTint(2));
        CreateTerminal("Terminal_4", "Pink Terminal", doors, new Vector2(163f, 0f), 2, out _, pink);
        Solid("Stair_4A", level, new Vector2(166f, 0.8f), new Vector2(2f, 1.6f), cover);              // x 165-167, top 1.6
        Solid("Stair_4B", level, new Vector2(169.75f, 2.95f), new Vector2(2.5f, 0.5f), step);         // x 168.5-171, top 3.2
        Solid("Shelf_4", level, new Vector2(174.75f, 4.55f), new Vector2(6.5f, 0.5f), step);          // x 171.5-178, top 4.8
        Solid("Vault_4", level, new Vector2(189.5f, 6.35f), new Vector2(23f, 0.5f), step);            // x 178-201, top 6.6
        Solid("Vault_4_Wall", level, new Vector2(200.25f, 3.05f), new Vector2(0.5f, 6.1f), grey, true); // x 200-200.5, under the vault end
        FloorSurface(level, 171.5f, 178f, 4.8f);
        FloorSurface(level, 178f, 201f, 6.6f);
        WallSegment(level, 173.5f, 7.8f, CeilingBottom);
        Label("Sign_4", level, new Vector2(166f, 6.5f),
            "The pink door stays open for 1 second - only Tetra makes it (stop time!).\nPricilla: put a suitcase down (C) for Tetra to carry up.\nTetra drops it on the vault, Pricilla teleports up (F).");

        PlaceCheckpoint(checkpoints, new Vector2(181f, 6.6f));                                         // CHECKPOINT 4 (on the vault)

        // =====================================================================================
        // STAGE 5 (x 201-246): Requiem dozes, then Helix under platforms, green time-gated door.
        // =====================================================================================
        // Two threats stacked: Requiem dozes ON the platforms (the safe route of stage 2 is now timed), Helix walks
        // below them all the way to the green door - press it and get both through while she walks away.
        Label("Sign_5", level, new Vector2(192f, 8.7f), "Drop down. Requiem dozes up top (red ! = waking up), Helix walks below.\nPick your route - and your moment at the green door.");
        Solid("Plat_5A", level, new Vector2(217.25f, 0.8f), new Vector2(2.5f, 1.6f), cover);          // x 216-218.5, top 1.6
        Solid("Plat_5B", level, new Vector2(221.5f, 2.95f), new Vector2(3f, 0.5f), step);             // x 220-223, top 3.2
        Solid("Plat_5C", level, new Vector2(226.5f, 3.15f), new Vector2(3f, 0.5f), step);             // x 225-228, top 3.4
        Solid("Plat_5D", level, new Vector2(233f, 3.15f), new Vector2(6f, 0.5f), step);               // x 230-236, top 3.4
        CreateDozingGuard("Requiem_5", enemies, new Vector2(226.5f, 4.4f), guardVision, -8f, false, new Vector2(4f, 6f), new Vector2(2.5f, 3.5f), 5,
            Art("RequiemDoze"), Art("RequiemStand"), showZzz: false);                                 // on Plat_5C, facing left
        CreateGuard("Helix_5", enemies, new Vector2(226.5f, 1f), new[] { 223f, 238f }, guardVision, -8f); // right end sees the green door
        var green = CreateRemoteDoor("TimedDoor_5", "Green Door", doors, new Vector2(243f, 0f), SecurityDoor_Manager.DoorType.Timed, doorProfile, TerminalTint(1));
        CreateTerminal("Terminal_5", "Green Terminal", doors, new Vector2(240.5f, 0f), 1, out _, green);
        WallSegment(level, 243f, 3f, CeilingBottom);

        PlaceCheckpoint(checkpoints, new Vector2(246.5f, 0f));                                         // CHECKPOINT 5

        // =====================================================================================
        // STAGE 6 (x 246-301): finale. Eirene under a roof, then the purple 1-second door and a second vault,
        // Requiem dozing on it, the lime time-gated door, and the exit.
        // =====================================================================================
        Solid("Stair_6A", level, new Vector2(251.5f, 0.8f), new Vector2(2f, 1.6f), cover);           // x 250.5-252.5, top 1.6
        Solid("Stair_6B", level, new Vector2(255.5f, 2.95f), new Vector2(3f, 0.5f), step);            // x 254-257, top 3.2
        // Eirene now guards the purple terminal (her right look covers it and the stairs). Tetra's one time stop
        // must cover her AND the 1s door, so it can't be spent earlier; Pricilla waits on the roof or in a suitcase.
        // Ends 1.6 before Stair_6C: at the terminal you must be able to stand clear of the roof to jump onto the stair.
        Solid("Roof_6", level, new Vector2(263.95f, 3.2f), new Vector2(10.9f, 0.5f), step);           // x 258.5-269.4, top 3.45
        CreateStationGuard("Eirene_6", enemies, new Vector2(266f, 1f), guardVision, -8f, false);
        var purple = CreateRemoteDoor("TimedDoor_6", "Purple Door", doors, new Vector2(279f, 4.8f), SecurityDoor_Manager.DoorType.Timed, oneSecond, TerminalTint(3));
        CreateTerminal("Terminal_6", "Purple Terminal", doors, new Vector2(269.5f, 0f), 3, out _, purple);
        Solid("Stair_6C", level, new Vector2(272f, 0.8f), new Vector2(2f, 1.6f), cover);              // x 271-273, top 1.6
        Solid("Stair_6D", level, new Vector2(275.75f, 2.95f), new Vector2(2.5f, 0.5f), step);         // x 274.5-277, top 3.2
        Solid("Shelf_6", level, new Vector2(279.25f, 4.55f), new Vector2(3.5f, 0.5f), step);          // x 277.5-281, top 4.8
        Solid("Vault_6", level, new Vector2(291f, 6.35f), new Vector2(20f, 0.5f), step);              // x 281-301, top 6.6
        FloorSurface(level, 277.5f, 281f, 4.8f);
        FloorSurface(level, 281f, 301f, 6.6f);
        WallSegment(level, 279f, 7.8f, CeilingBottom);
        Label("Sign_6", level, new Vector2(266f, 7.5f), "Finale: Eirene guards the purple terminal.\nSave Tetra's time stop for the door - Pricilla hides in her suitcase.");
        PlaceCheckpoint(checkpoints, new Vector2(282f, 6.6f));                                         // CHECKPOINT 6 (on the vault)
        CreateDozingGuard("Requiem_6", enemies, new Vector2(290f, 7.6f), guardVision, -8f, false, new Vector2(3.5f, 5f), new Vector2(3f, 4f), 11,
            Art("RequiemDoze"), Art("RequiemStand"), showZzz: false);
        var lime = CreateRemoteDoor("TimedDoor_6B", "Lime Door", doors, new Vector2(295.5f, 6.6f), SecurityDoor_Manager.DoorType.Timed, doorProfile, TerminalTint(4));
        // Terminal in FRONT of Requiem (her cone reaches x 284), door 11.5 units behind her: park one character
        // behind her (x 291-294), press with the other while she sleeps, then run past her before the door shuts.
        CreateTerminal("Terminal_6B", "Lime Terminal", doors, new Vector2(284.5f, 6.6f), 4, out _, lime);

        var goal = new GameObject("Goal");
        goal.transform.SetParent(level);
        goal.transform.position = new Vector2(298.5f, 8.1f);
        goal.transform.localScale = new Vector3(2f, 3f, 1f);
        var goalSr = goal.AddComponent<SpriteRenderer>();
        goalSr.sprite = square;
        goalSr.color = new Color(0.4f, 1f, 0.55f, 0.3f);
        goalSr.sortingOrder = 2;
        goal.AddComponent<BoxCollider2D>().isTrigger = true;
        var levelGoal = goal.AddComponent<LevelGoal>();
        Set(levelGoal, "requireBothCharacters", true);
        Set(levelGoal, "sceneOnReached", "Assets/Scenes/03_Ending.unity"); // the ending CG
        Label("Sign_Goal", level, new Vector2(298.5f, 9.2f), "EXIT - bring both");

        // Only stage 1 (the enemy-free tutorial) keeps its hint signs; later ones stay in the scene, switched off.
        foreach (Transform t in level)
            if (t.name.StartsWith("Sign") && t.position.x >= 45f) t.gameObject.SetActive(false);

        // Boxes standing on a floor (ground or upper storey) draw over the floor's surface strip (order 1), like the
        // characters do, so they sit ON the floor instead of looking set back behind it.
        foreach (Transform t in level)
            if (t.TryGetComponent(out SpriteRenderer sr) && t.TryGetComponent(out BoxCollider2D col)
                && (Mathf.Abs(col.bounds.min.y) < 0.05f || t.name.StartsWith("Box") || t.name.StartsWith("Crate")))
                sr.sortingOrder = 2;
    }

    static void AddFullExtras(Context ctx)
    {
        // Side-scroller camera: never shows past the outer walls, under the ground or over the ceiling.
        ConfineCamera(ctx.vcam, Rect.MinMaxRect(-1.5f, -1.5f, 302f, CeilingBottom + 0.5f)); // bottom = the outer walls' foot
        new GameObject("GameOver_Manager").AddComponent<GameOver_Manager>();
        new GameObject("CircuitView_Manager").AddComponent<CircuitView_Manager>();
        AddGameSystems(ctx); // SoundManager + sounds, Pause menu
    }

    /// <summary>
    /// Visual only: the floor's top surface, a lighter strip from 0.2 below the walking line to 0.3 above it.
    /// Things standing at topY (characters, doors, terminals) then sit ON the floor instead of on its front edge.
    /// No collider - collisions still use the floor's real top.
    /// </summary>
    static void FloorSurface(Transform parent, float fromX, float toX, float topY)
    {
        var go = new GameObject($"FloorSurface_{fromX}_{topY}");
        go.transform.SetParent(parent);
        go.transform.position = new Vector2((fromX + toX) * 0.5f, topY + 0.05f);
        go.transform.localScale = new Vector3(TileScale, TileScale, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 1; // above the floor block, below doors (4-6) and characters (90+)
        if (whiteTile != null)
        {
            sr.sprite = whiteTile;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(toX - fromX, 0.5f) / TileScale;
            sr.color = new Color(0.86f, 0.86f, 0.88f);
        }
        else
        {
            go.transform.localScale = new Vector3(toX - fromX, 0.5f, 1f);
            sr.sprite = square;
            sr.color = new Color(0.75f, 0.75f, 0.78f);
        }
    }

    /// <summary>
    /// "CameraBounds": a trigger rectangle on Ignore Raycast (so guards' sight and ground checks never hit it) that a
    /// CinemachineConfiner2D on the follow camera keeps the view inside. The level must be at least one screen tall.
    /// </summary>
    internal static void ConfineCamera(Unity.Cinemachine.CinemachineCamera vcam, Rect bounds)
    {
        var go = new GameObject("CameraBounds") { layer = 2 }; // Ignore Raycast
        var poly = go.AddComponent<PolygonCollider2D>();
        poly.isTrigger = true;
        poly.points = new[] { new Vector2(bounds.xMin, bounds.yMin), new Vector2(bounds.xMax, bounds.yMin), new Vector2(bounds.xMax, bounds.yMax), new Vector2(bounds.xMin, bounds.yMax) };
        if (!vcam.TryGetComponent(out Unity.Cinemachine.CinemachineConfiner2D confiner)) confiner = vcam.gameObject.AddComponent<Unity.Cinemachine.CinemachineConfiner2D>();
        confiner.BoundingShape2D = poly;
        confiner.Damping = 0.2f;
    }

    /// <summary>Grey wall piece from fromY to toY (e.g. above a door, so nobody jumps over it).</summary>
    static void WallSegment(Transform parent, float x, float fromY, float toY)
    {
        Solid($"Wall_{x}_{fromY}", parent, new Vector2(x, (fromY + toY) * 0.5f), new Vector2(1f, toY - fromY), Color.white, true)
            .GetComponent<SpriteRenderer>().sortingOrder = 10;
    }
}
