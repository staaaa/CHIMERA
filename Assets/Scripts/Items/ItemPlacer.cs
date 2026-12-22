using System;
using System.Collections.Generic;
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
    private readonly List<(InputAction action, Action<InputAction.CallbackContext> handler)> _subscriptions =
        new List<(InputAction, Action<InputAction.CallbackContext>)>();

    private void OnEnable()
    {
        foreach (var binding in testItems)
        {
            binding.action.action.Enable();
            var b = binding;
            Subscribe(binding.action.action, _ => PutItem(b.width, b.height, b.sprite, b.itemName, b.description));
        }
        dropItem.action.Enable();
        Subscribe(dropItem.action, _ => DropItem());
    }

    private void OnDisable()
    {
        foreach (var (action, handler) in _subscriptions)
        {
            action.performed -= handler;
        }
        _subscriptions.Clear();
    }

    private void Subscribe(InputAction action, Action<InputAction.CallbackContext> handler)
    {
        action.performed += handler;
        _subscriptions.Add((action, handler));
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
        
        if (!EquipmentManager.Instance.TryPutItemInInventory(item))
        {
            Destroy(go);
            return;
        }
        Debug.Log($"Item {width}x{height} was equipped");
    }

    private void DropItem()
    {
        EquipmentManager.Instance.DropItemFromInventory(Mouse.current.position.ReadValue(), null);
    }
}
