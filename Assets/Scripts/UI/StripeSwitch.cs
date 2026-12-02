using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Turns one of the Options stripes (a Slider) into an on/off switch: click anywhere on it to flip between 0 and OnValue.
/// On fills the lower part like the volume stripes, so the label (upper part) stays readable. No dragging.
/// </summary>
[RequireComponent(typeof(Slider))]
public class StripeSwitch : MonoBehaviour, IPointerClickHandler
{
    /// <summary>Slider value meaning "on" (fill stops below the label).</summary>
    public const float OnValue = 0.45f;

    Slider slider;

    void Awake()
    {
        slider = GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.interactable = false;            // no dragging; clicks come through OnPointerClick
        slider.transition = Selectable.Transition.None;
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) return;
        slider.value = slider.value > 0.01f ? 0f : OnValue;
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick(); // same click as every button
    }
}
