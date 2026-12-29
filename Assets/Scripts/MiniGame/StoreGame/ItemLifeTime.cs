using System.Collections.Generic;
using UnityEngine;

// 아이템 수명. 쓰레기에 가려져 있으면 기다렸다가, 드러난 순간부터 시간을 셈
public class ItemLifetime : MonoBehaviour
{
    private List<RectTransform> covers;
    private float remaining;
    private bool revealed;
    private Camera cam;

    public void Init(List<RectTransform> covers, float seconds)
    {
        this.covers = covers;
        remaining = seconds;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            cam = canvas.worldCamera;
    }

    void Update()
    {
        if (!revealed)
        {
            if (IsCovered()) return;
            revealed = true;             // 한 번 드러나면 다시 가려져도 계속 셈
        }

        remaining -= Time.deltaTime;
        if (remaining <= 0f) Destroy(gameObject);
    }

    // 아이템 중심이 쓰레기 사각형 안에 있으면 가려진 것으로 판단
    bool IsCovered()
    {
        if (covers == null) return false;

        RectTransform rt = (RectTransform)transform;
        Vector2 point = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));

        foreach (RectTransform cover in covers)
        {
            if (cover != null && cover.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(cover, point, cam))
                return true;
        }
        return false;
    }
}