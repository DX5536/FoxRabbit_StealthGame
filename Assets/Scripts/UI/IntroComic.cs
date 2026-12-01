using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Intro comic before the level. Panels slam in one by one in reading order (from off-screen, tilted and oversized,
/// snapping into place with a small screen shake). Each waits Panel Interval seconds, or a click / Space / Enter
/// shows the next one straight away. After the last panel the Start Game button slides in and loads the level.
/// </summary>
public class IntroComic : MonoBehaviour
{
    [Tooltip("Panels in reading order; each is placed where it should end up.")]
    [SerializeField] RectTransform[] panels;
    [Tooltip("Where each panel flies in from, relative to its place (same order as Panels).")]
    [SerializeField] Vector2[] enterFrom = { new Vector2(-1200f, 500f), new Vector2(1300f, 400f), new Vector2(0f, -1100f) };
    [SerializeField] float panelInterval = 2.2f;
    [SerializeField] float slamTime = 0.5f;
    [Tooltip("Shaken when a panel lands (e.g. the whole canvas content).")]
    [SerializeField] RectTransform shakeOnLand;
    [Tooltip("\"Click to continue\" hint, hidden once the comic is done.")]
    [SerializeField] CanvasGroup continueHint;
    [SerializeField] CanvasGroup startButton;
    [SerializeField] string gameScene = "Assets/Scenes/02_GameLevel.unity";

    Vector2[] home;
    float[] homeRot;

    void Start()
    {
        home = new Vector2[panels.Length];
        homeRot = new float[panels.Length];
        for (int i = 0; i < panels.Length; i++)
        {
            home[i] = panels[i].anchoredPosition;
            homeRot[i] = panels[i].localEulerAngles.z;
            panels[i].gameObject.SetActive(false);
        }
        if (startButton != null)
        {
            startButton.alpha = 0f;
            startButton.interactable = startButton.blocksRaycasts = false;
            if (startButton.TryGetComponent(out Button b)) b.onClick.AddListener(() => SceneLoader.Load(gameScene));
        }
        StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        yield return new WaitForSeconds(0.4f);
        for (int i = 0; i < panels.Length; i++)
        {
            var slam = Slam(i);
            yield return null; // the click that skipped the previous panel must not skip this one too
            float t = 0f;
            while (t < panelInterval && !AdvancePressed()) { t += Time.deltaTime; yield return null; }
            if (slam.IsActive()) slam.Complete(true); // clicked mid-slam: land it now
        }
        if (continueHint != null) continueHint.DOFade(0f, 0.3f).SetLink(gameObject);
        yield return new WaitForSeconds(0.3f);
        ShowStartButton();
    }

    Sequence Slam(int i)
    {
        var p = panels[i];
        p.gameObject.SetActive(true);
        p.SetAsLastSibling(); // later panels overlap earlier ones
        Vector2 from = i < enterFrom.Length ? enterFrom[i] : new Vector2(0f, -1100f);
        float tilt = from.x == 0f ? 8f : -Mathf.Sign(from.x) * 14f;
        p.anchoredPosition = home[i] + from;
        p.localEulerAngles = new Vector3(0f, 0f, homeRot[i] + tilt);
        p.localScale = Vector3.one * 1.25f;

        var s = DOTween.Sequence().SetLink(p.gameObject);
        s.Append(p.DOAnchorPos(home[i], slamTime).SetEase(Ease.OutExpo));
        s.Join(p.DOLocalRotate(new Vector3(0f, 0f, homeRot[i]), slamTime * 1.2f).SetEase(Ease.OutBack, 2f));
        s.Join(p.DOScale(1f, slamTime).SetEase(Ease.OutBack, 1.6f));
        s.InsertCallback(slamTime * 0.55f, () =>
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
            if (shakeOnLand != null) shakeOnLand.DOShakeAnchorPos(0.22f, 16f, 28).SetLink(shakeOnLand.gameObject);
        });
        return s;
    }

    void ShowStartButton()
    {
        if (startButton == null) return;
        var rt = (RectTransform)startButton.transform;
        Vector2 target = rt.anchoredPosition;
        rt.anchoredPosition = target + new Vector2(500f, 0f);
        DOTween.Sequence().SetLink(gameObject)
            .Append(rt.DOAnchorPos(target, 0.45f).SetEase(Ease.OutExpo))
            .Join(startButton.DOFade(1f, 0.3f))
            .AppendCallback(() => startButton.interactable = startButton.blocksRaycasts = true);
    }

    static bool AdvancePressed()
    {
        var m = Mouse.current; var k = Keyboard.current; var g = Gamepad.current;
        return (m != null && m.leftButton.wasPressedThisFrame)
            || (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
            || (g != null && g.buttonSouth.wasPressedThisFrame);
    }
}
