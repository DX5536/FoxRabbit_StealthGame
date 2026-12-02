using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The ending CG. Soft steam keeps rising along the mug's inked steam strokes; the present drops onto the desk, squashes and bounces to rest
/// (a little dust puff on each landing); the thank-you letters hop in one by one and keep bobbing; then the Back button appears.
/// Steam puffs are made at runtime from a soft round texture, so only the art and UI need to be in the scene.
/// </summary>
public class EndingCG : MonoBehaviour
{
    [Header("Steam")]
    [Tooltip("One object per inked steam stroke; its children (in order, from the mug up) are the points the puffs follow.")]
    [SerializeField] Transform[] steamPaths;
    [SerializeField] float steamInterval = 0.09f;
    [SerializeField] float steamLife = 4.5f;
    [Tooltip("Puff size (world units) leaving the mug and at the end of the stroke.")]
    [SerializeField] Vector2 steamSize = new Vector2(0.9f, 3.6f);
    [Tooltip("Random sideways spread around the stroke (world units).")]
    [SerializeField] float steamSpread = 0.35f;
    [SerializeField] Color steamColor = new Color(1f, 0.99f, 0.96f, 0.38f);
    [SerializeField] int steamSortingOrder = 5;

    [Header("Present")]
    [SerializeField] Transform present;
    [SerializeField] float presentDelay = 1.2f;
    [Tooltip("How far above its resting place the present starts (world units).")]
    [SerializeField] float dropHeight = 13f; // the present is ~7 tall: start fully above the screen
    [SerializeField] float fallTime = 0.6f;

    [Header("Text & button")]
    [SerializeField] TMP_Text[] lines;
    [Tooltip("Optional line (also listed in Lines) that shows the speedrun time; hidden when the timer is off.")]
    [SerializeField] TMP_Text finalTime;
    [SerializeField] float textDelayAfterLanding = 0.8f;
    [SerializeField] float lineGap = 0.9f;
    [Tooltip("Seconds between two letters popping in.")]
    [SerializeField] float letterDelay = 0.035f;
    [SerializeField] float letterPopTime = 0.45f;
    [Tooltip("Idle bob of the letters once shown (pixels).")]
    [SerializeField] float bobAmount = 4f;
    [SerializeField] CanvasGroup backButton;
    [SerializeField] float buttonDelayAfterText = 1.4f;
    [SerializeField] string menuScene = "Assets/Scenes/00_Menu.unity";

    Sprite puff;
    float steamClock;
    int steamNext;
    float[] lineStart;

    void Start()
    {
        puff = MakePuffSprite();
        if (finalTime != null)
        {
            finalTime.gameObject.SetActive(SpeedrunTimer.Enabled);
            finalTime.text = "Time  " + SpeedrunTimer.Format(SpeedrunTimer.Elapsed);
        }
        lineStart = new float[lines.Length];
        for (int i = 0; i < lines.Length; i++) { lineStart[i] = -1f; if (lines[i] != null) lines[i].alpha = 0f; }
        if (backButton != null)
        {
            backButton.alpha = 0f;
            backButton.interactable = backButton.blocksRaycasts = false;
            if (backButton.TryGetComponent(out Button b)) b.onClick.AddListener(() => SceneLoader.Load(menuScene));
        }
        if (present != null) StartCoroutine(PresentAfterTransition());
    }

    // The present waits off-screen until the iris has opened, so it never hangs half in view.
    System.Collections.IEnumerator PresentAfterTransition()
    {
        var sr = present.GetComponent<Renderer>();
        if (sr != null) sr.enabled = false;
        while (SceneLoader.Busy) yield return null;
        if (sr != null) sr.enabled = true;
        PlayPresent();
    }

    void Update()
    {
        AnimateLetters();
        if (steamPaths == null || steamPaths.Length == 0) return;
        steamClock += Time.deltaTime;
        while (steamClock >= steamInterval)
        {
            steamClock -= steamInterval;
            var path = steamPaths[steamNext++ % steamPaths.Length];
            if (path != null && path.childCount >= 2) SteamPuff(path);
        }
    }

