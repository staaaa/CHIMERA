using UnityEngine;

namespace Equipment
{
    public interface IItemLayerManager
    {
        RectTransform GetLayerRect();

        /// <summary>Returns false if there is no space for the item.</summary>
        bool PutItemIntoLayer(Item item);
        void EraseItemFromLayer(Item item);

        bool TryGetItemAtScreenPosition(Vector2 screenPosition, Camera camera, out Item item);
        bool TryPlaceItemAtScreenPosition(Item item, Vector2 itemTopLeftScreenPosition, Vector2 mouseScreenPosition, Camera camera);
        void EraseFromRepositoryOnly(Item item);
    }
}