using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class PlayerTests
    {
        // TestMaps.FourExits: oyuncu (4,4); sağ çıkış (8,4) sıra 2; (1,4)'ün üstü duvar.
        static Sim NewSim(SimConfig config = null, Int2? spawn = null) =>
            new Sim(TestMaps.FourExits(), config ?? new SimConfig(), spawn ?? TestMaps.FourExitsSpawn);

        static void Hold(Sim sim, Direction dir, int steps, bool sword = false)
        {
            for (int i = 0; i < steps; i++) sim.Step(sim.Config.StepDt, dir, sword);
        }

        // ---------------------------------------------------------------- Süre

        [Test]
        public void TimeRunsOut()
        {
            var sim = NewSim(new SimConfig { RoundTime = 1f });

            Hold(sim, Direction.None, 19);
            Assert.That(sim.Outcome, Is.EqualTo(Outcome.Running));
            Assert.That(sim.TimeLeft, Is.EqualTo(0.05f).Within(1e-3f));

            Hold(sim, Direction.None, 1);
            Assert.That(sim.Outcome, Is.EqualTo(Outcome.TimeUp));
            Assert.That(sim.TimeLeft, Is.EqualTo(0f));
            Assert.That(sim.ElapsedTime, Is.EqualTo(1f).Within(1e-3f));
        }
    }
}
