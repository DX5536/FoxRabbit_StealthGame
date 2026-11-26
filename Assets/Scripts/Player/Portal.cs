using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A placed suitcase (portal). Added automatically to the prefab instance by Teleportation_Manager if missing.
/// Every character standing in it is tracked: anyone can pick it up with [C], only Pricilla (the owner) teleports with [F].
/// </summary>
[DisallowMultipleComponent]
public class Portal : MonoBehaviour
{
    [Tooltip("Optional teleport icon. Shown while Pricilla stands in this suitcase and the other one is placed. Its text becomes [Ability key].")]
    public GameObject teleportPrompt;
    [Tooltip("Optional pick-up icon. Shown while the selected character stands in it and has a free hand. Its text becomes [Suitcase key].")]
    public GameObject recallPrompt;
    [Tooltip("Where the character appears when arriving at this portal, relative to the portal.")]
    public Vector2 exitOffset = Vector2.zero;

    [Header("Events")]
    public UnityEvent onOwnerEnter;
    public UnityEvent onOwnerExit;
    public UnityEvent onPlaced;
    public UnityEvent onTeleportFrom;
    public UnityEvent onTeleportTo;

    public int Index { get; private set; }
    public Teleportation_Manager Owner { get; private set; }
    public bool OwnerInside { get; private set; }
    public Vector2 ExitPoint => (Vector2)transform.position + exitOffset;

    readonly HashSet<PlayerCharacter> inside = new HashSet<PlayerCharacter>();

    /// <summary>Is this character standing in the suitcase?</summary>
    public bool Contains(PlayerCharacter character) => character != null && inside.Contains(character);

    public void Init(Teleportation_Manager owner, int index)
    {
        Owner = owner;
        Index = index;
        EnsureTrigger();
        SetPrompts(false, false);
    }

    void EnsureTrigger()
    {
        var col = GetComponent<Collider2D>();
        if (col == null)
        {
            var box = gameObject.AddComponent<BoxCollider2D>();
            var sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                box.size = sr.sprite.bounds.size;
                box.offset = sr.sprite.bounds.center;
            }
            col = box;
        }
        col.isTrigger = true;
    }

    /// <summary>Called when the suitcase is (re)placed somewhere new.</summary>
    public void OnPlaced()
    {
        OwnerInside = false;
        inside.Clear();
        SetPrompts(false, false);
        onPlaced?.Invoke();
        Physics2D.SyncTransforms(); // trigger enters for whoever stands here arrive next physics step
    }

    public void SetPrompts(bool showTeleport, bool showPickUp)
    {
        SetPrompt(teleportPrompt, showTeleport, GameAction.Ability);
        SetPrompt(recallPrompt, showPickUp, GameAction.Suitcase);
    }

    static void SetPrompt(GameObject prompt, bool show, GameAction key)
    {
        if (prompt == null) return;
        prompt.SetActive(show);
        if (show && prompt.TryGetComponent(out TMP_Text text)) text.text = $"[{Keybinds.Label(key)}]"; // follows rebinding
    }

    void OnDisable()
    {
        // Disabled suitcases get no exit callbacks, so reset here (picked-up suitcases are disabled).
        OwnerInside = false;
        inside.Clear();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var who = PlayerCharacter.From(other);
        if (who == null || Owner == null || !inside.Add(who)) return;
        Owner.NotifyEnter(this, who);
        if (who == Owner.Character)
        {
            OwnerInside = true;
            onOwnerEnter?.Invoke();
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        var who = PlayerCharacter.From(other);
        if (who == null || Owner == null || !inside.Remove(who)) return;
        Owner.NotifyExit(this, who);
        if (who == Owner.Character)
        {
            OwnerInside = false;
            onOwnerExit?.Invoke();
        }
    }
}
