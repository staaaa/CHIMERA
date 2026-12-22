using System;
using System.Collections.Generic;
using UnityEngine;

namespace Equipment.GearInventory
{
    [Serializable]
    public class GearSlotEntry
    {
        public GearType gearType;
        public RectTransform slotTransform;
    }
    public class GearLayer: MonoBehaviour, IItemLayerManager
    {
        [Header("UI References")]
        [SerializeField] private List<GearSlotEntry> itemSlots = new List<GearSlotEntry>();
        [SerializeField] private RectTransform gearLayer;
        [SerializeField] private RectTransform itemSlotLayer;
        [SerializeField] private ItemView itemPrefab;
        
        // [Header("Equipment Settings")]

        private IItemRepository<GearType> _repository;
        public Dictionary<Item, ItemView> Items = new Dictionary<Item, ItemView>();

        private void Start()
        {
            _repository = new SlotRepository();
            if (EquipmentManager.Instance != null)
            {
                EquipmentManager.Instance.RegisterLayer(this);
            }
        }

        private void OnDestroy()
        {
            if (EquipmentManager.Instance != null)
            {
                EquipmentManager.Instance.UnregisterLayer(this);
            }
        }

        private GearType GetSlotByScreenPosition(Vector2 screenPosition, Camera camera)
        {
            foreach (GearSlotEntry gearSlot in itemSlots)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(gearSlot.slotTransform, screenPosition, camera))
                {
                    return gearSlot.gearType;
                }
            }

            return GearType.NONE;
        }
        
        public RectTransform GetLayerRect()
        {
            return gearLayer;
        }

        public bool PutItemIntoLayer(Item item)
        {
            if (!_repository.TryAdd(item)) return false;
            SpawnView(item);
            return true;
        }

        public void EraseItemFromLayer(Item item)
        {
            if (!_repository.TryRemove(item)) return;
            if(!Items.TryGetValue(item, out var viewToRemove)) return;
            Destroy(viewToRemove.gameObject);
            Items.Remove(item);
        }

        public bool TryGetItemAtScreenPosition(Vector2 screenPosition, Camera camera, out Item item)
        {
            var slotType = GetSlotByScreenPosition(screenPosition, camera);
            item = null;
            if (slotType == GearType.NONE) return false;
            return _repository.TryGetItemAt(slotType, out item);
        }

        public bool GetItemInSlot(GearType gearType, out Item item)
        {
            return _repository.TryGetItemAt(gearType, out item);
        }

        public bool TryPlaceItemAtScreenPosition(Item item, Vector2 itemTopLeftScreenPosition, Vector2 mouseScreenPosition, Camera camera)
        {
            var slotType = GetSlotByScreenPosition(mouseScreenPosition, camera);
            if (slotType == GearType.NONE) return false;
            if (_repository.TryAddAt(item, slotType))
            {
                SpawnView(item);
                return true;
            }
            return false;
        }

        public void EraseFromRepositoryOnly(Item item)
        {
            _repository.TryRemove(item);
            Items.Remove(item);
        }

        private void SpawnView(Item item)
        {
            GearType currentType = item.GetCurrentType();
            GearSlotEntry slotEntry = itemSlots.Find(slot => slot.gearType == currentType);
            RectTransform parentTransform = slotEntry != null ? slotEntry.slotTransform : gearLayer;

            ItemView itemView = Instantiate(itemPrefab, parentTransform);
            itemView.Setup(item);
            // Big items are shown smaller to fit into the slot
            RectTransform viewRect = itemView.GetRectTransform();
            Vector2 slotSize = parentTransform.rect.size;
            float scale = Mathf.Min(1f, slotSize.x / viewRect.sizeDelta.x, slotSize.y / viewRect.sizeDelta.y);
            viewRect.localScale = new Vector3(scale, scale, 1f);

            itemView.SetItemLayer(this);
            Items[item] = itemView;
        }
    }
}