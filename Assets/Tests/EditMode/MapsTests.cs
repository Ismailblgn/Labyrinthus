using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class MapsTests
    {
        [Test]
        public void AllGameMapsFollowTheRules()
        {
            foreach (var map in Maps.All())
            {
                var errors = MapRules.Validate(map);
                Assert.That(errors, Is.Empty, map.Name + ":\n" + string.Join("\n", errors));
            }
        }

        [Test]
        public void MapIdsMatchTheirOrder()
        {
            var all = Maps.All();
            for (int i = 0; i < all.Count; i++)
                Assert.That(all[i].Id, Is.EqualTo(i), all[i].Name);
        }

        [Test]
        public void Map1ExitsAreTopLeftRightBottom()
        {
            var map = Maps.Map1();
            Assert.That(map.Exits, Is.EqualTo(new[] { new Int2(11, 24), new Int2(0, 13), new Int2(24, 11), new Int2(13, 0) }));
            Assert.That(map.ExitFronts, Is.EqualTo(new[] { new Int2(11, 23), new Int2(1, 13), new Int2(23, 11), new Int2(13, 1) }));
            Assert.That(map.Spawns.Count, Is.EqualTo(3));
        }

        [Test]
        public void EveryMapHasLongEnoughEscapes()
        {
            // 15x15'te kaçış ~5 sn sürüyordu ve büyücü 1–2 duvar koyabiliyordu. En az 60 kare (~15 sn) istiyoruz.
            foreach (var map in Maps.All())
            {
                var field = new DistanceField(map.Width, map.Height);
                foreach (var spawn in map.Spawns)
                {
                    field.Compute(spawn, map.IsWall);
                    int shortest = int.MaxValue;
                    foreach (var exit in map.Exits)
                        if (field[exit] < shortest) shortest = field[exit];
                    Assert.That(shortest, Is.GreaterThanOrEqualTo(60), map.Name + " " + spawn);
                }
            }
        }

        [Test]
        public void Map1EscapeDistances()
        {
            // Başlangıç noktaları okuma sırasıyla; mesafeler üst, sol, sağ, alt çıkışa.
            var map = Maps.Map1();
            var expected = new[]
            {
                new[] { 73, 73, 97, 65 }, // (11,15): alt çıkış belirgin şekilde yakın
                new[] { 67, 67, 91, 67 }, // (7,13): üç çıkış eşit uzaklıkta
                new[] { 61, 61, 85, 73 }, // (9,9): üst ve sol eşit
            };
            Assert.That(map.Spawns, Is.EqualTo(new[] { new Int2(11, 15), new Int2(7, 13), new Int2(9, 9) }));

            var field = new DistanceField(map.Width, map.Height);
            for (int s = 0; s < map.Spawns.Count; s++)
            {
                field.Compute(map.Spawns[s], map.IsWall);
                for (int e = 0; e < map.Exits.Count; e++)
                    Assert.That(field[map.Exits[e]], Is.EqualTo(expected[s][e]), "spawn " + map.Spawns[s] + ", çıkış " + e);
            }
        }

        [Test]
        public void SimStartsOnMap1()
        {
            var map = Maps.Map1();
            var sim = new Sim(map, new SimConfig(), new System.Random(1));
            Assert.That(map.Spawns, Does.Contain(sim.PlayerTile));
            Assert.That(sim.Outcome, Is.EqualTo(Outcome.Running));
        }
    }
}
