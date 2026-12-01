using System;
using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class ReverseControlsTests
    {
        // Ters tuş: 4 sn, cooldown 10 sn. Açık alanda oyuncu (4,4).
        static Sim NewSim(SimConfig config = null) =>
            new Sim(TestMaps.Open(9, 9), config ?? new SimConfig(), new Int2(4, 4));

        static void Hold(Sim sim, Direction dir, int steps)
        {
            for (int i = 0; i < steps; i++) sim.Step(sim.Config.StepDt, dir);
        }

        static List<SimEvent> Record(Sim sim)
        {
            var events = new List<SimEvent>();
            sim.Events += e =>
            {
                if (e.Type == SimEventType.ReverseStarted || e.Type == SimEventType.ReverseEnded) events.Add(e);
            };
            return events;
        }

        [Test]
        public void ReverseFlipsTheDirections()
        {
            var sim = NewSim();
            var events = Record(sim);

            Assert.That(sim.Execute(WizardAction.ReverseControls), Is.EqualTo(ActionResult.Ok));
            Assert.That(sim.IsReversed, Is.True);
            Assert.That(sim.ReverseLeft, Is.EqualTo(4f));
            Assert.That(events, Is.EqualTo(new[] { new SimEvent(SimEventType.ReverseStarted, new Int2(4, 4)) }));

            Hold(sim, Direction.Right, 5);
            Assert.That(sim.PlayerTile, Is.EqualTo(new Int2(3, 4)));
            Assert.That(sim.LastMoveDirection, Is.EqualTo(Direction.Left));

            Hold(sim, Direction.Up, 5);
            Assert.That(sim.PlayerTile, Is.EqualTo(new Int2(3, 3)));
        }

        [Test]
        public void ReverseEndsAfterFourSeconds()
        {
            var sim = NewSim();
            var events = Record(sim);
            sim.Execute(WizardAction.ReverseControls);

            Hold(sim, Direction.None, 79);
            Assert.That(sim.IsReversed, Is.True);
            Hold(sim, Direction.None, 1);
            Assert.That(sim.IsReversed, Is.False);
            Assert.That(sim.ReverseLeft, Is.EqualTo(0f));
            Assert.That(events, Is.EqualTo(new[]
            {
                new SimEvent(SimEventType.ReverseStarted, new Int2(4, 4)),
                new SimEvent(SimEventType.ReverseEnded, new Int2(4, 4)),
            }));

            Hold(sim, Direction.Right, 5);
            Assert.That(sim.PlayerTile, Is.EqualTo(new Int2(5, 4)), "Süre dolunca yönler düzelmeli.");
        }

        [Test]
        public void SelectingAgainRenewsTheDurationWithoutStacking()
        {
            var sim = NewSim(new SimConfig { ReverseCooldown = 1f });
            var events = Record(sim);
            sim.Execute(WizardAction.ReverseControls);
            Hold(sim, Direction.None, 40); // 2 sn

            Assert.That(sim.Execute(WizardAction.ReverseControls), Is.EqualTo(ActionResult.Ok));
            Assert.That(sim.ReverseLeft, Is.EqualTo(4f), "Üst üste binmiyor, süre yenileniyor.");
            Assert.That(events.Count, Is.EqualTo(1), "ReverseStarted tekrar yayınlanmamalı.");

            Hold(sim, Direction.None, 79);
            Assert.That(sim.IsReversed, Is.True);
            Hold(sim, Direction.None, 1);
            Assert.That(sim.IsReversed, Is.False);
            Assert.That(events.Count, Is.EqualTo(2));
        }

        [Test]
        public void ReverseHasCooldown()
        {
            var sim = NewSim();
            sim.Execute(WizardAction.ReverseControls);
            Assert.That(sim.Execute(WizardAction.ReverseControls), Is.EqualTo(ActionResult.OnCooldown));
            Assert.That(sim.CooldownLeft(WizardAction.ReverseControls), Is.EqualTo(10f));

            Hold(sim, Direction.None, 200);
            Assert.That(sim.Execute(WizardAction.ReverseControls), Is.EqualTo(ActionResult.Ok));
        }

        [Test]
        public void CooldownFollowsDifficulty()
        {
            var sim = new Sim(TestMaps.Open(9, 9), SimConfig.ForDifficulty(Difficulty.Easy), new Int2(4, 4));
            sim.Execute(WizardAction.ReverseControls);
            Assert.That(sim.CooldownLeft(WizardAction.ReverseControls), Is.EqualTo(15f).Within(1e-4f));
            Assert.That(sim.ReverseLeft, Is.EqualTo(4f), "Zorluk sadece cooldown'u değiştirir, süreyi değil.");
        }

        [Test]
        public void NoReverseAfterRoundEnds()
        {
            var sim = NewSim(new SimConfig { RoundTime = 0.05f });
            Hold(sim, Direction.None, 1);
            Assert.That(sim.IsOver, Is.True);

            Assert.That(sim.Execute(WizardAction.ReverseControls), Is.EqualTo(ActionResult.Invalid));
            Assert.That(sim.IsReversed, Is.False);
        }
    }
}
