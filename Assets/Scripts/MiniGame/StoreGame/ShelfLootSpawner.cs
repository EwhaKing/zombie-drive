using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 선반(기울어진 선) 위에 아이템을 랜덤 배치하고, 클릭하면 바로 획득
public class ShelfLootSpawner : MonoBehaviour
{
    // 선반 윗면을 "왼쪽 끝점 ~ 오른쪽 끝점" 선으로 정의 (spawnArea 기준 0~1 비율)
    // x: 0(왼쪽) ~ 1(오른쪽), y: 0(맨 아래) ~ 1(맨 위)
    [System.Serializable]
    public class ShelfLine
    {
        public Vector2 left = new Vector2(0f, 0.2f);
        public Vector2 right = new Vector2(1f, 0.2f);
    }

    [Header("참조")]
    public RectTransform spawnArea;
    public List<ItemData> possibleItems;

    [Header("선반 설정 - 선택 후 Scene 뷰의 하늘색 선을 보며 조절")]
    public ShelfLine[] shelves = new ShelfLine[]
    {
        new ShelfLine { left = new Vector2(0f, 0.17f), right = new Vector2(1f, 0.25f) }, // 아래 칸
        new ShelfLine { left = new Vector2(0f, 0.49f), right = new Vector2(1f, 0.55f) }, // 가운데 칸
        new ShelfLine { left = new Vector2(0f, 0.79f), right = new Vector2(1f, 0.81f) }  // 위 칸
    };

    [Header("배치 개수 (선반 한 칸당)")]
    public int minPerShelf = 0;
    public int maxPerShelf = 2;
    public int slotsPerShelf = 4;            // 한 칸을 가로로 나눌 셀 수 (셀당 최대 1개 → 겹침 방지)
    public float sidePadding = 20f;

    [Header("아이템 모양")]
    public float itemTargetSize = 130f;
    public float footOffset = 0f;            // +면 선반 위로 띄움, -면 선반 안쪽으로 살짝 파묻음 (그림자/두께 보정용)
    [Range(0f, 1f)] public float tiltFollow = 0f; // 0: 똑바로 세움 / 1: 선반 기울기만큼 같이 기울임

    [Header("편의점 타이머 모드 (Timer를 비워두면 기존처럼 한 번만 생성)")]
    public StoreTimer timer;
    public List<RectTransform> trashPiles;   // 치울 수 있는 쓰레기들
    [Range(0f, 1f)] public float spoiledChance = 0.55f;
    [Range(0f, 1f)] public float foodChance = 0.30f;   // 나머지는 재료
    public int maxItems = 11;
    public float lifetime = 3f;
    public bool refill = false;                // 끄면: 시작할 때 한 번만 생성
    public float refillInterval = 0.8f;        // 새 아이템이 생기는 간격
    public Color spoiledColor = new Color(0.4f, 0.9f, 0.3f, 1f);
    public float wrongItemPenalty = 1f;        // 상한 식량을 누르면 깎이는 시간

    private GameObject[] occupied;           // 칸마다 놓인 아이템 (사라지면 null)
    private float cooldown;

    private readonly List<GameObject> spawned = new List<GameObject>();
    private bool isInitialized = false;

    void Awake()
    {
        if (timer != null) timer.onTimeUp.AddListener(Clear);
    }

    void OnEnable()
    {
        if (timer != null) return;  // 타이머 모드는 Update에서 생성
        if (isInitialized) return; // 재진입 시 리셋 방지
        Spawn();
        isInitialized = true;
    }

    // 타이머 모드 + 리필 끔: 씬 시작 때 한꺼번에 생성
    void Start()
    {
        if (timer == null || refill || spawnArea == null) return;

        int cells = Mathf.Max(1, slotsPerShelf);
        occupied = new GameObject[shelves.Length * cells];
        int total = 0;

        for (int line = 0; line < shelves.Length; line++)
        {
            int count = Mathf.Min(Random.Range(minPerShelf, maxPerShelf + 1), cells);

            List<int> free = new List<int>();
            for (int c = 0; c < cells; c++) free.Add(line * cells + c);

            for (int n = 0; n < count && total < maxItems; n++)
            {
                if (!TryPickItem(out ItemData item, out bool spoiled)) break;

                int pick = Random.Range(0, free.Count);
                SpawnAt(free[pick], item, spoiled);
                free.RemoveAt(pick);
                total++;
            }
        }
    }

    void Update()
    {
        if (timer == null || !refill || !timer.IsRunning) return;

        cooldown -= Time.deltaTime;
        if (cooldown > 0f) return;

        if (TrySpawnOne()) cooldown = refillInterval;
    }

