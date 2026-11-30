using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The three door kinds, with the hand-drawn switch / terminal art from Assets/Art:
///   Normal door      : CreateSimpleDoor - stand next to it, [E] opens / closes.
///   Remote door      : CreateRemoteDoor(Toggle) - neutral grey shutter that slides up / down, worked by a
///                      DoorSwitch_Normal switch (CreateSwitch). Its wire is grey and faint.
///   Time-gated door  : CreateRemoteDoor(Timed) - slides up / down, shuts by itself after the profile's Open Time,
///                      can't be closed by hand. Coloured like its DoorTerminal_TimeGated_N terminal (darker); the wire
///                      has the terminal's colour.
/// </summary>
public static partial class TestSceneBuilder
{
    static readonly Color RemoteDoorGrey = new Color(0.6f, 0.62f, 0.66f);
    static readonly Color RemoteWireGrey = new Color(0.82f, 0.84f, 0.88f, 0.45f);

    /// <summary>Shutter door at (x, y = floor). Remote doors are grey; pass the terminal colour for a time-gated door.</summary>
    static SecurityDoor_Manager CreateRemoteDoor(string name, string displayName, Transform parent, Vector2 pos,
        SecurityDoor_Manager.DoorType type, DoorProfile doorProfile, Color? terminalColor = null)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = pos;
        var zone = root.AddComponent<BoxCollider2D>(); // status popup range
        zone.isTrigger = true;
        zone.size = new Vector2(3f, 3f);
        zone.offset = new Vector2(0f, 1.5f);

        Color panelColor = terminalColor.HasValue ? Color.Lerp(terminalColor.Value, Color.black, 0.35f) : RemoteDoorGrey;
        var panel = Solid("Panel", root.transform, pos + new Vector2(0f, 1.5f), new Vector2(0.7f, 3f), panelColor);
        panel.GetComponent<SpriteRenderer>().sortingOrder = 5;

        var light = new GameObject("StateLight");
        light.transform.SetParent(root.transform, false);
        light.transform.localPosition = new Vector3(-0.6f, 2.7f, 0f);
        light.transform.localScale = new Vector3(0.22f, 0.22f, 1f);
        var lightSr = light.AddComponent<SpriteRenderer>();
        lightSr.sprite = square;
        lightSr.sortingOrder = 11;

        var door = root.AddComponent<SecurityDoor_Manager>();
        Set(door, "profile", doorProfile);
        Set(door, "solidCollider", panel.GetComponent<BoxCollider2D>());
        Set(door, "panel", panel.transform);
        Set(door, "doorType", (int)type);
        Set(door, "displayName", displayName);
        Set(door, "stateLight", lightSr);
        Set(door, "popupOffset", new Vector2(0f, 3.6f));
        return door;
    }

    /// <summary>Wall switch (DoorSwitch_Normal_ON / OFF) for remote doors. pos = the floor under it.</summary>
    static SecurityConsole CreateSwitch(string name, string displayName, Transform parent, Vector2 pos, params SecurityDoor_Manager[] doors)
    {
        Sprite off = Art("DoorSwitch_Normal_OFF"), on = Art("DoorSwitch_Normal_ON");
        var console = CreateConsoleRoot(name, displayName, parent, pos, RemoteWireGrey, doors);
        if (off != null)
        {
            var icon = AddStaticArt(console.transform, off, 0.7f, 1.0f, 4); // on the wall at hand height
            Set(console, "icon", icon);
            Set(console, "offSprite", off);
            Set(console, "onSprite", on != null ? on : off);
        }
        return console;
    }

    /// <summary>Time-gated terminal DoorTerminal_TimeGated_{index}. Its colour is read from the drawing and returned for the door / wire.</summary>
    static SecurityConsole CreateTerminal(string name, string displayName, Transform parent, Vector2 pos, int index, out Color color,
        params SecurityDoor_Manager[] doors)
    {
        Sprite art = Art($"DoorTerminal_TimeGated_{index}");
        color = art != null ? DominantColor(art) : new Color(1f, 0.55f, 0.15f);
        var console = CreateConsoleRoot(name, displayName, parent, pos, color, doors);
        // Transform scale 0.5 (the 500 px drawing is 2.5 units), feet of the drawing on the floor.
        if (art != null) Set(console, "icon", AddStaticArt(console.transform, art, OpaqueRect(art).height * art.bounds.size.y * 0.5f, 0f, 4));
        return console;
    }

    static SecurityConsole CreateConsoleRoot(string name, string displayName, Transform parent, Vector2 pos, Color wire, SecurityDoor_Manager[] doors)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = pos;
        var zone = root.AddComponent<BoxCollider2D>();
        zone.isTrigger = true;
        zone.size = new Vector2(2.2f, 2.5f);
        zone.offset = new Vector2(0f, 1.2f);
        var console = root.AddComponent<SecurityConsole>();
        Set(console, "displayName", displayName);
        Set(console, "circuitColor", wire);
        Set(console, "popupOffset", new Vector2(0f, 2.6f));
        SetArray(console, "linkedDoors", doors);
        return console;
    }

    /// <summary>Colour of terminal drawing N (for its time-gated door), or null if the art is missing.</summary>
    static Color? TerminalTint(int index)
    {
        Sprite art = Art($"DoorTerminal_TimeGated_{index}");
        return art != null ? DominantColor(art) : (Color?)null;
    }

    /// <summary>Average of the drawing's strongly coloured pixels (ignores the white margin, outlines and grey parts).</summary>
    static Color DominantColor(Sprite sprite)
    {
        var tex = new Texture2D(2, 2);
        try
        {
            if (!tex.LoadImage(File.ReadAllBytes(Path.GetFullPath(AssetDatabase.GetAssetPath(sprite))))) return Color.white;
            Color sum = Color.black;
            int n = 0;
            foreach (Color32 c in tex.GetPixels32())
            {
                if (c.a < 200) continue;
                Color.RGBToHSV(c, out _, out float s, out float v);
                if (s < 0.5f || v < 0.35f || v > 0.95f) continue;
                sum += (Color)c;
                n++;
            }
            return n > 0 ? new Color(sum.r / n, sum.g / n, sum.b / n, 1f) : Color.white;
        }
        finally { Object.DestroyImmediate(tex); }
    }
}
