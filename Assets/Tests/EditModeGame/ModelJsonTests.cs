using System;
using Labyrinthus.Core;
using Labyrinthus.Game;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    /// <summary>
    /// Unity'ye bağlı testler (JsonUtility). DotnetTests bu klasörü derlemiyor, CI'da çalışmıyor;
    /// Unity'de (Test Runner ya da batchmode) çalışıyor.
    /// </summary>
    public class ModelJsonTests
    {
        [Test]
        public void SaveDataSurvivesJsonUtility()
        {
            var agent = new DqnAgent(new Random(1), new DqnSettings { WarmUp = 32, BatchSize = 8 });
            var rng = new Random(2);
            for (int i = 0; i < 40; i++)
            {
                var s = new float[ObservationBuilder.Size];
                var s2 = new float[ObservationBuilder.Size];
                for (int k = 0; k < ObservationBuilder.Size; k++) { s[k] = (float)rng.NextDouble(); s2[k] = (float)rng.NextDouble(); }
                agent.Observe(s, rng.Next(8), (float)rng.NextDouble(), s2, i % 10 == 9);
            }
            agent.EndEpisode();
            var data = agent.ToSaveData();
            data.totalSteps = 5000000000L; // long alanı int'e sığmayan bir değerle de çalışmalı

            string json = ModelJson.ToJson(data);
            var back = ModelJson.FromJsonOrNull(json);

            Assert.That(back, Is.Not.Null);
            Assert.That(back.version, Is.EqualTo(data.version));
            Assert.That(back.layerSizes, Is.EqualTo(data.layerSizes));
            Assert.That(back.parameters, Is.EqualTo(data.parameters), "Ağırlıklar birebir aynı dönmeli.");
            Assert.That(back.adamM, Is.EqualTo(data.adamM));
            Assert.That(back.adamV, Is.EqualTo(data.adamV));
            Assert.That(back.adamStep, Is.EqualTo(data.adamStep));
            Assert.That(back.totalSteps, Is.EqualTo(5000000000L));
            Assert.That(back.episodes, Is.EqualTo(1));

            var loaded = new DqnAgent(new Random(3));
            back.totalSteps = data.totalSteps;
            loaded.Load(back);
            Assert.That(loaded.TrainingEpsilon, Is.EqualTo(0.05f));
        }

        [Test]
        public void ShippedPretrainedModelLoads()
        {
            // pretrained.json ön eğitimden (Editor menüsü ya da .NET'te aynı Pretrainer) geliyor; Unity'de okunabilmeli.
            var data = ModelJson.FromJsonOrNull(ModelStorage.LoadPretrainedOrNull());
            Assert.That(data, Is.Not.Null);
            Assert.That(data.layerSizes, Is.EqualTo(new[] { ObservationBuilder.Size, 64, 64, 8 }));

            var agent = new DqnAgent(new Random(1));
            agent.Load(data);
            Assert.That(data.parameters.Length, Is.EqualTo(ObservationBuilder.Size * 64 + 64 + 64 * 64 + 64 + 64 * 8 + 8));
            foreach (float p in data.parameters) Assert.That(float.IsNaN(p) || float.IsInfinity(p), Is.False);
        }

        [Test]
        public void EmptyOrBrokenJsonGivesNull()
        {
            Assert.That(ModelJson.FromJsonOrNull(null), Is.Null);
            Assert.That(ModelJson.FromJsonOrNull("   "), Is.Null);
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            Assert.That(ModelJson.FromJsonOrNull("{bozuk"), Is.Null);
        }
    }
}
