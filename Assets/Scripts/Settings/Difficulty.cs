using UnityEngine;

public enum DifficultyLevel { Easy, Normal, Hard }

/// <summary>
/// Game difficulty, chosen in Options and saved in PlayerPrefs.
/// Multipliers are applied on top of the values set in the Inspector / ScriptableObjects:
///   Easy   : Tetra recharges faster, time stop lasts longer, guards react slower, timed doors stay open longer,
///            dozing guards sleep longer.
///   Normal : some slack on the time stop, timed doors and naps; Hard plays the level's raw tuning (or harsher).
/// </summary>
public static class Difficulty
{
    const string Key = "difficulty";
    static DifficultyLevel? current;

    public static DifficultyLevel Current
    {
        get => current ??= (DifficultyLevel)PlayerPrefs.GetInt(Key, (int)DifficultyLevel.Normal);
        set
        {
            current = value;
            PlayerPrefs.SetInt(Key, (int)value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Tetra's hourglass refill time.</summary>
    public static float TimeStopCooldown => Pick(0.7f, 1f, 1.35f);
    /// <summary>How long a time stop lasts.</summary>
    public static float TimeStopDuration => Pick(1.6f, 1.25f, 0.75f);
    /// <summary>Seconds a guard needs to see you before you're caught.</summary>
    public static float GuardReactionTime => Pick(1.6f, 1f, 0.6f);
    /// <summary>How long a time-gated door stays open. Easy stays under the run time of the stage 1 practice doors (~1.9s).</summary>
    public static float DoorOpenTime => Pick(1.3f, 1.2f, 1f);
    /// <summary>How long a dozing guard sleeps.</summary>
    public static float DozeSleepTime => Pick(1.4f, 1.2f, 1f);

    static float Pick(float easy, float normal, float hard) =>
        Current == DifficultyLevel.Easy ? easy : Current == DifficultyLevel.Hard ? hard : normal;
}
