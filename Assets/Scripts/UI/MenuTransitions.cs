using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Main menu Options transition. OpenOptions: the art panel slides off to the right, then the Options panel slides in
/// and its stripes shoot in one after another along their slant. CloseOptions plays it backwards.
/// Hook: MenuController.onOpenOptions -> OpenOptions, onOpenCredits -> OpenCredits, onBackToMain -> CloseOptions
/// (+ ShatterCredits.Reassemble).
/// Switching between the two: Options while the Credits glass is out mends the glass INTO the Options panel
/// (the pieces show Options Snapshot, then the real panel takes over). Credits while Options is open turns the
/// Options panel back into the artwork, then shatters it - so Back always mends into the original art.
/// </summary>
public class MenuTransitions : MonoBehaviour
{
    [SerializeField] RectTransform artPanel;
    [SerializeField] RectTransform optionsPanel;
    [Tooltip("Options panel position while open (it waits off-screen at its editor position).")]
    [SerializeField] Vector2 optionsOpenPosition = Vector2.zero;
    [Tooltip("How far the art panel moves right to get out of the way.")]
    [SerializeField] float artAwayDistance = 1300f;
    [SerializeField] float duration = 0.55f;
    [Tooltip("Pieces that fly in one after another (the stripes), in order.")]
    [SerializeField] List<RectTransform> staggered = new List<RectTransform>();
    [Tooltip("Where staggered pieces come from, relative to their resting place (along the stripe slant).")]
    [SerializeField] Vector2 staggerFrom = new Vector2(-380f, -1200f);
    [SerializeField] float staggerDelay = 0.07f;
    [Tooltip("Staggered pieces named Stripe* are claw marks: they rake down from their top end one after another.")]
    [SerializeField] float clawDelay = 0.11f;
    [SerializeField] float clawTime = 0.26f;
    [Tooltip("Sound name played as each claw lands.")]
    [SerializeField] string clawSound = "claw";

    [Header("Intro (on scene start)")]
    [SerializeField] bool playIntro = true;
    [Tooltip("Slanted bars that slash across the screen right to left before the art lands, in order.")]
    [SerializeField] List<RectTransform> introStreaks = new List<RectTransform>();
    [Tooltip("Shaken when the art lands (e.g. the main panel).")]
    [SerializeField] RectTransform shakeOnLand;
    [SerializeField] float introDelay = 0.15f;

    [Header("Credits hand-off")]
    [SerializeField] ShatterCredits credits;
    [Tooltip("Picture of the open Options panel cut to the art panel's rect (Tools > FoxRabbit > Bake Options Snapshot).")]
    [SerializeField] Texture optionsSnapshot;
    [Tooltip("Seconds the intact art takes to fade between the artwork and the Options snapshot.")]
    [SerializeField] float crossfadeDuration = 1f;

    public bool OptionsOpen { get; private set; }

    Vector2 artHome, optionsParked;
    readonly List<Vector2> staggerHome = new List<Vector2>();
    Sequence seq, intro;
    Texture mainArt;
    CanvasGroup optionsGroup;
    bool mendIntoOptions;

    void Awake()
    {
        if (credits != null && credits.Artwork != null)
        {
            mainArt = credits.Artwork.texture;
            credits.onReassembled.AddListener(OnMended);
        }
        if (optionsPanel != null && !optionsPanel.TryGetComponent(out optionsGroup)) optionsGroup = optionsPanel.gameObject.AddComponent<CanvasGroup>();
        if (artPanel != null) artHome = artPanel.anchoredPosition;
        if (optionsPanel != null) optionsParked = optionsPanel.anchoredPosition;
        foreach (var s in staggered)
        {
            if (IsClaw(s)) PivotKeepPlace(s, new Vector2(0.5f, 1f)); // claws grow from their top end
            staggerHome.Add(s != null ? s.anchoredPosition : Vector2.zero);
        }
    }

    static bool IsClaw(RectTransform r) => r != null && r.name.StartsWith("Stripe");

    static void PivotKeepPlace(RectTransform r, Vector2 pivot)
    {
        Vector2 d = pivot - r.pivot;
        var shift = new Vector3(d.x * r.rect.width * r.localScale.x, d.y * r.rect.height * r.localScale.y, 0f);
        r.pivot = pivot;
        r.localPosition += r.localRotation * shift;
    }

