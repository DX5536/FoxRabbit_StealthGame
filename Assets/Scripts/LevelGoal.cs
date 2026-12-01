using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>Reaching this trigger completes the level.</summary>
public class LevelGoal : MonoBehaviour
{
    [SerializeField] string message = "You made it out unseen.";
    [Tooltip("Both characters must be inside to finish.")]
    [SerializeField] bool requireBothCharacters = false;
    [Tooltip("Scene (path, must be in the build list) played straight away on reaching the goal, e.g. the ending CG. Empty = the level-complete popup.")]
    [SerializeField] string sceneOnReached = "";
    public UnityEvent onReached;

    readonly HashSet<PlayerCharacter> inside = new HashSet<PlayerCharacter>();
    bool reached;

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var character = PlayerCharacter.From(other);
        if (character == null) return;
        inside.Add(character);

        int needed = requireBothCharacters && PlayerController.Instance != null ? PlayerController.Instance.Characters.Count : 1;
        if (inside.Count >= needed && !reached)
        {
            reached = true;
            SpeedrunTimer.Finish();
            onReached?.Invoke();
            int next = string.IsNullOrEmpty(sceneOnReached) ? -1 : UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(sceneOnReached);
            if (next < 0) // no ending set, or it is missing from the build list: never freeze the player, show the popup
            {
                if (!string.IsNullOrEmpty(sceneOnReached)) Debug.LogError($"[LevelGoal] '{sceneOnReached}' is not in the build list.", this);
                GameOver_Manager.TriggerLevelComplete(message);
                return;
            }
            if (PlayerController.Instance != null) PlayerController.Instance.InputEnabled = false;
            Checkpoint.Clear(); // finished: a new run starts from the beginning
            SceneLoader.Load(next);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        var character = PlayerCharacter.From(other);
        if (character != null) inside.Remove(character);
    }
}
