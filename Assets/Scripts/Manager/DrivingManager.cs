
using UnityEngine;
using UnityEngine.SceneManagement;

public class DrivingManager : MonoBehaviour
{
    public static DrivingManager Instance;

    [Header("날짜")]
    public int currentDay = 1;

    [Header("파밍 알림")]
    public float popupInterval = 300f;
    private float timer = 0f;

    public bool isPopupActive = false;

    [Header("체력")]
    public int maxHp = 100;
    public int currentHp = 100;
    public int hpCostPerFarm = 20;

    [Header("파밍 횟수")]
    public int farmedCountToday = 0;
    public const int REQUIRED_FARM_COUNT = 3;

    [Header("이동 가능한 장소")]
    [SerializeField]
    private string[] destinationScenes =
    {
        "StoreGame",
        "ChargingMinigame",
        "RepairShop"
    };

    private string currentSelectedScene = "";

    [Header("좀비 위험도")]
    [Range(0, 100)]
    public int zombieAttackChance = 10;

    [Header("파밍 장소까지 거리")]
    public float nextFarmingDistanceKM = 1f;

    private int currentFarmingCost = 20;

    [Header("날짜 변경")]
    public float dayChangeDelay = 300f;

    private float dayChangeTimer = 0f;
    private bool waitingForNextDay = false;

    private bool farmingStarted = false;

    // =====================================
    // GameManager 생성
    // =====================================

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
                "[DrivingManager] GameManager 프리팹 없음"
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

    // =====================================
    // 주행 타이머
    // =====================================

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != "DrivingScene")
            return;

        // 세 번째 파밍 이후 날짜 변경 대기
        if (waitingForNextDay)
        {
            dayChangeTimer += Time.deltaTime;

            if (dayChangeTimer >= dayChangeDelay)
            {
                EndDay();
            }

            return;
        }

        if (isPopupActive)
            return;

        if (GPSManager.Instance != null &&
            !GPSManager.Instance.CanDrive)
            return;

        if (popupInterval <= 0f)
            return;

        timer += Time.deltaTime;

        if (timer >= popupInterval)
        {
            timer = 0f;
            ShowNavigationPopup();
        }
    }

    // =====================================
    // 파밍 위험도
    // =====================================

    private void GenerateFarmingRisk()
    {
        int riskLevel = Random.Range(0, 3);

        switch (riskLevel)
        {
            case 0:
                zombieAttackChance =
                    Random.Range(10, 31);

                currentFarmingCost = 10;
                break;

            case 1:
                zombieAttackChance =
                    Random.Range(40, 61);

                currentFarmingCost = 20;
                break;

            case 2:
                zombieAttackChance =
                    Random.Range(70, 91);

                currentFarmingCost = 30;
                break;
        }

        hpCostPerFarm = currentFarmingCost;
    }

    // =====================================
    // Warning 팝업
    // =====================================

    private void ShowNavigationPopup()
    {
        if (WarningUI.Instance == null)
        {
            Debug.LogWarning("[GPS] WarningUI 없음");
            return;
        }

        if (destinationScenes == null ||
            destinationScenes.Length == 0)
        {
            Debug.LogError("[GPS] 목적지 씬 없음");
            return;
        }

        int randomIndex =
            Random.Range(0, destinationScenes.Length);

        currentSelectedScene =
            destinationScenes[randomIndex];

        GenerateFarmingRisk();

        // 실제 GPS에서 다음 장소 거리 가져오기
        if (GPSManager.Instance != null)
        {
            nextFarmingDistanceKM =
                GPSManager.Instance.GetNextStopDistance();
        }

        // 팝업이 표시되면 차량 정지
        isPopupActive = true;

        WarningUI.Instance.Show(
            currentFarmingCost,
            currentSelectedScene,
            nextFarmingDistanceKM,
            zombieAttackChance
        );

        Debug.Log(
            "[GPS WARNING] 장소: " +
            currentSelectedScene +
            " / 남은 거리: " +
            nextFarmingDistanceKM.ToString("F2") +
            "km / 습격 확률: " +
            zombieAttackChance +
            "% / 체력: " +
            currentFarmingCost
        );
    }

    // =====================================
    // 내리지 않기
    // =====================================

    public void OnStayInCar()
    {
        isPopupActive = false;
        currentSelectedScene = "";
        timer = 0f;

        ResetGPSStop();

        Debug.Log("[GPS] 주행 계속");
    }

    // =====================================
    // 내리기
    // =====================================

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
            Debug.LogError("목적지가 없습니다.");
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

        currentHp = Mathf.Clamp(
            currentHp - cost,
            0,
            maxHp
        );

        farmingStarted = true;
        isPopupActive = true;

        SceneController.Instance.LoadScene(
            currentSelectedScene
        );
    }

    // =====================================
    // 파밍 복귀
    // =====================================

    public void ReturnFromDestination()
    {
        if (SceneController.Instance == null)
        {
            Debug.LogError("SceneController가 없습니다.");
            return;
        }

        if (farmingStarted)
        {
            farmingStarted = false;
            OnReturnedToDrivingScene();
        }

        SceneController.Instance.LoadScene(
            "DrivingScene"
        );
    }

    public void ReturnFromFarming()
    {
        ReturnFromDestination();
    }

    private void OnReturnedToDrivingScene()
    {
        farmedCountToday++;

        timer = 0f;
        isPopupActive = false;
        currentSelectedScene = "";

        Debug.Log(
            "[FARMING] 오늘 파밍: " +
            farmedCountToday + "/" +
            REQUIRED_FARM_COUNT
        );

        // 다음 파밍 장소까지 거리 재설정
        ResetGPSStop();

        if (farmedCountToday >= REQUIRED_FARM_COUNT)
        {
            waitingForNextDay = true;
            dayChangeTimer = 0f;

            Debug.Log("[DAY] 다음 날 전환 대기");
        }

        SyncGPSToUI();
        RefreshEnvironment();
    }

    // =====================================
    // 다음 날
    // =====================================


    private void EndDay()
    {
        currentDay++;

        farmedCountToday = 0;
        timer = 0f;
        dayChangeTimer = 0f;

        waitingForNextDay = false;
        isPopupActive = false;

        Debug.Log("[DAY] DAY " + currentDay);

        SyncGPSToUI();
        RefreshEnvironment();

        if (GPSManager.Instance != null &&
            GPSManager.Instance.CanDrive)
        {
            // 다음 날 첫 알림은 1km 앞에서 시작
            GPSManager.Instance.nextStopDistanceKM =
                Mathf.Min(
                    GPSManager.Instance.warningDistanceKM,
                    GPSManager.Instance.remainingDistanceKM
                );

            ShowNavigationPopup();
        }
    }

    // =====================================
    // GPS 다음 장소 초기화
    // =====================================

    private void ResetGPSStop()
    {
        if (GPSManager.Instance != null)
        {
            GPSManager.Instance.ResetNextStopDistance(
                popupInterval
            );

            nextFarmingDistanceKM =
                GPSManager.Instance.GetNextStopDistance();
        }
    }

    // =====================================
    // GPS UI 갱신
    // =====================================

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

    // =====================================
    // 낮 / 저녁 배경
    // =====================================

    private void RefreshEnvironment()
    {
        if (DrivingEnvironmentController.Instance != null)
        {
            DrivingEnvironmentController.Instance
                .RefreshEnvironment();
        }
    }
}
