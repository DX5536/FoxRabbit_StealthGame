using TMPro;
using UnityEngine;

/// <summary>
/// Optional speedrun timer (Options > Speedrun Timer). Counts real time: Tetra's time stop, slow motion and Restart
/// from a checkpoint don't pause it. Start Game resets it, reaching the goal stops it, the ending shows the result.
/// Put one in the level with a label; the time keeps counting even while the label is hidden.
/// </summary>
public class SpeedrunTimer : MonoBehaviour
{
    const string PrefKey = "speedrun_timer";

    [SerializeField] TMP_Text label;

    static float elapsed;
    static bool finished;
    static int enabledCache = -1;

    public static float Elapsed => elapsed;

    public static bool Enabled
    {
        get { if (enabledCache < 0) enabledCache = PlayerPrefs.GetInt(PrefKey, 0); return enabledCache == 1; }
        set { enabledCache = value ? 1 : 0; PlayerPrefs.SetInt(PrefKey, enabledCache); }
    }

    public static void ResetRun() { elapsed = 0f; finished = false; }
    public static void Finish() => finished = true;

    /// <summary>mm:ss.cc</summary>
    public static string Format(float seconds) => $"{(int)(seconds / 60f):00}:{seconds % 60f:00.00}";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { ResetRun(); enabledCache = -1; }

    void Update()
    {
        if (!finished) elapsed += Time.unscaledDeltaTime; // real time, whatever the game's clock does
        if (label == null) return;
        if (label.gameObject.activeSelf != Enabled) label.gameObject.SetActive(Enabled);
        if (Enabled) label.text = Format(elapsed);
    }
}
