using System;
using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class WizardBrainTests
    {
        struct Experience
        {
            public int Action;
            public float Reward;
            public bool Done;
        }

        static DqnAgent NewAgent() =>
            new DqnAgent(new Random(1), new DqnSettings { WarmUp = 32, BatchSize = 8, TargetUpdateInterval = 50 });

        static Sim NewSim(SimConfig config = null) =>
            new Sim(TestMaps.FourExits(), config ?? new SimConfig(), TestMaps.FourExitsSpawn, new Random(1));

        static WizardBrain NewBrain(Sim sim, DqnAgent agent, List<Experience> log, WizardAction? fixedAction,
            bool training = true, float epsilon = 0f)
        {
            var brain = new WizardBrain(sim, agent, training, epsilon);
            if (fixedAction.HasValue) brain.PolicyOverride = _ => (int)fixedAction.Value;
            brain.ExperienceRecorded = (a, r, d) => log.Add(new Experience { Action = a, Reward = r, Done = d });
            return brain;
        }

        static void Run(Sim sim, WizardBrain brain, Direction dir, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                sim.Step(sim.Config.StepDt, dir);
                brain.Tick();
            }
        }

        [Test]
        public void DecidesEveryHalfSecond()
        {
            var sim = NewSim();
            var log = new List<Experience>();
            var brain = NewBrain(sim, NewAgent(), log, WizardAction.Wait);

            Run(sim, brain, Direction.None, 1);
            Assert.That(brain.Decisions, Is.EqualTo(1), "İlk Tick'te karar.");
            Assert.That(log, Is.Empty, "İlk kararda kaydedilecek deneyim yok.");

            Run(sim, brain, Direction.None, 9);
            Assert.That(brain.Decisions, Is.EqualTo(1));
            Run(sim, brain, Direction.None, 1); // 0,5 sn sonra
            Assert.That(brain.Decisions, Is.EqualTo(2));

            Run(sim, brain, Direction.None, 200); // 10 sn
            Assert.That(brain.Decisions, Is.EqualTo(22));
            Assert.That(log.Count, Is.EqualTo(21));
            foreach (var e in log)
            {
                Assert.That(e.Reward, Is.EqualTo(0f), "Bekle ve hareketsiz oyuncu: ödül yok.");
                Assert.That(e.Done, Is.False);
            }
        }

        [Test]
        public void ActionOnCooldownIsPenalisedInItsOwnExperience()
        {
            var sim = NewSim();
            var log = new List<Experience>();
            var brain = NewBrain(sim, NewAgent(), log, WizardAction.ReverseControls);

            Run(sim, brain, Direction.None, 21); // kararlar: 1., 11., 21. adım
            Assert.That(brain.LastResult, Is.EqualTo(ActionResult.OnCooldown));
            Assert.That(log.Count, Is.EqualTo(2));
            Assert.That(log[0].Reward, Is.EqualTo(0f), "İlk ters tuş uygulandı.");
            Assert.That(log[1].Reward, Is.EqualTo(WizardRewards.WastedAction), "İkincisi cooldown'daydı.");
            Assert.That(log[1].Action, Is.EqualTo((int)WizardAction.ReverseControls));
        }

        [Test]
        public void InvalidActionIsPenalised()
        {
            // Cooldown yok: ikinci duvar aynı (kapalı) çıkışa → geçersiz.
            var sim = NewSim(TestMaps.NoWallDistanceRule(new SimConfig { CooldownMultiplier = 0f }));
            var log = new List<Experience>();
            var brain = NewBrain(sim, NewAgent(), log, WizardAction.WallExit0);

            Run(sim, brain, Direction.None, 21);
            Assert.That(log[0].Reward, Is.EqualTo(0f), "Duvar konunca en yakın açık çıkış yine 4 kare.");
            Assert.That(log[1].Reward, Is.EqualTo(WizardRewards.WastedAction));
            Assert.That(brain.LastResult, Is.EqualTo(ActionResult.Invalid));
        }

        [Test]
        public void DamageIsRewarded()
        {
            var sim = NewSim();
            var log = new List<Experience>();
            var brain = NewBrain(sim, NewAgent(), log, WizardAction.Wait);

            Run(sim, brain, Direction.None, 3);
            Assert.That(sim.TryDamage(), Is.True);
            Run(sim, brain, Direction.None, 8); // 2. karar

            Assert.That(log.Count, Is.EqualTo(1));
            Assert.That(log[0].Reward, Is.EqualTo(WizardRewards.PlayerDamaged));
        }

        [Test]
        public void DistanceRewardIsSymmetric()
        {
            // Oyuncu en yakın çıkışa 2 kare yaklaşıp geri dönüyor: önce −0,1, sonra +0,1, toplam 0.
            var sim = NewSim();
            var log = new List<Experience>();
            var brain = NewBrain(sim, NewAgent(), log, WizardAction.Wait);

            Run(sim, brain, Direction.None, 1);  // karar 1: (4,4), en yakın çıkış 4
            Run(sim, brain, Direction.Up, 9);
            Run(sim, brain, Direction.None, 1);  // karar 2: (4,6), en yakın çıkış 2
            Assert.That(sim.PlayerCurrentTile, Is.EqualTo(new Int2(4, 6)));
            Run(sim, brain, Direction.Down, 9);
            Run(sim, brain, Direction.None, 1);  // karar 3: (4,4)
            Assert.That(sim.PlayerCurrentTile, Is.EqualTo(new Int2(4, 4)));

            Assert.That(log.Count, Is.EqualTo(2));
            Assert.That(log[0].Reward, Is.EqualTo(-0.1f).Within(1e-6), "Yaklaşma cezalı.");
            Assert.That(log[1].Reward, Is.EqualTo(0.1f).Within(1e-6), "Uzaklaşma ödüllü.");
            Assert.That(brain.EpisodeReward, Is.EqualTo(0f).Within(1e-6), "İleri geri gitmek puan kazandırmaz.");
        }

        [Test]
        public void EscapeEndsWithADoneExperience()
        {
            var sim = NewSim();
            var agent = NewAgent();
            var log = new List<Experience>();
            var brain = NewBrain(sim, agent, log, WizardAction.Wait);

            Run(sim, brain, Direction.None, 15); // 2 karar
            sim.EndRound(Outcome.Escaped, 0);
            brain.Tick();

            Assert.That(brain.RoundFinished, Is.True);
            Assert.That(log.Count, Is.EqualTo(2));
            Assert.That(log[1].Done, Is.True);
            Assert.That(log[1].Reward, Is.EqualTo(WizardRewards.PlayerEscaped));
            Assert.That(agent.Episodes, Is.EqualTo(1));
            Assert.That(agent.TotalSteps, Is.EqualTo(2));

            brain.Tick();
            Assert.That(log.Count, Is.EqualTo(2), "Tur kapandıktan sonra deneyim yok.");
            Assert.That(agent.Episodes, Is.EqualTo(1));
        }

        [Test]
        public void TimeUpIsRewardedEvenBetweenDecisions()
        {
            var sim = NewSim(new SimConfig { RoundTime = 1.2f });
            var log = new List<Experience>();
            var brain = NewBrain(sim, NewAgent(), log, WizardAction.Wait);

            Run(sim, brain, Direction.None, 30);

            Assert.That(sim.Outcome, Is.EqualTo(Outcome.TimeUp));
            Assert.That(brain.Decisions, Is.EqualTo(3), "Kararlar 0,05, 0,55, 1,05 sn'de; tur 1,2 sn'de bitiyor.");
            Assert.That(log.Count, Is.EqualTo(3));
            Assert.That(log[2].Done, Is.True);
            Assert.That(log[2].Reward, Is.EqualTo(WizardRewards.TimeUp));
        }

        [Test]
        public void DeathGivesDamageAndRoundRewards()
        {
            var sim = NewSim();
            var log = new List<Experience>();
            var brain = NewBrain(sim, NewAgent(), log, WizardAction.Wait);

            Run(sim, brain, Direction.None, 1);
            for (int i = 0; i < 3; i++)
            {
                Assert.That(sim.TryDamage(), Is.True);
                Run(sim, brain, Direction.None, 25); // dokunulmazlık 1 sn
            }

            Assert.That(sim.Outcome, Is.EqualTo(Outcome.Died));
            Assert.That(brain.RoundFinished, Is.True);
            var last = log[log.Count - 1];
            Assert.That(last.Done, Is.True);
            Assert.That(last.Reward, Is.EqualTo(WizardRewards.PlayerDamaged + WizardRewards.PlayerDied));
            Assert.That(brain.EpisodeReward, Is.EqualTo(3 * WizardRewards.PlayerDamaged + WizardRewards.PlayerDied));
        }

        [Test]
        public void CuttingTheOrbIsPenalised()
        {
            var sim = NewSim();
            var log = new List<Experience>();
            var brain = NewBrain(sim, NewAgent(), log, null);
            brain.PolicyOverride = _ => sim.Orb == null && sim.OrbsCut == 0 ? (int)WizardAction.IceOrb : (int)WizardAction.Wait;

            for (int step = 0; step < 60 && sim.OrbsCut == 0; step++)
            {
                bool swing = false;
                if (sim.Orb != null)
                {
                    float dx = sim.Orb.X - sim.PlayerX, dy = sim.Orb.Y - sim.PlayerY;
                    swing = dx * dx + dy * dy < 1.2f * 1.2f;
                }
                sim.Step(sim.Config.StepDt, Direction.None, swing);
                brain.Tick();
            }
            Assert.That(sim.OrbsCut, Is.EqualTo(1));
            Assert.That(sim.Lives, Is.EqualTo(3));

            Run(sim, brain, Direction.None, 10);
            Assert.That(log[0].Action, Is.EqualTo((int)WizardAction.IceOrb));
            // Ceza, kesildiği andaki kararın deneyimine yazılıyor; turdaki tek ödül bu.
            Assert.That(log.Exists(e => e.Reward == WizardRewards.OrbCut), Is.True);
            Assert.That(brain.EpisodeReward, Is.EqualTo(WizardRewards.OrbCut));
        }

        [Test]
        public void TrainedModeDoesNotLearn()
        {
            var sim = new Sim(Maps.Map1(), new SimConfig(), new Random(2));
            var agent = NewAgent();
            var before = (float[])agent.Online.Parameters.Clone();
            var log = new List<Experience>();
            var brain = NewBrain(sim, agent, log, null, training: false, epsilon: 0.3f);

            Assert.That(brain.Epsilon, Is.EqualTo(0.3f));
            Run(sim, brain, Direction.Left, 400);
            sim.EndRound(Outcome.Escaped, 0);
            brain.Tick();

            Assert.That(log.Count, Is.GreaterThan(30), "Deneyimler hesaplanıyor ama öğrenilmiyor.");
            Assert.That(agent.Buffer.Count, Is.EqualTo(0));
            Assert.That(agent.TotalSteps, Is.EqualTo(0));
            Assert.That(agent.Episodes, Is.EqualTo(0));
            Assert.That(agent.Online.Parameters, Is.EqualTo(before));
        }

        [Test]
        public void TrainingModeUsesTheTrainingEpsilon()
        {
            var agent = NewAgent();
            var brain = new WizardBrain(NewSim(), agent, true, 0.3f);
            Assert.That(brain.Epsilon, Is.EqualTo(agent.TrainingEpsilon));
            Assert.That(brain.Epsilon, Is.EqualTo(1f));
        }

        [Test]
        public void DifficultyEpsilons()
        {
            Assert.That(WizardBrain.EpsilonFor(Difficulty.Easy), Is.EqualTo(0.3f));
            Assert.That(WizardBrain.EpsilonFor(Difficulty.Normal), Is.EqualTo(0.1f));
            Assert.That(WizardBrain.EpsilonFor(Difficulty.Hard), Is.EqualTo(0f));
        }

        [Test]
        public void FullTrainingRoundsStayFinite()
        {
            var rng = new Random(4);
            var agent = NewAgent();
            int experiences = 0;

            for (int round = 0; round < 3; round++)
            {
                var sim = new Sim(Maps.Map1(), new SimConfig(), rng);
                var brain = new WizardBrain(sim, agent, true);
                brain.ExperienceRecorded = (a, r, d) =>
                {
                    experiences++;
                    Assert.That(float.IsNaN(r) || float.IsInfinity(r), Is.False);
                };

                var dir = Direction.None;
                for (int step = 0; step < 5000 && !brain.RoundFinished; step++)
                {
                    if (step % 6 == 0) dir = (Direction)rng.Next(5);
                    sim.Step(sim.Config.StepDt, dir, rng.Next(8) == 0);
                    brain.Tick();
                }
                Assert.That(brain.RoundFinished, Is.True);
                Assert.That(brain.Decisions, Is.GreaterThan(1));
            }

            Assert.That(agent.Episodes, Is.EqualTo(3));
            Assert.That(agent.TotalSteps, Is.EqualTo(experiences));
            Assert.That(agent.TrainSteps, Is.GreaterThan(0));
            foreach (float p in agent.Online.Parameters) Assert.That(float.IsNaN(p) || float.IsInfinity(p), Is.False);
        }

        [Test]
        public void AgentMustMatchTheObservation()
        {
            var wrong = new DqnAgent(new[] { 10, 8, 8 }, new Random(1));
            Assert.Throws<ArgumentException>(() => new WizardBrain(NewSim(), wrong, true));
        }
    }
}
