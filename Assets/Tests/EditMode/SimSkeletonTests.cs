using System;
using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class SimSkeletonTests
    {
        [Test]
        public void StartsWithFullLivesAndTime()
        {
            var config = new SimConfig();
            var sim = new Sim(TestMaps.FourExits(), config, TestMaps.FourExitsSpawn);

            Assert.That(sim.PlayerTile, Is.EqualTo(TestMaps.FourExitsSpawn));
            Assert.That(sim.PlayerCurrentTile, Is.EqualTo(TestMaps.FourExitsSpawn));
            Assert.That(sim.Lives, Is.EqualTo(config.MaxLives));
            Assert.That(sim.TimeLeft, Is.EqualTo(config.RoundTime));
            Assert.That(sim.Outcome, Is.EqualTo(Outcome.Running));
            Assert.That(sim.EscapedExitIndex, Is.EqualTo(-1));
            Assert.That(sim.LastMoveDirection, Is.EqualTo(Direction.None));
        }

        [Test]
        public void RandomSpawnIsOneOfTheCandidates()
        {
            var map = MapData.Parse(0, "t",
                "##E##",
                "##.##",
                "#S.S#",
                "##S##",
                "#####");
            var seen = new HashSet<Int2>();
            var rng = new Random(1);
            for (int i = 0; i < 100; i++)
            {
                var sim = new Sim(map, new SimConfig(), rng);
                Assert.That(map.Spawns, Does.Contain(sim.PlayerTile));
                seen.Add(sim.PlayerTile);
            }
            Assert.That(seen.Count, Is.EqualTo(3));
        }

        [Test]
        public void RejectsSpawnOnWall()
        {
            Assert.Throws<ArgumentException>(() => new Sim(TestMaps.FourExits(), new SimConfig(), new Int2(0, 0)));
        }

        [Test]
        public void BlockedIncludesMapWallsAndOutside()
        {
            var sim = new Sim(TestMaps.FourExits(), new SimConfig(), TestMaps.FourExitsSpawn);
            Assert.That(sim.IsBlocked(new Int2(0, 0)), Is.True);
            Assert.That(sim.IsBlocked(new Int2(-1, 0)), Is.True);
            Assert.That(sim.IsBlocked(TestMaps.FourExitsSpawn), Is.False);
        }

        [Test]
        public void CooldownDurationsFollowDifficulty()
        {
            var normal = new Sim(TestMaps.FourExits(), SimConfig.ForDifficulty(Difficulty.Normal), TestMaps.FourExitsSpawn);
            var hard = new Sim(TestMaps.FourExits(), SimConfig.ForDifficulty(Difficulty.Hard), TestMaps.FourExitsSpawn);
            var easy = new Sim(TestMaps.FourExits(), SimConfig.ForDifficulty(Difficulty.Easy), TestMaps.FourExitsSpawn);

            Assert.That(normal.CooldownDuration(WizardAction.WallExit2), Is.EqualTo(4f).Within(1e-5));
            Assert.That(normal.CooldownDuration(WizardAction.Spike), Is.EqualTo(3f).Within(1e-5));
            Assert.That(normal.CooldownDuration(WizardAction.IceOrb), Is.EqualTo(6f).Within(1e-5));
            Assert.That(normal.CooldownDuration(WizardAction.ReverseControls), Is.EqualTo(10f).Within(1e-5));
            Assert.That(normal.CooldownDuration(WizardAction.Wait), Is.EqualTo(0f));

            Assert.That(hard.CooldownDuration(WizardAction.WallExit0), Is.EqualTo(2.8f).Within(1e-5));
            Assert.That(easy.CooldownDuration(WizardAction.ReverseControls), Is.EqualTo(15f).Within(1e-5));
        }

        [Test]
        public void WizardActionOrderMatchesModelOutputs()
        {
            Assert.That(WizardActions.Count, Is.EqualTo(Enum.GetValues(typeof(WizardAction)).Length));
            Assert.That((int)WizardAction.WallExit0, Is.EqualTo(0));
            Assert.That((int)WizardAction.Wait, Is.EqualTo(7));
            Assert.That(WizardAction.WallExit3.WallExitIndex(), Is.EqualTo(3));
            Assert.That(WizardAction.Spike.WallExitIndex(), Is.EqualTo(-1));
        }

        [Test]
        public void CountDownSnapsTinyRemaindersToZero()
        {
            float t = 1f;
            for (int i = 0; i < 20; i++) t = Sim.CountDown(t, 0.05f);
            Assert.That(t, Is.EqualTo(0f));
            Assert.That(Sim.CountDown(0f, 0.05f), Is.EqualTo(0f));
            Assert.That(Sim.CountDown(1f, 0.25f), Is.EqualTo(0.75f).Within(1e-6));
        }

        [Test]
        public void WaitIsAlwaysOk()
        {
            var sim = new Sim(TestMaps.FourExits(), new SimConfig(), TestMaps.FourExitsSpawn);
            Assert.That(sim.Execute(WizardAction.Wait), Is.EqualTo(ActionResult.Ok));
        }
    }
}
