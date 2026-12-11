using UnityEngine;

public class DrivingBackgroundAnimator : MonoBehaviour
{
    [Header("배경 애니메이터")]
    [SerializeField] private Animator backgroundAnimator;

    private void Awake()
    {
        if (backgroundAnimator == null)
        {
            backgroundAnimator = GetComponent<Animator>();
        }
    }

    private void Update()
    {
        if (backgroundAnimator == null)
            return;

        // GPS, 연료, 타이어 상태에 따라 재생/정지
        bool canDrive =
            GPSManager.Instance != null &&
            GPSManager.Instance.CanDrive;

        backgroundAnimator.speed = canDrive ? 1f : 0f;
    }
}

