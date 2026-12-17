using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlotMachine.Core
{
    /// <summary>
    /// ScriptableObject holding all designer-tunable slot machine parameters:
    /// virtual credits, bet steps, symbol weights, payout multipliers, and reel timing.
    /// </summary>
    [CreateAssetMenu(fileName = "SlotMachineConfig", menuName = "SlotMachine/Config")]
    public sealed class SlotMachineConfig : ScriptableObject
    {
        [Header("Virtual Economy")]
        [SerializeField, Min(0)] private int _startingCredits = 1000;
        [SerializeField, Min(1)] private int _freeRefillAmount = 500;
        [SerializeField] private int[] _betSteps = { 10, 25, 50, 100 };
        [SerializeField, Min(0)] private int _defaultBetIndex;

        [Header("Reel Layout & Symbols")]
        [SerializeField] private SymbolDefinition[] _symbols =
        {
            new SymbolDefinition(SymbolId.Seven, "7", null, 1, 50),
            new SymbolDefinition(SymbolId.TripleBar, "BAR", null, 2, 25),
            new SymbolDefinition(SymbolId.Bell, "Bell", null, 3, 15),
            new SymbolDefinition(SymbolId.Cherry, "Cherry", null, 4, 10)
        };

        // Visual strip order matches the reference GIF: Seven -> TripleBar -> Bell -> Cherry.
        [SerializeField] private SymbolId[] _reelStripOrder =
        {
            SymbolId.Seven,
            SymbolId.TripleBar,
            SymbolId.Bell,
            SymbolId.Cherry
        };

        [Header("Spin Animation Timing")]
        [SerializeField, Min(0.2f)] private float _baseSpinDurationSeconds = 1.15f;
        [SerializeField, Min(0.05f)] private float _reelStopStaggerSeconds = 0.45f;
        [SerializeField, Min(1f)] private float _spinSpeedSymbolsPerSecond = 14f;

        public int StartingCredits => _startingCredits;
        public int FreeRefillAmount => _freeRefillAmount;
        public IReadOnlyList<int> BetSteps => _betSteps;
        public int DefaultBetIndex => Mathf.Clamp(_defaultBetIndex, 0, Math.Max(0, _betSteps.Length - 1));
        public IReadOnlyList<SymbolDefinition> Symbols => _symbols;
        public IReadOnlyList<SymbolId> ReelStripOrder => _reelStripOrder;
        public float BaseSpinDurationSeconds => _baseSpinDurationSeconds;
        public float ReelStopStaggerSeconds => _reelStopStaggerSeconds;
        public float SpinSpeedSymbolsPerSecond => _spinSpeedSymbolsPerSecond;

        public bool TryGetSymbolDefinition(SymbolId symbolId, out SymbolDefinition definition)
        {
            for (int i = 0; i < _symbols.Length; i++)
            {
                if (_symbols[i] != null && _symbols[i].Id == symbolId)
                {
                    definition = _symbols[i];
                    return true;
                }
            }

            definition = null;
            return false;
        }

        public IReadOnlyDictionary<SymbolId, int> BuildMultiplierLookup()
        {
            var lookup = new Dictionary<SymbolId, int>(_symbols.Length);
            for (int i = 0; i < _symbols.Length; i++)
            {
                SymbolDefinition def = _symbols[i];
                if (def != null)
                {
                    lookup[def.Id] = def.ThreeOfAKindMultiplier;
                }
            }

            return lookup;
        }

        public void SetSymbolsForEditor(SymbolDefinition[] symbols)
        {
            _symbols = symbols ?? Array.Empty<SymbolDefinition>();
        }

        private void OnValidate()
        {
            if (_betSteps == null || _betSteps.Length == 0)
            {
                _betSteps = new[] { 10, 25, 50, 100 };
            }

            for (int i = 0; i < _betSteps.Length; i++)
            {
                if (_betSteps[i] < 1)
                {
                    _betSteps[i] = 1;
                }
            }

            _defaultBetIndex = Mathf.Clamp(_defaultBetIndex, 0, _betSteps.Length - 1);

            if (_reelStripOrder == null || _reelStripOrder.Length == 0)
            {
                _reelStripOrder = new[]
                {
                    SymbolId.Seven,
                    SymbolId.TripleBar,
                    SymbolId.Bell,
                    SymbolId.Cherry
                };
            }
        }
    }
}
