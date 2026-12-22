using Character.Combat;
using Interaction;
using Level_Generation;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>Health bar, number of enemies left in the room and the interaction prompt.</summary>
    public class HudController : MonoBehaviour
    {
        [SerializeField] private EntityStats playerStats;
        [SerializeField] private PlayerInteractor interactor;
        [Tooltip("Optional, the test scene has no floors.")]
        [SerializeField] private FloorManager floor;

        [SerializeField] private RectTransform healthFill;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text enemiesText;
        [SerializeField] private TMP_Text promptText;

        private void OnEnable()
        {
            playerStats.HealthChanged += ShowHealth;
        }

        private void OnDisable()
        {
            playerStats.HealthChanged -= ShowHealth;
        }

        private void Start()
        {
            ShowHealth(playerStats.Health, playerStats.MaxHealth);
        }

        private void Update()
        {
            RoomEncounter encounter = floor != null ? floor.ActiveEncounter : null;
            enemiesText.enabled = encounter != null;
            if (encounter != null) enemiesText.text = $"Enemies: {encounter.AliveCount}";

            promptText.enabled = interactor.Current != null;
            if (interactor.Current != null) promptText.text = interactor.Current.Prompt;
        }

        private void ShowHealth(float health, float maxHealth)
        {
            healthFill.anchorMax = new Vector2(maxHealth > 0f ? health / maxHealth : 0f, 1f);
            healthText.text = $"HP {Mathf.CeilToInt(health)}/{Mathf.CeilToInt(maxHealth)}";
        }
    }
}
