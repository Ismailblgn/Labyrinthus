using System;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class WizardSessionTests
    {
        static DqnSettings SmallSettings() => new DqnSettings { WarmUp = 32, BatchSize = 8, TargetUpdateInterval = 50 };

        static Sim NewSim(float roundTime = 180f) =>
            new Sim(TestMaps.FourExits(), new SimConfig { RoundTime = roundTime }, TestMaps.FourExitsSpawn, new Random(1));

        static void Play(WizardSession session, Sim sim, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                sim.Step(sim.Config.StepDt, Direction.None);
                session.AfterStep(sim);
            }
        }

        [Test]
        public void ApprenticeLearnsAndReportsEachRoundOnce()
        {
            var session = new WizardSession(WizardMode.Apprentice, Difficulty.Normal, null, new Random(1), SmallSettings());
            int completed = 0;
            session.RoundCompleted += () => completed++;

            Assert.That(session.IsTraining, Is.True);
            Assert.That(session.LoadedFromSave, Is.False);
            Assert.That(session.Brain, Is.Null);

            var sim = NewSim(roundTime: 2f);
            Play(session, sim, 60); // tur 2 sn'de bitiyor, sonra da adım atılmaya devam ediliyor
            Assert.That(sim.IsOver, Is.True);
            Assert.That(session.Brain.RoundFinished, Is.True);
            Assert.That(completed, Is.EqualTo(1), "Tur sonu bir kez bildirilmeli.");
            Assert.That(session.Agent.Episodes, Is.EqualTo(1));
            Assert.That(session.Agent.TotalSteps, Is.EqualTo(4), "Kararlar 0,05 / 0,55 / 1,05 / 1,55 sn; son deneyim tur sonunda.");
            Assert.That(session.Brain.Epsilon, Is.EqualTo(session.Agent.TrainingEpsilon));
        }

        [Test]
        public void NewSimStartsANewRoundWithTheSameAgent()
        {
            var session = new WizardSession(WizardMode.Apprentice, Difficulty.Normal, null, new Random(1), SmallSettings());
            int completed = 0;
            session.RoundCompleted += () => completed++;

            Play(session, NewSim(roundTime: 1f), 25);
            var firstBrain = session.Brain;
            var agent = session.Agent;

            Play(session, NewSim(roundTime: 1f), 25);
            Assert.That(session.Brain, Is.Not.SameAs(firstBrain));
            Assert.That(session.Agent, Is.SameAs(agent));
            Assert.That(completed, Is.EqualTo(2));
            Assert.That(agent.Episodes, Is.EqualTo(2));
        }

        [Test]
        public void SavedModelIsLoadedAndCountersContinue()
        {
            var first = new WizardSession(WizardMode.Apprentice, Difficulty.Normal, null, new Random(1), SmallSettings());
            Play(first, NewSim(roundTime: 1f), 25);
            var saved = first.ToSaveData();

            var second = new WizardSession(WizardMode.Apprentice, Difficulty.Normal, saved, new Random(2), SmallSettings());
            Assert.That(second.LoadedFromSave, Is.True);
            Assert.That(second.LoadError, Is.Null);
            Assert.That(second.Agent.Episodes, Is.EqualTo(1), "Tur sayısı kayıtla korunuyor.");
            Assert.That(second.Agent.TotalSteps, Is.EqualTo(first.Agent.TotalSteps));
            Assert.That(second.Agent.Online.Parameters, Is.EqualTo(first.Agent.Online.Parameters));
        }

        [Test]
        public void BrokenSaveFallsBackToAFreshNetwork()
        {
            var broken = new WizardSession(WizardMode.Apprentice, Difficulty.Normal, null, new Random(1)).ToSaveData();
            broken.layerSizes = new[] { 35, 32, 8 };

            var session = new WizardSession(WizardMode.Apprentice, Difficulty.Normal, broken, new Random(1));
            Assert.That(session.LoadedFromSave, Is.False);
            Assert.That(session.LoadError, Is.Not.Null);
            Assert.That(session.Agent.TotalSteps, Is.EqualTo(0));
        }

        [Test]
        public void MasterPlaysWithTheDifficultyEpsilonAndDoesNotLearn()
        {
            var trained = new WizardSession(WizardMode.Apprentice, Difficulty.Normal, null, new Random(1), SmallSettings());
            Play(trained, NewSim(roundTime: 1f), 25);
            var saved = trained.ToSaveData();

            var master = new WizardSession(WizardMode.Master, Difficulty.Easy, saved, new Random(2), SmallSettings());
            int completed = 0;
            master.RoundCompleted += () => completed++;
            var before = (float[])master.Agent.Online.Parameters.Clone();

            Assert.That(master.IsTraining, Is.False);
            Play(master, NewSim(roundTime: 3f), 70);

            Assert.That(master.Brain.Epsilon, Is.EqualTo(0.3f));
            Assert.That(master.Brain.Decisions, Is.GreaterThan(1));
            Assert.That(master.Agent.Online.Parameters, Is.EqualTo(before));
            Assert.That(master.Agent.Episodes, Is.EqualTo(1), "Tur sayısı ilerlemiyor (kayıttaki gibi).");
            Assert.That(completed, Is.EqualTo(1), "Tur sonu yine bildiriliyor; kaydedip kaydetmemek oyun tarafının işi.");
        }
    }
}
