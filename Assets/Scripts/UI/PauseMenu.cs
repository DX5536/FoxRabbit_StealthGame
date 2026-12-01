using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// [Esc] pauses: Resume, Restart (from the last checkpoint), and an exit button that asks before going to the main menu.
/// Freezes time and player input; disabled on the game over / level complete screen.
/// Options is optional: leave it empty for no options in the pause screen.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] GameObject pausePanel;
    [SerializeField] OptionsPanel optionsPanel;
    [Tooltip("\"Are you sure?\" prompt shown by the exit button (AskExit). Empty = exit straight away.")]
    [SerializeField] GameObject exitConfirm;
    [Tooltip("Build index of the main menu.")]
    [SerializeField] string menuScene = "Assets/Scenes/00_Menu.unity";

    public static bool IsPaused { get; private set; }

    bool inputBeforePause;

    void Start()
    {
        IsPaused = false;
        pausePanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.gameObject.SetActive(false);
        if (exitConfirm != null) exitConfirm.SetActive(false);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame || KeybindRow.IsListening || GameOver_Manager.IsGameOver) return;

        if (!IsPaused) Pause();
        else if (exitConfirm != null && exitConfirm.activeSelf) CancelExit(); // Esc = back
        else if (optionsPanel != null && optionsPanel.gameObject.activeSelf) optionsPanel.Close();
        else Resume();
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        if (PlayerController.Instance != null)
        {
            inputBeforePause = PlayerController.Instance.InputEnabled; // false during the VN intro: keep it that way
            PlayerController.Instance.InputEnabled = false;
        }
        if (exitConfirm != null) exitConfirm.SetActive(false);
        pausePanel.SetActive(true);
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (PlayerController.Instance != null) PlayerController.Instance.InputEnabled = inputBeforePause;
        if (optionsPanel != null) optionsPanel.gameObject.SetActive(false);
        if (exitConfirm != null) exitConfirm.SetActive(false);
        pausePanel.SetActive(false);
    }

    public void OpenOptions()
    {
        if (optionsPanel == null) return;
        pausePanel.SetActive(false);
        optionsPanel.Open();
    }

    /// <summary>Exit button: shows the "are you sure?" prompt (or exits straight away if there is none).</summary>
    public void AskExit()
    {
        if (exitConfirm != null) exitConfirm.SetActive(true);
        else MainMenu();
    }

    public void CancelExit()
    {
        if (exitConfirm != null) exitConfirm.SetActive(false);
    }

    /// <summary>Hooked to OptionsPanel.onClosed.</summary>
    public void BackFromOptions()
    {
        if (IsPaused) pausePanel.SetActive(true);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        if (GameOver_Manager.Instance != null) GameOver_Manager.Instance.Restart();
        else SceneLoader.Load(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    public void MainMenu()
    {
        IsPaused = false;
        SceneLoader.Load(menuScene);
    }

    void OnDestroy()
    {
        if (IsPaused) Time.timeScale = 1f;
        IsPaused = false;
    }
}
