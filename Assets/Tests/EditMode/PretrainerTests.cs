using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Xml.Linq;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class PretrainerTests
    {
        static PretrainSettings Small(int seed = 1) => new PretrainSettings
        {
            Seed = seed,
            Dqn = new DqnSettings { WarmUp = 64, BatchSize = 8, TargetUpdateInterval = 100 },
        };

        static Pretrainer NewTrainer(int seed = 1) => new Pretrainer(Maps.All(), Small(seed));

        [Test]
        public void EpisodesProduceStatsAndTrainTheAgent()
        {
            var trainer = NewTrainer();
            int played = trainer.Run(3);

            Assert.That(played, Is.EqualTo(3));
            Assert.That(trainer.History.Count, Is.EqualTo(3));
            Assert.That(trainer.Agent.Episodes, Is.EqualTo(3));
            Assert.That(trainer.Agent.TrainSteps, Is.GreaterThan(0));

            for (int i = 0; i < 3; i++)
            {
                var s = trainer.History[i];
                Assert.That(s.Episode, Is.EqualTo(i + 1));
                Assert.That(s.Outcome, Is.Not.EqualTo(Outcome.Running));
                Assert.That(s.Duration, Is.GreaterThan(0f).And.LessThanOrEqualTo(180f + 1e-3f));
                Assert.That(new[] { 0.7f, 1f, 1.5f }, Does.Contain(s.CooldownMultiplier));
                Assert.That(s.Epsilon, Is.InRange(0.05f, 1f));
                int decisions = 0;
                foreach (int c in s.ActionCounts) decisions += c;
                Assert.That(decisions, Is.GreaterThan(0));
                Assert.That(float.IsNaN(s.TotalReward), Is.False);
            }
        }

        [Test]
        public void SameSeedGivesTheSameTraining()
        {
            var a = NewTrainer(7);
            var b = NewTrainer(7);
            a.Run(3);
            b.Run(3);

            Assert.That(PretrainLog.Build(b.History), Is.EqualTo(PretrainLog.Build(a.History)));
            Assert.That(b.Agent.Online.Parameters, Is.EqualTo(a.Agent.Online.Parameters));
        }

        [Test]
        public void RunStopsWhenCancelled()
        {
            var trainer = NewTrainer();
            int played = trainer.Run(10, s => s.Episode < 2);
            Assert.That(played, Is.EqualTo(2));
            Assert.That(trainer.History.Count, Is.EqualTo(2));
        }

        [Test]
        public void CanContinueFromASavedModel()
        {
            var first = NewTrainer();
            first.Run(2);
            var saved = first.Agent.ToSaveData();

            var second = new Pretrainer(Maps.All(), Small(2), saved);
            Assert.That(second.Agent.Episodes, Is.EqualTo(2));
            second.Run(1);
            Assert.That(second.Agent.Episodes, Is.EqualTo(3));
        }

        [Test]
        public void CsvUsesTheDocumentedColumnsAndInvariantNumbers()
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                // Türkçe Windows'ta ondalık ayıracı virgül: CSV yine nokta kullanmalı.
                Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
                var stats = new EpisodeStats
                {
                    Episode = 12, MapId = 1, CooldownMultiplier = 0.7f, Outcome = Outcome.TimeUp,
                    Duration = 180f, TotalReward = 4.25f, Epsilon = 0.5f,
                    ActionCounts = new[] { 1, 2, 3, 4, 5, 6, 7, 8 },
                };

                Assert.That(PretrainLog.Header, Is.EqualTo(
                    "episode,map,cooldown_mult,outcome,winner,duration_s,total_reward,epsilon,wall_1,wall_2,wall_3,wall_4,spike,ice_orb,reverse,wait"));
                Assert.That(PretrainLog.Row(stats), Is.EqualTo("12,2,0.7,TimeUp,wizard,180.00,4.250,0.5000,1,2,3,4,5,6,7,8"));

                stats.Outcome = Outcome.Escaped;
                Assert.That(PretrainLog.Row(stats), Does.Contain(",Escaped,player,"));

                var csv = PretrainLog.Build(new List<EpisodeStats> { stats, stats });
                var lines = csv.TrimEnd('\n').Split('\n');
                Assert.That(lines.Length, Is.EqualTo(3));
                foreach (var line in lines) Assert.That(line.Split(',').Length, Is.EqualTo(16));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Test]
        public void WinRateAndSummary()
        {
            var stats = new List<EpisodeStats>();
            for (int i = 0; i < 200; i++)
                stats.Add(new EpisodeStats
                {
                    Episode = i + 1,
                    Outcome = i < 100 ? (i % 4 == 0 ? Outcome.Died : Outcome.Escaped) : (i % 4 == 0 ? Outcome.Escaped : Outcome.TimeUp),
                    TotalReward = i < 100 ? -2f : 3f,
                });

            Assert.That(Pretrainer.WizardWinRate(stats, 0, 100), Is.EqualTo(0.25f));
            Assert.That(Pretrainer.WizardWinRate(stats, 100, 100), Is.EqualTo(0.75f));
            Assert.That(Pretrainer.WizardWinRate(stats, 500, 100), Is.EqualTo(0f));
            Assert.That(Pretrainer.AverageReward(stats, 100, 100), Is.EqualTo(3f));
            Assert.That(Pretrainer.Summary(stats), Is.EqualTo(
                "200 tur. Büyücünün kazanma oranı: ilk 100 tur %25, son 100 tur %75. Ortalama ödül: -2.00 → 3.00."));
        }

        [Test]
        public void MovingAverage()
        {
            var avg = LearningCurveSvg.MovingAverage(new[] { 0f, 100f, 100f, 0f, 0f }, 2);
            Assert.That(avg, Is.EqualTo(new[] { 0f, 50f, 100f, 50f, 0f }));
        }

        [Test]
        public void LearningCurveIsAValidSvgWithTwoPanels()
        {
            var trainer = NewTrainer();
            trainer.Run(3);

            var svg = LearningCurveSvg.Build(trainer.History);
            var doc = XDocument.Parse(svg);
            XNamespace ns = "http://www.w3.org/2000/svg";

            Assert.That(doc.Root.Name, Is.EqualTo(ns + "svg"));
            Assert.That(doc.Root.Elements(ns + "polyline").Count(), Is.EqualTo(2), "Ödül ve kazanma oranı çizgileri");
            Assert.That(doc.Root.Elements(ns + "circle").Count(), Is.EqualTo(3), "Her tur bir nokta");
            Assert.That(svg, Does.Not.Contain("NaN"));
            Assert.That(svg, Does.Contain("Büyücünün kazanma oranı"));

            // Boş veriyle de geçerli bir dosya.
            Assert.That(XDocument.Parse(LearningCurveSvg.Build(new List<EpisodeStats>())).Root.Name, Is.EqualTo(ns + "svg"));
        }

        [Test]
        public void ValidationKeepsTheBestModel()
        {
            var settings = Small();
            settings.ValidateEvery = 1;
            settings.ValidationBotSeeds = new[] { 1 };
            var trainer = new Pretrainer(Maps.All(), settings);
            trainer.Run(3);

            Assert.That(trainer.Validations.Count, Is.EqualTo(3));
            Assert.That(trainer.Validations.Select(v => v.Episode), Is.EqualTo(new[] { 1, 2, 3 }));
            foreach (var v in trainer.Validations)
                Assert.That(v.Rounds, Is.EqualTo(3 * 3 * 1), "3 harita × 3 başlangıç × 1 çarpan (oyundaki) × 1 bot");

            var best = trainer.BestValidation;
            foreach (var v in trainer.Validations)
                Assert.That(v.WinRate > best.WinRate || (v.WinRate == best.WinRate && v.AverageReward > best.AverageReward), Is.False,
                    "En iyi, en yüksek kazanma oranı (eşitlikte ödül).");

            // Kaydedilecek model en iyi sınavdaki ağ: aynı sınavı yeniden oynayınca aynı sonuç.
            var agent = new DqnAgent(new Random(5), Small().Dqn);
            agent.Load(trainer.BestModel);
            var again = Pretrainer.Evaluate(agent, Maps.All(), new[] { 1 }, null, null, settings.ValidationMultipliers, settings.ValidationEpsilon);
            Assert.That(again.WinRate, Is.EqualTo(best.WinRate));
            Assert.That(again.AverageReward, Is.EqualTo(best.AverageReward).Within(1e-4));

            Assert.That(trainer.Report(), Does.Contain("En iyi doğrulama"));
        }

        [Test]
        public void ValidationPlaysLikeTheGame()
        {
            var settings = new PretrainSettings();
            Assert.That(settings.ValidationEpsilon, Is.EqualTo(WizardBrain.EpsilonFor(Difficulty.Normal)), "Usta oyunda Orta'da oynuyor.");
            Assert.That(settings.ValidationMultipliers, Is.EqualTo(new[] { 1f }));

            // Rastgele aksiyonlar sınavın kendi seed'inden: ajanın durumundan bağımsız, aynı sonuç.
            var a = new DqnAgent(new Random(3), Small().Dqn);
            var b = new DqnAgent(new Random(99), Small().Dqn);
            b.Load(a.ToSaveData());
            var ra = Pretrainer.Evaluate(a, Maps.All(), new[] { 1 }, null, null, new[] { 1f }, 0.5f);
            var rb = Pretrainer.Evaluate(b, Maps.All(), new[] { 1 }, null, null, new[] { 1f }, 0.5f);
            Assert.That(ra.Rounds, Is.EqualTo(9));
            Assert.That(rb.WinRate, Is.EqualTo(ra.WinRate));
            Assert.That(rb.AverageReward, Is.EqualTo(ra.AverageReward).Within(1e-4));

            var greedy = Pretrainer.Evaluate(a, Maps.All(), new[] { 1 }, null, null, new[] { 1f });
            Assert.That(greedy.AverageReward, Is.Not.EqualTo(ra.AverageReward), "Epsilon sınavı değiştiriyor.");
        }

        [Test]
        public void WithoutValidationTheLastModelIsSaved()
        {
            var settings = Small();
            settings.ValidateEvery = 0;
            var trainer = new Pretrainer(Maps.All(), settings);
            trainer.Run(2);

            Assert.That(trainer.Validations, Is.Empty);
            Assert.That(trainer.BestValidation, Is.Null);
            Assert.That(trainer.BestModel.parameters, Is.EqualTo(trainer.Agent.Online.Parameters));
        }

        [Test]
        public void EvaluationDoesNotTrain()
        {
            var agent = new DqnAgent(new Random(1), Small().Dqn);
            var before = (float[])agent.Online.Parameters.Clone();

            var result = Pretrainer.Evaluate(agent, Maps.All(), new[] { 1, 2 });

            Assert.That(result.Rounds, Is.EqualTo(54));
            Assert.That(result.WinRate, Is.InRange(0f, 1f));
            Assert.That(agent.Online.Parameters, Is.EqualTo(before));
            Assert.That(agent.TotalSteps, Is.EqualTo(0));
            Assert.That(agent.Episodes, Is.EqualTo(0));
        }

        [Test]
        public void ValidationLogAndCurve()
        {
            var validations = new List<ValidationResult>
            {
                new ValidationResult { Episode = 100, WinRate = 0.25f, AverageReward = -3.5f, Rounds = 54 },
                new ValidationResult { Episode = 200, WinRate = 0.5f, AverageReward = 1f, Rounds = 54 },
            };
            Assert.That(PretrainLog.BuildValidation(validations),
                Is.EqualTo("episode,win_rate,average_reward,rounds\n100,0.250,-3.500,54\n200,0.500,1.000,54\n"));

            var trainer = NewTrainer();
            trainer.Run(3);
            var doc = XDocument.Parse(LearningCurveSvg.Build(trainer.History, validations));
            XNamespace ns = "http://www.w3.org/2000/svg";
            Assert.That(doc.Root.Elements(ns + "polyline").Count(), Is.EqualTo(3), "Ödül, eğitim ve doğrulama çizgileri");
            Assert.That(doc.Root.ToString(), Does.Contain("en iyi doğrulama %50 (tur 200"));
        }

        [Test]
        public void PretrainingUsesALargeBufferAndDoubleDqn()
        {
            var settings = new PretrainSettings();
            Assert.That(settings.Dqn.BufferCapacity, Is.EqualTo(100000));
            Assert.That(settings.Dqn.DoubleDqn, Is.True);
            Assert.That(new DqnSettings().BufferCapacity, Is.EqualTo(10000), "Oyundaki Çırak küçük bellekle.");
        }

        [Test]
        public void InvalidSetupIsRejected()
        {
            Assert.Throws<ArgumentException>(() => new Pretrainer(new List<MapData>()));
            Assert.Throws<ArgumentException>(() => new Pretrainer(Maps.All(), new PretrainSettings { CooldownMultipliers = new float[0] }));
            Assert.Throws<ArgumentOutOfRangeException>(() => NewTrainer().Run(-1));
        }
    }
}
