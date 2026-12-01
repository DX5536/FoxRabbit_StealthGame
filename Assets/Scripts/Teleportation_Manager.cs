using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Pricilla's two suitcases (portals).
///   [C] (any character): standing in a placed suitcase picks it up; otherwise puts down a carried suitcase at the feet.
///       Pricilla carries up to two, every other character up to Max Carried By Others (Tetra: one). So during Tetra's
///       time stop, Tetra can fetch a suitcase and drop it where Pricilla needs it.
///   [F] (Pricilla): standing in one suitcase while the other is placed teleports her to it. Only Pricilla teleports.
///   [C] (Pricilla, empty hands, not in a suitcase): takes back the suitcase SHE placed last, wherever it is (never one Tetra has or placed).
/// Placement never overlaps a door or console sprite: it is pushed out to the side the character faces
/// (an open door is background and doesn't count). Placement into a wall is refused.
/// The two charge bars next to Pricilla light up for the suitcases she is carrying.
/// Assign this component to Pricilla's PlayerCharacter.ability.
/// </summary>
public class Teleportation_Manager : CharacterAbility
{
    /// <summary>The suitcase owner in this scene (characters press [C] through this).</summary>
    public static Teleportation_Manager Active { get; private set; }

    [Header("Suitcases")]
    [Tooltip("Suitcase prefabs. Element 0 = suitcase_0, element 1 = suitcase_1. If only one is set it is used for both.")]
    [SerializeField] GameObject[] portalPrefabs = new GameObject[2];
    [Tooltip("Offset from the feet where a suitcase is placed (its pivot).")]
    [SerializeField] Vector2 placeOffset = new Vector2(0f, 0.5f);
    [Tooltip("Only allow putting a suitcase down while standing on the ground.")]
    [SerializeField] bool requireGrounded = false;
    [Tooltip("How many suitcases a character other than Pricilla can carry at once.")]
    [Min(0)] [SerializeField] int maxCarriedByOthers = 1;
    [Tooltip("Suitcase footprint used to keep it clear of doors, consoles and walls (width, height, from the feet).")]
    [SerializeField] Vector2 suitcaseSize = new Vector2(1.3f, 1.4f);
    [Tooltip("Optional parent for spawned suitcases (keeps the hierarchy clean). Empty = scene root.")]
    [SerializeField] Transform portalParent;

    [Header("Teleport")]
    [Tooltip("Time between pressing F and arriving (room for a vanish animation). 0 = instant.")]
    [SerializeField] float teleportDelay = 0.15f;
    [Tooltip("Built-in shrink/grow effect on Pricilla while teleporting.")]
    [SerializeField] bool builtInTeleportEffect = true;
    [Tooltip("Ignore F for this long after arriving so she doesn't bounce straight back.")]
    [SerializeField] float teleportCooldown = 0.25f;

    [Header("Charge Bars (2 bars next to Pricilla)")]
    [Tooltip("Element 0 = bar for suitcase_0, element 1 = bar for suitcase_1. Lit = Pricilla carries it, faded = placed, pulsing = another character carries it.")]
    [SerializeField] SpriteRenderer[] chargeBars = new SpriteRenderer[2];
    [SerializeField] Color barAvailableColor = Color.white;
    [SerializeField] Color barUsedColor = new Color(1f, 1f, 1f, 0.25f);
    [SerializeField] Color barWithOtherColor = new Color(1f, 1f, 1f, 0.6f);

    [Header("Carry Icon (other characters)")]
    [Tooltip("A small copy of the suitcase shown on a character who carries one (Pricilla shows it on her bars instead).")]
    [SerializeField] float carryIconHeight = 0.45f;
    [Tooltip("Where the carried-suitcase icon sits, relative to the carrier's ability icon (Tetra's hourglass).\nWithout one, relative to the character.")]
    [SerializeField] Vector2 carryIconOffset = new Vector2(0.45f, 0f);