    // One claw: rakes down from nothing, thin and over-rotated, snapping to full width as it lands.
    void Claw(Sequence s, RectTransform r, float at)
    {
        var rest = r.localEulerAngles;
        r.localScale = new Vector3(0.55f, 0f, 1f);
        r.localEulerAngles = rest + new Vector3(0f, 0f, 5f);
        s.Insert(at, r.DOScaleY(1f, clawTime).SetEase(Ease.OutExpo));
        s.Insert(at + clawTime * 0.35f, r.DOScaleX(1f, clawTime * 0.8f).SetEase(Ease.OutQuart));
        s.Insert(at, r.DOLocalRotate(rest, clawTime * 1.3f).SetEase(Ease.OutQuart));
        s.InsertCallback(at + clawTime * 0.3f, () => { if (SoundManager.Instance != null) SoundManager.Instance.PlaySFX(clawSound); });
    }

    void Start()
    {
        foreach (var s in introStreaks) if (s != null) s.gameObject.SetActive(false);
        if (playIntro) PlayIntro();
    }

    /// <summary>Streaks slash across, then the art panel slams in from the right, tilted, and snaps straight.</summary>
    public void PlayIntro()
    {
        if (artPanel == null) return;
        intro?.Kill(true);
        var seq = intro = DOTween.Sequence().SetLink(gameObject);
        float w = ((RectTransform)artPanel.parent).rect.width;
        for (int i = 0; i < introStreaks.Count; i++)
        {
            var s = introStreaks[i];
            if (s == null) continue;
            float y = s.anchoredPosition.y;
            seq.InsertCallback(introDelay + i * 0.08f, () => { s.gameObject.SetActive(true); s.anchoredPosition = new Vector2(w, y); });
            seq.Insert(introDelay + i * 0.08f, s.DOAnchorPosX(-w, 0.35f).SetEase(Ease.InOutQuart));
            seq.InsertCallback(introDelay + i * 0.08f + 0.35f, () => s.gameObject.SetActive(false));
        }
        float land = introDelay + 0.25f;
        artPanel.anchoredPosition = artHome + Vector2.right * artAwayDistance;
        artPanel.localEulerAngles = new Vector3(0f, 0f, -10f);
        artPanel.localScale = Vector3.one * 1.15f;
        seq.Insert(land, artPanel.DOAnchorPos(artHome, 0.45f).SetEase(Ease.OutExpo));
        seq.Insert(land + 0.1f, artPanel.DOLocalRotate(Vector3.zero, 0.5f).SetEase(Ease.OutBack, 2.5f));
        seq.Insert(land + 0.1f, artPanel.DOScale(1f, 0.4f).SetEase(Ease.OutBack, 2f));
        if (shakeOnLand != null) seq.Insert(land + 0.3f, shakeOnLand.DOShakeAnchorPos(0.25f, 14f, 30));
    }

    public void OpenOptions()
    {
        if (OptionsOpen || mendIntoOptions) return;
        if (credits != null && credits.IsShattered && optionsSnapshot != null)
        {
            // Glass is out: mend it back into the artwork first, OnMended then fades the artwork into Options.
            mendIntoOptions = true;
            credits.Reassemble();
            return;
        }
        OptionsOpen = true;
        intro?.Kill(true); // pressed during the intro: land the art first
        seq?.Kill();
        if (optionsGroup != null) optionsGroup.alpha = 1f;
        seq = DOTween.Sequence().SetLink(gameObject);
        if (artPanel != null) seq.Append(artPanel.DOAnchorPos(artHome + Vector2.right * artAwayDistance, duration * 0.8f).SetEase(Ease.InBack, 1.2f));
        if (optionsPanel != null) seq.Insert(duration * 0.35f, optionsPanel.DOAnchorPos(optionsOpenPosition, duration).SetEase(Ease.OutCubic));
        float clawStart = duration * 0.75f, lastClaw = -1f;
        int claws = 0;
        for (int i = 0; i < staggered.Count; i++)
        {
            if (staggered[i] == null) continue;
            if (IsClaw(staggered[i]))
            {
                staggered[i].anchoredPosition = staggerHome[i];
                lastClaw = clawStart + claws++ * clawDelay;
                Claw(seq, staggered[i], lastClaw);
                continue;
            }
            staggered[i].anchoredPosition = staggerHome[i] + staggerFrom;
            seq.Insert(duration * 0.45f + i * staggerDelay, staggered[i].DOAnchorPos(staggerHome[i], duration * 1.1f).SetEase(Ease.OutExpo));
        }
        // the last claw's impact jolts the whole panel
        if (lastClaw >= 0f && optionsPanel != null)
            seq.Insert(lastClaw + clawTime * 0.5f, optionsPanel.DOShakeAnchorPos(0.2f, 9f, 28, 90f, false, true));
    }

