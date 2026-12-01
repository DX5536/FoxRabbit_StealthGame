using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Plays the hover sound when the pointer enters a usable control. SoundManager adds it to every Selectable.</summary>
public class UIHoverSound : MonoBehaviour, IPointerEnterHandler
{
    Selectable selectable;
    bool isSwitch; // StripeSwitch sliders are non-interactable on purpose but still clickable

    void Awake()
    {
        selectable = GetComponent<Selectable>();
        isSwitch = GetComponent<StripeSwitch>() != null;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (selectable != null && !selectable.IsInteractable() && !isSwitch) return;
        if (SoundManager.Instance != null) SoundManager.Instance.PlayHover();
    }
}
