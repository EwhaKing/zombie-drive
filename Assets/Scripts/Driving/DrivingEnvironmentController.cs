
using UnityEngine;
using System.Collections;

public class DrivingEnvironmentController : MonoBehaviour
{
    public static DrivingEnvironmentController Instance
    {
        get;
        private set;
    }

    [Header("저녁 배경 어둡게 처리")]
    [SerializeField]
    private CanvasGroup nightTint;

    [Header("저녁 밝기")]
    [Range(0f, 1f)]
    [SerializeField]
    private float eveningTintAlpha = 0.4f;

    [Header("밝기 전환 시간")]
    [SerializeField]
    private float transitionDuration = 2f;

    public bool IsEvening { get; private set; }

    private Coroutine fadeCoroutine;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        RefreshEnvironment(true);
    }

    public void RefreshEnvironment()
    {
        RefreshEnvironment(false);
    }

    public void RefreshEnvironment(bool instant)
    {
        if (DrivingManager.Instance == null)
            return;

        // 두 번째 파밍부터 저녁
        IsEvening =
            DrivingManager.Instance.farmedCountToday >= 2;

        float targetAlpha =
            IsEvening ? eveningTintAlpha : 0f;

        if (nightTint == null)
        {
            Debug.LogWarning(
                "NightTint CanvasGroup이 연결되지 않았습니다."
            );
            return;
        }

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }

        if (instant || transitionDuration <= 0f)
        {
            nightTint.alpha = targetAlpha;
        }
        else
        {
            fadeCoroutine = StartCoroutine(
                FadeNightTint(targetAlpha)
            );
        }

        Debug.Log(
            IsEvening
                ? "저녁 배경으로 전환"
                : "낮 배경으로 전환"
        );
    }

    private IEnumerator FadeNightTint(float targetAlpha)
    {
        float startAlpha = nightTint.alpha;
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / transitionDuration
            );

            nightTint.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                t
            );

            yield return null;
        }

        nightTint.alpha = targetAlpha;
        fadeCoroutine = null;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