    void PlayPresent()
    {
        Vector3 rest = present.position, baseScale = present.localScale;
        // Pivot at the bottom so squash/stretch happens on the desk, not around the middle.
        present.position = rest + Vector3.up * dropHeight;
        present.localEulerAngles = new Vector3(0f, 0f, -9f);
        present.localScale = new Vector3(baseScale.x * 0.92f, baseScale.y * 1.1f, 1f); // stretched while falling

        float bounce1 = 0.7f, bounce2 = 0.22f;
        var s = DOTween.Sequence().SetLink(gameObject).SetDelay(presentDelay);
        s.Append(present.DOMove(rest, fallTime).SetEase(Ease.InQuad));
        s.Join(present.DOLocalRotate(new Vector3(0f, 0f, 4f), fallTime).SetEase(Ease.InOutSine));
        // landing 1: squash, dust, hop
        s.AppendCallback(() => Dust(rest));
        s.Append(present.DOScale(new Vector3(baseScale.x * 1.12f, baseScale.y * 0.84f, 1f), 0.08f).SetEase(Ease.OutQuad));
        s.Append(present.DOMoveY(rest.y + bounce1, 0.26f).SetEase(Ease.OutQuad));
        s.Join(present.DOScale(new Vector3(baseScale.x * 0.97f, baseScale.y * 1.04f, 1f), 0.26f));
        s.Join(present.DOLocalRotate(new Vector3(0f, 0f, -3f), 0.26f));
        s.Append(present.DOMoveY(rest.y, 0.22f).SetEase(Ease.InQuad));
        // landing 2: small squash, small hop
        s.AppendCallback(() => Dust(rest, 0.5f));
        s.Append(present.DOScale(new Vector3(baseScale.x * 1.05f, baseScale.y * 0.95f, 1f), 0.06f));
        s.Append(present.DOMoveY(rest.y + bounce2, 0.14f).SetEase(Ease.OutQuad));
        s.Join(present.DOScale(baseScale, 0.14f));
        s.Append(present.DOMoveY(rest.y, 0.12f).SetEase(Ease.InQuad));
        // settle: a wobble back to straight
        s.Append(present.DOLocalRotate(Vector3.zero, 0.5f).SetEase(Ease.OutElastic, 1.2f, 0.35f));
        s.Join(present.DOPunchScale(new Vector3(0.03f, -0.03f, 0f), 0.35f, 5, 0.5f));
        s.AppendInterval(textDelayAfterLanding);
        s.AppendCallback(ShowText);
    }

    void ShowText()
    {
        for (int i = 0; i < lines.Length; i++) lineStart[i] = Time.time + i * lineGap;
        if (backButton == null) return;
        float textDone = (lines.Length - 1) * lineGap + LongestLine() * letterDelay + letterPopTime;
        DOTween.Sequence().SetLink(gameObject)
            .AppendInterval(textDone + buttonDelayAfterText)
            .Append(backButton.DOFade(1f, 0.5f))
            .AppendCallback(() => backButton.interactable = backButton.blocksRaycasts = true);
    }

    int LongestLine()
    {
        int n = 0;
        foreach (var l in lines) if (l != null) n = Mathf.Max(n, l.text.Length);
        return n;
    }

    // Letters hop up into place one after another (overshoot + a small spin), then keep bobbing in a slow wave.
    void AnimateLetters()
    {
        if (lineStart == null) return;
        for (int li = 0; li < lines.Length; li++)
        {
            var tmp = lines[li];
            if (tmp == null || lineStart[li] < 0f || Time.time < lineStart[li]) continue;
            if (tmp.alpha < 1f) tmp.alpha = 1f;
            tmp.ForceMeshUpdate();
            var info = tmp.textInfo;
            for (int c = 0; c < info.characterCount; c++)
            {
                var ch = info.characterInfo[c];
                if (!ch.isVisible) continue;
                float e = Mathf.Clamp01((Time.time - lineStart[li] - c * letterDelay) / letterPopTime);
                float pop = EaseOutBack(e);
                float bob = Mathf.Sin(Time.time * 2.2f + c * 0.45f + li) * bobAmount * Mathf.Clamp01(e * 2f - 1f);
                Vector3 offset = new Vector3(0f, (1f - pop) * -60f + bob, 0f);
                float scale = Mathf.Lerp(0.4f, 1f, pop);
                float spin = (1f - e) * (c % 2 == 0 ? 25f : -25f);

                int m = ch.materialReferenceIndex, v = ch.vertexIndex;
                var verts = info.meshInfo[m].vertices;
                Vector3 mid = (verts[v] + verts[v + 2]) * 0.5f;
                var tr = Matrix4x4.TRS(mid + offset, Quaternion.Euler(0f, 0f, spin), Vector3.one * scale);
                for (int k = 0; k < 4; k++) verts[v + k] = tr.MultiplyPoint3x4(verts[v + k] - mid);
                var cols = info.meshInfo[m].colors32;
                byte a = (byte)(Mathf.Clamp01(e * 2.5f) * 255);
                for (int k = 0; k < 4; k++) cols[v + k].a = a;
            }
            tmp.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }
    }

