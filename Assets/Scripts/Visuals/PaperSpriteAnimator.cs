using UnityEngine;

/// <summary>
/// Paper-cutout animation for a character sprite (Paper Mario style). Sits on the VISUAL child, never on the
/// physics root, so squash and flip never change the collider.
///   - Stand / Action sprite swap: Action shows while moving (or while forced, e.g. a dozing guard that is awake).
///   - Walk: a little hop per step with squash and stretch and a slight paper tilt.
///   - Jump / land: stretch up, squash down (call Impulse).
///   - Turning: the sheet flips edge-on through zero width and comes back mirrored, with a small lift.
/// Squash keeps the feet planted: scaling happens around the sprite's bottom edge.
/// The owner (PlayerCharacter / EnemyMovement_Manager) calls SetFacing; movement is read from the root's position.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PaperSpriteAnimator : MonoBehaviour
{
    [Header("Sprites")]
    [SerializeField] Sprite standSprite;
    [Tooltip("Shown while moving (or when forced). Empty = keep the stand sprite.")]
    [SerializeField] Sprite actionSprite;
    [Tooltip("Show the action sprite while moving faster than Move Threshold (and in mid-air).")]
    [SerializeField] bool actionWhenMoving = true;
    [Tooltip("Walking swaps Stand / Action on every step (on foot-down) instead of holding Action. Mid-air always holds Action.")]
    [SerializeField] bool alternateWhenWalking = true;
    [Tooltip("Seconds each pose stays on screen while walking (lower = faster Stand / Action swaps).")]
    [Min(0.02f)] [SerializeField] float walkPoseSwitchTime = 0.15f;
    [Tooltip("Speed (units/s) the switch time above is tuned for. Slower walkers swap poses more slowly, so legs match the ground they cover.")]
    [Min(0.1f)] [SerializeField] float poseReferenceSpeed = 5f;
    [Tooltip("Tick if the art is drawn facing left.")]
    [SerializeField] bool artFacesLeft = false;

    [Header("Walk")]
    [Tooltip("Horizontal speed (units/s) that counts as moving.")]
    [SerializeField] float moveThreshold = 0.15f;
    [Tooltip("Hops per unit travelled (0.5 = 2.5 hops/s at walking speed 5).")]
    [SerializeField] float stepsPerUnit = 0.5f;
    [Tooltip("How high each step hops (units).")]
    [SerializeField] float hopHeight = 0.06f;
    [Tooltip("Squash at the bottom of each step (0.1 = 10%).")]
    [Range(0f, 0.3f)] [SerializeField] float stepSquash = 0.05f;
    [Tooltip("Paper tilt into the walk direction, in degrees.")]
    [SerializeField] float walkTilt = 3f;
    [Tooltip("Mid-air: slow sway (cycles per second) while steering, instead of hopping.")]
    [SerializeField] float airSwayRate = 1.2f;

    [Header("Impulse (jump / land)")]
    [SerializeField] float springStiffness = 260f;
    [Range(0f, 1f)] [SerializeField] float springDamping = 0.35f;

    [Header("Paper flip")]
    [SerializeField] float flipDuration = 0.16f;
    [Tooltip("The sheet lifts a little while it flips.")]
    [SerializeField] float flipLift = 0.06f;

    [Header("Head shake (\"no\")")]
    [SerializeField] float shakeDuration = 0.35f;
    [Tooltip("Side-to-side distance (units).")]
    [SerializeField] float shakeDistance = 0.08f;
    [Tooltip("Side-to-side swings per second.")]
    [SerializeField] float shakeRate = 16f;

    public int Facing { get; private set; } = 1;
    /// <summary>Force the action sprite (e.g. a dozing guard that is awake).</summary>
    public bool ForceAction { get; set; }
    public bool IsMoving { get; private set; }

    bool driven, intentMoving, grounded = true;

    /// <summary>
    /// Optional, every frame from the owner (PlayerCharacter): is the player steering, and is the character on the ground?
    /// Steering shows the walk pose right away (also mid-jump); in the air it sways instead of hopping.
    /// Without this call, movement is read from the root's speed and the character counts as grounded.
    /// </summary>
    public void SetMotion(bool moving, bool onGround)
    {
        driven = true;
        intentMoving = moving;
        grounded = onGround;
    }

    SpriteRenderer sr;
    Transform root;
    Vector3 baseLocalPos, baseScale;
    float halfHeight;          // local units from pivot to the sprite's bottom edge (feet)
    Vector3 lastRootPos;
    float stepPhase, moveBlend, groundBlend = 1f;
    float poseTimer;
    bool actionPose = true; // walking starts on the Action pose, so a step reads at once
    float squash, squashVel;   // spring: + = stretch tall, - = squash flat
    float flipT = 1f;          // 0..1 progress of the current flip
    int flipFrom = 1;
    float shakeT = 1f;         // 0..1 progress of the head shake (1 = idle)

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        root = transform.parent != null ? transform.parent : transform;
        baseLocalPos = transform.localPosition;
        baseScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
        if (standSprite == null) standSprite = sr.sprite;
        Sprite s = standSprite != null ? standSprite : sr.sprite;
        halfHeight = s != null ? -s.bounds.min.y * baseScale.y : 0f;
        lastRootPos = root.position;
    }

    /// <summary>Face right (+1) or left (-1). Plays the paper flip unless instant.</summary>
    public void SetFacing(int facing, bool instant = false)
    {
        facing = facing >= 0 ? 1 : -1;
        if (facing == Facing) return;
        flipFrom = Facing;
        Facing = facing;
        flipT = instant || flipDuration <= 0f ? 1f : 0f;
    }

    /// <summary>Quick side-to-side wobble, like shaking the head "no" (e.g. an action that can't be done).</summary>
    public void ShakeNo() => shakeT = 0f;

    /// <summary>Kick the squash spring: positive = stretch (jump), negative = squash (landing).</summary>
    public void Impulse(float amount) => squashVel += amount * 12f;

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) { Apply(); return; } // time scale 0 (pause / game over): hold the pose

        // Movement read from the root, so it works for physics players and tweened enemies alike.
        Vector3 rootPos = root.position;
        float speed = Mathf.Abs(rootPos.x - lastRootPos.x) / dt;
        float travelled = Mathf.Abs(rootPos.x - lastRootPos.x);
        lastRootPos = rootPos;

        IsMoving = speed > moveThreshold || (driven && intentMoving);
        moveBlend = Mathf.MoveTowards(moveBlend, IsMoving ? 1f : 0f, dt * 8f);
        groundBlend = Mathf.MoveTowards(groundBlend, grounded ? 1f : 0f, dt * 10f);
        // One |sin| bump = one step, so a full 2-pi cycle is two steps (left foot, right foot).
        if (IsMoving && grounded) stepPhase += travelled * stepsPerUnit * Mathf.PI;
        else if (IsMoving) stepPhase += dt * airSwayRate * Mathf.PI * 2f; // steering mid-air: slow sway, no hop
        else stepPhase = Mathf.MoveTowards(stepPhase, Mathf.Round(stepPhase / Mathf.PI) * Mathf.PI, dt * 6f); // settle at a foot-down pose

        // Walking: Stand / Action swap every Walk Pose Switch Time. Mid-air: hold Action (also a straight-up jump).
        if (IsMoving && grounded)
        {
            // Mid-air steering has no ground speed; keep the tuned rate there.
            poseTimer += grounded ? dt * Mathf.Clamp(speed / poseReferenceSpeed, 0.25f, 2f) : dt;
            if (poseTimer >= walkPoseSwitchTime) { poseTimer -= walkPoseSwitchTime; actionPose = !actionPose; }
        }
        else { poseTimer = 0f; actionPose = true; }
        bool walkPose = IsMoving && (!alternateWhenWalking || actionPose);
        bool showAction = ForceAction || (actionWhenMoving && (!grounded || walkPose));
        Sprite want = showAction && actionSprite != null ? actionSprite : standSprite;
        if (want != null && sr.sprite != want) sr.sprite = want;

        // Damped spring back to rest for jump / land.
        float accel = -springStiffness * squash - 2f * springDamping * Mathf.Sqrt(springStiffness) * squashVel;
        squashVel += accel * dt;
        squash += squashVel * dt;

        if (flipT < 1f) flipT = Mathf.Min(1f, flipT + dt / flipDuration);
        if (shakeT < 1f) shakeT = Mathf.Min(1f, shakeT + dt / Mathf.Max(0.01f, shakeDuration));
        Apply();
    }

    void Apply()
    {
        // Walk: |sin| hop (one hop per step), squash at foot-down.
        float s = Mathf.Sin(stepPhase);
        float hop = Mathf.Abs(s) * hopHeight * moveBlend * groundBlend;          // no hopping mid-air
        float step = (1f - Mathf.Abs(s)) * stepSquash * moveBlend * groundBlend; // most squashed when the foot lands
        float sy = 1f + squash - step;
        float sx = 1f - squash * 0.6f + step * 0.8f;               // keep the area roughly constant

        // Paper flip: width goes from the old side through zero to the new side.
        float e = flipT * flipT * (3f - 2f * flipT);
        float side = Mathf.Lerp(flipFrom, Facing, e);
        float lift = Mathf.Sin(flipT * Mathf.PI) * flipLift;
        float mirror = artFacesLeft ? -1f : 1f;

        transform.localScale = new Vector3(baseScale.x * sx * side * mirror, baseScale.y * sy, baseScale.z);
        float feetFix = -halfHeight * (1f - sy); // scale around the feet, not the middle
        // Mirror the horizontal art offset with the facing so the body stays over the collider.
        float shake = shakeT < 1f ? Mathf.Sin(shakeT * shakeDuration * shakeRate * Mathf.PI * 2f) * (1f - shakeT) : 0f;
        transform.localPosition = new Vector3(baseLocalPos.x * side + shake * shakeDistance, baseLocalPos.y + feetFix + hop + lift, baseLocalPos.z);
        transform.localRotation = Quaternion.Euler(0f, 0f, -walkTilt * Facing * moveBlend * (0.5f + 0.5f * s) + shake * 4f);
    }
}
