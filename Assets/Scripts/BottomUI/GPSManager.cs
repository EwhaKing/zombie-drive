using UnityEngine;
using UnityEngine.SceneManagement;
using System;

public class GPSManager : MonoBehaviour
{
    public static GPSManager Instance { get; private set; }

    [Header("최종 목적지")]
    public float totalDistanceKM = 100f;
    public float remainingDistanceKM = 100f;
    public float speedKmPerHour = 50f;

    [Header("날짜별 이동 구간")]
    public float distancePerDay = 33.3f;

    [Header("주행 여부")]
    public bool isDriving = true;

    [Header("다음 파밍 장소")]
    public float nextStopDistanceKM = 0f;

    [Header("Warning 표시 거리")]
    public float warningDistanceKM = 1f;

    // 실제 주행 가능 상태
    public bool CanDrive
    {
        get
        {
            if (!isDriving)
                return false;

            if (SceneManager.GetActiveScene().name != "DrivingScene")
                return false;

            if (remainingDistanceKM <= 0f)
                return false;

            if (FuelManager.Instance != null &&
                !FuelManager.Instance.HasFuel)
                return false;

            if (VehicleTireStatusManager.Instance != null &&
                !VehicleTireStatusManager.Instance.HasTire)
                return false;

            // Warning 팝업이 열려 있으면 정지
            if (DrivingManager.Instance != null &&
                DrivingManager.Instance.isPopupActive)
                return false;

            return true;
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

        if (transform.parent == null)
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    private void Start()
    {
        if (nextStopDistanceKM <= 0f &&
            DrivingManager.Instance != null)
        {
            ResetNextStopDistance(
                DrivingManager.Instance.popupInterval
            );
        }
    }

    private void Update()
    {
        if (!CanDrive)
            return;

        if (speedKmPerHour <= 0f)
            return;

        float moveDistance =
            speedKmPerHour / 3600f * Time.deltaTime;

        // 최종 목적지 거리 감소
        remainingDistanceKM -= moveDistance;

        remainingDistanceKM = Mathf.Clamp(
            remainingDistanceKM,
            0f,
            totalDistanceKM
        );

        // 다음 파밍 장소까지 거리 감소
        nextStopDistanceKM = Mathf.Max(
            0f,
            nextStopDistanceKM - moveDistance
        );

        if (remainingDistanceKM <= 0f)
        {
            remainingDistanceKM = 0f;
            isDriving = false;

            Debug.Log("[GPS] 최종 목적지 도착!");
        }
    }

    // 다음 파밍 장소까지 거리 초기화
    public void ResetNextStopDistance(float intervalSeconds)
    {
        float travelDistance =
            speedKmPerHour / 3600f *
            Mathf.Max(0f, intervalSeconds);

        nextStopDistanceKM =
            travelDistance + warningDistanceKM;

        // 최종 목적지를 넘어가는 거리는 표시하지 않음
        nextStopDistanceKM = Mathf.Min(
            nextStopDistanceKM,
            remainingDistanceKM
        );

        Debug.Log(
            "[GPS] 다음 장소까지: " +
            nextStopDistanceKM.ToString("F2") +
            "km"
        );
    }

    // Warning 팝업에 실제 거리 전달
    public float GetNextStopDistance()
    {
        return Mathf.Max(0f, nextStopDistanceKM);
    }

    // 기존 코드 호환
    public float ReduceDistanceOnReturn()
    {
        float randomTravel =
            UnityEngine.Random.Range(10f, 20f);

        randomTravel =
            Mathf.Round(randomTravel * 10f) / 10f;

        remainingDistanceKM = Mathf.Max(
            0f,
            remainingDistanceKM - randomTravel
        );

        if (remainingDistanceKM <= 0f)
            isDriving = false;

        return randomTravel;
    }

    public TimeSpan GetRemainingRealTime()
    {
        if (remainingDistanceKM <= 0f ||
            speedKmPerHour <= 0f)
        {
            return TimeSpan.Zero;
        }

        double hours =
            remainingDistanceKM / speedKmPerHour;

        return TimeSpan.FromHours(hours);
    }

    public (float start, float end)
        GetDayDistanceRange(int currentDay)
    {
        float start = Mathf.Clamp(
            (currentDay - 1) * distancePerDay,
            0f,
            totalDistanceKM
        );

        float end = Mathf.Clamp(
            currentDay * distancePerDay,
            0f,
            totalDistanceKM
        );

        return (start, end);
    }
}

