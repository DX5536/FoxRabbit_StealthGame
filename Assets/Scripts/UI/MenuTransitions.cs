using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Main menu Options transition. OpenOptions: the art panel slides off to the right, then the Options panel slides in
/// and its stripes shoot in one after another along their slant. CloseOptions plays it backwards.
/// Hook: MenuController.onOpenOptions -> OpenOptions, MenuController.onBackToMain -> CloseOptions.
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

    public bool OptionsOpen { get; private set; }

    Vector2 artHome, optionsParked;
    readonly List<Vector2> staggerHome = new List<Vector2>();
    Sequence seq;

    void Awake()
    {
        if (artPanel != null) artHome = artPanel.anchoredPosition;
        if (optionsPanel != null) optionsParked = optionsPanel.anchoredPosition;
        foreach (var s in staggered) staggerHome.Add(s != null ? s.anchoredPosition : Vector2.zero);
    }

    public void OpenOptions()
    {
        if (OptionsOpen) return;
        OptionsOpen = true;
        seq?.Kill();
        seq = DOTween.Sequence().SetLink(gameObject);
        if (artPanel != null) seq.Append(artPanel.DOAnchorPos(artHome + Vector2.right * artAwayDistance, duration * 0.8f).SetEase(Ease.InBack, 1.2f));
        if (optionsPanel != null) seq.Insert(duration * 0.35f, optionsPanel.DOAnchorPos(optionsOpenPosition, duration).SetEase(Ease.OutCubic));
        for (int i = 0; i < staggered.Count; i++)
        {
            if (staggered[i] == null) continue;
            staggered[i].anchoredPosition = staggerHome[i] + staggerFrom;
            seq.Insert(duration * 0.45f + i * staggerDelay, staggered[i].DOAnchorPos(staggerHome[i], duration * 1.1f).SetEase(Ease.OutExpo));
        }
    }

    public void CloseOptions()
    {
        if (!OptionsOpen) return; // Back from Credits also lands here
        OptionsOpen = false;
        seq?.Kill();
        seq = DOTween.Sequence().SetLink(gameObject);
        for (int i = staggered.Count - 1; i >= 0; i--)
        {
            if (staggered[i] == null) continue;
            seq.Insert((staggered.Count - 1 - i) * staggerDelay * 0.6f, staggered[i].DOAnchorPos(staggerHome[i] + staggerFrom, duration * 0.6f).SetEase(Ease.InCubic));
        }
        if (optionsPanel != null) seq.Insert(duration * 0.3f, optionsPanel.DOAnchorPos(optionsParked, duration * 0.8f).SetEase(Ease.InCubic));
        if (artPanel != null) seq.Insert(duration * 0.55f, artPanel.DOAnchorPos(artHome, duration).SetEase(Ease.OutBack, 1.1f));
    }
}
