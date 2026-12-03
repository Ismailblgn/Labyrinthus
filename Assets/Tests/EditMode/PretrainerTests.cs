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
        public void InvalidSetupIsRejected()
        {
            Assert.Throws<ArgumentException>(() => new Pretrainer(new List<MapData>()));
            Assert.Throws<ArgumentException>(() => new Pretrainer(Maps.All(), new PretrainSettings { CooldownMultipliers = new float[0] }));
            Assert.Throws<ArgumentOutOfRangeException>(() => NewTrainer().Run(-1));
        }
    }
}