    [Header("Suitcase Events")]
    public UnityEvent<int> onPortalPlaced;      // index put down
    public UnityEvent<int> onPortalRecalled;    // index picked up (by anyone)
    public UnityEvent onTeleportStart;
    public UnityEvent onTeleported;
    [Tooltip("Pressed F inside a suitcase but the other suitcase is not placed.")]
    public UnityEvent onTeleportFailed;
    [Tooltip("Pressed C but nothing could be placed / picked up (hands full, no suitcase, blocked by a wall).")]
    public UnityEvent onSuitcaseDenied;

    public bool IsTeleporting { get; private set; }
    /// <summary>The placed suitcase Pricilla stands in, or null.</summary>
    public Portal CurrentPortal { get; private set; }
    /// <summary>The suitcase at this index, or null if it is not placed.</summary>
    public Portal GetPortal(int index) => IsPlaced(index) ? portals[index] : null;
    public bool IsPlaced(int index) => portals[index] != null && portals[index].gameObject.activeSelf;
    /// <summary>Who carries this suitcase (null while it is placed).</summary>
    public PlayerCharacter CarriedBy(int index) => carriers[index];

    readonly Portal[] portals = new Portal[2];
    readonly PlayerCharacter[] carriers = new PlayerCharacter[2];
    readonly PlayerCharacter[] placedBy = new PlayerCharacter[2]; // can't pick up again before stepping out once
    readonly GameObject[] carryIcons = new GameObject[2];
    readonly int[] ownerPlacedStamp = new int[2]; // > 0: placed by Pricilla (higher = more recent); 0 = carried or placed by Tetra
    int placeCounter;
    readonly Tween[] barTweens = new Tween[2];
    readonly Vector3[] barBaseScales = { Vector3.one, Vector3.one };
    readonly Collider2D[] overlap = new Collider2D[8];
    readonly RaycastHit2D[] lineHits = new RaycastHit2D[8];
    int nextIndex;
    float lastTeleportTime = -99f;
    Sequence teleportSequence;

    void Awake() => Active = this;

    void Start()
    {
        for (int i = 0; i < 2; i++) carriers[i] = Character; // Pricilla starts with both
        for (int i = 0; i < 2 && chargeBars != null && i < chargeBars.Length; i++)
            if (chargeBars[i] != null) barBaseScales[i] = chargeBars[i].transform.localScale;
        RefreshBars(true);
    }

    void OnDestroy()
    {
        if (Active == this) Active = null;
        teleportSequence?.Kill();
        foreach (var t in barTweens) t?.Kill();
    }

    #region [F] teleport (Pricilla)

    public override bool CanActivate() => base.CanActivate() && Character != null && !IsTeleporting;

    protected override bool Activate()
    {
        if (CurrentPortal == null) return false;
        if (Time.time - lastTeleportTime < teleportCooldown) return false;
        Portal to = GetPortal(1 - CurrentPortal.Index);
        if (to == null)
        {
            onTeleportFailed?.Invoke();
            return false;
        }
        StartTeleport(CurrentPortal, to);
        return true;
    }

    void StartTeleport(Portal from, Portal to)
    {
        IsTeleporting = true;
        Character.MovementLocked = true;
        onTeleportStart?.Invoke();
        from.onTeleportFrom?.Invoke();

        Transform t = Character.transform;
        Vector3 scale = Character.BaseScale; // not t.localScale: a selection squash may be mid-animation
        float half = Mathf.Max(teleportDelay, 0f) * 0.5f;

        teleportSequence?.Kill();
        teleportSequence = DOTween.Sequence().SetLink(Character.gameObject);
        if (builtInTeleportEffect && half > 0f)
            teleportSequence.Append(t.DOScale(new Vector3(scale.x * 0.2f, scale.y * 1.4f, scale.z), half).SetEase(Ease.InBack));
        else if (half > 0f)
            teleportSequence.AppendInterval(half);

        teleportSequence.AppendCallback(() =>
        {
            Vector2 feetToPivot = (Vector2)t.position - Character.FeetPosition;
            Character.TeleportTo(to.ExitPoint - placeOffset + feetToPivot);
            to.onTeleportTo?.Invoke();
        });

        if (builtInTeleportEffect && half > 0f)
            teleportSequence.Append(t.DOScale(scale, half).SetEase(Ease.OutBack));
        else if (half > 0f)
            teleportSequence.AppendInterval(half);

        teleportSequence.OnComplete(() => FinishTeleport(scale));
        teleportSequence.OnKill(() => { if (IsTeleporting) FinishTeleport(scale); });
    }

