using System.Collections.Generic;
using Equipment;
using UnityEngine;

public class Item: MonoBehaviour
{
    [Header("Statistics of item")]
    [SerializeField] private int width;
    [SerializeField] private int height;
    [SerializeField] private float weight;
    [SerializeField] private string itemName;
    [SerializeField] private string description;
    
    [Header("Item sprite")]
    [Tooltip("Leave empty to make the icon from the model.")]
    [SerializeField] private Sprite itemSprite;
    [Tooltip("Turns the model on the generated icon. Without it the front (Z axis) points to the right.")]
    [SerializeField] private Vector3 iconRotation;

    [Header("Slots where the item can be worn")]
    [SerializeField] private List<GearType> gearTypes = new List<GearType>();

    private Sprite _generatedIcon;
    private GearType _currentGearPosition = GearType.NONE;
    
    //This defines the item orientation while equipped. If item is not equipped, dropped or anything it
    //should be reset to DEFAULT
    private Orientation _orientation = Orientation.DEFAULT;

    private int _equipmentX = -1; 
    private int _equipmentY = -1;

    public void ResetItem()
    {
        _equipmentX = -1;
        _equipmentY = -1;
        // _orientation = Orientation.DEFAULT;
        _currentGearPosition = GearType.NONE;
    }

    public (int, int) GetDimensions()
    {
        if (_orientation == Orientation.DEFAULT)
        {
            return (width, height);
        }
        return (height, width);
    }
    public (int, int) GetBaseDimensions()
    {
        return (width, height);
    }

    public int GetSize()
    {
        return width * height;
    }

    public void SetDimensions(int width, int height)
    {
        this.width = width;
        this.height = height;
    }

    public void SetOrientation(Orientation orientation)
    {
        _orientation = orientation;
    }

    public void SetEquipmentPosition(int x, int y)
    {
        _equipmentX = x;
        _equipmentY = y;
    }

    public (int, int) GetEquipmentPosition()
    {
        return (_equipmentX, _equipmentY);
    }

    public void SetSprite(Sprite sprite)
    {
        this.itemSprite = sprite;
    }

    /// <summary>The assigned picture, or one made from the model at the first use.</summary>
    public Sprite GetSprite()
    {
        if (itemSprite != null) return itemSprite;
        if (_generatedIcon == null && ItemModel.Exists(this)) _generatedIcon = ItemIconRenderer.Render(this, iconRotation);
        return _generatedIcon;
    }

    private void OnDestroy()
    {
        if (_generatedIcon == null) return;
        Destroy(_generatedIcon.texture);
        Destroy(_generatedIcon);
    }
    
    public float GetWeight()
    {
        return weight;
    }

    public Orientation GetOrientation()
    {
        return _orientation;
    }

    public void RotateItem()
    {
        if (_orientation == Orientation.DEFAULT)
        {
            _orientation = Orientation.ROTATED;
            
        }
        else if (_orientation == Orientation.ROTATED)
        {
            _orientation = Orientation.DEFAULT;
        }
    }

    public void AddGearType(GearType gearType)
    {
        this.gearTypes.Add(gearType);
    }

    public void ResetGearTypes()
    {
        this.gearTypes.Clear();
    }

    public List<GearType> GetGearTypes()
    {
        return this.gearTypes;
    }

    public GearType GetCurrentType()
    {
        return this._currentGearPosition;
    }

    public void SetCurrentType(GearType gearType)
    {
        this._currentGearPosition = gearType;
    }

    public string GetItemName()
    {
        return itemName;
    }

    public string GetDescription()
    {
        return description;
    }

    public void SetDescription(string newDescription)
    {
        description = newDescription;
    }

    public void SetItemName(string newItemName)
    {
        itemName = newItemName;
    }

}
