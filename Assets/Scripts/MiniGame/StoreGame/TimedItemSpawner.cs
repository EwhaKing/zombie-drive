using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 아이템을 계속 리필: 최대 11개, 3초 후 소멸, 상한 55% / 정상 식량 30% / 재료 15%
public class TimedItemSpawner : MonoBehaviour
{
    [Header("참조")]
    public StoreTimer timer;
    public RectTransform spawnPointsRoot;    // 자식 하나가 생성 위치 하나

    [Header("아이템 목록")]
    public List<ItemData> normalFoods;       // 상한 식량도 이 목록의 그림을 초록색으로 사용
    public List<ItemData> materials;

    [Header("확률 (나머지가 재료)")]
    [Range(0f, 1f)] public float spoiledChance = 0.55f;
    [Range(0f, 1f)] public float foodChance = 0.30f;

    [Header("생성 규칙")]
    public int maxItems = 11;
    public float lifetime = 3f;
    public float spawnInterval = 0.25f;      // 기획서에 없는 값. 플레이하며 조절
    public float itemSize = 130f;

    [Header("상한 식량")]
    public Color spoiledColor = new Color(0.4f, 0.9f, 0.3f, 1f);
    public float spoiledPenalty = 1f;

    private float cooldown;

    void Awake()
    {
        timer.onTimeUp.AddListener(ClearItems);
    }

    void Update()
    {
        if (!timer.IsRunning) return;

        cooldown -= Time.deltaTime;
        if (cooldown > 0f) return;

        if (TrySpawn()) cooldown = spawnInterval;
    }

    bool TrySpawn()
    {
        List<Transform> emptyPoints = new List<Transform>();
        int itemCount = 0;

        foreach (Transform point in spawnPointsRoot)
        {
            if (point.childCount > 0) itemCount++;
            else emptyPoints.Add(point);
        }

        if (itemCount >= maxItems || emptyPoints.Count == 0) return false;

        float roll = Random.value;
        bool spoiled = roll < spoiledChance;
        bool isFood = spoiled || roll < spoiledChance + foodChance;

        ItemData item = LootService.PickWeighted(isFood ? normalFoods : materials);
        if (item == null) return false;

        SpawnItem(item, spoiled, emptyPoints[Random.Range(0, emptyPoints.Count)]);
        return true;
    }

    void SpawnItem(ItemData item, bool spoiled, Transform point)
    {
        GameObject obj = new GameObject("TimedItem", typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(point, false);

        Image img = obj.GetComponent<Image>();
        img.sprite = item.icon;
        img.preserveAspect = true;
        if (spoiled) img.color = spoiledColor;

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(itemSize, itemSize);
        rect.localScale = new Vector3(item.itemScale, item.itemScale, 1f);

        obj.GetComponent<Button>().onClick.AddListener(() => OnItemClicked(item, spoiled, obj));

        Destroy(obj, lifetime);              // 터치하지 않아도 3초 뒤 소멸
    }

    void OnItemClicked(ItemData item, bool spoiled, GameObject obj)
    {
        if (!timer.IsRunning) return;

        if (spoiled)
        {
            Destroy(obj);
            timer.Reduce(spoiledPenalty);
            return;
        }

        LootResult result = LootService.TryAddToInventory(item);

        if (result == LootResult.Success)
        {
            Destroy(obj);                    // 30초 게임이라 획득 팝업은 띄우지 않음
        }
        else if (result == LootResult.InventoryFull)
        {
            if (LootPopup.Instance != null) LootPopup.Instance.ShowFull();
        }
    }

    void ClearItems()
    {
        foreach (Transform point in spawnPointsRoot)
            foreach (Transform child in point)
                Destroy(child.gameObject);
    }
}