using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Dozing guard: stays in place and keeps nodding off. Asleep = eyes shut, no vision cone, "Zzz" floats up.
/// Shortly before waking a red "!" pops up, then the cone grows open. Awake = normal vision, then dozes off again.
/// Timing is "designer random": each nap / watch lasts a random time inside the ranges you set (min = max for a fixed rhythm).
/// Give it a Seed to make the rhythm repeat the same way every run, so players can learn it.
/// Put it next to EnemyVision_Manager (and EnemyMovement_Manager set to Stationary or LookAround).
/// </summary>
[RequireComponent(typeof(EnemyVision_Manager))]
public class EnemyDoze : MonoBehaviour
{
    [Header("Rhythm (seconds, min - max)")]
    [SerializeField] Vector2 sleepTime = new Vector2(4f, 6f);
    [SerializeField] Vector2 awakeTime = new Vector2(2.5f, 3.5f);
    [Tooltip("The red ! shows this long before the eyes open.")]
    [SerializeField] float warningTime = 1f;
    [Tooltip("How long the cone takes to open / close.")]
    [SerializeField] float eyeOpenDuration = 0.3f;
    [SerializeField] bool startAsleep = true;
    [Tooltip("Stay awake while still suspicious (suspicion > 0), so it can't nod off mid-detection.")]
    [SerializeField] bool stayAwakeWhileSuspicious = true;
    [Tooltip("0 = different every run. Any other number = the same rhythm every run.")]
    [SerializeField] int seed = 0;

    [Header("Visuals (optional - created at runtime if empty)")]
    [Tooltip("Where the Zzz and the ! appear (e.g. above the head).")]
    [SerializeField] Transform iconAnchor;
    [Tooltip("Awake shows the PaperSpriteAnimator's Action sprite, asleep its Stand sprite.")]
    [SerializeField] PaperSpriteAnimator paper;
    [SerializeField] TMP_Text warningIcon;
    [Tooltip("Float \"z\"s up while asleep. Untick for no Zzz (e.g. if you use your own sleep effect).")]
    [SerializeField] bool showZzz = true;
    [SerializeField] Color zColor = new Color(0.75f, 0.85f, 1f, 0.9f);
    [SerializeField] float zInterval = 0.7f;
    [SerializeField] float zRiseHeight = 1.2f;

    [Header("Events")]
    public UnityEvent onFallAsleep;
    public UnityEvent onWakeWarning;
    public UnityEvent onWakeUp;

    public bool IsAsleep { get; private set; }

    EnemyVision_Manager vision;
    System.Random rng;
    float timer, zTimer;
    bool warned;
    Tween coneTween, warnTween;
    readonly TMP_Text[] zPool = new TMP_Text[4];
    int zNext;

    void Awake()
    {
        vision = GetComponent<EnemyVision_Manager>();
        if (iconAnchor == null) iconAnchor = transform;
        rng = seed != 0 ? new System.Random(seed) : new System.Random();
        if (warningIcon == null) warningIcon = MakeText("WakeWarning", "!", new Color(1f, 0.2f, 0.2f), 7f);
        warningIcon.gameObject.SetActive(false);
        for (int i = 0; i < zPool.Length; i++)
        {
            zPool[i] = MakeText("Z", "z", zColor, 4f);
            zPool[i].gameObject.SetActive(false);
        }
    }

    void Start()
    {
        if (startAsleep) FallAsleep(true);
        else WakeUp(true);
    }

    void OnDestroy()
    {
        coneTween?.Kill();
        warnTween?.Kill();
    }

    void Update()
    {
        if (TimeStop_Manager.IsTimeStopped || GameOver_Manager.IsGameOver) return; // the nap clock freezes with the world

        if (IsAsleep)
        {
            zTimer -= Time.deltaTime;
            if (showZzz && zTimer <= 0f) { zTimer = zInterval; SpawnZ(); }
            timer -= Time.deltaTime;
            if (!warned && timer <= warningTime) ShowWarning();
            if (timer <= 0f) WakeUp(false);
        }
        else
        {
            if (stayAwakeWhileSuspicious && vision.Suspicion > 0f) return;
            timer -= Time.deltaTime;
            if (timer <= 0f) FallAsleep(false);
        }
    }

