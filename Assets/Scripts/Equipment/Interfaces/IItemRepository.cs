using System.Collections.Generic;

namespace Equipment
{
    public interface IItemRepository<TPosition>
    {
        bool TryAdd(Item item);
        bool TryAddAt(Item item, TPosition position);
        bool TryRemove(Item item);
        bool TryGetItemAt(TPosition position, out Item item);
        IEnumerable<Item> GetAllItems();
    }
}