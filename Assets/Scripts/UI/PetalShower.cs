using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Rose petals drifting down over the menu (the phantom thief's calling card). Pure uGUI: a pool of petal Images
/// that fall, sway, spin and tumble (X scale flips like a turning petal).
/// Two phases: a heavy, fast burst on this object (put it in front of the letter), then - once the letter swings back
/// to the right - a gentle, endless drizzle on Back Layer (a full-screen RectTransform behind the letter).
/// It never blocks clicks. Play() starts it (also on enable).
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class PetalShower : MonoBehaviour
{
    [SerializeField] Sprite petal;
    [Tooltip("Petal colours, picked at random (deep reds read best on the dark background).")]
    [SerializeField] Color[] colors = { new Color(0.62f, 0.04f, 0.1f), new Color(0.78f, 0.08f, 0.16f), new Color(0.5f, 0.02f, 0.08f), new Color(0.85f, 0.2f, 0.26f) };
    [SerializeField] bool playOnEnable = true;
    [SerializeField] float startDelay = 0.2f;
    [Header("Burst (in front)")]
    [Tooltip("Seconds of heavy shower in front. Default ends as LetterDrop's letter turns back right (0.3s + 42% of 3.4s).")]
    [SerializeField] float burstDuration = 1.5f;
    [SerializeField] float burstPerSecond = 40f;
    [SerializeField] float burstSpeedMultiplier = 1.7f;
    [Header("Gentle (behind)")]
    [Tooltip("Full-screen RectTransform behind the letter. Empty = the gentle petals stay on this object.")]
    [SerializeField] RectTransform backLayer;
    [SerializeField] float gentlePerSecond = 3f;
    [SerializeField] float gentleSpeedMultiplier = 0.55f;
    [Header("Petal")]
    [SerializeField] Vector2 sizeRange = new Vector2(26f, 54f);
    [SerializeField] Vector2 fallSpeedRange = new Vector2(160f, 300f);
    [Tooltip("Sideways drift of the whole shower (wind), units / second.")]
    [SerializeField] float wind = -60f;
    [SerializeField] float swayAmount = 70f;

    class Petal { public RectTransform rt; public Image img; public float speed, swayPhase, swayRate, spin, tumbleRate, size, life; public bool alive; }

    readonly List<Petal> pool = new List<Petal>();
    RectTransform area;
    float clock, spawnAcc;
    bool playing;

    void Awake() => area = (RectTransform)transform;

    void OnEnable() { if (playOnEnable) Play(); }

    public void Play()
    {
        clock = -startDelay;
        spawnAcc = 0f;
        playing = true;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f); // a long load frame must not skip the burst or dump petals at once
        if (playing)
        {
            clock += dt;
            if (clock >= 0f)
            {
                bool burst = clock < burstDuration;
                spawnAcc += (burst ? burstPerSecond : gentlePerSecond) * dt;
                while (spawnAcc >= 1f) { spawnAcc -= 1f; Spawn(burst); }
            }
        }

        Rect r = area.rect;
        foreach (var p in pool)
        {
            if (!p.alive) continue;
            p.life += dt;
            Vector2 pos = p.rt.anchoredPosition;
            pos.y -= p.speed * dt;
            pos.x += (wind + Mathf.Cos(p.life * p.swayRate + p.swayPhase) * swayAmount) * dt;
            p.rt.anchoredPosition = pos;
            p.rt.localEulerAngles = new Vector3(0f, 0f, p.rt.localEulerAngles.z + p.spin * dt);
            // Tumbling: the petal turns over, so its width flips through zero and back.
            float tumble = Mathf.Cos(p.life * p.tumbleRate);
            p.rt.localScale = new Vector3(Mathf.Lerp(0.25f, 1f, Mathf.Abs(tumble)) * Mathf.Sign(tumble), 1f, 1f);
            var c = p.img.color; c.a = Mathf.Clamp01(p.life * 3f); p.img.color = c; // fade in, no pop
            if (pos.y < r.yMin - p.size) { p.alive = false; p.rt.gameObject.SetActive(false); }
        }
    }

    void Spawn(bool burst)
    {
        Petal p = null;
        foreach (var q in pool) if (!q.alive) { p = q; break; }
        if (p == null)
        {
            var go = new GameObject("Petal", typeof(RectTransform));
            go.layer = gameObject.layer;
            var img = go.AddComponent<Image>();
            img.sprite = petal;
            img.raycastTarget = false;
            p = new Petal { rt = (RectTransform)go.transform, img = img };
            pool.Add(p);
        }
        p.rt.SetParent(burst || backLayer == null ? transform : backLayer, false); // same full-screen rect, so positions carry over
        Rect r = area.rect;
        p.size = Random.Range(sizeRange.x, sizeRange.y);
        p.rt.sizeDelta = new Vector2(p.size, p.size * 1.25f);
        p.rt.anchoredPosition = new Vector2(Random.Range(r.xMin, r.xMax + 200f), r.yMax + p.size);
        p.rt.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
        p.speed = Random.Range(fallSpeedRange.x, fallSpeedRange.y) * (burst ? burstSpeedMultiplier : gentleSpeedMultiplier);
        p.swayPhase = Random.Range(0f, Mathf.PI * 2f);
        p.swayRate = Random.Range(1.5f, 3f);
        p.spin = Random.Range(-140f, 140f);
        p.tumbleRate = Random.Range(2f, 5f);
        p.life = 0f;
        var col = colors.Length > 0 ? colors[Random.Range(0, colors.Length)] : Color.red;
        col.a = 0f;
        p.img.color = col;
        p.alive = true;
        p.rt.gameObject.SetActive(true);
    }
}
