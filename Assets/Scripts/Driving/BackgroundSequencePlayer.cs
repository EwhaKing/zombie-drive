
using UnityEngine;
using UnityEngine.UI;

public class BackgroundSequencePlayer : MonoBehaviour
{
    [Header("배경 이미지")]
    [SerializeField] private Image targetImage;

    [Header("프레임 순서대로 등록")]
    [SerializeField] private Sprite[] frames;

    [Header("재생 속도")]
    [SerializeField] private float framesPerSecond = 12f;

    [Header("반복 재생")]
    [SerializeField] private bool loop = true;

    [Header("차량 정지 시 애니메이션 정지")]
    [SerializeField] private bool stopWhenNotDriving = true;

    private int currentFrame = 0;
    private float frameTimer = 0f;

    private void Start()
    {
        if (targetImage != null &&
            frames != null &&
            frames.Length > 0)
        {
            targetImage.sprite = frames[0];
        }
    }

    private void Update()
    {
        if (targetImage == null ||
            frames == null ||
            frames.Length == 0 ||
            framesPerSecond <= 0f)
            return;

        if (stopWhenNotDriving &&
            GPSManager.Instance != null &&
            !GPSManager.Instance.CanDrive)
            return;

        frameTimer += Time.deltaTime;

        float frameDuration = 1f / framesPerSecond;

        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;

            currentFrame++;

            if (currentFrame >= frames.Length)
            {
                if (loop)
                    currentFrame = 0;
                else
                {
                    currentFrame = frames.Length - 1;
                    enabled = false;
                    return;
                }
            }

            targetImage.sprite = frames[currentFrame];
        }
    }
}
