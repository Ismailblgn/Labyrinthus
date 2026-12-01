using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class PlayerTests
    {
        // TestMaps.FourExits: oyuncu (4,4); sağ çıkış (8,4) sıra 2; (1,4)'ün üstü duvar.
        static Sim NewSim(SimConfig config = null, Int2? spawn = null) =>
            new Sim(TestMaps.FourExits(), config ?? new SimConfig(), spawn ?? TestMaps.FourExitsSpawn);

        static void Hold(Sim sim, Direction dir, int steps, bool sword = false)
        {
            for (int i = 0; i < steps; i++) sim.Step(sim.Config.StepDt, dir, sword);
        }

        // ---------------------------------------------------------------- Can

        [Test]
        public void DamageTakesALifeAndGivesInvulnerability()
        {
            var sim = NewSim();
            var damaged = new List<int>();
            var events = new List<SimEvent>();
            sim.Damaged += damaged.Add;
            sim.Events += events.Add;

            Assert.That(sim.TryDamage(), Is.True);
            Assert.That(sim.Lives, Is.EqualTo(2));
            Assert.That(sim.IsInvulnerable, Is.True);
            Assert.That(sim.TryDamage(), Is.False, "Dokunulmazken ikinci hasar alınmamalı.");
            Assert.That(sim.Lives, Is.EqualTo(2));

            Hold(sim, Direction.None, 20); // 1 sn
            Assert.That(sim.IsInvulnerable, Is.False);
            Assert.That(sim.TryDamage(), Is.True);

            Assert.That(damaged, Is.EqualTo(new[] { 2, 1 }));
            Assert.That(events, Is.EqualTo(new[]
            {
                new SimEvent(SimEventType.PlayerDamaged, new Int2(4, 4), 2),
                new SimEvent(SimEventType.PlayerDamaged, new Int2(4, 4), 1),
            }));
        }

        [Test]
        public void ThreeHitsKill()
        {
            var sim = NewSim();
            for (int i = 0; i < 3; i++)
            {
                Assert.That(sim.TryDamage(), Is.True);
                Hold(sim, Direction.None, 20);
            }

            Assert.That(sim.Lives, Is.EqualTo(0));
            Assert.That(sim.Outcome, Is.EqualTo(Outcome.Died));
        }

        // ---------------------------------------------------------------- Süre

        [Test]
        public void TimeRunsOut()
        {
            var sim = NewSim(new SimConfig { RoundTime = 1f });

            Hold(sim, Direction.None, 19);
            Assert.That(sim.Outcome, Is.EqualTo(Outcome.Running));
            Assert.That(sim.TimeLeft, Is.EqualTo(0.05f).Within(1e-3f));

            Hold(sim, Direction.None, 1);
            Assert.That(sim.Outcome, Is.EqualTo(Outcome.TimeUp));
            Assert.That(sim.TimeLeft, Is.EqualTo(0f));
            Assert.That(sim.ElapsedTime, Is.EqualTo(1f).Within(1e-3f));
        }
    }
}
