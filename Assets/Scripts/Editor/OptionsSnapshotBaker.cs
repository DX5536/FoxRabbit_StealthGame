using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > FoxRabbit > Bake Options Snapshot (with 00_Menu open).
/// Renders the open Options panel alone (transparent background, 1920x1080), cuts out the art panel's rect and saves it as
/// Assets/Art/Menu_OptionsSnapshot.png, then assigns it to MenuTransitions. The Credits glass shows it while it turns
/// into / out of the Options panel. Re-bake after changing the Options panel's look.
/// </summary>
public static class OptionsSnapshotBaker
{
    const string OutPath = "Assets/Art/Menu_OptionsSnapshot.png";

    [MenuItem("Tools/FoxRabbit/Bake Options Snapshot")]
    public static void Bake()
    {
        var transitions = Object.FindFirstObjectByType<MenuTransitions>();
        if (transitions == null) { Debug.LogError("[OptionsSnapshotBaker] Open the menu scene first (no MenuTransitions)."); return; }
        var so = new SerializedObject(transitions);
        var options = (RectTransform)so.FindProperty("optionsPanel").objectReferenceValue;
        var art = (RectTransform)so.FindProperty("artPanel").objectReferenceValue;
        var canvas = transitions.GetComponentInParent<Canvas>().rootCanvas;
        var canvasRt = (RectTransform)canvas.transform;

        // Remember everything we touch.
        var mode = canvas.renderMode; var oldCam = canvas.worldCamera; float dist = canvas.planeDistance;
        Vector2 optionsPos = options.anchoredPosition;
        var hidden = new System.Collections.Generic.List<GameObject>();
        foreach (Transform child in canvasRt)
            if (child != options && child.gameObject.activeSelf) { hidden.Add(child.gameObject); child.gameObject.SetActive(false); }

        var camGo = new GameObject("SnapshotCam") { hideFlags = HideFlags.HideAndDontSave };
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.orthographic = true;
        const int W = 1920, H = 1080;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        // ControlsText fills itself at runtime (empty in the editor): run its Refresh so the keys show in the picture.
        var filled = new System.Collections.Generic.List<TMPro.TMP_Text>();
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        foreach (var ct in options.GetComponentsInChildren<ControlsText>(true))
        {
            var tmp = ct.GetComponent<TMPro.TMP_Text>();
            typeof(ControlsText).GetField("text", flags)?.SetValue(ct, tmp);
            typeof(ControlsText).GetMethod("Refresh", flags)?.Invoke(ct, null);
            filled.Add(tmp);
        }
        try
        {
            options.anchoredPosition = so.FindProperty("optionsOpenPosition").vector2Value;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            cam.targetTexture = rt;
            cam.aspect = (float)W / H;
            Canvas.ForceUpdateCanvases();
            cam.Render();

            // The art panel's rect in canvas units -> pixels (canvas is W x H wide at this aspect with the 1920x1080 reference).
            Vector2 c = art.anchoredPosition; // centre-anchored in the canvas
            Vector2 size = art.rect.size;
            float sx = W / canvasRt.rect.width, sy = H / canvasRt.rect.height;
            int pw = Mathf.RoundToInt(size.x * sx), ph = Mathf.RoundToInt(size.y * sy);
            int px = Mathf.RoundToInt((c.x - size.x * 0.5f + canvasRt.rect.width * 0.5f) * sx);
            int py = Mathf.RoundToInt((c.y - size.y * 0.5f + canvasRt.rect.height * 0.5f) * sy);
            px = Mathf.Clamp(px, 0, W - 1); py = Mathf.Clamp(py, 0, H - 1);
            pw = Mathf.Min(pw, W - px); ph = Mathf.Min(ph, H - py);

            RenderTexture.active = rt;
            var tex = new Texture2D(pw, ph, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(px, py, pw, ph), 0, 0);
            tex.Apply();
            File.WriteAllBytes(OutPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        finally
        {
            RenderTexture.active = null;
            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camGo);
            canvas.renderMode = mode; canvas.worldCamera = oldCam; canvas.planeDistance = dist;
            options.anchoredPosition = optionsPos;
            foreach (var go in hidden) go.SetActive(true);
            foreach (var tmp in filled) tmp.text = ""; // keep the scene as it was
        }

        AssetDatabase.ImportAsset(OutPath);
        var imp = (TextureImporter)AssetImporter.GetAtPath(OutPath);
        imp.textureType = TextureImporterType.Default;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();

        so.FindProperty("optionsSnapshot").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(OutPath);
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(transitions.gameObject.scene);
        Debug.Log($"[OptionsSnapshotBaker] Saved {OutPath} and assigned it to MenuTransitions.");
    }
}
