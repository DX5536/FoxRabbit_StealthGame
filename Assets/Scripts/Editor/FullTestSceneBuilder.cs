using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > FoxRabbit > Build Full Test Scene
/// Creates Assets/Scenes/FullTestLevel.unity: the shippable playtest level, left to right, both characters must reach the exit.
///   Stage 1  Tutorial, no enemies. Tetra (lower floor) and Pricilla (upper floor) start apart; each lane has a normal door,
///            a switch that opens the OTHER lane's grey remote door, and its own remote door. Switch with Tab.
///            Both lanes end at Checkpoint 1, where the two meet.
///   Stage 2  Helix walks a fixed route; cross on the platforms above her. Time-gated door (orange terminal). -> Checkpoint 2
///   Stage 3  Eirene stands under a roof and looks left / right: cross on the roof. Then teamwork: a 1-second time-gated door
///            (pink) far from its terminal - only Tetra gets through (stop time pauses the clock, or Pricilla presses for her).
///            Pricilla hands Tetra a suitcase (C); Tetra puts it down up on the vault; Pricilla teleports up (F). -> Checkpoint 3
///   Stage 4  Requiem dozes on the vault: pass while she sleeps, open the green time-gated door, exit.
/// Every jump was checked against the real jump (feet rise about 2.5): steps up are 1.4 - 1.8, gaps 0.5 - 2.5;
/// the shelf / vault can't be reached by jumping (rise 3.15+).
/// </summary>
public static partial class TestSceneBuilder
{
    const string FullScenePath = "Assets/Scenes/FullTestLevel.unity";
    const float CeilingBottom = 9.8f;

    [MenuItem("Tools/FoxRabbit/Build Full Test Scene")]
    public static void BuildFull()
    {
        // Tetra on the lower floor, Pricilla on the upper floor: apart at the start, together from Checkpoint 1.
        BuildScene(FullScenePath, BuildFullLevel, AddFullExtras, new Vector2(3f, 1f), new Vector2(3f, 6f));
    }

