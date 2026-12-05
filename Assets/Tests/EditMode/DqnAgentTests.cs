using System;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class DqnAgentTests
    {
        // Küçük ağ ve kısa süreler: testler hızlı olsun.
        static readonly int[] SmallShape = { 4, 16, 3 };

        static DqnSettings Small(int warmUp = 4, int batch = 4, int targetInterval = 10) => new DqnSettings
        {
            BufferCapacity = 200,
            WarmUp = warmUp,
            BatchSize = batch,
            TargetUpdateInterval = targetInterval,
        };

        static float[] RandomState(Random rng, int size = 4)
        {
            var s = new float[size];
            for (int i = 0; i < size; i++) s[i] = (float)rng.NextDouble();
            return s;
        }

        static void ObserveRandom(DqnAgent agent, Random rng)
        {
            agent.Observe(RandomState(rng, agent.StateSize), rng.Next(agent.ActionCount), (float)rng.NextDouble() * 2 - 1,
                RandomState(rng, agent.StateSize), rng.Next(4) == 0);
        }

        [Test]
        public void DefaultAgentMatchesTheGame()
        {
            var agent = new DqnAgent(new Random(1));
            Assert.That(agent.StateSize, Is.EqualTo(ObservationBuilder.Size));
            Assert.That(agent.ActionCount, Is.EqualTo(WizardActions.Count));
            Assert.That(agent.Settings.Gamma, Is.EqualTo(0.975f));
            Assert.That(agent.Buffer.Capacity, Is.EqualTo(10000));
            Assert.That(agent.Settings.WarmUp, Is.EqualTo(1000));
            Assert.That(agent.Settings.BatchSize, Is.EqualTo(32));
            Assert.That(agent.Settings.TargetUpdateInterval, Is.EqualTo(500));
        }

        [Test]
        public void TrainingEpsilonFormula()
        {
            float EpsilonAt(long steps)
            {
                var agent = new DqnAgent(new Random(1));
                var data = agent.ToSaveData();
                data.totalSteps = steps;
                agent.Load(data);
                return agent.TrainingEpsilon;
            }

            Assert.That(EpsilonAt(0), Is.EqualTo(1f));
            Assert.That(EpsilonAt(25000), Is.EqualTo(0.5f).Within(1e-6));
            Assert.That(EpsilonAt(45000), Is.EqualTo(0.1f).Within(1e-6));
            Assert.That(EpsilonAt(47500), Is.EqualTo(0.05f).Within(1e-6));
            Assert.That(EpsilonAt(200000), Is.EqualTo(0.05f));
        }

        [Test]
        public void NoTrainingBeforeWarmUpThenOneStepPerDecision()
        {
            var rng = new Random(2);
            var agent = new DqnAgent(SmallShape, new Random(1), Small(warmUp: 10, batch: 4));
            var before = (float[])agent.Online.Parameters.Clone();

            for (int i = 0; i < 9; i++) ObserveRandom(agent, rng);
            Assert.That(agent.TrainSteps, Is.EqualTo(0));
            Assert.That(agent.Online.Parameters, Is.EqualTo(before), "Isınma bitmeden ağ değişmemeli.");

            ObserveRandom(agent, rng);
            Assert.That(agent.TrainSteps, Is.EqualTo(1));
            Assert.That(agent.Online.Parameters, Is.Not.EqualTo(before));

            for (int i = 0; i < 5; i++) ObserveRandom(agent, rng);
            Assert.That(agent.TrainSteps, Is.EqualTo(6));
            Assert.That(agent.TotalSteps, Is.EqualTo(15));
        }

        [Test]
        public void TargetNetworkIsCopiedEveryIntervalSteps()
        {
            var rng = new Random(3);
            var agent = new DqnAgent(SmallShape, new Random(1), Small(warmUp: 4, batch: 4, targetInterval: 10));
            Assert.That(agent.Target.Parameters, Is.EqualTo(agent.Online.Parameters), "Başta hedef ağ online ağın kopyası.");

            for (int i = 0; i < 9; i++) ObserveRandom(agent, rng);
            Assert.That(agent.Target.Parameters, Is.Not.EqualTo(agent.Online.Parameters), "Online eğitildi, hedef henüz eski.");

            ObserveRandom(agent, rng); // 10. adım
            Assert.That(agent.Target.Parameters, Is.EqualTo(agent.Online.Parameters));

            for (int i = 0; i < 9; i++) ObserveRandom(agent, rng);
            Assert.That(agent.Target.Parameters, Is.Not.EqualTo(agent.Online.Parameters));
            ObserveRandom(agent, rng); // 20. adım
            Assert.That(agent.Target.Parameters, Is.EqualTo(agent.Online.Parameters));
        }

        [Test]
        public void ClassicTargetIsRewardWhenDoneElseMaxOfTheTargetNetwork()
        {
            var settings = Small();
            settings.DoubleDqn = false;
            var agent = new DqnAgent(SmallShape, new Random(1), settings);
            var next = new[] { 0.2f, 0.4f, 0.6f, 0.8f };

            Assert.That(agent.TargetFor(-5f, next, true), Is.EqualTo(-5f));

            float maxQ = float.MinValue;
            foreach (float q in agent.Target.Predict(next)) maxQ = Math.Max(maxQ, q);
            Assert.That(agent.TargetFor(1f, next, false), Is.EqualTo(1f + 0.975f * maxQ).Within(1e-6));
        }

        [Test]
        public void DoubleDqnPicksTheActionWithTheOnlineNetworkAndValuesItWithTheTarget()
        {
            var settings = Small(warmUp: 4, batch: 4, targetInterval: 1000);
            settings.DoubleDqn = true;
            var agent = new DqnAgent(SmallShape, new Random(1), settings);
            var rng = new Random(2);
            for (int i = 0; i < 30; i++) ObserveRandom(agent, rng); // online eğitildi, hedef ağ hâlâ başlangıçtaki

            var next = new[] { 0.2f, 0.4f, 0.6f, 0.8f };
            var online = agent.Online.Predict(next);
            var target = agent.Target.Predict(next);
            int chosen = 0;
            for (int a = 1; a < online.Length; a++) if (online[a] > online[chosen]) chosen = a;

            Assert.That(agent.Online.Parameters, Is.Not.EqualTo(agent.Target.Parameters));
            Assert.That(agent.TargetFor(1f, next, false), Is.EqualTo(1f + 0.975f * target[chosen]).Within(1e-6));
            Assert.That(agent.TargetFor(-5f, next, true), Is.EqualTo(-5f), "Tur bitince yine sadece ödül.");
            Assert.That(new DqnSettings().DoubleDqn, Is.True, "Varsayılan: Double DQN.");
        }

        [Test]
        public void GreedyAndRandomActionSelection()
        {
            var agent = new DqnAgent(SmallShape, new Random(1), Small());
            var state = new[] { 0.1f, 0.9f, 0.3f, 0.5f };

            var q = new float[3];
            agent.QValues(state, q);
            int best = 0;
            for (int i = 1; i < 3; i++) if (q[i] > q[best]) best = i;

            Assert.That(agent.GreedyAction(state), Is.EqualTo(best));
            for (int i = 0; i < 20; i++) Assert.That(agent.SelectAction(state, 0f), Is.EqualTo(best));

            var counts = new int[3];
            for (int i = 0; i < 3000; i++) counts[agent.SelectAction(state, 1f)]++;
            foreach (int c in counts) Assert.That(c, Is.InRange(800, 1200), "epsilon 1'de aksiyonlar eşit olasılıklı olmalı.");
        }

        [Test]
        public void LearnsWhichActionPays()
        {
            // Tek durumlu oyun: sadece aksiyon 2 ödül veriyor, her deneyim bitiş. Q(2) → 1, diğerleri → 0.
            var agent = new DqnAgent(SmallShape, new Random(5), Small(warmUp: 32, batch: 16, targetInterval: 50));
            var state = new[] { 0.5f, 0.2f, 0.8f, 0.1f };
            for (int i = 0; i < 1500; i++)
            {
                int a = i % 3;
                agent.Observe(state, a, a == 2 ? 1f : 0f, state, true);
            }

            var q = new float[3];
            agent.QValues(state, q);
            Assert.That(agent.GreedyAction(state), Is.EqualTo(2));
            Assert.That(q[2], Is.EqualTo(1f).Within(0.1f));
            Assert.That(q[0], Is.EqualTo(0f).Within(0.1f));
            Assert.That(q[1], Is.EqualTo(0f).Within(0.1f));
            Assert.That(agent.LastLoss, Is.LessThan(0.01f));
        }

        [Test]
        public void SaveAndLoadRestoresOutputsCountersAndEpsilon()
        {
            var rng = new Random(6);
            var agent = new DqnAgent(SmallShape, new Random(1), Small());
            for (int i = 0; i < 30; i++) ObserveRandom(agent, rng);
            agent.EndEpisode();
            agent.EndEpisode();

            var data = agent.ToSaveData();
            Assert.That(data.version, Is.EqualTo(DqnSaveData.CurrentVersion));
            Assert.That(data.layerSizes, Is.EqualTo(SmallShape));
            Assert.That(data.totalSteps, Is.EqualTo(30));
            Assert.That(data.episodes, Is.EqualTo(2));
            Assert.That(data.adamStep, Is.EqualTo(agent.TrainSteps));

            var loaded = new DqnAgent(SmallShape, new Random(99), Small());
            loaded.Load(data);

            var state = new[] { 0.3f, 0.6f, 0.9f, 0.1f };
            Assert.That(loaded.Online.Predict(state), Is.EqualTo(agent.Online.Predict(state)));
            Assert.That(loaded.Target.Parameters, Is.EqualTo(loaded.Online.Parameters));
            Assert.That(loaded.TotalSteps, Is.EqualTo(30));
            Assert.That(loaded.Episodes, Is.EqualTo(2));
            Assert.That(loaded.TrainSteps, Is.EqualTo(agent.TrainSteps));
            Assert.That(loaded.TrainingEpsilon, Is.EqualTo(agent.TrainingEpsilon));
            Assert.That(loaded.Buffer.Count, Is.EqualTo(0), "Deneyim belleği kaydedilmiyor.");

            // Kayıt verisi kopya: ajan eğitilmeye devam edince kayıt değişmiyor.
            var saved = (float[])data.parameters.Clone();
            for (int i = 0; i < 5; i++) ObserveRandom(agent, rng);
            Assert.That(data.parameters, Is.EqualTo(saved));
        }

        [Test]
        public void LoadRejectsAnotherNetworkOrVersionAndChangesNothing()
        {
            var agent = new DqnAgent(SmallShape, new Random(1), Small());
            var before = (float[])agent.Online.Parameters.Clone();

            var other = new DqnAgent(new[] { 4, 8, 3 }, new Random(2), Small()).ToSaveData();
            Assert.Throws<ArgumentException>(() => agent.Load(other));

            var wrongVersion = new DqnAgent(SmallShape, new Random(2), Small()).ToSaveData();
            wrongVersion.version = 2;
            Assert.Throws<ArgumentException>(() => agent.Load(wrongVersion));

            var missing = new DqnAgent(SmallShape, new Random(2), Small()).ToSaveData();
            missing.adamV = null;
            Assert.Throws<ArgumentException>(() => agent.Load(missing));

            var noSizes = new DqnAgent(SmallShape, new Random(2), Small()).ToSaveData();
            noSizes.layerSizes = null;
            Assert.Throws<ArgumentException>(() => agent.Load(noSizes));

            Assert.Throws<ArgumentNullException>(() => agent.Load(null));
            Assert.That(agent.Online.Parameters, Is.EqualTo(before));
            Assert.That(agent.TotalSteps, Is.EqualTo(0));
        }

        [Test]
        public void SameSeedsGiveTheSameTraining()
        {
            DqnAgent Run()
            {
                var rng = new Random(7);
                var agent = new DqnAgent(SmallShape, new Random(1), Small());
                for (int i = 0; i < 50; i++) ObserveRandom(agent, rng);
                return agent;
            }

            Assert.That(Run().Online.Parameters, Is.EqualTo(Run().Online.Parameters));
        }

        [Test]
        public void InvalidSettingsAndActionsAreRejected()
        {
            Assert.Throws<ArgumentException>(() => new DqnAgent(SmallShape, new Random(1), Small(warmUp: 2, batch: 4)));
            Assert.Throws<ArgumentException>(() => new DqnAgent(SmallShape, new Random(1), Small(targetInterval: 0)));
            Assert.Throws<ArgumentNullException>(() => new DqnAgent(SmallShape, null));

            var agent = new DqnAgent(SmallShape, new Random(1), Small());
            var s = new float[4];
            Assert.Throws<ArgumentOutOfRangeException>(() => agent.Observe(s, 3, 0, s, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => agent.Observe(s, -1, 0, s, false));
        }

        [Test]
        public void GameSizedAgentTrainsWithoutNaN()
        {
            var rng = new Random(8);
            var agent = new DqnAgent(new Random(1), new DqnSettings { WarmUp = 64, TargetUpdateInterval = 50 });
            for (int i = 0; i < 300; i++)
                agent.Observe(RandomState(rng, ObservationBuilder.Size), rng.Next(8), (float)rng.NextDouble() * 10 - 5, RandomState(rng, ObservationBuilder.Size), rng.Next(10) == 0);

            Assert.That(agent.TrainSteps, Is.EqualTo(300 - 64 + 1));
            foreach (float p in agent.Online.Parameters) Assert.That(float.IsNaN(p) || float.IsInfinity(p), Is.False);
        }
    }
}