    void OnMended()
    {
        if (!mendIntoOptions) return;
        mendIntoOptions = false;
        OptionsOpen = true;
        seq?.Kill();
        // The real panel waits invisible under the art panel; the artwork crossfades into its snapshot,
        // then the real panel fades in under it and the art panel leaves.
        optionsPanel.anchoredPosition = optionsOpenPosition;
        for (int i = 0; i < staggered.Count; i++)
            if (staggered[i] != null) { staggered[i].anchoredPosition = staggerHome[i]; staggered[i].localScale = Vector3.one; }
        if (optionsGroup != null) optionsGroup.alpha = 0f;
        seq = DOTween.Sequence().SetLink(gameObject);
        Crossfade(seq, mainArt, optionsSnapshot);
        if (optionsGroup != null) seq.Append(optionsGroup.DOFade(1f, 0.3f));
        seq.AppendCallback(() =>
        {
            artPanel.anchoredPosition = artHome + Vector2.right * artAwayDistance;
            credits.SetArt(mainArt); // off-screen now; CloseOptions slides the real art back
        });
    }

    public void OpenCredits()
    {
        if (credits == null || credits.IsShattered || mendIntoOptions) return;
        if (!OptionsOpen || optionsSnapshot == null) { credits.Shatter(); return; }

        // Options is open: the art panel comes back as the Options snapshot (on top, so nothing jumps),
        // the real panel fades out under it, the snapshot crossfades into the artwork, then it breaks.
        OptionsOpen = false;
        intro?.Kill(true);
        seq?.Kill();
        artPanel.anchoredPosition = artHome;
        seq = DOTween.Sequence().SetLink(gameObject);
        Crossfade(seq, optionsSnapshot, mainArt);
        if (optionsGroup != null) seq.Insert(0f, optionsGroup.DOFade(0f, 0.3f));
        seq.InsertCallback(0.3f, () =>
        {
            optionsPanel.anchoredPosition = optionsParked;
            if (optionsGroup != null) optionsGroup.alpha = 1f;
        });
        seq.AppendCallback(credits.Shatter);
    }

    /// <summary>Appends to s: the intact art goes from one picture to the other (old fades out on top, new fades in).</summary>
    void Crossfade(Sequence s, Texture from, Texture to)
    {
        var art = credits.Artwork;
        var ghost = Instantiate(art, art.transform.parent);
        ghost.transform.SetSiblingIndex(art.transform.GetSiblingIndex() + 1);
        ghost.raycastTarget = false;
        ghost.texture = from;
        ghost.color = Color.white;
        credits.SetArt(to);
        art.color = new Color(1f, 1f, 1f, 0f);
        void Cleanup() { if (ghost != null) Destroy(ghost.gameObject); art.color = Color.white; }
        s.Append(ghost.DOFade(0f, crossfadeDuration).SetEase(Ease.InOutSine));
        s.Join(art.DOFade(1f, crossfadeDuration).SetEase(Ease.InOutSine));
        s.AppendCallback(Cleanup);
        s.OnKill(Cleanup); // interrupted: never leave the ghost behind
    }

    public void CloseOptions()
    {
        if (!OptionsOpen) return; // Back from Credits also lands here
        OptionsOpen = false;
        intro?.Kill(true);
        seq?.Kill();
        seq = DOTween.Sequence().SetLink(gameObject);
        for (int i = staggered.Count - 1; i >= 0; i--)
        {
            if (staggered[i] == null) continue;
            float at = (staggered.Count - 1 - i) * staggerDelay * 0.6f;
            if (IsClaw(staggered[i])) seq.Insert(at, staggered[i].DOScaleY(0f, clawTime * 0.6f).SetEase(Ease.InCubic)); // claws retract upward
            else seq.Insert(at, staggered[i].DOAnchorPos(staggerHome[i] + staggerFrom, duration * 0.6f).SetEase(Ease.InCubic));
        }
        if (optionsPanel != null) seq.Insert(duration * 0.3f, optionsPanel.DOAnchorPos(optionsParked, duration * 0.8f).SetEase(Ease.InCubic));
        if (artPanel != null) seq.Insert(duration * 0.55f, artPanel.DOAnchorPos(artHome, duration).SetEase(Ease.OutBack, 1.1f));
    }
}
