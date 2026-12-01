using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The menu letter drifting down like a sheet of paper: it starts small and far away, swings out past the Fall Point,
/// then floats in toward the camera and lands on the Landing marker, fluttering (rotation sway) the whole way.
/// On landing it squashes a little, then swaps to the real start letter in the same frame (no pop).
/// Every pose is read from markers in the scene, so you can move them in the editor to restage the fall.
/// </summary>
public class LetterDrop : MonoBehaviour
{
    [Header("Objects")]
    [Tooltip("The flying letter image (Letter_IMG).")]
    [SerializeField] RectTransform letter;
    [Tooltip("The interactive letter shown after landing (Letter_StartGame).")]
    [SerializeField] GameObject landedLetter;

    [Header("Path markers (same parent as the letter)")]
    [SerializeField] RectTransform fallPoint;
    [SerializeField] RectTransform landing;

    [Header("Timing")]
    [SerializeField] float startDelay = 0.3f;
    [SerializeField] float duration = 3.4f;

    [Header("Paper feel")]
    [Tooltip("Size while far away, at the Fall Point, and when landed.")]
    [SerializeField] float startScale = 0.12f;
    [SerializeField] float fallPointScale = 0.38f;
    [Tooltip("Tilt at the Fall Point (the letter banks into its swing).")]
    [SerializeField] float fallPointTilt = -58f;
    [Tooltip("Side-to-side flutter, degrees. Fades out as the letter lands.")]
    [SerializeField] float flutter = 16f;
    [SerializeField] float flutterCycles = 2.5f;
    [Tooltip("Rotation when landed (match the landed letter).")]
    [SerializeField] float landingTilt = 0f;
    [Tooltip("Snap the letter image to its sprite's native size so it lines up with the landed letter.")]
    [SerializeField] bool useNativeSize = true;

    public UnityEvent onLanded;

    Vector2 startPos;
    float startTilt;
    Sequence seq;

    void OnEnable()
    {
        if (letter == null || landing == null) return;
        if (useNativeSize && letter.TryGetComponent(out UnityEngine.UI.Image img) && img.sprite != null) img.SetNativeSize();
        startPos = letter.anchoredPosition;
        startTilt = letter.localEulerAngles.z;
        if (landedLetter != null) landedLetter.SetActive(false);
        letter.gameObject.SetActive(true);
        Pose(0f);

        seq?.Kill();
        seq = DOTween.Sequence().SetLink(gameObject)
            .AppendInterval(startDelay)
            .Append(DOVirtual.Float(0f, 1f, duration, Pose).SetEase(Ease.Linear))
            // landing: a quick squash, then settle
            .Append(letter.DOScale(new Vector3(1.05f, 0.94f, 1f), 0.08f).SetEase(Ease.OutQuad))
            .Append(letter.DOScale(Vector3.one, 0.18f).SetEase(Ease.OutBack))
            .AppendCallback(Land);
    }

    void OnDisable() => seq?.Kill();

    /// <summary>t 0..1 along the whole fall.</summary>
    void Pose(float t)
    {
        Vector2 p0 = startPos, p1 = fallPoint != null ? fallPoint.anchoredPosition : Vector2.Lerp(startPos, landing.anchoredPosition, 0.5f), p2 = landing.anchoredPosition;

        // Two legs: drift out to the fall point (slower start), then float in to land (slow finish).
        const float split = 0.42f;
        float k = t < split ? Ease01(t / split, inOut: true) * split : split + EaseOut((t - split) / (1f - split)) * (1f - split);
        Vector2 pos = Spline(p0, p1, p2, k);

        float tilt, scale;
        if (k < split)
        {
            float u = k / split;
            tilt = Mathf.LerpAngle(startTilt, fallPointTilt, u);
            scale = Mathf.Lerp(startScale, fallPointScale, u);
        }
        else
        {
            float u = (k - split) / (1f - split);
            tilt = Mathf.LerpAngle(fallPointTilt, landingTilt, u);
            scale = Mathf.Lerp(fallPointScale, 1f, u * u * (3f - 2f * u));
        }
        float fade = Mathf.Pow(1f - t, 1.3f);                      // flutter dies out as it lands
        tilt += Mathf.Sin(t * flutterCycles * Mathf.PI * 2f) * flutter * fade;
        pos.x += Mathf.Sin(t * flutterCycles * Mathf.PI * 2f + 1.2f) * 22f * fade; // paper drifts side to side

        letter.anchoredPosition = pos;
        letter.localEulerAngles = new Vector3(0f, 0f, tilt);
        letter.localScale = new Vector3(scale, scale, 1f);
    }

    void Land()
    {
        letter.gameObject.SetActive(false);
        if (landedLetter != null)
        {
            landedLetter.SetActive(true);
            landedLetter.transform.DOPunchScale(Vector3.one * 0.025f, 0.25f, 4, 0.6f).SetLink(landedLetter);
        }
        onLanded?.Invoke();
    }

    // Quadratic-through-the-middle curve: passes p1 at k = 0.42 (the split) and ends at p2.
    static Vector2 Spline(Vector2 p0, Vector2 p1, Vector2 p2, float k)
    {
        const float split = 0.42f;
        if (k <= split) return Vector2.Lerp(p0, p1, k / split) + Bulge(p0, p1, k / split, 90f);
        return Vector2.Lerp(p1, p2, (k - split) / (1f - split)) + Bulge(p1, p2, (k - split) / (1f - split), -60f);
    }

    // Sideways bow so each leg is an arc, not a straight line.
    static Vector2 Bulge(Vector2 a, Vector2 b, float u, float amount)
    {
        Vector2 d = (b - a).normalized;
        return new Vector2(-d.y, d.x) * amount * Mathf.Sin(u * Mathf.PI);
    }

    static float EaseOut(float x) => 1f - Mathf.Pow(1f - x, 3f);
    static float Ease01(float x, bool inOut) => inOut ? -(Mathf.Cos(Mathf.PI * x) - 1f) / 2f : x;
}
