using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Hand-drawn art for the test scenes: loads the 500x500 sprites from Assets/Art, measures where the drawing
/// actually is (the transparent margin is ignored) and puts it on a "Visual" child with SpriteHandDrawn_MAT and a
/// PaperSpriteAnimator. Physics stays on the root, so animations never move the collider.
/// Missing art falls back to the placeholder capsule.
/// </summary>
public static partial class TestSceneBuilder
{
    const string ArtFolder = "Assets/Art";
    const string HandDrawnMaterialPath = "Assets/Materials/SpriteHandDrawn_MAT.mat";
    /// <summary>Visible height of a character drawing, in units. Level rules (step up 1.9, headroom 2.5) assume about 2.</summary>
    const float CharacterHeight = 1.9f;
    /// <summary>Collider width as a share of the visible drawing: the art overhangs walls / doors by only a thin margin.</summary>
    const float ColliderWidthShare = 0.85f;

    internal static Material HandDrawnMaterial => AssetDatabase.LoadAssetAtPath<Material>(HandDrawnMaterialPath);

    /// <summary>First sprite in Assets/Art/{file}.png, or null.</summary>
    internal static Sprite Art(string file) => LoadFirstSprite($"{ArtFolder}/{file}.png");

    /// <summary>Where the drawing is inside the sprite, as 0-1 UVs (y up). Reads the PNG directly, so the texture needs no Read/Write.</summary>
    internal static Rect OpaqueRect(Sprite sprite)
    {
        string path = AssetDatabase.GetAssetPath(sprite);
        var tex = new Texture2D(2, 2);
        bool loaded = false;
        try { loaded = !string.IsNullOrEmpty(path) && tex.LoadImage(File.ReadAllBytes(Path.GetFullPath(path))); } // GetFullPath also resolves Packages/
        catch (IOException) { }
        if (!loaded) { Object.DestroyImmediate(tex); return new Rect(0, 0, 1, 1); }
        Color32[] px = tex.GetPixels32();
        int texW = tex.width;
        // Only the sprite's own rectangle counts (Single = the whole texture; Multiple = its slice of the sheet).
        // Scale it in case the importer's Max Size shrank the texture.
        float k = sprite.texture != null && sprite.texture.width > 0 ? texW / (float)sprite.texture.width : 1f;
        Rect r = sprite.rect;
        int x0 = Mathf.Clamp(Mathf.RoundToInt(r.xMin * k), 0, texW), x1 = Mathf.Clamp(Mathf.RoundToInt(r.xMax * k), 0, texW);
        int y0 = Mathf.Clamp(Mathf.RoundToInt(r.yMin * k), 0, tex.height), y1 = Mathf.Clamp(Mathf.RoundToInt(r.yMax * k), 0, tex.height);
        int minX = x1, maxX = -1, minY = y1, maxY = -1;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
                if (px[y * texW + x].a > 20)
                {
                    if (x < minX) minX = x; if (x > maxX) maxX = x;
                    if (y < minY) minY = y; if (y > maxY) maxY = y;
                }
        Object.DestroyImmediate(tex);
        if (maxX < 0 || x1 <= x0 || y1 <= y0) return new Rect(0, 0, 1, 1);
        float w = x1 - x0, h = y1 - y0;
        return Rect.MinMaxRect((minX - x0) / w, (minY - y0) / h, (maxX + 1 - x0) / w, (maxY + 1 - y0) / h);
    }

    /// <summary>A drawing that doesn't animate (switch, terminal, suitcase): same sizing as AddPaperVisual, no PaperSpriteAnimator.</summary>
    internal static SpriteRenderer AddStaticArt(Transform root, Sprite sprite, float visibleHeight, float feetY, int sortingOrder)
    {
        var sr = AddPaperVisual(root, sprite, null, visibleHeight, feetY, sortingOrder, Color.white, out _);
        Object.DestroyImmediate(sr.GetComponent<PaperSpriteAnimator>());
        sr.gameObject.name = "Art";
        return sr;
    }

    /// <summary>
    /// Adds a "Visual" child showing the drawing at the given visible height, its feet at feetY (root-local) and centred on x = 0.
    /// Returns the sprite renderer; visibleSize = the drawing's size in units.
    /// </summary>
    internal static SpriteRenderer AddPaperVisual(Transform root, Sprite stand, Sprite action, float visibleHeight, float feetY,
        int sortingOrder, Color color, out Vector2 visibleSize)
    {
        var go = new GameObject("Visual");
        go.transform.SetParent(root, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = stand;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        var mat = HandDrawnMaterial;
        if (mat != null) sr.sharedMaterial = mat;

        Rect o = OpaqueRect(stand);
        Vector2 size = stand.bounds.size;
        float k = visibleHeight / Mathf.Max(0.01f, o.height * size.y);
        go.transform.localScale = new Vector3(k, k, 1f);
        // Shift so the drawing (not the empty margin) sits on the feet and is centred on the root - works for any sprite pivot.
        Vector2 min = stand.bounds.min;
        go.transform.localPosition = new Vector3(-(min.x + o.center.x * size.x) * k, feetY - (min.y + o.yMin * size.y) * k, 0f);
        visibleSize = new Vector2(o.width * size.x * k, visibleHeight);

        var paper = go.AddComponent<PaperSpriteAnimator>();
        Set(paper, "standSprite", stand);
        if (action != null) Set(paper, "actionSprite", action);
        return sr;
    }
}
