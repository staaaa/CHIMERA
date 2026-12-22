using System.Collections.Generic;
using Equipment;
using Interaction;
using UnityEngine;

public class EquipmentManager : MonoBehaviour
{
    public static EquipmentManager Instance;
    public const float CellSize = 96f;

    [SerializeField] private InventoryLayer mainInventoryLayer;
    [SerializeField] private Tooltip tooltip; 

    private PlayerInteractor _player;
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
            // A closed panel is still in the same place of the screen
            if (layer.GetLayerRect().gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(layer.GetLayerRect(), screenPosition, camera))
            {
                return layer;
            }
        }
        return null;
    }
    
    /// <summary>Returns false if there is no space for the item.</summary>
    public bool TryPutItemInInventory(Item item)
    {
        if (!mainInventoryLayer.PutItemIntoLayer(item)) return false;

        item.gameObject.SetActive(false);
        item.transform.SetParent(null, true);
        return true;
    }
    
    public void DropItemFromInventory(Vector2 screenPosition, Camera camera)
    {
        var layer = GetLayerUnderScreenPosition(screenPosition, camera);
        if (layer == null) return;

        if (layer.TryGetItemAtScreenPosition(screenPosition, camera, out Item item))
        {
            layer.EraseItemFromLayer(item);
            item.SetOrientation(Orientation.DEFAULT);
            HideTooltip();

            if (_player == null) _player = FindFirstObjectByType<PlayerInteractor>();
            WorldItem.Drop(item, _player.transform.position, _player.ViewDirection);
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