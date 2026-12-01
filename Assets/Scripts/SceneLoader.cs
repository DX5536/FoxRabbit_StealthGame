using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Scene changes with a short fade to black. SceneLoader.Load(buildIndex) from anywhere.
/// LoadWithIris closes a black circle onto a screen point instead, then opens it again from the middle of the new scene.
/// The overlays are created on first use and survive scene loads. Busy is true until the new scene is fully shown.
/// </summary>
public static class SceneLoader
{
    const float FadeTime = 0.35f;
    const float IrisCloseTime = 0.9f, IrisHoldTime = 0.25f, IrisOpenTime = 1.0f;
    static CanvasGroup overlay;
    static Image iris;
    static Material irisMat;
    static bool loading;

    /// <summary>True while a scene change (fade or iris) is still running.</summary>
    public static bool Busy => loading;

    /// <summary>Load by path ("Assets/Scenes/00_Menu.unity"), so reordering the build list never breaks it.</summary>
    public static void Load(string scenePath) => Load(SceneUtility.GetBuildIndexByScenePath(scenePath));

    public static void Load(int buildIndex)
    {
        if (loading) return;
        if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogError($"[SceneLoader] Build index {buildIndex} is not in the build list (File > Build Profiles).");
            return;
        }

        loading = true;
        EnsureOverlay();
        overlay.blocksRaycasts = true;
        overlay.DOFade(1f, FadeTime).SetUpdate(true).OnComplete(() =>
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(buildIndex);
            overlay.DOFade(0f, FadeTime).SetUpdate(true).SetDelay(0.05f).OnComplete(() =>
            {
                overlay.blocksRaycasts = false;
                loading = false;
            });
        });
    }

    /// <summary>Iris transition: a circle closes onto screenPoint (pixels), the scene loads, the circle opens from the centre.</summary>
    public static void LoadWithIris(string scenePath, Vector2 screenPoint)
    {
        int buildIndex = SceneUtility.GetBuildIndexByScenePath(scenePath);
        if (loading) return;
        if (buildIndex < 0) { Debug.LogError($"[SceneLoader] '{scenePath}' is not in the build list (File > Build Profiles)."); return; }
        EnsureIris();
        if (iris == null) { Load(buildIndex); return; } // material missing: plain fade still works

        loading = true;
        iris.gameObject.SetActive(true);
        irisMat.SetVector("_Center", screenPoint);
        float radius = CoverRadius(screenPoint);
        DOTween.Sequence().SetUpdate(true)
            .Append(DOTween.To(() => radius, r => irisMat.SetFloat("_Radius", r), 0f, IrisCloseTime).SetEase(Ease.InCubic).SetUpdate(true))
            .AppendInterval(IrisHoldTime)
            .AppendCallback(() =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(buildIndex);
                var centre = new Vector2(Screen.width, Screen.height) * 0.5f;
                irisMat.SetVector("_Center", centre);
                float open = CoverRadius(centre);
                DOTween.To(() => 0f, r => irisMat.SetFloat("_Radius", r), open, IrisOpenTime).SetEase(Ease.OutCubic).SetUpdate(true).SetDelay(0.1f)
                    .OnComplete(() => { iris.gameObject.SetActive(false); loading = false; });
            });
    }

    static float CoverRadius(Vector2 p) =>
        Mathf.Max(Vector2.Distance(p, Vector2.zero), Vector2.Distance(p, new Vector2(Screen.width, 0f)),
                  Vector2.Distance(p, new Vector2(0f, Screen.height)), Vector2.Distance(p, new Vector2(Screen.width, Screen.height))) + 4f;

    static void EnsureIris()
    {
        if (iris != null) return;
        var mat = Resources.Load<Material>("UI_IrisWipe_MAT");
        if (mat == null) { Debug.LogWarning("[SceneLoader] Resources/UI_IrisWipe_MAT is missing; using the fade."); return; }
        EnsureOverlay();
        irisMat = new Material(mat);
        iris = new GameObject("Iris", typeof(RectTransform)).AddComponent<Image>();
        iris.transform.SetParent(overlay.transform.parent, false);
        iris.material = irisMat;
        iris.color = Color.black;
        var rt = iris.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        iris.gameObject.SetActive(false);
    }

    static void EnsureOverlay()
    {
        if (overlay != null) return;
        var go = new GameObject("SceneFade");
        Object.DontDestroyOnLoad(go);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;
        var scaler = go.AddComponent<CanvasScaler>(); // same as every other canvas in the game
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        // The fade has its own CanvasGroup, so fading it never hides the iris next to it.
        var fade = new GameObject("Fade", typeof(RectTransform));
        fade.transform.SetParent(go.transform, false);
        var frt = (RectTransform)fade.transform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = frt.offsetMax = Vector2.zero;
        overlay = fade.AddComponent<CanvasGroup>();
        overlay.alpha = 0f;
        overlay.blocksRaycasts = false;

        var img = new GameObject("Black", typeof(RectTransform)).AddComponent<Image>();
        img.transform.SetParent(fade.transform, false);
        img.color = Color.black;
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        overlay = null;
        iris = null;
        irisMat = null;
        loading = false;
    }
}
