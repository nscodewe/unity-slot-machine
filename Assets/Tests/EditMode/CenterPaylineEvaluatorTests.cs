using System.Collections.Generic;
using NUnit.Framework;
using SlotMachine.Core;

namespace SlotMachine.Tests.EditMode
{
    [TestFixture]
    public sealed class CenterPaylineEvaluatorTests
    {
        private CenterPaylineEvaluator _evaluator;

        [SetUp]
        public void SetUp()
        {
            _evaluator = new CenterPaylineEvaluator(new Dictionary<SymbolId, int>
            {
                { SymbolId.Seven, 50 },
                { SymbolId.TripleBar, 25 },
                { SymbolId.Bell, 15 },
                { SymbolId.Cherry, 10 }
            });
        }

        [TestCase(SymbolId.Seven, 10, 50, 500)]
        [TestCase(SymbolId.TripleBar, 25, 25, 625)]
        [TestCase(SymbolId.Bell, 50, 15, 750)]
        [TestCase(SymbolId.Cherry, 100, 10, 1000)]
        public void Evaluate_ThreeMatchingSymbols_ReturnsExpectedPayout(
            SymbolId symbol,
            int bet,
            int expectedMultiplier,
            int expectedPayout)
        {
            WinResult result = _evaluator.Evaluate(new[] { symbol, symbol, symbol }, bet);

            Assert.That(result.IsWin, Is.True);
            Assert.That(result.MatchedSymbol, Is.EqualTo(symbol));
            Assert.That(result.Multiplier, Is.EqualTo(expectedMultiplier));
            Assert.That(result.Payout, Is.EqualTo(expectedPayout));
        }

        [Test]
        public void Evaluate_TwoCherriesAndOneOther_StrictlyReturnsLoss()
        {
            WinResult result = _evaluator.Evaluate(
                new[] { SymbolId.Cherry, SymbolId.Cherry, SymbolId.Seven },
                betAmount: 50);

            Assert.That(result.IsWin, Is.False);
            Assert.That(result.Payout, Is.EqualTo(0));
            Assert.That(result.Multiplier, Is.EqualTo(0));
        }

        [Test]
        public void Evaluate_AllDifferentSymbols_ReturnsLoss()
        {
            WinResult result = _evaluator.Evaluate(
                new[] { SymbolId.Seven, SymbolId.TripleBar, SymbolId.Bell },
                betAmount: 10);

            Assert.That(result.IsWin, Is.False);
            Assert.That(result.Payout, Is.EqualTo(0));
        }
    }
}
