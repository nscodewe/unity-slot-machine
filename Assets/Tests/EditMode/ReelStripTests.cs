using System;
using System.Collections.Generic;
using NUnit.Framework;
using SlotMachine.Core;

namespace SlotMachine.Tests.EditMode
{
    [TestFixture]
    public sealed class ReelStripTests
    {
        private sealed class SequenceRandomProvider : IRandomProvider
        {
            private readonly Queue<int> _values;

            public SequenceRandomProvider(params int[] values)
            {
                _values = new Queue<int>(values);
            }

            public int NextInt(int minInclusive, int maxExclusive)
            {
                return _values.Dequeue();
            }
        }

        [Test]
        public void GetSymbolAt_WrapsPositiveAndNegativeIndices()
        {
            var strip = new ReelStrip(new[]
            {
                SymbolId.Seven,
                SymbolId.TripleBar,
                SymbolId.Bell,
                SymbolId.Cherry
            });

            Assert.That(strip.GetSymbolAt(0), Is.EqualTo(SymbolId.Seven));
            Assert.That(strip.GetSymbolAt(4), Is.EqualTo(SymbolId.Seven));
            Assert.That(strip.GetSymbolAt(-1), Is.EqualTo(SymbolId.Cherry));
            Assert.That(strip.GetSymbolAt(-5), Is.EqualTo(SymbolId.Cherry));
        }

        [Test]
        public void SelectRandomStopIndex_RespectsConfiguredSymbolWeights()
        {
            var weights = new Dictionary<SymbolId, int>
            {
                { SymbolId.Seven, 1 },
                { SymbolId.Cherry, 3 }
            };
            var strip = new ReelStrip(new[] { SymbolId.Seven, SymbolId.Cherry }, weights);

            // Total weight = 4: roll 0 -> index 0 (Seven); rolls 1,2,3 -> index 1 (Cherry)
            var rng = new SequenceRandomProvider(0, 1, 2, 3);

            Assert.That(strip.SelectRandomStopIndex(rng), Is.EqualTo(0));
            Assert.That(strip.SelectRandomStopIndex(rng), Is.EqualTo(1));
            Assert.That(strip.SelectRandomStopIndex(rng), Is.EqualTo(1));
            Assert.That(strip.SelectRandomStopIndex(rng), Is.EqualTo(1));
        }

        [Test]
        public void Constructor_ThrowsOnEmptySymbols()
        {
            Assert.Throws<ArgumentException>(() => new ReelStrip(Array.Empty<SymbolId>()));
        }
    }
}
