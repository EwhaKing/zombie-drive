
using UnityEngine;
using UnityEngine.SceneManagement;
using System;

public class GPSManager : MonoBehaviour
{
    public static GPSManager Instance { get; private set; }

    [Header("목적지 설정")]
    public float totalDistanceKM = 100f;
    public float remainingDistanceKM = 100f;
    public float speedKmPerHour = 50f;

    [Header("Day 설정")]
    public float distancePerDay = 33.3f;

    [Header("주행 상태")]
    public bool isDriving = true;

    // 실제 차량이 움직일 수 있는지 확인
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

    private void Update()
    {
        if (!CanDrive)
            return;

        if (speedKmPerHour <= 0f)
            return;

        float speedKmPerSec = speedKmPerHour / 3600f;

        remainingDistanceKM -=
            speedKmPerSec * Time.deltaTime;

        remainingDistanceKM =
            Mathf.Clamp(remainingDistanceKM, 0f, totalDistanceKM);

        if (remainingDistanceKM <= 0f)
        {
            remainingDistanceKM = 0f;
            isDriving = false;
            Debug.Log("최종 목적지에 도착했습니다.");
        }
    }

    // 기존 코드와의 호환성을 위해 유지
    public float ReduceDistanceOnReturn()
    {
        float randomTravel = UnityEngine.Random.Range(10f, 20f);
        randomTravel = Mathf.Round(randomTravel * 10f) / 10f;

        remainingDistanceKM =
            Mathf.Max(0f, remainingDistanceKM - randomTravel);

        if (remainingDistanceKM <= 0f)
        {
            isDriving = false;
        }

        Debug.Log(
            $"탐험 복귀! 추가 이동: {randomTravel}km / " +
            $"남은 거리: {remainingDistanceKM}km"
        );

        return randomTravel;
    }

    public TimeSpan GetRemainingRealTime()
    {
        if (remainingDistanceKM <= 0f ||
            speedKmPerHour <= 0f)
        {
            return TimeSpan.Zero;
        }

        double remainingHours =
            remainingDistanceKM / speedKmPerHour;

        return TimeSpan.FromHours(remainingHours);
    }

    public (float start, float end) GetDayDistanceRange(int currentDay)
    {
        float startDist =
            Mathf.Min((currentDay - 1) * distancePerDay, totalDistanceKM);

        float endDist =
            Mathf.Min(currentDay * distancePerDay, totalDistanceKM);

        return (startDist, endDist);
    }
}
