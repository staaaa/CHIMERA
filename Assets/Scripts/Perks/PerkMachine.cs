using System.Collections.Generic;
using System.Linq;
using Interaction;
using UnityEngine;

namespace Perks
{
    /// <summary>Offers a few random perks and gives one of them. It works once.</summary>
    public class PerkMachine : MonoBehaviour, IInteractable
    {
        private const string PerksFolder = "Perks";

        [SerializeField, Min(1)] private int offerCount = 3;
        [SerializeField] private Renderer screen;
        [SerializeField] private Material usedMaterial;

        private List<PerkDefinition> _offer;
        private bool _isUsed;

        public bool CanInteract => !_isUsed;
        public string Prompt => "[E] New perk";

        /// <summary>Drawn at the first use, stays the same until a perk is taken.</summary>
        public IReadOnlyList<PerkDefinition> Offer
        {
            get
            {
                _offer ??= Resources.LoadAll<PerkDefinition>(PerksFolder)
                    .OrderBy(_ => Random.value)
                    .Take(offerCount)
                    .ToList();
                return _offer;
            }
        }

        public void Interact(PlayerInteractor player)
        {
            if (_isUsed || PerkWindow.Instance == null) return;
            PerkWindow.Instance.Open(this, player.GetComponent<PlayerPerks>());
        }

        public void Take(PerkDefinition perk, PlayerPerks player)
        {
            if (_isUsed) return;
            _isUsed = true;
            player.Add(perk);
            if (screen != null && usedMaterial != null) screen.sharedMaterial = usedMaterial;
        }
    }
}
