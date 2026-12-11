
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WarningUI : MonoBehaviour
{
    public static WarningUI Instance;

    [Header("기존 UI 연결")]
    public GameObject popupPanel;
    public Button getOffButton;
    public Button stayButton;
    public TextMeshProUGUI warningText;
    public TextMeshProUGUI locationText;

    [Header("추가 정보 UI")]
    public TextMeshProUGUI distanceText;
    public TextMeshProUGUI attackChanceText;
    public TextMeshProUGUI hpCostText;

    private int currentCost;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (popupPanel != null)
            popupPanel.SetActive(false);

        if (getOffButton != null)
            getOffButton.onClick.AddListener(OnClickGetOff);

        if (stayButton != null)
            stayButton.onClick.AddListener(OnClickStay);
    }

    // 기존 호출 코드와 호환
    public void Show(int cost, string sceneName)
    {
        Show(cost, sceneName, 1f, 0);
    }

    // 거리와 습격 확률 포함
    public void Show(
        int cost,
        string sceneName,
        float distanceKM,
        int attackChance)
    {
        currentCost = cost;

        if (warningText != null)
            warningText.text = "";

        string locationName =
            GetDisplayLocationName(sceneName);

        if (locationText != null)
        {
            locationText.text =
                $"약 {distanceKM:F1}km 앞에 " +
                $"{locationName}이(가) 있습니다.";
        }

        if (distanceText != null)
            distanceText.text = $"{distanceKM:F1} km";

        if (attackChanceText != null)
            attackChanceText.text = $"{attackChance}%";

        if (hpCostText != null)
            hpCostText.text = $"{cost}";

        if (popupPanel != null)
            popupPanel.SetActive(true);
    }

    private string GetDisplayLocationName(string sceneName)
    {
        switch (sceneName)
        {
            case "StoreGame":
                return "편의점";

            case "ChargingMinigame":
                return "충전소";

            case "RepairShop":
                return "정비소";

            default:
                return "알 수 없는 장소";
        }
    }

    private void OnClickStay()
    {
        if (popupPanel != null)
            popupPanel.SetActive(false);

        if (DrivingManager.Instance != null)
            DrivingManager.Instance.OnStayInCar();
    }

    private void OnClickGetOff()
    {
        if (DrivingManager.Instance == null)
            return;

        if (DrivingManager.Instance.currentHp >= currentCost)
        {
            if (popupPanel != null)
                popupPanel.SetActive(false);

            DrivingManager.Instance.StartFarming(currentCost);
        }
        else
        {
            if (warningText != null)
                warningText.text = "체력이 부족합니다.";
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
