using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    /// <summary>
    /// Girdi katmanı (5 günlük plan, Gün 2, feature/input-effects): ters tuş ve buzun birlikte çalışması.
    /// Tek başlarına ReverseControlsTests ve IceOrbTests'te deneniyor; burada ikisi aynı anda.
    /// Açık alan 9x9, oyuncu (4,4). Buz yarıçapı 2 (varsayılan): (4,4)'ün 2 kare çevresi buzlu.
    /// </summary>
    public class InputEffectsTests
    {
        static Sim NewSim() => new Sim(TestMaps.Open(9, 9), new SimConfig(), new Int2(4, 4));

        static void Hold(Sim sim, Direction dir, int steps, bool sword = false)
        {
            for (int i = 0; i < steps; i++) sim.Step(sim.Config.StepDt, dir, sword);
        }

        [Test]
        public void ReversedOnIceMovesOppositeAtHalfSpeed()
        {
            var sim = NewSim();
            Assert.That(sim.Execute(WizardAction.ReverseControls), Is.EqualTo(ActionResult.Ok));
            sim.SpreadIce(new Int2(4, 4));
            Assert.That(sim.IsReversed && sim.IsOnIce, Is.True);

            Hold(sim, Direction.Right, 5); // 0,25 sn, buzda 2 kare/sn → 0,5 kare, ters → sola

            Assert.That(sim.PlayerX, Is.EqualTo(3.5f).Within(1e-4f));
            Assert.That(sim.PlayerY, Is.EqualTo(4f).Within(1e-5f));
            Assert.That(sim.LastMoveDirection, Is.EqualTo(Direction.Left));
            Assert.That(sim.IsOnIce, Is.True, "(3,4) de buzlu; hız yarıda kalıyor.");
        }

        [Test]
        public void ReversedVerticalOnIce()
        {
            var sim = NewSim();
            sim.Execute(WizardAction.ReverseControls);
            sim.SpreadIce(new Int2(4, 4));

            Hold(sim, Direction.Up, 5);

            Assert.That(sim.PlayerX, Is.EqualTo(4f).Within(1e-5f));
            Assert.That(sim.PlayerY, Is.EqualTo(3.5f).Within(1e-4f));
            Assert.That(sim.LastMoveDirection, Is.EqualTo(Direction.Down));
        }

        [Test]
        public void NoInputStaysStillWhileReversedOnIce()
        {
            var sim = NewSim();
            sim.Execute(WizardAction.ReverseControls);
            sim.SpreadIce(new Int2(4, 4));

            Hold(sim, Direction.None, 10);

            Assert.That(sim.PlayerTile, Is.EqualTo(new Int2(4, 4)));
            Assert.That(sim.IsMoving, Is.False);
        }

        [Test]
        public void DirectionReturnsToNormalAfterReverseEndsButIceStillSlows()
        {
            var sim = NewSim();
            sim.Execute(WizardAction.ReverseControls);
            sim.SpreadIce(new Int2(4, 4));

            Hold(sim, Direction.None, 80); // ters tuş 4 sn sürüyor; buz 5 sn'de eriyor
            Assert.That(sim.IsReversed, Is.False);
            Assert.That(sim.IsOnIce, Is.True);

            Hold(sim, Direction.Right, 5);

            Assert.That(sim.PlayerX, Is.EqualTo(4.5f).Within(1e-4f));
            Assert.That(sim.LastMoveDirection, Is.EqualTo(Direction.Right));
        }

        [Test]
        public void SwordStillSwingsWhileReversedOnIce()
        {
            var sim = NewSim();
            var swings = new List<SimEvent>();
            sim.Events += e => { if (e.Type == SimEventType.SwordSwing) swings.Add(e); };
            sim.Execute(WizardAction.ReverseControls);
            sim.SpreadIce(new Int2(4, 4));

            Hold(sim, Direction.None, 1, sword: true);

            Assert.That(swings.Count, Is.EqualTo(1), "Ters tuş ve buz kılıcı etkilemiyor.");
        }
    }
}
