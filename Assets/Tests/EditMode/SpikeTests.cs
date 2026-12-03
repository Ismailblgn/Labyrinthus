using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class SpikeTests
    {
        // TestMaps.FourExits: oyuncu (4,4); sol çıkışın ön karesi (1,4). Diken: 1 sn uyarı, 2 sn açık, cooldown 3 sn.
        static Sim NewSim(SimConfig config = null, Int2? spawn = null) =>
            new Sim(TestMaps.FourExits(), config ?? TestMaps.NoWallDistanceRule(), spawn ?? TestMaps.FourExitsSpawn);

        static void Hold(Sim sim, Direction dir, int steps)
        {
            for (int i = 0; i < steps; i++) sim.Step(sim.Config.StepDt, dir);
        }

        static List<SimEvent> Record(Sim sim)
        {
            var events = new List<SimEvent>();
            sim.Events += events.Add;
            return events;
        }

        [Test]
        public void SpikeStartsAsWarningUnderThePlayer()
        {
            var sim = NewSim();
            var events = Record(sim);

            Assert.That(sim.Execute(WizardAction.Spike), Is.EqualTo(ActionResult.Ok));

            Assert.That(sim.Spikes.Count, Is.EqualTo(1));
            Assert.That(sim.Spikes[0].Tile, Is.EqualTo(new Int2(4, 4)));
            Assert.That(sim.Spikes[0].IsRaised, Is.False);
            Assert.That(sim.HasSpikeAt(new Int2(4, 4)), Is.True);
            Assert.That(sim.CooldownLeft(WizardAction.Spike), Is.EqualTo(3f));
            Assert.That(events, Is.EqualTo(new[] { new SimEvent(SimEventType.SpikeWarning, new Int2(4, 4)) }));
        }

        [Test]
        public void NoDamageDuringWarning()
        {
            var sim = NewSim();
            sim.Execute(WizardAction.Spike);

            Hold(sim, Direction.None, 19); // 0,95 sn
            Assert.That(sim.Spikes[0].IsRaised, Is.False);
            Assert.That(sim.Lives, Is.EqualTo(3));

            Hold(sim, Direction.None, 1); // 1 sn: açılıyor ve hemen hasar veriyor
            Assert.That(sim.Spikes[0].IsRaised, Is.True);
            Assert.That(sim.Lives, Is.EqualTo(2));
        }

        [Test]
        public void PlayerCanEscapeDuringWarning()
        {
            var sim = NewSim();
            sim.Execute(WizardAction.Spike);

            Hold(sim, Direction.Right, 5); // 0,25 sn → bir kare sağa
            Hold(sim, Direction.None, 60);

            Assert.That(sim.PlayerTile, Is.EqualTo(new Int2(5, 4)));
            Assert.That(sim.Lives, Is.EqualTo(3));
            Assert.That(sim.Spikes, Is.Empty);
        }

        [Test]
        public void TakesAtMostTwoLivesAndRetractsAfterTwoSeconds()
        {
            var sim = NewSim();
            var events = Record(sim);
            sim.Execute(WizardAction.Spike);

            Hold(sim, Direction.None, 59); // 2,95 sn: hâlâ açık
            Assert.That(sim.Spikes.Count, Is.EqualTo(1));
            Assert.That(sim.Spikes[0].IsRaised, Is.True);

            Hold(sim, Direction.None, 1); // 3 sn: çekiliyor
            Assert.That(sim.Spikes, Is.Empty);
            Assert.That(sim.Lives, Is.EqualTo(1), "Dokunulmazlık 1 sn, açık kalma 2 sn: en fazla 2 can.");
            Assert.That(sim.Outcome, Is.EqualTo(Outcome.Running));

            var tile = new Int2(4, 4);
            Assert.That(events, Is.EqualTo(new[]
            {
                new SimEvent(SimEventType.SpikeWarning, tile),
                new SimEvent(SimEventType.SpikeRaised, tile),
                new SimEvent(SimEventType.PlayerDamaged, tile, 2),
                new SimEvent(SimEventType.PlayerDamaged, tile, 1),
                new SimEvent(SimEventType.SpikeRetracted, tile),
            }));

            Hold(sim, Direction.None, 40);
            Assert.That(sim.Lives, Is.EqualTo(1));
        }

        [Test]
        public void SteppingOntoARaisedSpikeHurts()
        {
            var sim = NewSim();
            sim.Execute(WizardAction.Spike);
            Hold(sim, Direction.Right, 5); // uyarıda kaçtı, (5,4)
            Hold(sim, Direction.None, 15); // 1 sn: diken açıldı
            Assert.That(sim.Lives, Is.EqualTo(3));

            Hold(sim, Direction.Left, 3); // yarıyı geçince (4,4) sayılıyor
            Assert.That(sim.PlayerCurrentTile, Is.EqualTo(new Int2(4, 4)));
            Assert.That(sim.Lives, Is.EqualTo(2));
        }

        [Test]
        public void SpikeHasCooldown()
        {
            var sim = NewSim();
            Assert.That(sim.Execute(WizardAction.Spike), Is.EqualTo(ActionResult.Ok));
            Assert.That(sim.Execute(WizardAction.Spike), Is.EqualTo(ActionResult.OnCooldown));
            Assert.That(sim.Spikes.Count, Is.EqualTo(1));

            Hold(sim, Direction.None, 59);
            Assert.That(sim.Execute(WizardAction.Spike), Is.EqualTo(ActionResult.OnCooldown));
            Hold(sim, Direction.None, 1);
            Assert.That(sim.Execute(WizardAction.Spike), Is.EqualTo(ActionResult.Ok));
        }

        [Test]
        public void CooldownFollowsDifficulty()
        {
            var sim = NewSim(SimConfig.ForDifficulty(Difficulty.Hard));
            sim.Execute(WizardAction.Spike);
            Assert.That(sim.CooldownLeft(WizardAction.Spike), Is.EqualTo(3f * 0.7f).Within(1e-5f));
        }

        [Test]
        public void NewSpikeOnTheSameTileReplacesTheOldOne()
        {
            var sim = NewSim(new SimConfig { SpikeCooldown = 0.5f });
            var events = Record(sim);
            sim.Execute(WizardAction.Spike);
            Hold(sim, Direction.None, 10);

            Assert.That(sim.Execute(WizardAction.Spike), Is.EqualTo(ActionResult.Ok));

            Assert.That(sim.Spikes.Count, Is.EqualTo(1));
            Assert.That(sim.Spikes[0].IsRaised, Is.False);
            Assert.That(sim.Spikes[0].PhaseLeft, Is.EqualTo(1f), "Uyarı baştan başlamalı.");
            Assert.That(events, Is.EqualTo(new[]
            {
                new SimEvent(SimEventType.SpikeWarning, new Int2(4, 4)),
                new SimEvent(SimEventType.SpikeRetracted, new Int2(4, 4)),
                new SimEvent(SimEventType.SpikeWarning, new Int2(4, 4)),
            }));
        }

        [Test]
        public void SpikesOnDifferentTilesCoexist()
        {
            var sim = NewSim(new SimConfig { SpikeCooldown = 0.25f });
            sim.Execute(WizardAction.Spike);
            Hold(sim, Direction.Right, 5);
            sim.Execute(WizardAction.Spike);

            Assert.That(sim.Spikes.Count, Is.EqualTo(2));
            Assert.That(sim.HasSpikeAt(new Int2(4, 4)), Is.True);
            Assert.That(sim.HasSpikeAt(new Int2(5, 4)), Is.True);
        }

        [Test]
        public void SpikeTargetsTheTileThePlayerIsEntering()
        {
            var sim = NewSim();
            Hold(sim, Direction.Right, 3); // ilerleme 0,6: (5,4) sayılıyor
            Assert.That(sim.IsMoving, Is.True);

            sim.Execute(WizardAction.Spike);

            Assert.That(sim.Spikes[0].Tile, Is.EqualTo(new Int2(5, 4)));
        }

        [Test]
        public void WallCancelsSpikeOnItsTile()
        {
            var sim = NewSim(spawn: new Int2(1, 4)); // sol çıkışın ön karesi
            sim.Execute(WizardAction.Spike);
            Hold(sim, Direction.Right, 5); // (2,4)
            var events = Record(sim);

            Assert.That(sim.Execute(WizardAction.WallExit1), Is.EqualTo(ActionResult.Ok));

            Assert.That(sim.Spikes, Is.Empty);
            Assert.That(events, Is.EqualTo(new[]
            {
                new SimEvent(SimEventType.SpikeRetracted, new Int2(1, 4)),
                new SimEvent(SimEventType.WallPlaced, new Int2(1, 4), 1),
            }));
        }

        [Test]
        public void SpikeCanKill()
        {
            var sim = NewSim(new SimConfig { MaxLives = 2 });
            sim.Execute(WizardAction.Spike);
            Hold(sim, Direction.None, 60);

            Assert.That(sim.Outcome, Is.EqualTo(Outcome.Died));
            Assert.That(sim.Execute(WizardAction.Spike), Is.EqualTo(ActionResult.Invalid));
        }
    }
}
