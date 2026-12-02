using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Options stripe look: a full-size blue copy of the stripe slides up along it as the slider value rises,
/// uncovering the white stripe underneath. The bar never stretches, so its slanted cut keeps its shape.
/// The label on the bar is moved back the other way, so the text stays still while the colours change under it.
/// </summary>
[RequireComponent(typeof(Slider))]
public class StripeBar : MonoBehaviour
{
    [Tooltip("Blue copy of the stripe (full size, inside the stripe's mask).")]
    [SerializeField] RectTransform bar;
    [Tooltip("White label inside the bar; kept in place while the bar moves.")]
    [SerializeField] RectTransform barLabel;
    [Tooltip("The stripe's own label; its text is copied to the bar label (e.g. Timer: On / Off).")]
    [SerializeField] TMPro.TMP_Text label;

    Slider slider;
    Vector2 labelHome;
    TMPro.TMP_Text barText;

    void Awake()
    {
        slider = GetComponent<Slider>();
        labelHome = barLabel.anchoredPosition;
        barText = barLabel.GetComponent<TMPro.TMP_Text>();
    }

    // Every frame instead of onValueChanged: SetValueWithoutNotify (Options opening) must move it too.
    void LateUpdate()
    {
        float y = slider.normalizedValue * bar.rect.height;
        bar.anchoredPosition = new Vector2(0f, y);
        barLabel.anchoredPosition = labelHome - new Vector2(0f, y);
        if (label != null && barText.text != label.text) barText.text = label.text;
    }
}