    // 비어 있는 칸 하나를 골라 아이템 생성
    bool TrySpawnOne()
    {
        if (spawnArea == null) return false;

        int cells = Mathf.Max(1, slotsPerShelf);
        if (occupied == null) occupied = new GameObject[shelves.Length * cells];

        List<int> empty = new List<int>();
        int itemCount = 0;
        for (int line = 0; line < shelves.Length; line++)
        {
            int onLine = 0;
            for (int c = 0; c < cells; c++)
                if (occupied[line * cells + c] != null) onLine++;
            itemCount += onLine;

            if (onLine >= maxPerShelf) continue;   // 한 칸에 너무 몰리지 않게
            for (int c = 0; c < cells; c++)
                if (occupied[line * cells + c] == null) empty.Add(line * cells + c);
        }
        if (itemCount >= maxItems || empty.Count == 0) return false;

        if (!TryPickItem(out ItemData item, out bool spoiled)) return false;

        SpawnAt(empty[Random.Range(0, empty.Count)], item, spoiled);
        return true;
    }

    // 지정한 칸에 아이템 하나 놓기
    void SpawnAt(int slot, ItemData item, bool spoiled)
    {
        int cells = Mathf.Max(1, slotsPerShelf);
        ShelfLine shelf = shelves[slot / cells];

        Rect r = spawnArea.rect;
        Vector2 a = shelf.left, b = shelf.right;
        if (a.x > b.x) { Vector2 tmp = a; a = b; b = tmp; }

        float ax = r.xMin + r.width * a.x, bx = r.xMin + r.width * b.x;
        float ay = r.yMin + r.height * a.y, by = r.yMin + r.height * b.y;
        float cellW = (bx - ax - sidePadding * 2f) / cells;
        float x = ax + sidePadding + cellW * (slot % cells + 0.5f);
        float y = Mathf.Lerp(ay, by, Mathf.InverseLerp(ax, bx, x)) + footOffset;
        float angle = Mathf.Atan2(by - ay, bx - ax) * Mathf.Rad2Deg * tiltFollow;

        GameObject obj = SpawnItem(item, new Vector2(x, y) - r.center, angle);
        occupied[slot] = obj;

        SetupTimedItem(obj, item, spoiled);
    }

    // 확률에 따라 아이템 하나 뽑기 (더미 뒤 아이템도 같이 사용)
    public bool TryPickItem(out ItemData item, out bool spoiled)
    {
        float roll = Random.value;
        spoiled = roll < spoiledChance;
        bool isFood = spoiled || roll < spoiledChance + foodChance;

        // Possible Items 목록에서 ItemData의 Category로 식량 / 재료를 나눔
        ItemCategory wanted = isFood ? ItemCategory.Food : ItemCategory.Material;
        List<ItemData> candidates = possibleItems.FindAll(i => i != null && i.category == wanted);

        item = LootService.PickWeighted(candidates);
        return item != null;
    }

    // 색, 터치, 3초 소멸 설정 (선반, 더미, 냉장고 공통)
    public void SetupTimedItem(GameObject obj, ItemData item, bool spoiled, List<RectTransform> covers = null)
    {
        if (spoiled) obj.GetComponent<Image>().color = spoiledColor;

        Button button = obj.GetComponent<Button>();
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => OnTimedItemClicked(item, spoiled, obj));

        obj.AddComponent<ItemLifetime>().Init(covers ?? trashPiles, lifetime);

