using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 30초 종료 화면: 종료 문구 + 얻은 아이템 목록 + OK 버튼
// 주의: 항상 켜져 있는 오브젝트(TimerSystem)에 붙이세요.
public class EndResultPanel : MonoBehaviour
{
    [Header("참조")]
    public StoreTimer timer;
    public GameObject panel;                 // 검은 반투명 배경 (처음엔 꺼짐)
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI itemListText;
    public Button okButton;

    [Header("문구")]
    public string endMessage = "파밍 종료!";
    public string emptyMessage = "얻은 아이템이 없습니다.";

    [Header("복귀 (Return Button을 연결하면 그 기능을 그대로 사용)")]
    public Button returnButton;
    public string mainSceneName;             // Return Button을 비웠을 때 이동할 씬

    void Awake()
    {
        panel.SetActive(false);
        timer.onTimeUp.AddListener(Show);
        okButton.onClick.AddListener(OnClickOk);
    }

    void Show()
    {
        titleText.text = endMessage;
        itemListText.text = BuildItemList();

        panel.SetActive(true);
        panel.transform.SetAsLastSibling();  // 다른 UI보다 앞에 표시
    }

    // 파밍 가방에 든 것을 "이름 x개"로 정리
    string BuildItemList()
    {
        FarmingBag bag = FarmingBag.Instance;
        if (bag == null || bag.Entries.Count == 0) return emptyMessage;

        StringBuilder text = new StringBuilder();
        foreach (var entry in bag.Entries)
            text.AppendLine($"{entry.item.itemName} x{entry.count}");

        return text.ToString();
    }

    void OnClickOk()
    {
        if (returnButton != null)
        {
            returnButton.onClick.Invoke();
            return;
        }

        if (FarmingBag.Instance != null) FarmingBag.Instance.CommitToMainInventory();
        SceneManager.LoadScene(mainSceneName);
    }
}