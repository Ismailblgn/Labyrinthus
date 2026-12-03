using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class GameSessionTests
    {
        [SetUp]
        [TearDown]
        public void Reset() => GameSession.Clear();

        [Test]
        public void NoChoiceUsesFallback()
        {
            Assert.That(GameSession.ChosenMode, Is.Null);
            Assert.That(GameSession.ModeOr(WizardMode.Apprentice), Is.EqualTo(WizardMode.Apprentice));
            Assert.That(GameSession.ModeOr(WizardMode.Master), Is.EqualTo(WizardMode.Master));
        }

        [Test]
        public void ChosenModeWinsOverFallback()
        {
            GameSession.Choose(WizardMode.Master);

            Assert.That(GameSession.ChosenMode, Is.EqualTo(WizardMode.Master));
            Assert.That(GameSession.ModeOr(WizardMode.Apprentice), Is.EqualTo(WizardMode.Master));
        }

        [Test]
        public void LastChoiceWins()
        {
            GameSession.Choose(WizardMode.Master);
            GameSession.Choose(WizardMode.Apprentice);

            Assert.That(GameSession.ModeOr(WizardMode.Master), Is.EqualTo(WizardMode.Apprentice));
        }

        [Test]
        public void ClearForgetsTheChoice()
        {
            GameSession.Choose(WizardMode.Master);
            GameSession.Clear();

            Assert.That(GameSession.ChosenMode, Is.Null);
        }
    }
}
