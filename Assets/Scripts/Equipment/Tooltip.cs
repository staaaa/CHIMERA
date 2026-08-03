using TMPro;
using UnityEngine;
using UnityEngine.PlayerLoop;

namespace Equipment
{
    public class Tooltip: MonoBehaviour
    {
        [SerializeField] private RectTransform tooltipRect;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI description;

        public void Show()
        {
            gameObject.SetActive(true);
            UpdateTooltipHeight();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void SetTitle(string newTitle)
        {
            title.text = newTitle;
        }

        public void SetDescription(string newDescription)
        {
            description.text = newDescription;
        }
        
        private void UpdateTooltipHeight()
        {
            title.ForceMeshUpdate();
            description.ForceMeshUpdate();

            float titleHeight = title.preferredHeight;
            float descriptionHeight = description.preferredHeight;

            float padding = 20f;
            float spacing = 10f;
            float totalHeight = padding + titleHeight + spacing + descriptionHeight + padding;

            tooltipRect.sizeDelta = new Vector2(tooltipRect.sizeDelta.x, totalHeight);

            // Reposition title at top
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0.5f, 1f);
            titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.sizeDelta = new Vector2(titleRect.sizeDelta.x, titleHeight);
            titleRect.anchoredPosition = new Vector2(0f, -padding);

            // Reposition description below title
            RectTransform descRect = description.rectTransform;
            descRect.anchorMin = new Vector2(0.5f, 1f);
            descRect.anchorMax = new Vector2(0.5f, 1f);
            descRect.pivot = new Vector2(0.5f, 1f);
            descRect.sizeDelta = new Vector2(descRect.sizeDelta.x, descriptionHeight);
            descRect.anchoredPosition = new Vector2(descRect.anchoredPosition.x, -padding - titleHeight - spacing);
        }
    }
}