    static float EaseOutBack(float x) { const float c1 = 1.9f, c3 = c1 + 1f; return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f); }

    void Dust(Vector3 at, float strength = 1f)
    {
        for (int i = 0; i < 6; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            var p = Puff(at + new Vector3(side * Random.Range(1.5f, 2.6f), 0.15f, 0f), 0.5f * strength, 0.6f,
                         new Color(0.85f, 0.83f, 0.8f, 0.6f * strength), Random.Range(0.35f, 0.6f) * strength, side * 1.2f * strength);
            p.sortingOrder = steamSortingOrder + 20; // in front of the present's foot
        }
    }

    // One soft blob drifting up along a stroke: small and faint at the mug, swelling into a big cloud at the stroke's end.
    void SteamPuff(Transform path)
    {
        var offset = (Vector3)(Random.insideUnitCircle * steamSpread);
        var points = new Vector3[path.childCount];
        for (int i = 0; i < points.Length; i++) points[i] = path.GetChild(i).position + offset * (0.4f + i / (float)points.Length);

        var go = new GameObject("Steam");
        go.transform.SetParent(transform, false);
        go.transform.position = points[0];
        go.transform.localScale = Vector3.one * steamSize.x;
        go.transform.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = puff;
        sr.sortingOrder = steamSortingOrder;
        sr.color = new Color(steamColor.r, steamColor.g, steamColor.b, 0f);
        float life = steamLife * Random.Range(0.85f, 1.15f);
        DOTween.Sequence().SetLink(go)
            .Join(go.transform.DOPath(points, life, PathType.CatmullRom).SetEase(Ease.OutSine))
            .Join(go.transform.DOScale(steamSize.y * Random.Range(0.8f, 1.15f), life).SetEase(Ease.OutQuad))
            .Join(go.transform.DORotate(new Vector3(0f, 0f, Random.Range(-60f, 60f)), life, RotateMode.LocalAxisAdd))
            .Join(sr.DOFade(steamColor.a, life * 0.3f))
            .Insert(life * 0.55f, sr.DOFade(0f, life * 0.45f).SetEase(Ease.InSine))
            .OnComplete(() => Destroy(go));
    }

    SpriteRenderer Puff(Vector3 from, float rise, float life, Color color, float size, float drift = 0f)
    {
        var go = new GameObject("Puff");
        go.transform.SetParent(transform, false);
        go.transform.position = from + new Vector3(Random.Range(-0.25f, 0.25f), 0f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = puff;
        sr.sortingOrder = steamSortingOrder;
        sr.color = new Color(color.r, color.g, color.b, 0f);
        go.transform.localScale = Vector3.one * size * 0.5f;
        float sway = Random.Range(-0.5f, 0.5f) + drift;
        DOTween.Sequence().SetLink(go)
            .Join(go.transform.DOMove(from + new Vector3(sway, rise, 0f), life).SetEase(Ease.OutSine))
            .Join(go.transform.DOScale(size * Random.Range(1.4f, 2f), life).SetEase(Ease.OutSine))
            .Join(sr.DOFade(color.a, life * 0.25f))
            .Insert(life * 0.35f, sr.DOFade(0f, life * 0.65f).SetEase(Ease.InSine))
            .OnComplete(() => Destroy(go));
        return sr;
    }

    // A soft white blob (radial falloff), one world unit across at scale 1.
    static Sprite MakePuffSprite()
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }
}
