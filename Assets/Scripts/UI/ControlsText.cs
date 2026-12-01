using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Fills a text with the current controls from Keybinds (updates when keys are rebound).</summary>
[RequireComponent(typeof(TMP_Text))]
public class ControlsText : MonoBehaviour
{
    [Tooltip("Separator between key and action.")]
    [SerializeField] string separator = "   ";

    TMP_Text text;

    void Awake() => text = GetComponent<TMP_Text>();
    void OnEnable() { Keybinds.Changed += Refresh; Refresh(); }
    void OnDisable() => Keybinds.Changed -= Refresh;

    void Refresh()
    {
        var sb = new StringBuilder();
        Line(sb, $"{Name(GameAction.MoveLeft)} / {Name(GameAction.MoveRight)}", "Move");
        Line(sb, Name(GameAction.Jump), "Jump");
        Line(sb, Name(GameAction.Sprint), "Sprint / show circuit");
        Line(sb, Name(GameAction.SwitchCharacter), "Switch character");
        Line(sb, Name(GameAction.Ability), "Ability");
        Line(sb, Name(GameAction.Interact), "Interact");
        Line(sb, Name(GameAction.Suitcase), "Suitcase");
        text.text = sb.ToString().TrimEnd();
    }

    void Line(StringBuilder sb, string key, string action) => sb.Append("<b>").Append(key).Append("</b>").Append(separator).Append(action).Append('\n');

    // English key names (the keyboard's display names follow the OS language, e.g. "Leer" for Space on a German layout).
    static string Name(GameAction action)
    {
        Key k = Keybinds.Get(action);
        switch (k)
        {
            case Key.LeftShift: case Key.RightShift: return "Shift";
            case Key.LeftCtrl: case Key.RightCtrl: return "Ctrl";
            case Key.LeftAlt: case Key.RightAlt: return "Alt";
            default: return k.ToString();
        }
    }
}
