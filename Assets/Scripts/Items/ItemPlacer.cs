using System;
using Character.Combat;
using Equipment;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public class TestItemBinding
{
    public InputActionReference action;
    public int width;
    public int height;
    public Sprite sprite;
    public string itemName;
    public string description;
}

//TEST CLASS TO MANUALLY ADD ITEMS TO INVENTORY ON KEYBINDS 1,2,3,4,5
public class ItemPlacer : MonoBehaviour
{
    [SerializeField] private TestItemBinding[] testItems;
    [SerializeField] private InputActionReference dropItem;
    private void OnEnable()
    {
        foreach (var binding in testItems)
        {
            binding.action.action.Enable();
            var b = binding;
            binding.action.action.performed += ctx => PutItem(b.width, b.height, b.sprite, b.itemName, b.description);
        }
        dropItem.action.Enable();
        dropItem.action.performed += ctx => DropItem();
    }

    private void PutItem(int width, int height, Sprite sprite, string itemName, string description)
    {
        GameObject go = new GameObject($"TestItem_{width}x{height}");
        Item item = go.AddComponent<Item>();
        item.AddGearType(GearType.HEAD);
        item.AddGearType(GearType.CHEST);
        item.AddGearType(GearType.TROUSERS);
        item.SetItemName(itemName);
        item.SetDescription(description);
        item.SetSprite(sprite);
        item.SetDimensions(width, height);
        WeaponStats weapon = go.AddComponent<WeaponStats>();
        if (width == 1 && height == 1)
        {
            weapon.BaseDamage = 50;
            weapon.DamageType = TypeOfDamage.MELEE;
            item.ResetGearTypes();
            item.AddGearType(GearType.LEFTHAND);
            item.AddGearType(GearType.RIGHTHAND);
        }

        if (width == 1 && height == 2)
        {
            weapon.BaseDamage = 15;
            weapon.DamageType = TypeOfDamage.RANGED;
            weapon.Range = 50f; // Domyślnie było 2 metry!
            item.ResetGearTypes();
            item.AddGearType(GearType.LEFTHAND);
            item.AddGearType(GearType.RIGHTHAND);
        }
        
        EquipmentManager.Instance.PutItemInInventory(item);
        Debug.Log($"Item {width}x{height} was equipped");
    }

    private void DropItem()
    {
        EquipmentManager.Instance.DropItemFromInventory(Mouse.current.position.ReadValue(), null);
    }
}
