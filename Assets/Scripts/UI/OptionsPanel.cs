using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Music / SFX volume, text speed, difficulty, keybinding and Back. Every field except the volume sliders is optional.
/// Open() / Close() just toggle the GameObject and raise events - add your own animation on those events
/// (or on the panel's OnEnable).
/// </summary>
public class OptionsPanel : MonoBehaviour
{
    [SerializeField] Slider musicSlider;
    [SerializeField] Slider sfxSlider;
    [Tooltip("Optional: text / comic speed, saved as OptionsPanel.TextSpeed (0 slow - 1 fast).")]
    [SerializeField] Slider textSpeedSlider;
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

    const string TextSpeedKey = "text_speed";
    /// <summary>Text / comic speed chosen in Options, 0 (slow) to 1 (fast).</summary>
    public static float TextSpeed => PlayerPrefs.GetFloat(TextSpeedKey, 0.5f);

    void Awake()
    {
        musicSlider.onValueChanged.AddListener(v => SoundManager.Instance?.SetMusicVolume(v));
        sfxSlider.onValueChanged.AddListener(v => SoundManager.Instance?.SetSfxVolume(v));
        if (textSpeedSlider != null) textSpeedSlider.onValueChanged.AddListener(v => PlayerPrefs.SetFloat(TextSpeedKey, v));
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
        if (textSpeedSlider != null) textSpeedSlider.SetValueWithoutNotify(TextSpeed);
        if (SoundManager.Instance == null) return;
        musicSlider.SetValueWithoutNotify(SoundManager.Instance.MusicVolume01);
        sfxSlider.SetValueWithoutNotify(SoundManager.Instance.SfxVolume01);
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
