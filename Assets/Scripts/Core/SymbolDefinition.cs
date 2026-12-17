using System;
using UnityEngine;

namespace SlotMachine.Core
{
    /// <summary>
    /// Configurable definition for a single slot symbol, including visual sprite,
    /// relative RNG weight, and three-of-a-kind payout multiplier.
    /// </summary>
    [Serializable]
    public sealed class SymbolDefinition
    {
        [SerializeField] private SymbolId _id;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField] private Sprite _sprite;
        [SerializeField, Min(1)] private int _weight = 1;
        [SerializeField, Min(1)] private int _threeOfAKindMultiplier = 10;

        public SymbolId Id => _id;
        public string DisplayName => string.IsNullOrWhiteSpace(_displayName) ? _id.ToString() : _displayName;
        public Sprite Sprite => _sprite;
        public int Weight => Mathf.Max(1, _weight);
        public int ThreeOfAKindMultiplier => Mathf.Max(1, _threeOfAKindMultiplier);

        public SymbolDefinition()
        {
        }

        public SymbolDefinition(SymbolId id, string displayName, Sprite sprite, int weight, int threeOfAKindMultiplier)
        {
            _id = id;
            _displayName = displayName ?? id.ToString();
            _sprite = sprite;
            _weight = Math.Max(1, weight);
            _threeOfAKindMultiplier = Math.Max(1, threeOfAKindMultiplier);
        }

        public void SetRuntimeData(SymbolId id, string displayName, Sprite sprite, int weight, int threeOfAKindMultiplier)
        {
            _id = id;
            _displayName = displayName ?? id.ToString();
            _sprite = sprite;
            _weight = Math.Max(1, weight);
            _threeOfAKindMultiplier = Math.Max(1, threeOfAKindMultiplier);
        }
    }
}