    static void BuildFullLevel()
    {
        CreateProfiles();
        doorProfile = Profile<DoorProfile>("Door_Default", p => p.openTime = 5f);
        var corridorProfile = Profile<DoorProfile>("Door_OneSecond", p => { p.openTime = 1f; p.warningTime = 0.5f; });

        var level = new GameObject("> Level").transform;
        var doors = new GameObject("> Doors & Switches").transform;
        var enemies = new GameObject("> Enemies").transform;
        var checkpoints = new GameObject("> Checkpoints").transform;
        Color step = new Color(0.62f, 0.72f, 0.8f);     // platforms / stairs (white tile tint)
        Color cover = new Color(0.75f, 0.62f, 0.5f);    // boxes
        Color unused = Color.white;                     // grey tiles ignore the tint

        // ===== Shell (grey tiles): floor top y = 0, ceiling bottom y = 9.8 =====
        Solid("Ceiling", level, new Vector2(59.5f, CeilingBottom + 0.25f), new Vector2(122f, 0.5f), unused, true);
        Solid("Wall_Left", level, new Vector2(-1f, 4.5f), new Vector2(1f, 12f), unused, true);
        Solid("Wall_Right", level, new Vector2(119f, 4.5f), new Vector2(1f, 12f), unused, true);
        Solid("Ground_A", level, new Vector2(4f, -1f), new Vector2(10f, 2f), unused, true);           // x -1 to 9
        Solid("Pit_Floor", level, new Vector2(10.25f, -2.6f), new Vector2(2.5f, 2f), unused, true);   // pit x 9-11.5, floor -1.6
        Solid("Ground_B", level, new Vector2(65.25f, -1f), new Vector2(107.5f, 2f), unused, true);    // x 11.5 to 119
        FloorSurface(level, -0.5f, 9f, 0f);
        FloorSurface(level, 11.5f, 118.5f, 0f);

        // ===== Stage 1: two lanes, meet at Checkpoint 1 =====
        Solid("Floor_Upper", level, new Vector2(12.25f, 4.75f), new Vector2(26.5f, 0.5f), unused, true); // x -1 to 25.5, top 5
        FloorSurface(level, -0.5f, 25.5f, 5f);

        // Lower lane (Tetra): box, pit, switch for Pricilla's door, normal door, remote door opened by Pricilla.
        Label("Sign_Tetra", level, new Vector2(4f, 3.3f), "TETRA\nA/D move   Space jump   Tab switch to Pricilla");
        Solid("Box_L1", level, new Vector2(6.75f, 0.7f), new Vector2(1.5f, 1.4f), cover);              // top 1.4
        Label("Sign_Pit", level, new Vector2(10.25f, 2f), "Fell in? Jump back out.");
        var upperRemote = CreateRemoteDoor("RemoteDoor_Upper", "Pricilla's Door", doors, new Vector2(18f, 5f),
            SecurityDoor_Manager.DoorType.Toggle, doorProfile);
        var lowerRemote = CreateRemoteDoor("RemoteDoor_Lower", "Tetra's Door", doors, new Vector2(20f, 0f),
            SecurityDoor_Manager.DoorType.Toggle, doorProfile);
        CreateSwitch("Switch_Lower", "Switch (Pricilla's door)", doors, new Vector2(14f, 0f), upperRemote);
        CreateSimpleDoor("Door_Lower", doors, 16f);
        WallSegment(level, 16f, 3f, 4.5f);
        WallSegment(level, 20f, 3f, 4.5f);
        Label("Sign_Switch", level, new Vector2(15f, 3.9f), "[E] the switch opens Pricilla's grey door. Hold Shift to see the wire.");

        // Upper lane (Pricilla): box, normal door, switch for Tetra's door, remote door opened by Tetra; drop down at the end.
        Label("Sign_Pricilla", level, new Vector2(4f, 8.3f), "PRICILLA\nTab switch to Tetra");
        Solid("Box_U1", level, new Vector2(7.75f, 5.75f), new Vector2(1.5f, 1.5f), cover);             // top 6.5
        CreateSimpleDoor("Door_Upper", doors, 11f, 5f);
        WallSegment(level, 11f, 8f, CeilingBottom);
        CreateSwitch("Switch_Upper", "Switch (Tetra's door)", doors, new Vector2(14f, 5f), lowerRemote);
        WallSegment(level, 18f, 8f, CeilingBottom);
        Label("Sign_Drop", level, new Vector2(23f, 8.3f), "Drop down and meet Tetra");

        PlaceCheckpoint(checkpoints, new Vector2(28f, 0f));                                            // Checkpoint 1: they meet

        // ===== Stage 2: Helix walks x 38-45; cross on the platforms (they block her view) =====
        Solid("Plat_2A", level, new Vector2(32.25f, 0.8f), new Vector2(2.5f, 1.6f), cover);           // x 31-33.5, top 1.6
        Solid("Plat_2B", level, new Vector2(36.5f, 2.95f), new Vector2(3f, 0.5f), step);              // x 35-38, top 3.2
        Solid("Plat_2C", level, new Vector2(41.5f, 3.15f), new Vector2(3f, 0.5f), step);              // x 40-43, top 3.4
        Solid("Plat_2D", level, new Vector2(48.5f, 3.15f), new Vector2(7f, 0.5f), step);              // x 45-52, top 3.4
        CreateGuard("Helix_2", enemies, new Vector2(41.5f, 1f), new[] { 38f, 45f }, guardVision, -8f);
        Label("Sign_2", level, new Vector2(41.5f, 7f), "Helix walks the same route every time.\nStay on the platforms above her - they block her view.");
        var timed2 = CreateRemoteDoor("TimedDoor_2", "Orange Door", doors, new Vector2(57f, 0f),
            SecurityDoor_Manager.DoorType.Timed, doorProfile, TerminalTint(5));
        CreateTerminal("Terminal_2", "Orange Terminal", doors, new Vector2(55f, 0f), 5, out _, timed2);
        WallSegment(level, 57f, 3f, CeilingBottom);
        Label("Sign_2B", level, new Vector2(55.5f, 5f), "Time-gated door: shuts by itself after 5s.\nTetra's F (stop time) pauses its clock.");
        PlaceCheckpoint(checkpoints, new Vector2(60.5f, 0f));                                          // Checkpoint 2

        // ===== Stage 3: Eirene under a roof, then the teamwork vault =====
        Solid("Stair_3A", level, new Vector2(65f, 0.8f), new Vector2(2f, 1.6f), cover);               // x 64-66, top 1.6
        Solid("Stair_3B", level, new Vector2(69f, 2.95f), new Vector2(3f, 0.5f), step);               // x 67.5-70.5, top 3.2
        Solid("Roof_3", level, new Vector2(75.5f, 3.2f), new Vector2(7f, 0.5f), step);                // x 72-79, top 3.45
        CreateStationGuard("Eirene_3", enemies, new Vector2(75.5f, 1f), guardVision, -8f, false);
        Label("Sign_3", level, new Vector2(73f, 6.5f), "Eirene stands guard and looks left and right.\nCross on her roof, drop off when she looks away.");

        // Teamwork: the pink door stays open for 1 second and its terminal is 10 units away.
        Solid("Stair_3C", level, new Vector2(86f, 0.8f), new Vector2(2f, 1.6f), cover);              // x 85-87, top 1.6
        Solid("Stair_3D", level, new Vector2(89.75f, 2.95f), new Vector2(2.5f, 0.5f), step);          // x 88.5-91, top 3.2
        Solid("Shelf_3", level, new Vector2(94.75f, 4.55f), new Vector2(6.5f, 0.5f), step);           // x 91.5-98, top 4.8
        Solid("Vault", level, new Vector2(108.25f, 6.35f), new Vector2(20.5f, 0.5f), step);           // x 98-118.5, top 6.6
        FloorSurface(level, 91.5f, 98f, 4.8f);  // shelf
        FloorSurface(level, 98f, 118.5f, 6.6f); // vault
        var corridor = CreateRemoteDoor("TimedDoor_3", "Pink Door", doors, new Vector2(93.5f, 4.8f),
            SecurityDoor_Manager.DoorType.Timed, corridorProfile, TerminalTint(2));
        CreateTerminal("Terminal_3", "Pink Terminal", doors, new Vector2(83f, 0f), 2, out _, corridor);
        WallSegment(level, 93.5f, 7.8f, CeilingBottom);
        Label("Sign_3B", level, new Vector2(85f, 6.3f),
            "The pink door stays open for 1 second - only Tetra makes it (stop time!).\nPricilla: put a suitcase down (C) for Tetra to carry up.\nTetra drops it on the vault, Pricilla teleports up (F).");

        // ===== Stage 4: Requiem dozes on the vault, green time-gated door, exit =====
        PlaceCheckpoint(checkpoints, new Vector2(99f, 6.6f));                                          // Checkpoint 3 (7 units from Requiem: outside her cone)
        CreateDozingGuard("Requiem_4", enemies, new Vector2(106f, 7.6f), guardVision, -8f, false, new Vector2(4f, 6f), new Vector2(2.5f, 3.5f), 7,
            Art("RequiemDoze"), Art("RequiemStand"), showZzz: false);
        var timed4 = CreateRemoteDoor("TimedDoor_4", "Green Door", doors, new Vector2(112f, 6.6f),
            SecurityDoor_Manager.DoorType.Timed, doorProfile, TerminalTint(1));
        CreateTerminal("Terminal_4", "Green Terminal", doors, new Vector2(109.5f, 6.6f), 1, out _, timed4);
        Label("Sign_4", level, new Vector2(104f, 9.2f), "Requiem dozes. Pass while she sleeps - the red ! means she is waking up.");

        var goal = new GameObject("Goal");
        goal.transform.SetParent(level);
        goal.transform.position = new Vector2(115.5f, 8.1f);
        goal.transform.localScale = new Vector3(2f, 3f, 1f);
        var goalSr = goal.AddComponent<SpriteRenderer>();
        goalSr.sprite = square;
        goalSr.color = new Color(0.4f, 1f, 0.55f, 0.3f);
        goalSr.sortingOrder = 2;
        goal.AddComponent<BoxCollider2D>().isTrigger = true;
        var levelGoal = goal.AddComponent<LevelGoal>();
        Set(levelGoal, "requireBothCharacters", true);
        Label("Sign_Goal", level, new Vector2(115.5f, 9.2f), "EXIT - bring both");
    }

    static void AddFullExtras(Context ctx)
    {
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

    /// <summary>Grey wall piece from fromY to toY (e.g. above a door, so nobody jumps over it).</summary>
    static void WallSegment(Transform parent, float x, float fromY, float toY)
    {
        Solid($"Wall_{x}_{fromY}", parent, new Vector2(x, (fromY + toY) * 0.5f), new Vector2(1f, toY - fromY), Color.white, true)
            .GetComponent<SpriteRenderer>().sortingOrder = 10;
    }
}
