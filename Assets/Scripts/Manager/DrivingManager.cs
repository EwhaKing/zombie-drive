using UnityEngine;
using UnityEngine.SceneManagement;

public class DrivingManager : MonoBehaviour
{
    public static DrivingManager Instance;

    private string currentSelectedScene = "";

    [Header("날짜 설정")]
    public int currentDay = 1;

    [Header("타이머 설정")]
    public float popupInterval = 300f;
    private float timer = 0f;

    [Header("체력 설정")]
    public int maxHp = 100;
    public int currentHp = 100;
    public int hpCostPerFarm = 20;

    [Header("파밍 진행도")]
    public int farmedCountToday = 0;
    public const int REQUIRED_FARM_COUNT = 3;

    [Header("내리기 시 이동 가능한 장소")]
    [SerializeField]
    private string[] destinationScenes =
    {
        "StoreGame",
        "ChargingMinigame",
        "RepairShop"
    };

    [Header("하루 종료 설정")]
    public float dayChangeDelay = 300f;

    private float dayChangeTimer = 0f;
    private bool waitingForNextDay = false;

    // 실제 파밍을 시작했는지 확인
    private bool farmingStarted = false;

    public bool isPopupActive = false;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void EnsureExists()
    {
        if (Instance != null)
            return;

        GameObject prefab =
            Resources.Load<GameObject>("GameManager");

        if (prefab != null)
        {
            Instantiate(prefab);
        }
        else
        {
            Debug.LogError(
                "Resources/GameManager 프리팹을 찾을 수 없습니다."
            );
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }


    private void Update()
    {
        // 메인 주행 화면에서만 실행
        if (SceneManager.GetActiveScene().name != "DrivingScene")
            return;

        // 세 번째 파밍 후 날짜 변경 대기
        if (waitingForNextDay)
        {
            dayChangeTimer += Time.deltaTime;

            // 약 60프레임마다 날짜 타이머 확인
            if (Time.frameCount % 60 == 0)
            {
                Debug.Log(
                    "[DAY TIMER] 현재 날짜: " + currentDay +
                    " / 경과 시간: " + dayChangeTimer.ToString("F1") +
                    "초 / 목표 시간: " + dayChangeDelay + "초"
                );
            }

            // 지정된 시간이 지나면 다음 날로 변경
            if (dayChangeTimer >= dayChangeDelay)
            {
                Debug.Log("[DAY DEBUG] 날짜 변경 조건 달성!");
                EndDay();
            }

            return;
        }

        // 팝업이 열려 있으면 타이머 정지
        if (isPopupActive)
            return;

        // 연료, 타이어, 목적지 상태 확인
        if (GPSManager.Instance != null &&
            !GPSManager.Instance.CanDrive)
            return;

        // 잘못된 알림 간격 방지
        if (popupInterval <= 0f)
            return;

        // 네비게이션 알림 타이머
        timer += Time.deltaTime;

        if (timer >= popupInterval)
        {
            timer = 0f;
            ShowNavigationPopup();
        }
    }

    // 네비게이션 알림
    private void ShowNavigationPopup()
    {
        if (WarningUI.Instance == null)
        {
            Debug.LogWarning(
                "WarningUI를 찾을 수 없습니다."
            );
            return;
        }

        if (destinationScenes == null ||
            destinationScenes.Length == 0)
        {
            Debug.LogError(
                "이동 가능한 씬이 등록되지 않았습니다."
            );
            return;
        }

        int randomIndex =
            Random.Range(0, destinationScenes.Length);

        currentSelectedScene =
            destinationScenes[randomIndex];

        isPopupActive = true;

        WarningUI.Instance.Show(
            hpCostPerFarm,
            currentSelectedScene
        );

        Debug.Log(
            "네비게이션 알림: " + currentSelectedScene
        );
    }

    // 내리지 않기
    public void OnStayInCar()
    {
        isPopupActive = false;
        timer = 0f;

        Debug.Log("차에서 내리지 않았습니다.");
    }

    // 내리기
    public void StartFarming(int cost)
    {
        if (farmingStarted)
            return;

        if (currentHp < cost)
        {
            Debug.LogWarning("체력이 부족합니다.");
            return;
        }

        if (string.IsNullOrEmpty(currentSelectedScene))
        {
            Debug.LogError("목적지가 설정되지 않았습니다.");
            return;
        }

        if (SceneController.Instance == null)
        {
            Debug.LogError("SceneController가 없습니다.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(
                currentSelectedScene))
        {
            Debug.LogError(
                "씬을 불러올 수 없습니다: " +
                currentSelectedScene
            );
            return;
        }

        currentHp -= cost;
        currentHp = Mathf.Clamp(currentHp, 0, maxHp);

        isPopupActive = true;
        farmingStarted = true;

        Debug.Log(
            "파밍 시작: " + currentSelectedScene +
            " / 남은 체력: " + currentHp
        );

        SceneController.Instance.LoadScene(
            currentSelectedScene
        );
    }

    // 미니게임에서 복귀
    public void ReturnFromDestination()
    {
        if (SceneController.Instance == null)
        {
            Debug.LogError("SceneController가 없습니다.");
            return;
        }

        // 파밍을 시작하지 않았다면 일반 복귀
        if (!farmingStarted)
        {
            SceneController.Instance.LoadScene(
                "DrivingScene"
            );
            return;
        }

        // 중복 복귀 및 중복 카운트 방지
        farmingStarted = false;

        OnReturnedToDrivingScene();

        SceneController.Instance.LoadScene(
            "DrivingScene"
        );
    }

    public void ReturnFromFarming()
    {
        ReturnFromDestination();
    }

    // 파밍 완료 처리
    private void OnReturnedToDrivingScene()
    {
        farmedCountToday++;

        timer = 0f;
        isPopupActive = false;

        Debug.Log(
            "오늘 파밍 횟수: " +
            farmedCountToday + " / " +
            REQUIRED_FARM_COUNT
        );

        if (farmedCountToday >= REQUIRED_FARM_COUNT)
        {
            waitingForNextDay = true;
            dayChangeTimer = 0f;

            Debug.Log(
                "세 번째 파밍 완료! 다음 날 전환 대기 시작"
            );
        }

        SyncGPSToUI();
        RefreshEnvironment();
    }

    // 다음 날로 전환
    private void EndDay()
    {
        currentDay++;

        farmedCountToday = 0;
        dayChangeTimer = 0f;
        timer = 0f;

        waitingForNextDay = false;
        isPopupActive = false;

        Debug.Log("다음 날 시작! DAY " + currentDay);

        SyncGPSToUI();
        RefreshEnvironment();

        // 새 하루의 첫 네비게이션 알림
        // 5분 대기 없이 즉시 발생
        if (GPSManager.Instance != null &&
            GPSManager.Instance.CanDrive)
        {
            ShowNavigationPopup();
        }
    }

    // GPS UI 연동
    private void SyncGPSToUI()
    {
        GPSUIController gpsUI =
            FindFirstObjectByType<GPSUIController>();

        if (gpsUI != null)
        {
            gpsUI.currentDay = currentDay;
            gpsUI.UpdateGPSUI();
        }
    }

    // 저녁 배경 연동
    private void RefreshEnvironment()
    {
        if (DrivingEnvironmentController.Instance != null)
        {
            DrivingEnvironmentController.Instance
                .RefreshEnvironment();
        }
    }
}