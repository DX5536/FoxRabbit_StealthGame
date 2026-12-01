using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Rose petals drifting down over the menu (the phantom thief's calling card). Pure uGUI: a pool of petal Images
/// that fall, sway, spin and tumble (X scale flips like a turning petal), spawned in a burst that thins out.
/// Put it on a full-screen RectTransform; it never blocks clicks. Play() starts a shower (also on enable).
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class PetalShower : MonoBehaviour
{
    [SerializeField] Sprite petal;
    [Tooltip("Petal colours, picked at random (deep reds read best on the dark background).")]
    [SerializeField] Color[] colors = { new Color(0.62f, 0.04f, 0.1f), new Color(0.78f, 0.08f, 0.16f), new Color(0.5f, 0.02f, 0.08f), new Color(0.85f, 0.2f, 0.26f) };
    [SerializeField] bool playOnEnable = true;
    [SerializeField] float startDelay = 0.2f;
    [Tooltip("Seconds the shower keeps spawning; it is densest at the start and thins out.")]
    [SerializeField] float showerDuration = 4f;
    [SerializeField] int petalCount = 60;
    [SerializeField] Vector2 sizeRange = new Vector2(26f, 54f);
    [SerializeField] Vector2 fallSpeedRange = new Vector2(160f, 300f);
    [Tooltip("Sideways drift of the whole shower (wind), units / second.")]
    [SerializeField] float wind = -60f;
    [SerializeField] float swayAmount = 70f;

    class Petal { public RectTransform rt; public Image img; public float speed, swayPhase, swayRate, spin, tumbleRate, size, life; public bool alive; }

    readonly List<Petal> pool = new List<Petal>();
    RectTransform area;
    float clock, spawnAcc;
    int spawned;
    bool playing;

    void Awake() => area = (RectTransform)transform;

    void OnEnable() { if (playOnEnable) Play(); }

    public void Play()
    {
        clock = -startDelay;
        spawned = 0;
        spawnAcc = 0f;
        playing = true;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (playing)
        {
            clock += dt;
            if (clock >= 0f && spawned < petalCount)
            {
                // Spawn rate falls off over the shower: a burst first, then a few stragglers.
                float u = Mathf.Clamp01(clock / Mathf.Max(0.1f, showerDuration));
                float rate = petalCount / Mathf.Max(0.1f, showerDuration) * 2f * (1f - u);
                spawnAcc += rate * dt;
                while (spawnAcc >= 1f && spawned < petalCount) { spawnAcc -= 1f; Spawn(); spawned++; }
            }
            if (clock > showerDuration && !AnyAlive()) playing = false;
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

    void Spawn()
    {
        Petal p = null;
        foreach (var q in pool) if (!q.alive) { p = q; break; }
        if (p == null)
        {
            var go = new GameObject("Petal", typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = petal;
            img.raycastTarget = false;
            p = new Petal { rt = (RectTransform)go.transform, img = img };
            pool.Add(p);
        }
        Rect r = area.rect;
        p.size = Random.Range(sizeRange.x, sizeRange.y);
        p.rt.sizeDelta = new Vector2(p.size, p.size * 1.25f);
        p.rt.anchoredPosition = new Vector2(Random.Range(r.xMin, r.xMax + 200f), r.yMax + p.size);
        p.rt.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
        p.speed = Random.Range(fallSpeedRange.x, fallSpeedRange.y);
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

    bool AnyAlive()
    {
        foreach (var p in pool) if (p.alive) return true;
        return false;
    }
}
