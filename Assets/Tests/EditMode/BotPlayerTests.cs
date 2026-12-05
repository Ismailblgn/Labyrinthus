using System;
using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class BotPlayerTests
    {
        /// <summary>Sapmasız ve hatasız (küreye hep tepki, her dikeni görür) bot.</summary>
        static BotSettings NoDetours() => new BotSettings { DetourChance = 0, SwordReactChance = 1, SpikeMissChance = 0 };

        /// <summary>
        /// Tek çıkış (3,6), iki yol: başlangıç (4,1)'den sağ yol 8 kare ((5,1)…(5,4)), sol yol 10 kare ((3,1)…(1,4)).
        /// </summary>
        static readonly string[] TwoRoutesRows =
        {
            "###E###", // y = 6
            "###.###", // y = 5
            "#.....#", // y = 4
            "#.###.#", // y = 3
            "#.###.#", // y = 2
            "#...S.#", // y = 1
            "#######", // y = 0
        };

        static readonly Int2 TwoRoutesSpawn = new Int2(4, 1);

        static Sim FourExitsSim(int seed = 1) =>
            new Sim(TestMaps.FourExits(), TestMaps.NoWallDistanceRule(), TestMaps.FourExitsSpawn, new Random(seed));

        static void Hold(Sim sim, Direction dir, int steps)
        {
            for (int i = 0; i < steps; i++) sim.Step(sim.Config.StepDt, dir);
        }

        /// <summary>Bot tur bitene kadar (en fazla maxSteps) oynar; atılan adım sayısını döndürür.</summary>
        static int Play(Sim sim, BotPlayer bot, int maxSteps = 4000, Action<int> beforeStep = null)
        {
            int steps = 0;
            while (!sim.IsOver && steps < maxSteps)
            {
                beforeStep?.Invoke(steps);
                var dir = bot.Act(out bool sword);
                sim.Step(sim.Config.StepDt, dir, sword);
                steps++;
            }
            return steps;
        }

        [Test]
        public void EscapesByTheShortestPathWhenNothingHappens()
        {
            var sim = FourExitsSim();
            var bot = new BotPlayer(sim, new Random(1), NoDetours());
            int target = bot.TargetExit;

            int steps = Play(sim, bot);

            Assert.That(sim.Outcome, Is.EqualTo(Outcome.Escaped));
            Assert.That(sim.EscapedExitIndex, Is.EqualTo(target));
            Assert.That(steps, Is.EqualTo(20), "4 kare, 4 kare/sn → 1 sn.");
        }

        [Test]
        public void TargetsDifferentExits()
        {
            var escaped = new HashSet<int>();
            for (int seed = 0; seed < 40; seed++)
            {
                var sim = FourExitsSim(seed);
                Play(sim, new BotPlayer(sim, new Random(seed), NoDetours()));
                escaped.Add(sim.EscapedExitIndex);
            }
            Assert.That(escaped, Is.EquivalentTo(new[] { 0, 1, 2, 3 }), "Model tek bir çıkışı kapatmayı ezberlemesin.");
        }

        [Test]
        public void ChangesTargetWhenItsExitCloses()
        {
            var sim = FourExitsSim();
            var bot = new BotPlayer(sim, new Random(1), NoDetours());
            int target = bot.TargetExit;

            Play(sim, bot, maxSteps: 3);
            Assert.That(sim.Execute((WizardAction)target), Is.EqualTo(ActionResult.Ok));
            Play(sim, bot);

            Assert.That(sim.Outcome, Is.EqualTo(Outcome.Escaped));
            Assert.That(bot.TargetExit, Is.Not.EqualTo(target));
            Assert.That(sim.EscapedExitIndex, Is.EqualTo(bot.TargetExit));
        }

        [Test]
        public void GoesAroundASpike()
        {
            var sim = new Sim(MapData.Parse(0, "t", TwoRoutesRows), new SimConfig(), TwoRoutesSpawn, new Random(1));
            var spikeTile = new Int2(5, 2);

            // Önce bot kısa yolu seçiyor.
            var probe = new BotPlayer(sim, new Random(1), NoDetours());
            Assert.That(probe.Act(out _), Is.EqualTo(Direction.Right));
            Assert.That(probe.CostToGo(TwoRoutesSpawn), Is.EqualTo(8));

            // Oyuncuyu elle (5,2)'ye götürüp dikeni orada bırak, başlangıca geri getir.
            Hold(sim, Direction.Right, 5);
            Hold(sim, Direction.Up, 5);
            Assert.That(sim.Execute(WizardAction.Spike), Is.EqualTo(ActionResult.Ok));
            Hold(sim, Direction.Down, 5);
            Hold(sim, Direction.Left, 5);
            Assert.That(sim.PlayerTile, Is.EqualTo(TwoRoutesSpawn));
            Assert.That(sim.HasSpikeAt(spikeTile), Is.True);

            var bot = new BotPlayer(sim, new Random(1), NoDetours());
            Assert.That(bot.Act(out _), Is.EqualTo(Direction.Left), "Dikenli yol 8 + 25, diğeri 10.");
            Assert.That(bot.CostToGo(TwoRoutesSpawn), Is.EqualTo(10));

            Play(sim, bot, beforeStep: _ =>
                Assert.That(sim.PlayerCurrentTile == spikeTile && sim.HasSpikeAt(spikeTile), Is.False, "Dikene basmamalı."));
            Assert.That(sim.Outcome, Is.EqualTo(Outcome.Escaped));
            Assert.That(sim.Lives, Is.EqualTo(3));
        }

        /// <summary>TwoRoutes'ta oyuncuyu (5,2)'ye götürüp diken atar ve başlangıca geri getirir.</summary>
        static Sim TwoRoutesWithSpike(int seed)
        {
            var sim = new Sim(MapData.Parse(0, "t", TwoRoutesRows), new SimConfig(), TwoRoutesSpawn, new Random(seed));
            Hold(sim, Direction.Right, 5);
            Hold(sim, Direction.Up, 5);
            Assert.That(sim.Execute(WizardAction.Spike), Is.EqualTo(ActionResult.Ok));
            Hold(sim, Direction.Down, 5);
            Hold(sim, Direction.Left, 5);
            return sim;
        }

        [Test]
        public void SometimesMissesASpikeWarning()
        {
            int missed = 0, seen = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var sim = TwoRoutesWithSpike(seed);
                var bot = new BotPlayer(sim, new Random(seed), new BotSettings { DetourChance = 0 });
                if (bot.Act(out _) == Direction.Right) missed++; // dikeni görmeyince kısa yol
                else seen++;
            }
            Assert.That(new BotSettings().SpikeMissChance, Is.EqualTo(0.3));
            Assert.That(missed, Is.InRange(8, 32), "Yaklaşık %30.");
            Assert.That(seen, Is.GreaterThan(missed));
        }

        [Test]
        public void SometimesIgnoresTheOrb()
        {
            int cut = 0, ignored = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var sim = new Sim(TestMaps.Open(9, 9), new SimConfig(), new Int2(4, 4), new Random(seed));
                var bot = new BotPlayer(sim, new Random(seed), new BotSettings { DetourChance = 0 });
                Assert.That(sim.Execute(WizardAction.IceOrb), Is.EqualTo(ActionResult.Ok));
                Play(sim, bot, maxSteps: 40);
                if (sim.OrbsCut == 1) cut++;
                else
                {
                    ignored++;
                    Assert.That(sim.Lives, Is.EqualTo(2), "Kesmediği küre çarpıyor.");
                }
            }
            Assert.That(new BotSettings().SwordReactChance, Is.EqualTo(0.5));
            Assert.That(cut, Is.InRange(15, 45));
            Assert.That(ignored, Is.InRange(15, 45));
        }

        [Test]
        public void IceCostsTwoExtraPerTile()
        {
            var sim = new Sim(MapData.Parse(0, "t", TwoRoutesRows), new SimConfig(), TwoRoutesSpawn, new Random(1));
            sim.SpreadIce(new Int2(5, 2)); // sağ yolun 4 karesi buzlu: 8 + 4·2 = 16 > 10

            var bot = new BotPlayer(sim, new Random(1), NoDetours());
            Assert.That(bot.Act(out _), Is.EqualTo(Direction.Left));
            Assert.That(bot.CostToGo(TwoRoutesSpawn), Is.EqualTo(10));
            Assert.That(bot.CostToGo(new Int2(5, 1)), Is.EqualTo(3 + 3 + 3 + 1 + 1 + 1 + 1), "(5,1)'den: 3 buzlu kare (1 + 2) + 4 normal.");
        }

        [Test]
        public void CutsTheOrbWithTheSword()
        {
            // Çıkışsız açık alan: bot yerinde duruyor, küre yaklaşınca kılıcı sallıyor.
            var sim = new Sim(TestMaps.Open(9, 9), new SimConfig(), new Int2(4, 4), new Random(1));
            var bot = new BotPlayer(sim, new Random(1), NoDetours());
            Assert.That(bot.TargetExit, Is.EqualTo(-1));
            Assert.That(sim.Execute(WizardAction.IceOrb), Is.EqualTo(ActionResult.Ok));

            Play(sim, bot, maxSteps: 40);

            Assert.That(sim.OrbsCut, Is.EqualTo(1));
            Assert.That(sim.Lives, Is.EqualTo(3));
        }

        [Test]
        public void ReverseControlsConfuseOnlyAtFirst()
        {
            int confused = 0, clean = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var sim = FourExitsSim(seed);
                var bot = new BotPlayer(sim, new Random(seed), NoDetours());
                Assert.That(sim.Execute(WizardAction.ReverseControls), Is.EqualTo(ActionResult.Ok));

                int steps = Play(sim, bot);

                Assert.That(sim.Outcome, Is.EqualTo(Outcome.Escaped), "Seed " + seed + ": sonunda telafi edip kaçmalı.");
                Assert.That(steps, Is.LessThanOrEqualTo(20 + 6 * 5), "En fazla 3 yanlış kare ve 3 dönüş.");
                if (steps == 20) clean++;
                else confused++;
            }
            Assert.That(clean, Is.GreaterThan(0), "Bazen hiç şaşırmıyor (%12,5).");
            Assert.That(confused, Is.GreaterThan(clean), "Çoğu zaman en az bir kez şaşırıyor.");
        }

        [Test]
        public void ReverseNearASpikeConfusesMore()
        {
            int ConfusedFirstSteps(bool spike)
            {
                int confused = 0;
                for (int seed = 0; seed < 200; seed++)
                {
                    var sim = FourExitsSim(seed);
                    var bot = new BotPlayer(sim, new Random(seed), new BotSettings { DetourChance = 0 });
                    if (spike) Assert.That(sim.Execute(WizardAction.Spike), Is.EqualTo(ActionResult.Ok));
                    Assert.That(sim.Execute(WizardAction.ReverseControls), Is.EqualTo(ActionResult.Ok));
                    var front = sim.Map.ExitFronts[bot.TargetExit];
                    var towardTarget = DirectionExtensions.FromDelta(new Int2(Math.Sign(front.X - 4), Math.Sign(front.Y - 4)));
                    if (bot.Act(out _) == towardTarget) confused++; // telafi etmedi: ters tuşla yanlış yöne gidecek
                }
                return confused;
            }

            int calm = ConfusedFirstSteps(false), panic = ConfusedFirstSteps(true);
            Assert.That(calm, Is.InRange(70, 130), "~%50");
            Assert.That(panic, Is.InRange(140, 185), "Dikenin yanında ~%80");
        }

        [Test]
        public void DetourAtAJunctionNeverTakesTheBestTile()
        {
            // Ortadaki (4,4) 4 yollu kavşak; sapma olasılığı 1 iken ilk adım hedefe giden yön olmamalı.
            var seen = new HashSet<Direction>();
            for (int seed = 0; seed < 20; seed++)
            {
                var sim = FourExitsSim(seed);
                var bot = new BotPlayer(sim, new Random(seed), new BotSettings { DetourChance = 1 });
                var front = sim.Map.ExitFronts[bot.TargetExit]; // ön kareler ortaya düz bir çizgide
                var towardTarget = DirectionExtensions.FromDelta(new Int2(Math.Sign(front.X - 4), Math.Sign(front.Y - 4)));

                var first = bot.Act(out _);
                Assert.That(first, Is.Not.EqualTo(towardTarget), "Seed " + seed);
                Assert.That(first, Is.Not.EqualTo(Direction.None));
                Assert.That(bot.IsDetouring, Is.True, "2–5 karelik sapmanın ilk karesi.");
                seen.Add(first);
            }
            Assert.That(seen.Count, Is.GreaterThan(1), "Sapma yönü rastgele.");
        }

        [Test]
        public void DetoursMakeTheRouteLongerButTheBotStillEscapes()
        {
            long straight = 0, detoured = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var a = new Sim(Maps.Map1(), new SimConfig(), new Random(seed));
                straight += Play(a, new BotPlayer(a, new Random(seed), NoDetours()));
                Assert.That(a.Outcome, Is.EqualTo(Outcome.Escaped));

                var b = new Sim(Maps.Map1(), new SimConfig(), new Random(seed));
                detoured += Play(b, new BotPlayer(b, new Random(seed)));
                Assert.That(b.Outcome, Is.EqualTo(Outcome.Escaped), "Varsayılan %10 sapmayla da kaçmalı (seed " + seed + ").");
            }
            Assert.That(detoured, Is.GreaterThan(straight));
        }

        [Test]
        public void PlaysWholeRoundsAgainstARandomWizard()
        {
            var rng = new Random(9);
            var outcomes = new Dictionary<Outcome, int>();
            for (int game = 0; game < 20; game++)
            {
                var sim = new Sim(Maps.Map1(), new SimConfig(), rng);
                var bot = new BotPlayer(sim, rng);
                Play(sim, bot, maxSteps: 4000, beforeStep: step =>
                {
                    if (step % 10 == 0) sim.Execute((WizardAction)rng.Next(WizardActions.Count));
                });

                Assert.That(sim.IsOver, Is.True);
                outcomes.TryGetValue(sim.Outcome, out int n);
                outcomes[sim.Outcome] = n + 1;
            }
            Assert.That(outcomes.ContainsKey(Outcome.Escaped), Is.True, "Bot rastgele büyücüye karşı en azından bazen kaçmalı.");
        }
    }
}
