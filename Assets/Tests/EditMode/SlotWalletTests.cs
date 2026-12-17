using System;
using NUnit.Framework;
using SlotMachine.Core;

namespace SlotMachine.Tests.EditMode
{
    [TestFixture]
    public sealed class SlotWalletTests
    {
        [Test]
        public void StepBet_ClampsAtBoundsAndFiresBetChanged()
        {
            var wallet = new SlotWallet(1000, new[] { 10, 25, 50, 100 }, defaultBetIndex: 0);
            int lastEventBet = -1;
            wallet.BetChanged += bet => lastEventBet = bet;

            Assert.That(wallet.StepBet(-1), Is.False);
            Assert.That(wallet.CurrentBet, Is.EqualTo(10));

            Assert.That(wallet.StepBet(1), Is.True);
            Assert.That(wallet.CurrentBet, Is.EqualTo(25));
            Assert.That(lastEventBet, Is.EqualTo(25));

            Assert.That(wallet.StepBet(10), Is.True);
            Assert.That(wallet.CurrentBet, Is.EqualTo(100));
            Assert.That(wallet.StepBet(1), Is.False);
        }

        [Test]
        public void TryPlaceBet_DeductsCreditsWhenAffordableAndRejectsOtherwise()
        {
            var wallet = new SlotWallet(30, new[] { 10, 25, 50 }, defaultBetIndex: 1);

            Assert.That(wallet.TryPlaceBet(out int placed), Is.True);
            Assert.That(placed, Is.EqualTo(25));
            Assert.That(wallet.Credits, Is.EqualTo(5));

            Assert.That(wallet.CanAffordCurrentBet, Is.False);
            Assert.That(wallet.CanAffordMinimumBet, Is.False);
            Assert.That(wallet.TryPlaceBet(out int rejected), Is.False);
            Assert.That(rejected, Is.EqualTo(0));
            Assert.That(wallet.Credits, Is.EqualTo(5));
        }

        [Test]
        public void AddPayoutAndRefill_UpdateCreditsAccurately()
        {
            var wallet = new SlotWallet(0, new[] { 10 });

            wallet.Refill(500);
            Assert.That(wallet.Credits, Is.EqualTo(500));

            wallet.AddPayout(250);
            Assert.That(wallet.Credits, Is.EqualTo(750));

            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.AddPayout(-5));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Refill(0));
        }
    }
}
