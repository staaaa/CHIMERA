using System.Collections.Generic;
using System.Linq;

namespace Equipment.GearInventory
{
    public class SlotRepository:IItemRepository<GearType>
    {
        private Dictionary<GearType, Item> _items;

        public SlotRepository()
        {
            _items = new Dictionary<GearType, Item>();
        }

        private bool CanAdd(Item item, GearType position)
        {
            if(position == GearType.NONE) return false;
            if (_items.ContainsKey(position) && _items[position] != null) return false;
            if (!item.GetGearTypes().Contains(position)) return false;
            return true;
        }
        public bool TryAdd(Item item)
        {
            foreach (var type in item.GetGearTypes())
            {
                if (CanAdd(item, type))
                {
                    _items[type] = item;
                    item.SetCurrentType(type);
                    item.SetOrientation(Orientation.DEFAULT);
                    return true;
                }
            }

            return false;
        }

        public bool TryAddAt(Item item, GearType position)
        {
            if (CanAdd(item, position))
            {
                _items[position] = item;
                item.SetCurrentType(position);
                item.SetOrientation(Orientation.DEFAULT);
                return true;
            }

            return false;
        }

        public bool TryRemove(Item item)
        {
            GearType? foundSlot = null;
            foreach (var kv in _items.Where(kv => kv.Value == item))
            {
                foundSlot = kv.Key;
                break;
            }

            if (foundSlot == null) return false;

            _items.Remove(foundSlot.Value);
            item.ResetItem();
            return true;
        }

        public bool TryGetItemAt(GearType position, out Item item)
        {
            return _items.TryGetValue(position, out item);
        }

        public IEnumerable<Item> GetAllItems()
        {
            return _items.Values;
        }
    }
}