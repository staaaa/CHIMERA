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
    [SerializeField] private Sprite itemSprite;

    private List<GearType> _types = new List<GearType>();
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

    public Sprite GetSprite()
    {
        return this.itemSprite;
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
        this._types.Add(gearType);
    }

    public void ResetGearTypes()
    {
        this._types.Clear();
    }

    public List<GearType> GetGearTypes()
    {
        return this._types;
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
