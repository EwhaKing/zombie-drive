using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// 정지 타임: 3~7초 대기 → 경고 1초(2회 깜빡임) → 정지 2초 → 반복
public class StopTimeController : MonoBehaviour
{
    [Header("참조")]
    public StoreTimer timer;
    public GameObject warningEdge;       // 가장자리 붉은 빛
    public GameObject stopFilter;        // 화면 전체 붉은 필터

    [Header("시간")]
    public float minInterval = 3f;
    public float maxInterval = 7f;
    public float warningDuration = 1f;
    public int blinkCount = 2;
    public float stopDuration = 2f;

    [Header("실패")]
    public string zombieSceneName;       // 좀비 습격 씬 이름

    void Awake()
    {
        HideFilters();
        timer.onTimeUp.AddListener(Cancel);
    }

    void Start()
    {
        StartCoroutine(Loop());
    }

    IEnumerator Loop()
    {
        yield return null;               // StoreTimer가 시작할 때까지 한 프레임 대기

        while (timer.IsRunning)
        {
            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));

            // 1) 경고: 조작 가능
            float half = warningDuration / (blinkCount * 2);
            for (int i = 0; i < blinkCount; i++)
            {
                warningEdge.SetActive(true);
                yield return new WaitForSeconds(half);
                warningEdge.SetActive(false);
                yield return new WaitForSeconds(half);
            }

            // 2) 정지: 입력이 있으면 실패
            stopFilter.SetActive(true);
            float elapsed = 0f;
            while (elapsed < stopDuration)
            {
                if (HasInput())
                {
                    Fail();
                    yield break;
                }
                yield return null;
                elapsed += Time.deltaTime;
            }

            // 3) 성공: 계속 파밍
            stopFilter.SetActive(false);
        }
    }

    // 누르는 중, 드래그 중, 새 터치 모두 감지
    bool HasInput()
    {
        return Input.GetMouseButton(0) || Input.GetMouseButtonDown(0) || Input.touchCount > 0;
    }

    void Fail()
    {
        timer.Stop();                    // 타이머와 아이템 터치 중단

        if (FarmingBag.Instance != null) FarmingBag.Instance.LoseRandomHalf();

        SceneManager.LoadScene(zombieSceneName);
    }

    // 30초가 끝나면 정지 타임도 중단
    void Cancel()
    {
        StopAllCoroutines();
        HideFilters();
    }

    void HideFilters()
    {
        warningEdge.SetActive(false);
        stopFilter.SetActive(false);
    }
}