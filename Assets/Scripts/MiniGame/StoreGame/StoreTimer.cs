using TMPro;
using UnityEngine;
using UnityEngine.Events;

// 편의점 미니게임 30초 제한시간
public class StoreTimer : MonoBehaviour
{
    public float duration = 30f;
    public TextMeshProUGUI timerText;
    public UnityEvent onTimeUp;          // 나중에 종료 화면 연결

    public float Remaining { get; private set; }
    public bool IsRunning { get; private set; }

    void Start()                         // 편의점 씬 진입 시 자동 시작
    {
        Remaining = duration;
        IsRunning = true;
        UpdateText();
    }

    void Update()
    {
        if (IsRunning) Reduce(Time.deltaTime);
    }

    // 상한 식량 터치 시에도 이 함수로 시간을 깎음
    public void Reduce(float seconds)
    {
        if (!IsRunning) return;

        Remaining = Mathf.Max(0f, Remaining - seconds);
        UpdateText();

        if (Remaining <= 0f)
        {
            IsRunning = false;
            onTimeUp?.Invoke();
        }
    }

    // 정지 타임 실패 시 사용 (종료 화면 이벤트는 부르지 않음)
    public void Stop()
    {
        IsRunning = false;
    }

    void UpdateText()
    {
        if (timerText != null) timerText.text = Mathf.CeilToInt(Remaining).ToString();
    }
}