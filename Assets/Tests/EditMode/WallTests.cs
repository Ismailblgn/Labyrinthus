using System;
using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class WallTests
    {
        // TestMaps.FourExits: çıkış ön kareleri üst (4,7), sol (1,4), sağ (7,4), alt (4,1); oyuncu (4,4).
        static Sim NewSim(SimConfig config = null, Int2? spawn = null) =>
            new Sim(TestMaps.FourExits(), config ?? TestMaps.NoWallDistanceRule(), spawn ?? TestMaps.FourExitsSpawn);

        static void Advance(Sim sim, float seconds)
        {
            int steps = (int)Math.Round(seconds / sim.Config.StepDt);
            for (int i = 0; i < steps; i++) sim.Step(sim.Config.StepDt, Direction.None);
        }

        static void WaitWallCooldown(Sim sim) => Advance(sim, sim.CooldownDuration(WizardAction.WallExit0));

        [Test]
        public void WallClosesTheExit()
        {
            var sim = NewSim();
            var events = new List<SimEvent>();
            sim.Events += events.Add;

            Assert.That(sim.Execute(WizardAction.WallExit0), Is.EqualTo(ActionResult.Ok));

            Assert.That(sim.IsExitClosed(0), Is.True);
            Assert.That(sim.IsExitClosed(1), Is.False);
            Assert.That(sim.IsBlocked(new Int2(4, 7)), Is.True);
            Assert.That(sim.Map.IsWall(new Int2(4, 7)), Is.False, "Harita değişmemeli, duvar Sim'de.");
            Assert.That(sim.WallCount, Is.EqualTo(1));
            Assert.That(sim.OldestWallExit, Is.EqualTo(0));
            Assert.That(events, Is.EqualTo(new[] { new SimEvent(SimEventType.WallPlaced, new Int2(4, 7), 0) }));
        }

        [Test]
        public void WallBlocksTheWayToTheExit()
        {
            var sim = NewSim();
            sim.Execute(WizardAction.WallExit0);
            var dist = Distances(sim, TestMaps.FourExitsSpawn);
            var top = sim.Map.Exits[0];
            var left = sim.Map.Exits[1];
            Assert.That(dist[top.X, top.Y], Is.EqualTo(-1));
            Assert.That(dist[left.X, left.Y], Is.EqualTo(4));
        }

        static int[,] Distances(Sim sim, Int2 source)
        {
            // DistanceField bu branch'te yok (feature/bfs-and-ice'ta); burada küçük bir BFS yeterli.
            var dist = new int[sim.Map.Width, sim.Map.Height];
            for (int x = 0; x < sim.Map.Width; x++)
                for (int y = 0; y < sim.Map.Height; y++) dist[x, y] = -1;
            var queue = new Queue<Int2>();
            dist[source.X, source.Y] = 0;
            queue.Enqueue(source);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var d in Int2.Neighbors4)
                {
                    var n = p + d;
                    if (sim.IsBlocked(n) || dist[n.X, n.Y] != -1) continue;
                    dist[n.X, n.Y] = dist[p.X, p.Y] + 1;
                    queue.Enqueue(n);
                }
            }
            return dist;
        }

        [Test]
        public void AllWallsShareOneCooldown()
        {
            var sim = NewSim();
            sim.Execute(WizardAction.WallExit0);

            Assert.That(sim.CooldownLeft(WizardAction.WallExit2), Is.EqualTo(4f).Within(1e-5));
            Assert.That(sim.Execute(WizardAction.WallExit2), Is.EqualTo(ActionResult.OnCooldown));
            Assert.That(sim.IsExitClosed(2), Is.False);
            Assert.That(sim.CooldownLeft(WizardAction.Spike), Is.EqualTo(0f));
            Assert.That(sim.CooldownLeft(WizardAction.Wait), Is.EqualTo(0f));
        }

        [Test]
        public void CooldownRunsOutAfterItsDuration()
        {
            var sim = NewSim();
            sim.Execute(WizardAction.WallExit0);

            Advance(sim, 3.95f);
            Assert.That(sim.CooldownLeft(WizardAction.WallExit1), Is.GreaterThan(0f));
            Assert.That(sim.Execute(WizardAction.WallExit1), Is.EqualTo(ActionResult.OnCooldown));

            Advance(sim, 0.05f);
            Assert.That(sim.CooldownLeft(WizardAction.WallExit1), Is.EqualTo(0f));
            Assert.That(sim.Execute(WizardAction.WallExit1), Is.EqualTo(ActionResult.Ok));
        }

        [TestCase(Difficulty.Easy, 6f)]
        [TestCase(Difficulty.Normal, 4f)]
        [TestCase(Difficulty.Hard, 2.8f)]
        public void CooldownFollowsDifficulty(Difficulty difficulty, float expected)
        {
            var sim = NewSim(TestMaps.NoWallDistanceRule(SimConfig.ForDifficulty(difficulty)));
            sim.Execute(WizardAction.WallExit0);
            Assert.That(sim.CooldownLeft(WizardAction.WallExit0), Is.EqualTo(expected).Within(1e-5));

            Advance(sim, expected - 0.05f);
            Assert.That(sim.CooldownLeft(WizardAction.WallExit0), Is.GreaterThan(0f));
            Advance(sim, 0.05f);
            Assert.That(sim.CooldownLeft(WizardAction.WallExit0), Is.EqualTo(0f));
        }

        [Test]
        public void ThirdWallRemovesTheOldest()
        {
            var sim = NewSim();
            var events = new List<SimEvent>();
            Assert.That(sim.Config.MaxWalls, Is.EqualTo(2), "En az iki çıkış hep açık.");

            for (int i = 0; i < 2; i++)
            {
                Assert.That(sim.Execute((WizardAction)i), Is.EqualTo(ActionResult.Ok));
                WaitWallCooldown(sim);
            }
            Assert.That(sim.WallCount, Is.EqualTo(2));
            Assert.That(sim.OldestWallExit, Is.EqualTo(0));

            sim.Events += events.Add;
            Assert.That(sim.Execute(WizardAction.WallExit3), Is.EqualTo(ActionResult.Ok));

            Assert.That(sim.WallCount, Is.EqualTo(2));
            Assert.That(sim.IsExitClosed(0), Is.False);
            Assert.That(sim.IsExitClosed(3), Is.True);
            Assert.That(sim.IsBlocked(new Int2(4, 7)), Is.False);
            Assert.That(sim.OldestWallExit, Is.EqualTo(1));
            Assert.That(events, Is.EqualTo(new[]
            {
                new SimEvent(SimEventType.WallRemoved, new Int2(4, 7), 0),
                new SimEvent(SimEventType.WallPlaced, new Int2(4, 1), 3),
            }));
        }

        [Test]
        public void AtLeastOneExitIsAlwaysOpen()
        {
            var sim = NewSim();
            var rng = new Random(7);
            for (int i = 0; i < 300; i++)
            {
                sim.Execute((WizardAction)rng.Next(4));
                Advance(sim, 0.5f);

                int closed = 0;
                for (int e = 0; e < 4; e++) if (sim.IsExitClosed(e)) closed++;
                Assert.That(closed, Is.EqualTo(sim.WallCount));
                Assert.That(sim.WallCount, Is.LessThanOrEqualTo(sim.Config.MaxWalls));
                Assert.That(closed, Is.LessThan(4));
            }
        }

        [Test]
        public void ClosedExitIsInvalidAndCostsNoCooldown()
        {
            var sim = NewSim();
            sim.Execute(WizardAction.WallExit0);
            WaitWallCooldown(sim);
            var events = new List<SimEvent>();
            sim.Events += events.Add;

            Assert.That(sim.Execute(WizardAction.WallExit0), Is.EqualTo(ActionResult.Invalid));

            Assert.That(sim.CooldownLeft(WizardAction.WallExit0), Is.EqualTo(0f));
            Assert.That(sim.WallCount, Is.EqualTo(1));
            Assert.That(events, Is.Empty);
            Assert.That(sim.Execute(WizardAction.WallExit1), Is.EqualTo(ActionResult.Ok));
        }

        [Test]
        public void CannotPlaceAWallOnThePlayer()
        {
            var front = new Int2(4, 7); // üst çıkışın ön karesi
            var sim = NewSim(spawn: front);

            Assert.That(sim.Execute(WizardAction.WallExit0), Is.EqualTo(ActionResult.Invalid));
            Assert.That(sim.IsExitClosed(0), Is.False);
            Assert.That(sim.IsBlocked(front), Is.False);
            Assert.That(sim.CooldownLeft(WizardAction.WallExit0), Is.EqualTo(0f));
            Assert.That(sim.Execute(WizardAction.WallExit1), Is.EqualTo(ActionResult.Ok));
        }

        [Test]
        public void ExitIndexOutsideTheMapIsInvalid()
        {
            var map = MapData.Parse(0, "t",
                "#E#",
                "#.#",
                "#S#");
            var sim = new Sim(map, TestMaps.NoWallDistanceRule(), new Int2(1, 0));
            Assert.That(sim.Execute(WizardAction.WallExit3), Is.EqualTo(ActionResult.Invalid));
            Assert.That(sim.CooldownLeft(WizardAction.WallExit0), Is.EqualTo(0f));
            Assert.That(sim.Execute(WizardAction.WallExit0), Is.EqualTo(ActionResult.Ok));
        }

        [Test]
        public void WallsVersionChangesOnPlaceAndRemove()
        {
            var sim = NewSim();
            int v0 = sim.WallsVersion;
            sim.Execute(WizardAction.WallExit0);
            Assert.That(sim.WallsVersion, Is.GreaterThan(v0));

            int v1 = sim.WallsVersion;
            sim.Execute(WizardAction.WallExit1); // cooldown'da, değişmemeli
            Assert.That(sim.WallsVersion, Is.EqualTo(v1));
        }

        [Test]
        public void ExitNearThePlayerCannotBeClosed()
        {
            // Oyuncu (4,4)'te; dört ön kare de 3 kare uzakta.
            var sim = NewSim(new SimConfig { WallBlockedNearPlayer = 3 });
            for (int exit = 0; exit < 4; exit++)
                Assert.That(sim.Execute((WizardAction)exit), Is.EqualTo(ActionResult.Invalid), "çıkış " + exit);
            Assert.That(sim.CooldownLeft(WizardAction.WallExit0), Is.EqualTo(0f), "Geçersiz duvar cooldown harcamaz.");
            Assert.That(sim.WallCount, Is.EqualTo(0));

            var farther = NewSim(new SimConfig { WallBlockedNearPlayer = 2 });
            Assert.That(farther.Execute(WizardAction.WallExit0), Is.EqualTo(ActionResult.Ok), "3 kare uzaklık, sınır 2: kapatılabilir.");
            Assert.That(new SimConfig().WallBlockedNearPlayer, Is.EqualTo(3), "Oyundaki değer (deneyle seçildi).");
        }

        [Test]
        public void ExitBecomesClosableWhenThePlayerMovesAway()
        {
            var sim = NewSim(new SimConfig { WallBlockedNearPlayer = 3 });
            for (int i = 0; i < 5; i++) sim.Step(sim.Config.StepDt, Direction.Left); // (3,4)
            Assert.That(sim.PlayerCurrentTile, Is.EqualTo(new Int2(3, 4)));

            Assert.That(sim.Execute(WizardAction.WallExit1), Is.EqualTo(ActionResult.Invalid), "Sol ön kare (1,4) 2 kare uzakta.");
            Assert.That(sim.Execute(WizardAction.WallExit0), Is.EqualTo(ActionResult.Ok), "Üst ön kare (4,7) artık 4 kare uzakta.");
        }

        [Test]
        public void NothingHappensAfterTheRoundEnds()
        {
            var sim = NewSim();
            sim.EndRound(Outcome.Died);
            Assert.That(sim.Execute(WizardAction.WallExit0), Is.EqualTo(ActionResult.Invalid));
            Assert.That(sim.Execute(WizardAction.Wait), Is.EqualTo(ActionResult.Invalid));
            Assert.That(sim.WallCount, Is.EqualTo(0));
        }
    }
}
