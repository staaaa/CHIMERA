using System.Collections.Generic;

namespace Equipment
{
    public class GridItemRepository : IItemRepository<(int x, int y)>
    {
        private Item[,] items;
        private HashSet<Item> _uniqueItems;
        private int _size;
        private int _capacity;
        private int _cols;
        private int _rows;

        public GridItemRepository(int cols, int rows)
        {
            items = new Item[cols, rows];
            _uniqueItems = new HashSet<Item>();
            _size = 0;
            _capacity = cols * rows;
            _cols = cols;
            _rows = rows;
        }

        private bool CanAdd(int width, int height, int x, int y)
        {
            if (x < 0 || y < 0 || x + width > _cols || y + height > _rows) return false;
            for (int i = x; i < x + width; i++)
            {
                for (int j = y; j < y + height; j++)
                {
                    if (items[i, j] != null) return false;
                }
            }
            return true;
        }

        private void PlaceAt(int x, int y, Item item)
        {
            int width = item.GetDimensions().Item1;
            int height = item.GetDimensions().Item2;
            for (int i = x; i < x + width; i++)
            {
                for (int j = y; j < y + height; j++)
                {
                    items[i, j] = item;
                }
            }
            item.SetEquipmentPosition(x, y);
            _size += item.GetSize();
            _uniqueItems.Add(item);
        }

        public bool TryAdd(Item item)
        {
            if (_size + item.GetSize() > _capacity) return false;

            int baseWidth = item.GetBaseDimensions().Item1;
            int baseHeight = item.GetBaseDimensions().Item2;
            
            bool isRotated = item.GetOrientation() == Orientation.ROTATED;

            for (int i = 0; i < _cols; i++)
            {
                for (int j = 0; j < _rows; j++)
                {
                    int currentWidth = isRotated ? baseHeight : baseWidth;
                    int currentHeight = isRotated ? baseWidth : baseHeight;
                    
                    if (CanAdd(currentWidth, currentHeight, i, j))
                    {
                        PlaceAt(i, j, item);
                        return true;
                    }
                    
                    int otherWidth = isRotated ? baseWidth : baseHeight;
                    int otherHeight = isRotated ? baseHeight : baseWidth;

                    if (CanAdd(otherWidth, otherHeight, i, j))
                    {
                        item.SetOrientation(isRotated ? Orientation.DEFAULT : Orientation.ROTATED);
                        PlaceAt(i, j, item);
                        return true;
                    }
                }
            }
            return false;
        }

        public bool TryAddAt(Item item, (int x, int y) position)
        {
            if (_size + item.GetSize() > _capacity) return false;

            int baseWidth = item.GetBaseDimensions().Item1;
            int baseHeight = item.GetBaseDimensions().Item2;

            bool isRotated = item.GetOrientation() == Orientation.ROTATED;
            int currentWidth = isRotated ? baseHeight : baseWidth;
            int currentHeight = isRotated ? baseWidth : baseHeight;

            //try current rotation
            if (CanAdd(currentWidth, currentHeight, position.x, position.y))
            {
                PlaceAt(position.x, position.y, item);
                return true;
            }

            //try other rotation
            int otherWidth = isRotated ? baseWidth : baseHeight;
            int otherHeight = isRotated ? baseHeight : baseWidth;
            
            if (CanAdd(otherWidth, otherHeight, position.x, position.y))
            {
                item.SetOrientation(isRotated ? Orientation.DEFAULT : Orientation.ROTATED);
                PlaceAt(position.x, position.y, item);
                return true;
            }

            return false;
        }

        public bool TryRemove(Item item)
        {
            if (!_uniqueItems.Contains(item)) return false;

            int x, y, width, height;
            (x, y) = item.GetEquipmentPosition();
            width = item.GetDimensions().Item1;
            height = item.GetDimensions().Item2;

            for (int i = x; i < x + width; i++)
            {
                for (int j = y; j < y + height; j++)
                {
                    items[i, j] = null;
                }
            }
            item.ResetItem();
            _size -= item.GetSize();
            _uniqueItems.Remove(item);
            return true;
        }

        public bool TryGetItemAt((int x, int y) position, out Item item)
        {
            item = null;
            if (position.x < 0 || position.y < 0 || position.x >= _cols || position.y >= _rows)
                return false;

            item = items[position.x, position.y];
            return item != null;
        }

        public IEnumerable<Item> GetAllItems()
        {
            return _uniqueItems;
        }
    }
}