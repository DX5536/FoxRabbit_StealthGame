using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hover / press feedback for a button: grows a little and tints its label on hover (and keyboard / pad selection),
/// dips on press, and draws an optional underline that sweeps in under the label.
/// Works on scaled and rotated buttons (it scales relative to the start size).
/// </summary>
[RequireComponent(typeof(Selectable))]
public class UIButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [SerializeField] TMP_Text label;
    [SerializeField] Color hoverColor = new Color(0.62f, 0.08f, 0.1f);
    [SerializeField] float hoverScale = 1.08f;
    [SerializeField] float pressScale = 0.94f;
    [Tooltip("Optional bar under the label; its X scale sweeps 0 -> 1 on hover.")]
    [SerializeField] RectTransform underline;
    [SerializeField] float duration = 0.18f;

    Vector3 baseScale;
    Color normalColor; // the label's own colour from the editor
    bool hovered;

    void Awake()
    {
        baseScale = transform.localScale;
        if (label != null) normalColor = label.color;
        if (underline != null) underline.localScale = new Vector3(0f, 1f, 1f);
    }

    void OnDisable()
    {
        transform.DOKill();
        transform.localScale = baseScale;
        hovered = false;
        if (label != null) { label.DOKill(); label.color = normalColor; }
        if (underline != null) { underline.DOKill(); underline.localScale = new Vector3(0f, 1f, 1f); }
    }

    public void OnPointerEnter(PointerEventData e) => SetHover(true);
    public void OnPointerExit(PointerEventData e) => SetHover(false);
    public void OnSelect(BaseEventData e) => SetHover(true);
    public void OnDeselect(BaseEventData e) => SetHover(false);

    public void OnPointerDown(PointerEventData e) => ScaleTo(pressScale, 0.08f, Ease.OutQuad);
    public void OnPointerUp(PointerEventData e) => ScaleTo(hovered ? hoverScale : 1f, duration, Ease.OutBack);

    void SetHover(bool on)
    {
        if (hovered == on) return;
        hovered = on;
        ScaleTo(on ? hoverScale : 1f, duration, Ease.OutBack);
        if (label != null) { label.DOKill(); DOTween.To(() => label.color, c => label.color = c, on ? hoverColor : normalColor, duration).SetTarget(label).SetLink(gameObject); }
        if (underline != null) { underline.DOKill(); underline.DOScaleX(on ? 1f : 0f, duration * 1.3f).SetEase(on ? Ease.OutCubic : Ease.InCubic).SetLink(gameObject); }
    }

    void ScaleTo(float k, float time, Ease ease)
    {
        transform.DOKill();
        transform.DOScale(baseScale * k, time).SetEase(ease).SetLink(gameObject);
    }
}