    void FallAsleep(bool instant)
    {
        IsAsleep = true;
        warned = false;
        timer = Range(sleepTime) * Difficulty.DozeSleepTime;
        zTimer = 0.2f;
        if (paper != null) paper.ForceAction = false;
        coneTween?.Kill();
        if (instant) { vision.ConeOpen = 0f; vision.EyesClosed = true; }
        else coneTween = DOTween.To(() => vision.ConeOpen, v => vision.ConeOpen = v, 0f, eyeOpenDuration)
            .SetEase(Ease.InQuad).SetLink(gameObject)
            .OnComplete(() => vision.EyesClosed = true); // sees until the eyes are fully shut
        onFallAsleep?.Invoke();
    }

    void WakeUp(bool instant)
    {
        IsAsleep = false;
        timer = Range(awakeTime);
        HideWarning();
        if (paper != null) paper.ForceAction = true;
        vision.EyesClosed = false;
        coneTween?.Kill();
        if (instant) vision.ConeOpen = 1f;
        else
        {
            vision.ConeOpen = 0f;
            coneTween = DOTween.To(() => vision.ConeOpen, v => vision.ConeOpen = v, 1f, eyeOpenDuration).SetEase(Ease.OutBack).SetLink(gameObject);
            if (paper != null) paper.Impulse(0.3f); // little start
        }
        onWakeUp?.Invoke();
    }

    void ShowWarning()
    {
        warned = true;
        var t = warningIcon.transform;
        warningIcon.gameObject.SetActive(true);
        t.localScale = Vector3.zero;
        warnTween?.Kill();
        warnTween = DOTween.Sequence()
            .Append(t.DOScale(1f, 0.18f).SetEase(Ease.OutBack))
            .Append(t.DOShakeRotation(Mathf.Max(0.05f, warningTime - 0.18f), new Vector3(0f, 0f, 25f), 14, 0f, false))
            .SetLink(gameObject);
        onWakeWarning?.Invoke();
    }

    void HideWarning()
    {
        warnTween?.Kill();
        warningIcon.transform.localRotation = Quaternion.identity;
        warningIcon.gameObject.SetActive(false);
    }

    void SpawnZ()
    {
        var z = zPool[zNext];
        zNext = (zNext + 1) % zPool.Length;
        var t = z.transform;
        z.gameObject.SetActive(true);
        t.localPosition = new Vector3(0.15f, 0f, 0f);
        t.localScale = Vector3.one * 0.5f;
        z.alpha = 0f;
        float life = zRiseHeight * 1.4f;
        DOTween.Sequence()
            .Append(DOTween.To(() => z.alpha, a => z.alpha = a, zColor.a, life * 0.25f))
            .Join(t.DOLocalMove(new Vector3(0.6f, zRiseHeight, 0f), life).SetEase(Ease.OutSine))
            .Join(t.DOScale(1.1f, life))
            .Join(t.DOLocalRotate(new Vector3(0f, 0f, 15f), life))
            .Insert(life * 0.6f, DOTween.To(() => z.alpha, a => z.alpha = a, 0f, life * 0.4f))
            .OnComplete(() => z.gameObject.SetActive(false))
            .SetLink(z.gameObject);
    }

    TMP_Text MakeText(string objName, string text, Color color, float size)
    {
        var go = new GameObject(objName);
        go.transform.SetParent(iconAnchor, false);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(1f, 1f);
        tmp.sortingOrder = 96;
        return tmp;
    }

    float Range(Vector2 r) => Mathf.Lerp(Mathf.Min(r.x, r.y), Mathf.Max(r.x, r.y), (float)rng.NextDouble());
}
