using DG.Tweening;
using UnityEngine;

/// <summary>
/// A normal door seen from the side. Stand next to it and press [E] to open / close.
///   Closed: a thin panel (the door's edge) with the knob sticking out on the side it opens towards.
///   Open:   the panel swings flat towards that side and shows its full width (face-on), and the door and knob
///           darken so they read as background. Its solid collider is off, so characters and vision pass.
/// While closed the solid collider blocks characters and enemy vision.
///
/// Setup: root (this script + trigger zone) > Panel (sprite + solid BoxCollider2D, scaled to the closed size) and Knob (sprite).
/// Pricilla: if she stands in one of her portals, [E] teleports first (handled by PlayerCharacter).
/// </summary>
public class SimpleDoor_Manager : DoorBase
{
    [Header("Swing")]
    [Tooltip("Door panel (thin while closed). Its X scale is animated; the hinge is its edge opposite the knob.")]
    [SerializeField] Transform panel;
    [Tooltip("Door knob. Sticks out on the opening side while closed, sits on the face while open.")]
    [SerializeField] Transform knob;
    [Tooltip("Which way the door opens: +1 = right, -1 = left. The knob shows this side.")]
    [SerializeField] int openSide = 1;
    [Tooltip("Width of the door seen face-on when open (units).")]
    [SerializeField] float openWidth = 1.8f;
    [Tooltip("Door and knob colours are multiplied by this when open (fades them into the background).")]
    [SerializeField] Color openTint = new Color(0.5f, 0.5f, 0.55f, 1f);

    SpriteRenderer panelSr, knobSr;
    Color panelColor, knobColor;
    Vector3 panelClosedPos, panelClosedScale, knobClosedPos, knobClosedScale;
    float t; // 0 = closed, 1 = open
    Tween swingTween;

    protected override void Awake()
    {
        base.Awake();
        if (panel == null && solidCollider != null) panel = solidCollider.transform;
        openSide = openSide >= 0 ? 1 : -1;
        if (panel != null)
        {
            panelSr = panel.GetComponent<SpriteRenderer>();
            panelClosedPos = panel.localPosition;
            panelClosedScale = panel.localScale;
        }
        if (knob != null)
        {
            knobSr = knob.GetComponent<SpriteRenderer>();
            knobClosedPos = knob.localPosition;
            knobClosedScale = knob.localScale;
        }
        if (panelSr != null) panelColor = panelSr.color;
        if (knobSr != null) knobColor = knobSr.color;
    }

    protected override bool OnInteract(PlayerCharacter character) => SetOpen(!IsOpen);

    protected override void ApplyState(bool open, bool instant)
    {
        // Closed door must block immediately; open door stops blocking right away (feels responsive).
        if (solidCollider != null) solidCollider.enabled = !open;

        swingTween?.Kill();
        if (instant) Pose(open ? 1f : 0f);
        else swingTween = DOTween.To(() => t, Pose, open ? 1f : 0f, profile.swingDuration)
            .SetEase(open ? profile.openEase : profile.closeEase).SetLink(gameObject);
    }

    /// <summary>0 = closed (edge-on), 1 = open (face-on, darker).</summary>
    void Pose(float value)
    {
        t = value;
        float k = Mathf.Clamp01(value);
        if (panel != null)
        {
            // Grow from the hinge edge (the side away from the knob) towards the opening side.
            float closedW = panelClosedScale.x;
            float w = Mathf.LerpUnclamped(closedW, openWidth, value); // unclamped: OutBack overshoot reads as a swing
            float hingeX = panelClosedPos.x - openSide * closedW * 0.5f;
            panel.localPosition = new Vector3(hingeX + openSide * w * 0.5f, panelClosedPos.y, panelClosedPos.z);
            panel.localScale = new Vector3(w, panelClosedScale.y, panelClosedScale.z);
            if (panelSr != null) panelSr.color = Color.Lerp(panelColor, panelColor * openTint, k);

            if (knob != null)
            {
                // Closed: sticking out of the edge. Open: on the face, near the free edge, seen face-on (a small round-ish dot).
                Vector3 openKnobPos = new Vector3(hingeX + openSide * (openWidth - 0.3f), knobClosedPos.y, knobClosedPos.z);
                knob.localPosition = Vector3.Lerp(knobClosedPos, openKnobPos, k);
                float dot = Mathf.Max(knobClosedScale.x, knobClosedScale.y);
                knob.localScale = Vector3.Lerp(knobClosedScale, new Vector3(dot * 0.7f, dot * 0.7f, 1f), k);
                if (knobSr != null) knobSr.color = Color.Lerp(knobColor, knobColor * openTint, k);
            }
        }
    }

    protected override string GetStatusText(PlayerCharacter character)
        => $"Door: {StateText}\n<size=75%>[{Keybinds.Label(GameAction.Interact)}] {(IsOpen ? "Close" : "Open")}</size>";

    void OnDestroy() => swingTween?.Kill();
}
