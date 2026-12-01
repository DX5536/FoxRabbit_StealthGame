using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Music / SFX volume, speedrun timer switch, difficulty, keybinding and Back. Every field except the volume sliders is optional.
/// Open() / Close() just toggle the GameObject and raise events - add your own animation on those events
/// (or on the panel's OnEnable).
/// </summary>
public class OptionsPanel : MonoBehaviour
{
    [SerializeField] Slider musicSlider;
    [SerializeField] Slider sfxSlider;
    [Tooltip("Optional: on/off stripe for the speedrun timer (needs a StripeSwitch).")]
    [SerializeField] Slider timerSwitch;
    [SerializeField] TMPro.TMP_Text timerLabel;
    [Tooltip("Easy / Normal / Hard, in that order. Put them in one ToggleGroup so only one can be on.")]
    [SerializeField] Toggle[] difficultyToggles = new Toggle[3];
    [Tooltip("Rows are created here, one per GameAction, from the template.")]
    [SerializeField] Transform keybindContainer;
    [SerializeField] KeybindRow rowTemplate;
    [SerializeField] Button resetKeysButton;
    [SerializeField] Button backButton;
    [Tooltip("Hide the panel on Back (Pause menu). Untick when your own tween moves it away (Main Menu).")]
    [SerializeField] bool deactivateOnClose = true;

    public UnityEvent onOpened;
    public UnityEvent onClosed;

    bool built;

    void Awake()
    {
        // The stripes fill white from the bottom: all blue = full volume, all white = silent.
        musicSlider.onValueChanged.AddListener(v => SoundManager.Instance?.SetMusicVolume(1f - v));
        sfxSlider.onValueChanged.AddListener(v => SoundManager.Instance?.SetSfxVolume(1f - v));
        foreach (var s in new[] { musicSlider, sfxSlider, timerSwitch })
            if (s != null) s.onValueChanged.AddListener(_ => ShowHandle(s));
        if (timerSwitch != null) timerSwitch.onValueChanged.AddListener(v => { SpeedrunTimer.Enabled = v > 0.01f; ShowTimerLabel(); });
        if (resetKeysButton != null) resetKeysButton.onClick.AddListener(Keybinds.ResetAll);
        if (backButton != null) backButton.onClick.AddListener(Close);
        for (int i = 0; i < difficultyToggles.Length; i++)
        {
            if (difficultyToggles[i] == null) continue; // panels built before difficulty existed
            var level = (DifficultyLevel)i;
            difficultyToggles[i].onValueChanged.AddListener(on => { if (on) Difficulty.Current = level; });
        }
        BuildRows();
    }

    void OnEnable()
    {
        int current = (int)Difficulty.Current;
        for (int i = 0; i < difficultyToggles.Length; i++)
            if (difficultyToggles[i] != null) difficultyToggles[i].SetIsOnWithoutNotify(i == current);
        if (timerSwitch != null) timerSwitch.SetValueWithoutNotify(SpeedrunTimer.Enabled ? StripeSwitch.OnValue : 0f);
        ShowTimerLabel();
        if (SoundManager.Instance != null)
        {
            musicSlider.SetValueWithoutNotify(1f - SoundManager.Instance.MusicVolume01);
            sfxSlider.SetValueWithoutNotify(1f - SoundManager.Instance.SfxVolume01);
        }
        foreach (var s in new[] { musicSlider, sfxSlider, timerSwitch }) ShowHandle(s);
    }

    // The black edge line on top of the white fill; a fully blue stripe has no edge to draw.
    static void ShowHandle(Slider s)
    {
        if (s != null && s.handleRect != null && s.handleRect.TryGetComponent(out Graphic g)) g.enabled = s.value > 0.001f;
    }

    void ShowTimerLabel()
    {
        if (timerLabel != null) timerLabel.text = SpeedrunTimer.Enabled ? "Timer: On" : "Timer: Off";
    }

    public void Open()
    {
        gameObject.SetActive(true);
        onOpened?.Invoke();
    }

    public void Close()
    {
        if (KeybindRow.IsListening) return; // Esc / Back while rebinding just cancels the rebinding
        if (deactivateOnClose) gameObject.SetActive(false);
        onClosed?.Invoke();
    }

    void BuildRows()
    {
        if (built || rowTemplate == null) return;
        built = true;
        rowTemplate.gameObject.SetActive(false);
        foreach (GameAction action in Enum.GetValues(typeof(GameAction)))
        {
            var row = Instantiate(rowTemplate, keybindContainer);
            row.gameObject.SetActive(true);
            row.Init(action);
        }
    }
}