    void FinishTeleport(Vector3 scale)
    {
        if (Character != null)
        {
            Character.transform.localScale = scale;
            Character.MovementLocked = false;
        }
        IsTeleporting = false;
        lastTeleportTime = Time.time;
        onTeleported?.Invoke();
    }

    #endregion

    #region [C] place / pick up (any character)

    /// <summary>Pick up the suitcase this character stands in, or put down one it carries. False = nothing happened.</summary>
    public bool UseSuitcase(PlayerCharacter who)
    {
        bool done = who != null && !(IsTeleporting && who == Character) && (TryPickUp(who) || TryPlace(who) || TryRecallOwn(who));
        if (!done)
        {
            onSuitcaseDenied?.Invoke();
            if (who != null && who.Paper != null) who.Paper.ShakeNo();
        }
        return done;
    }

    int CarriedCount(PlayerCharacter who) => (carriers[0] == who ? 1 : 0) + (carriers[1] == who ? 1 : 0);
    bool CanCarryMore(PlayerCharacter who) => CarriedCount(who) < (who == Character ? 2 : maxCarriedByOthers);

    bool TryPickUp(PlayerCharacter who)
    {
        for (int i = 0; i < 2; i++)
        {
            if (!IsPlaced(i) || !portals[i].Contains(who) || placedBy[i] == who) continue;
            if (!CanCarryMore(who)) return false; // standing in one with full hands: don't drop another on top of it
            TakeBack(i, who);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Pricilla with empty hands: [C] takes back the suitcase SHE placed most recently, wherever it is.
    /// Suitcases Tetra carries or put down are never pulled back from afar, so Pricilla can't undo Tetra's placement by
    /// accident (she can still pick one up by standing in it).
    /// </summary>
    bool TryRecallOwn(PlayerCharacter who)
    {
        if (who != Character || CarriedCount(who) > 0) return false;
        int best = -1;
        for (int i = 0; i < 2; i++)
            if (IsPlaced(i) && ownerPlacedStamp[i] > 0 && (best < 0 || ownerPlacedStamp[i] > ownerPlacedStamp[best])) best = i;
        if (best < 0) return false;
        TakeBack(best, who);
        return true;
    }

    void TakeBack(int i, PlayerCharacter who)
    {
        Portal portal = portals[i];
        if (CurrentPortal == portal) CurrentPortal = null;
        portal.SetPrompts(false, false);
        portal.gameObject.SetActive(false);
        carriers[i] = who;
        placedBy[i] = null;
        ownerPlacedStamp[i] = 0;
        if (who == Character) nextIndex = i; // she puts this one down next
        else
        {
            ShowCarryIcon(i, who);
            // Only the suitcase Tetra is helping with stays protected: one she placed earlier goes back to Pricilla,
            // so Pricilla can't end up with both suitcases out of reach of her [C] recall.
            int other = 1 - i;
            if (IsPlaced(other) && ownerPlacedStamp[other] == 0) ownerPlacedStamp[other] = ++placeCounter;
        }
        onPortalRecalled?.Invoke(i);
        UpdatePrompts();
        RefreshBars(false);
    }

    bool TryPlace(PlayerCharacter who)
    {
        int index = carriers[nextIndex] == who ? nextIndex : carriers[1 - nextIndex] == who ? 1 - nextIndex : -1;
        if (index < 0) return false;
        if (requireGrounded && !who.IsGrounded) return false;
        if (!TryGetPlacement(who, out Vector2 pos)) return false;

        if (portals[index] == null)
        {
            GameObject prefab = GetPrefab(index);
            if (prefab == null)
            {
                Debug.LogWarning("[Teleportation_Manager] No suitcase prefab assigned.", this);
                return false;
            }
            GameObject go = Instantiate(prefab, pos, Quaternion.identity, portalParent);
            go.name = $"Suitcase_{index}";
            var portal = go.GetComponent<Portal>();
            if (portal == null) portal = go.AddComponent<Portal>();
            portal.Init(this, index);
            portals[index] = portal;
        }
        else
        {
            portals[index].transform.position = pos;
            portals[index].gameObject.SetActive(true);
        }

        carriers[index] = null;
        placedBy[index] = who; // can't pick it straight back up from under the feet
        ownerPlacedStamp[index] = who == Character ? ++placeCounter : 0; // only Pricilla's own placements can be recalled from afar
        HideCarryIcon(index);
        portals[index].OnPlaced();
        if (who == Character) nextIndex = 1 - index;
        onPortalPlaced?.Invoke(index);
        UpdatePrompts();
        RefreshBars(false);
        return true;
    }

    /// <summary>
    /// At the feet, unless that overlaps a door or console sprite: then just past it on the side the character faces.
    /// Open doors are background and don't count. False if the spot ends up inside a wall.
    /// </summary>
    bool TryGetPlacement(PlayerCharacter who, out Vector2 pos)
    {
        // Facing side first; if that side is walled off (e.g. pushing out of a door's sprite would land behind the door),
        // try the other side. Never place where the character couldn't walk to.
        int facing = who.Facing >= 0 ? 1 : -1;
        return TryPlacementToward(who, facing, out pos) || TryPlacementToward(who, -facing, out pos);
    }

    bool TryPlacementToward(PlayerCharacter who, int dir, out Vector2 pos)
    {
        Vector2 feet = who.FeetPosition;
        pos = feet + placeOffset;
        float half = suitcaseSize.x * 0.5f;
        float bottom = feet.y, top = feet.y + suitcaseSize.y;
        var interactables = FindObjectsByType<Interactable>(FindObjectsSortMode.None);

        for (int pass = 0; pass < 4; pass++) // a few passes in case pushing out of one lands on the next
        {
            bool moved = false;
            foreach (var it in interactables)
            {
                if (it is DoorBase door && door.IsOpen) continue;
                // Each drawing on its own: a door's status popup floats above it and must not widen the door.
                foreach (var sr in it.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (!sr.enabled || sr.sprite == null) continue;
                    Bounds b = sr.bounds;
                    if (b.max.y <= bottom || b.min.y >= top) continue;                  // not at suitcase height
                    if (pos.x + half <= b.min.x || pos.x - half >= b.max.x) continue;  // no overlap
                    pos.x = dir > 0 ? b.max.x + half + 0.05f : b.min.x - half - 0.05f;
                    moved = true;
                }
            }
            if (!moved) break;
        }

        var filter = ContactFilter2D.noFilter;
        filter.useTriggers = false;
        float midY = feet.y + suitcaseSize.y * 0.5f + 0.05f;

        // Nothing solid between the character and the spot (a closed door or wall would mean "behind it").
        Vector2 from = new Vector2(feet.x, midY), to = new Vector2(pos.x, midY);
        if ((to - from).sqrMagnitude > 0.0001f)
        {
            int hits = Physics2D.Linecast(from, to, filter, lineHits);
            for (int i = 0; i < hits; i++)
                if (PlayerCharacter.From(lineHits[i].collider) == null) return false;
        }

        // And not inside a wall.
        int n = Physics2D.OverlapBox(new Vector2(pos.x, midY), suitcaseSize * 0.85f, 0f, filter, overlap);
        for (int i = 0; i < n; i++)
            if (PlayerCharacter.From(overlap[i]) == null) return false;
        return true;
    }

    void ShowCarryIcon(int index, PlayerCharacter who)
    {
        HideCarryIcon(index);
        var source = portals[index] != null ? portals[index].GetComponentInChildren<SpriteRenderer>(true) : null;
        if (source == null || source.sprite == null) return;
        var go = new GameObject($"CarriedSuitcase_{index}");
        go.transform.SetParent(who.transform, false);
        // Side UI like Pricilla's bars: next to the carrier's hourglass (fixed, doesn't flip with the facing).
        var hourglass = who.GetComponentInChildren<HourglassFill>();
        Vector2 anchor = hourglass != null ? (Vector2)hourglass.transform.localPosition : new Vector2(0.6f, 0.7f);
        go.transform.localPosition = anchor + carryIconOffset;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.sharedMaterial = source.sharedMaterial;
        sr.color = source.color;
        sr.sortingOrder = 5; // same as the hourglass
        go.transform.localScale = Vector3.one * (carryIconHeight / Mathf.Max(0.01f, source.sprite.bounds.size.y));
        go.transform.DOPunchScale(go.transform.localScale * 0.3f, 0.25f, 6, 0.5f).SetLink(go);
        carryIcons[index] = go;
    }

    void HideCarryIcon(int index)
    {
        if (carryIcons[index] != null) Destroy(carryIcons[index]);
        carryIcons[index] = null;
    }

    #endregion

    #region Called by Portal

    public void NotifyEnter(Portal portal, PlayerCharacter who)
    {
        if (who == Character) CurrentPortal = portal;
        UpdatePrompts();
    }

    public void NotifyExit(Portal portal, PlayerCharacter who)
    {
        if (who == Character && CurrentPortal == portal) CurrentPortal = null;
        if (placedBy[portal.Index] == who) placedBy[portal.Index] = null; // stepped out once: may pick it up now
        UpdatePrompts();
    }

    #endregion

    protected override void OnSelectedChanged(bool selected) => UpdatePrompts(); // fires on every switch (2 characters)

    void UpdatePrompts()
    {
        PlayerCharacter selected = PlayerController.Instance != null ? PlayerController.Instance.ActiveCharacter : null;
        for (int i = 0; i < 2; i++)
        {
            if (!IsPlaced(i)) continue;
            bool inside = selected != null && portals[i].Contains(selected);
            bool teleport = inside && selected == Character && IsPlaced(1 - i);
            bool pickUp = inside && placedBy[i] != selected && CanCarryMore(selected);
            portals[i].SetPrompts(teleport, pickUp);
        }
    }

    GameObject GetPrefab(int index)
    {
        if (portalPrefabs == null || portalPrefabs.Length == 0) return null;
        if (index < portalPrefabs.Length && portalPrefabs[index] != null) return portalPrefabs[index];
        foreach (var p in portalPrefabs) if (p != null) return p;
        return null;
    }

    void RefreshBars(bool instant)
    {
        if (chargeBars == null) return;
        for (int i = 0; i < chargeBars.Length && i < 2; i++)
        {
            SpriteRenderer bar = chargeBars[i];
            if (bar == null) continue;

            barTweens[i]?.Kill();
            bar.transform.localScale = barBaseScales[i];
            bool withOther = carriers[i] != null && carriers[i] != Character;
            Color target = carriers[i] == Character ? barAvailableColor : withOther ? barWithOtherColor : barUsedColor;

            if (instant) bar.color = target;
            else if (withOther)
            {
                // Away with Tetra: gently pulse so Pricilla's player knows it isn't lost, just carried.
                bar.color = barUsedColor;
                barTweens[i] = bar.DOColor(target, 0.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(bar.gameObject);
            }
            else barTweens[i] = DOTween.Sequence()
                .Append(bar.DOColor(target, 0.15f))
                .Join(bar.transform.DOPunchScale(barBaseScales[i] * 0.25f, 0.25f, 6, 0.5f))
                .SetLink(bar.gameObject);
        }
    }
}
