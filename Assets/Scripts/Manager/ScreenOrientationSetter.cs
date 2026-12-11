using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ScreenOrientationSetter : MonoBehaviour
{
    [Header("세로 화면 씬")]
    [SerializeField]
    private string[] portraitScenes =
    {
        "DrivingScene"
    };

    [Header("가로 화면 씬")]
    [SerializeField]
    private string[] landscapeScenes =
    {
        "ChargingMinigame",
        "RepairShop",
        "StoreGame"
    };

    [Header("방향 변경 로그")]
    [SerializeField]
    private bool showDebugLog = true;

    private Coroutine orientationCoroutine;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void SetCanvasSize(int width, int height);
#endif

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        // 게임이 시작되는 첫 씬에도 적용
        ApplyOrientation(
            SceneManager.GetActiveScene().name
        );
    }

    private void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        ApplyOrientation(scene.name);
    }

    private void ApplyOrientation(string sceneName)
    {
        ScreenOrientation targetOrientation;

        if (IsInList(sceneName, portraitScenes))
        {
            targetOrientation =
                ScreenOrientation.Portrait;
        }
        else if (IsInList(sceneName, landscapeScenes))
        {
            targetOrientation =
                ScreenOrientation.LandscapeLeft;
        }
        else
        {
            // 목록에 없는 씬은 기본적으로 세로
            targetOrientation =
                ScreenOrientation.Portrait;

            Debug.LogWarning(
                "[Orientation] 등록되지 않은 씬: " +
                sceneName + " / 세로 적용"
            );
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // 웹 빌드: 브라우저 캔버스 크기로 가로/세로 전환
        if (targetOrientation == ScreenOrientation.Portrait)
            SetCanvasSize(540, 960);   // 세로
        else
            SetCanvasSize(960, 540);   // 가로
#endif

        // 자동 회전 대신 코드에서 방향 지정
        Screen.orientation = targetOrientation;

        if (orientationCoroutine != null)
        {
            StopCoroutine(orientationCoroutine);
        }

        orientationCoroutine = StartCoroutine(
            ApplyAgainNextFrame(sceneName, targetOrientation)
        );

        if (showDebugLog)
        {
            Debug.Log(
                "[Orientation] 씬: " + sceneName +
                " / 요청 방향: " + targetOrientation
            );
        }
    }

    private IEnumerator ApplyAgainNextFrame(
        string sceneName,
        ScreenOrientation targetOrientation)
    {
        // 새 씬이 초기화되는 동안 한 프레임 대기
        yield return null;

        // 대기 중 다른 씬으로 바뀌었다면 적용하지 않음
        if (SceneManager.GetActiveScene().name == sceneName)
        {
            Screen.orientation = targetOrientation;
        }

        orientationCoroutine = null;
    }

    private bool IsInList(
        string sceneName,
        string[] sceneList)
    {
        if (sceneList == null)
            return false;

        foreach (string name in sceneList)
        {
            if (name == sceneName)
                return true;
        }

        return false;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}