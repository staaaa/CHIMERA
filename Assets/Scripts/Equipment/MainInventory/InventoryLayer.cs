using System.Collections.Generic;
using Equipment;
using UnityEngine;

public class InventoryLayer : MonoBehaviour, IItemLayerManager
{
    [Header("UI References")]
    [SerializeField] private RectTransform itemSlot;
    [SerializeField] private RectTransform frame;
    [SerializeField] private RectTransform itemLayer;
    [SerializeField] private RectTransform itemSlotLayer;
    [SerializeField] private ItemView itemPrefab;

    [Header("Equipment Settings")]
    [SerializeField] private int numOfCols;
    [SerializeField] private int numOfRows;

    private IItemRepository<(int x, int y)> _repository;
    public Dictionary<Item, ItemView> Items = new Dictionary<Item, ItemView>();

    private void SetupRect(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private void SetupSlots()
    {
        for (int i = 0; i < numOfCols; i++)
        {
            for (int j = 0; j < numOfRows; j++)
            {
                RectTransform itemSlotRect = Instantiate(itemSlot, itemSlotLayer, false);
                itemSlotRect.anchorMin = new Vector2(0, 1);
                itemSlotRect.anchorMax = new Vector2(0, 1);
                itemSlotRect.pivot = new Vector2(0, 1);
                itemSlotRect.sizeDelta = new Vector2(EquipmentManager.CellSize, EquipmentManager.CellSize);
                itemSlotRect.anchoredPosition = new Vector2(i * EquipmentManager.CellSize, -j * EquipmentManager.CellSize);
                Debug.Log($"AnchoredPosition: {itemSlotRect.anchoredPosition} Slot size: {itemSlotRect.sizeDelta}, CellSize: {EquipmentManager.CellSize}");
            }
        }
    }

    void Start()
    {
        EnsureInitialized();
    }

    // Items can be added before the panel is opened for the first time, so before Start
    private void EnsureInitialized()
    {
        if (_repository != null) return;

        _repository = new GridItemRepository(numOfCols, numOfRows);

        Vector2 gridSize = new Vector2(numOfCols * EquipmentManager.CellSize,
            numOfRows * EquipmentManager.CellSize);
        SetupRect(itemSlotLayer, gridSize);
        SetupSlots();
        RectTransform _frame = Instantiate(frame, itemLayer, false);
        SetupRect(_frame, gridSize);
        SetupRect(itemLayer, gridSize);

        EquipmentManager.Instance.RegisterLayer(this);
    }

    private void OnDestroy()
    {
        if (EquipmentManager.Instance != null)
            EquipmentManager.Instance.UnregisterLayer(this);
    }

    private (int x, int y) ScreenToGridCell(Vector2 screenPosition, Camera camera)
    {
        var (x, y) = ScreenToLocalGridSpace(screenPosition, camera);
        return (Mathf.FloorToInt(x / EquipmentManager.CellSize),
                Mathf.FloorToInt(y / EquipmentManager.CellSize));
    }

    private (int x, int y) ScreenToGridPlacement(Vector2 screenPosition, Camera camera)
    {
        var (x, y) = ScreenToLocalGridSpace(screenPosition, camera);
        float half = EquipmentManager.CellSize * 0.5f;
        return (Mathf.FloorToInt((x + half) / EquipmentManager.CellSize),
                Mathf.FloorToInt((y + half) / EquipmentManager.CellSize));
    }

    private (float x, float y) ScreenToLocalGridSpace(Vector2 screenPosition, Camera camera)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            itemLayer, screenPosition, camera, out Vector2 localPoint);
        
        Rect rect = itemLayer.rect;
        return (localPoint.x - rect.xMin, rect.yMax - localPoint.y);
    }

    public bool PutItemIntoLayer(Item item)
    {
        EnsureInitialized();
        if (!_repository.TryAdd(item)) return false;
        SpawnView(item);
        return true;
    }

    public void EraseItemFromLayer(Item item)
    {
        if (!_repository.TryRemove(item)) return;
        if (!Items.TryGetValue(item, out ItemView viewToRemove)) return;
        Destroy(viewToRemove.gameObject);
        Items.Remove(item);
    }

    public bool TryGetItemAtScreenPosition(Vector2 screenPosition, Camera camera, out Item item)
    {
        var gridPos = ScreenToGridCell(screenPosition, camera);
        return _repository.TryGetItemAt(gridPos, out item);
    }

    public bool TryPlaceItemAtScreenPosition(Item item, Vector2 itemTopLeftScreenPosition, Vector2 mouseScreenPosition, Camera camera)
    {
        var gridPos = ScreenToGridPlacement(itemTopLeftScreenPosition, camera);
        if (_repository.TryAddAt(item, gridPos))
        {
            SpawnView(item);
            return true;
        }
        return false;
    }

    private void SpawnView(Item item)
    {
        ItemView itemView = Instantiate(itemPrefab, itemLayer);
        itemView.Setup(item);
        
        RectTransform rectTransform = itemView.GetRectTransform();
        rectTransform.anchorMin = new Vector2(0, 1);
        rectTransform.anchorMax = new Vector2(0, 1);
        rectTransform.pivot = new Vector2(0, 1);

        var (gridX, gridY) = item.GetEquipmentPosition();
        rectTransform.anchoredPosition = new Vector2(gridX * EquipmentManager.CellSize, -gridY * EquipmentManager.CellSize);

        itemView.SetItemLayer(this);
        Items[item] = itemView;
    }

    public RectTransform GetLayerRect()
    {
        return itemLayer;
    }
    
    public void EraseFromRepositoryOnly(Item item)
    {
        _repository.TryRemove(item);
        Items.Remove(item);
    }
}