        spawned.RemoveAll(o => o == null);
        if (!spawned.Contains(obj)) spawned.Add(obj);   // 시간 종료 시 함께 삭제
    }

    void OnTimedItemClicked(ItemData item, bool spoiled, GameObject obj)
    {
        if (!timer.IsRunning) return;

        if (spoiled)
        {
            Destroy(obj);
            timer.Reduce(wrongItemPenalty);
            return;
        }

        LootResult result = LootService.TryAddToInventory(item);

        if (result == LootResult.Success) Destroy(obj);
        else if (result == LootResult.InventoryFull && LootPopup.Instance != null) LootPopup.Instance.ShowFull();
    }

    public void Spawn()
    {
        Clear();
        if (spawnArea == null || possibleItems == null || possibleItems.Count == 0) return;

        Rect areaRect = spawnArea.rect;
        Vector2 center = areaRect.center;
        int cells = Mathf.Max(1, slotsPerShelf);

        foreach (ShelfLine shelf in shelves)
        {
            // 왼쪽/오른쪽 끝점을 영역 좌표(px)로 변환
            Vector2 a = shelf.left, b = shelf.right;
            if (a.x > b.x) { Vector2 t = a; a = b; b = t; }

            float ax = areaRect.xMin + areaRect.width * a.x;
            float bx = areaRect.xMin + areaRect.width * b.x;
            float ay = areaRect.yMin + areaRect.height * a.y;
            float by = areaRect.yMin + areaRect.height * b.y;

            float startX = ax + sidePadding;
            float endX = bx - sidePadding;
            float cellW = (endX - startX) / cells;
            if (cellW <= 0f) continue;

            // 선반 기울기 각도 (tiltFollow용)
            float slopeAngle = Mathf.Atan2(by - ay, bx - ax) * Mathf.Rad2Deg;

            int count = Mathf.Min(Random.Range(minPerShelf, maxPerShelf + 1), cells);
            if (count <= 0) continue;

            // 셀 번호를 섞어서 앞에서 count개만 사용 (중복 없음)
            List<int> cellOrder = new List<int>();
            for (int i = 0; i < cells; i++) cellOrder.Add(i);
            for (int i = cellOrder.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (cellOrder[i], cellOrder[j]) = (cellOrder[j], cellOrder[i]);
            }

            for (int n = 0; n < count; n++)
            {
                ItemData item = LootService.PickWeighted(possibleItems);
                if (item == null) continue;

                float size = itemTargetSize * item.StoreScale;
                int c = cellOrder[n];

                float cellCenterX = startX + cellW * (c + 0.5f);
                float jitterX = Mathf.Max(0f, (cellW - size) * 0.5f);
                float x = cellCenterX + Random.Range(-jitterX, jitterX);

                // 이 x 위치에서의 선반 높이 (선 위의 점)
                float t = Mathf.InverseLerp(ax, bx, x);
                float y = Mathf.Lerp(ay, by, t) + footOffset;

                SpawnItem(item, new Vector2(x, y) - center, slopeAngle * tiltFollow);
            }
        }
    }

    GameObject SpawnItem(ItemData item, Vector2 pos, float angle)
    {
        GameObject obj = new GameObject("ShelfItem", typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(spawnArea, false);
        spawned.Add(obj);

        Image img = obj.GetComponent<Image>();
        img.sprite = item.icon;
        img.preserveAspect = true;

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.pivot = new Vector2(0.5f, 0f);   // 아이템 "바닥 중앙"이 선반 선 위에 닿도록
        rect.anchoredPosition = pos;

        if (item.icon != null)
        {
            float w = item.icon.rect.width;
            float h = item.icon.rect.height;
            rect.sizeDelta = (w > h)
                ? new Vector2(itemTargetSize, itemTargetSize * (h / w))
                : new Vector2(itemTargetSize * (w / h), itemTargetSize);
        }
        else
        {
            rect.sizeDelta = new Vector2(itemTargetSize, itemTargetSize);
        }
        rect.localScale = new Vector3(item.StoreScale, item.StoreScale, 1f);
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);

        obj.GetComponent<Button>().onClick.AddListener(() => OnItemClicked(item, obj));
        return obj;
    }

    void OnItemClicked(ItemData item, GameObject obj)
    {
        LootResult result = LootService.TryAddToInventory(item);

        if (result == LootResult.Success)
        {
            if (LootPopup.Instance != null) LootPopup.Instance.ShowAcquired(item);
            spawned.Remove(obj);
            Destroy(obj);
        }
        else if (result == LootResult.InventoryFull)
        {
            // 아이템은 그대로 두고, 가방을 비운 뒤 다시 클릭하면 획득
            if (LootPopup.Instance != null) LootPopup.Instance.ShowFull();
        }
    }

    void Clear()
    {
        foreach (var o in spawned) if (o != null) Destroy(o);
        spawned.Clear();
    }

    // Scene 뷰에서 선반 선을 눈으로 보며 수치를 맞추기 위한 기즈모
    void OnDrawGizmosSelected()
    {
        if (spawnArea == null || shelves == null) return;

        Rect r = spawnArea.rect;
        Gizmos.color = Color.cyan;
        foreach (ShelfLine s in shelves)
        {
            Vector3 p1 = spawnArea.TransformPoint(new Vector3(r.xMin + r.width * s.left.x, r.yMin + r.height * s.left.y, 0f));
            Vector3 p2 = spawnArea.TransformPoint(new Vector3(r.xMin + r.width * s.right.x, r.yMin + r.height * s.right.y, 0f));
            Gizmos.DrawLine(p1, p2);
            Gizmos.DrawSphere(p1, 4f);
            Gizmos.DrawSphere(p2, 4f);
        }
    }
}