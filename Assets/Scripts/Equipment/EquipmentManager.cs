using System.Collections.Generic;
using Equipment;
using UnityEngine;

public class EquipmentManager : MonoBehaviour
{
    public static EquipmentManager Instance;
    public const float CellSize = 96f;

    [SerializeField] private InventoryLayer mainInventoryLayer;
    [SerializeField] private Tooltip tooltip; 

    private List<IItemLayerManager> _itemLayerManagers = new List<IItemLayerManager>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        tooltip.Hide();
    }

    public void RegisterLayer(IItemLayerManager layer)
    {
        if (!_itemLayerManagers.Contains(layer))
            _itemLayerManagers.Add(layer);
    }

    public void UnregisterLayer(IItemLayerManager layer)
    {
        _itemLayerManagers.Remove(layer);
    }

    public IItemLayerManager GetLayerUnderScreenPosition(Vector2 screenPosition, Camera camera)
    {
        foreach (var layer in _itemLayerManagers)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(layer.GetLayerRect(), screenPosition, camera))
            {
                return layer;
            }
        }
        return null;
    }
    
    public void PutItemInInventory(Item item)
    {
        mainInventoryLayer.PutItemIntoLayer(item);
    }
    
    public void DropItemFromInventory(Vector2 screenPosition, Camera camera)
    {
        var layer = GetLayerUnderScreenPosition(screenPosition, camera);
        if (layer == null) return;

        if (layer.TryGetItemAtScreenPosition(screenPosition, camera, out Item item))
        {
            layer.EraseItemFromLayer(item);
        }
    }

    public bool GetItemInGearSlot(GearType gearType, out Item item)
    {
        item = null;
        foreach (var layer in _itemLayerManagers)
        {
            if (layer is Equipment.GearInventory.GearLayer gearLayer)
            {
                if (gearLayer.GetItemInSlot(gearType, out item))
                {
                    return true;
                }
            }
        }
        return false;
    }

    public void ShowTooltip(Item item)
    {
        tooltip.SetTitle(item.GetItemName());
        tooltip.SetDescription(item.GetDescription());
        tooltip.Show();
    }

    public void HideTooltip()
    {
        tooltip.Hide();
    }
}