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

        // ---------------------------------------------------------------- Hareket

        [Test]
        public void MovesFourTilesPerSecond()
        {
            var sim = NewSim();
            Hold(sim, Direction.Right, 10); // 0,5 sn → 2 kare

            Assert.That(sim.PlayerX, Is.EqualTo(6f).Within(0.02f));
            Assert.That(sim.PlayerY, Is.EqualTo(4f).Within(1e-5f));
            Assert.That(sim.LastMoveDirection, Is.EqualTo(Direction.Right));
        }

        [Test]
        public void CannotWalkIntoWall()
        {
            var sim = NewSim(spawn: new Int2(1, 4));
            Hold(sim, Direction.Up, 20);

            Assert.That(sim.PlayerTile, Is.EqualTo(new Int2(1, 4)));
            Assert.That(sim.IsMoving, Is.False);
            Assert.That(sim.LastMoveDirection, Is.EqualTo(Direction.None), "Duvara yürümek hareket sayılmaz.");
        }

        [Test]
        public void FinishesTileAfterKeyIsReleased()
        {
            var sim = NewSim();
            Hold(sim, Direction.Right, 1);
            Assert.That(sim.IsMoving, Is.True);

            Hold(sim, Direction.None, 10);

            Assert.That(sim.PlayerTile, Is.EqualTo(new Int2(5, 4)));
            Assert.That(sim.IsMoving, Is.False);
            Assert.That(sim.PlayerX, Is.EqualTo(5f).Within(1e-5f));
        }

        [Test]
        public void CurrentTileSwitchesAtHalfway()
        {
            var sim = NewSim();
            Hold(sim, Direction.Right, 2); // ilerleme 0,4
            Assert.That(sim.PlayerCurrentTile, Is.EqualTo(new Int2(4, 4)));

            Hold(sim, Direction.Right, 1); // ilerleme 0,6
            Assert.That(sim.PlayerCurrentTile, Is.EqualTo(new Int2(5, 4)));
        }

        [Test]
        public void LeftoverTimeCarriesToNextTile()
        {
            var sim = NewSim();
            for (int i = 0; i < 3; i++) sim.Step(0.1f, Direction.Right); // 0,3 sn → 1,2 kare

            Assert.That(sim.PlayerTile, Is.EqualTo(new Int2(5, 4)));
            Assert.That(sim.IsMoving, Is.True);
            Assert.That(sim.PlayerX, Is.EqualTo(5.2f).Within(0.01f));
        }

        [Test]
        public void ReachingExitEscapes()
        {
            var sim = NewSim();
            var outcomes = new List<Outcome>();
            sim.RoundEnded += outcomes.Add;

            Hold(sim, Direction.Right, 30);

            Assert.That(sim.Outcome, Is.EqualTo(Outcome.Escaped));
            Assert.That(sim.EscapedExitIndex, Is.EqualTo(2));
            Assert.That(sim.PlayerTile, Is.EqualTo(new Int2(8, 4)));
            Assert.That(outcomes, Is.EqualTo(new[] { Outcome.Escaped }));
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

        [Test]
        public void NothingChangesAfterRoundEnds()
        {
            var sim = NewSim(new SimConfig { RoundTime = 0.1f });
            Hold(sim, Direction.None, 2);
            Assert.That(sim.IsOver, Is.True);

            Hold(sim, Direction.Right, 10);
            Assert.That(sim.PlayerTile, Is.EqualTo(TestMaps.FourExitsSpawn));
            Assert.That(sim.IsMoving, Is.False);
            Assert.That(sim.TryDamage(), Is.False);
            Assert.That(sim.Lives, Is.EqualTo(sim.Config.MaxLives));
        }

        // ---------------------------------------------------------------- Kılıç

        [Test]
        public void SwordHasCooldown()
        {
            var sim = NewSim();
            var swings = new List<SimEvent>();
            sim.Events += e => { if (e.Type == SimEventType.SwordSwing) swings.Add(e); };

            Hold(sim, Direction.None, 1, sword: true);
            Assert.That(sim.SwordReady, Is.False);
            Assert.That(swings, Is.EqualTo(new[] { new SimEvent(SimEventType.SwordSwing, new Int2(4, 4)) }));

            Hold(sim, Direction.None, 5, sword: true); // cooldown sürüyor
            Assert.That(swings.Count, Is.EqualTo(1));

            Hold(sim, Direction.None, 16); // toplam 0,8 sn+
            Assert.That(sim.SwordReady, Is.True);
            Hold(sim, Direction.None, 1, sword: true);
            Assert.That(swings.Count, Is.EqualTo(2));
        }
    }
}
