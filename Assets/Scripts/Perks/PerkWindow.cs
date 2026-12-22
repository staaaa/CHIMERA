using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Perks
{
    /// <summary>Window of the perk machine. The game is paused as long as it is open.</summary>
    public class PerkWindow : MonoBehaviour
    {
        public static PerkWindow Instance;

        [SerializeField] private GameObject panel;
        [SerializeField] private List<Button> perkButtons;
        [SerializeField] private Button closeButton;
        [SerializeField] private PlayerStateMachine stateMachine;

        private PerkMachine _machine;
        private PlayerPerks _player;

        public bool IsOpen => _machine != null;
        public IReadOnlyList<Button> PerkButtons => perkButtons;
        public Button CloseButton => closeButton;

        private void Awake()
        {
            Instance = this;
            panel.SetActive(false);
            closeButton.onClick.AddListener(Close);
            for (int i = 0; i < perkButtons.Count; i++)
            {
                int index = i;
                perkButtons[i].onClick.AddListener(() => Choose(index));
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (IsOpen) Time.timeScale = 1f;
        }

        public void Open(PerkMachine machine, PlayerPerks player)
        {
            if (IsOpen) return;
            _machine = machine;
            _player = player;

            for (int i = 0; i < perkButtons.Count; i++)
            {
                bool hasPerk = i < machine.Offer.Count;
                perkButtons[i].gameObject.SetActive(hasPerk);
                if (!hasPerk) continue;

                PerkDefinition perk = machine.Offer[i];
                int copies = player.GetCopies(perk);
                string owned = copies > 0 ? $"\n\nOwned: {copies}" : "";
                perkButtons[i].GetComponentInChildren<TMP_Text>().text = $"{perk.DisplayName}\n\n{perk.Description}{owned}";
            }

            panel.SetActive(true);
            stateMachine.OpenWindow(PlayerMovementState.InPerkWindow);
            Time.timeScale = 0f;
        }

        public void Close()
        {
            if (!IsOpen) return;
            _machine = null;
            _player = null;
            panel.SetActive(false);
            stateMachine.CloseWindow(PlayerMovementState.InPerkWindow);
            Time.timeScale = 1f;
        }

        private void Choose(int index)
        {
            if (!IsOpen) return;
            _machine.Take(_machine.Offer[index], _player);
            Close();
        }
    }
}
