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
        public void EveryMapHasTheSameExitPositions()
        {
            // Büyücünün "Duvar 1–4" aksiyonları çıkışların sırasıyla eşleşiyor; her haritada aynı yerde olmalılar.
            var expected = Maps.Map1();
            foreach (var map in Maps.All())
            {
                Assert.That(map.Exits, Is.EqualTo(expected.Exits), map.Name);
                Assert.That(map.ExitFronts, Is.EqualTo(expected.ExitFronts), map.Name);
                Assert.That(map.Spawns.Count, Is.EqualTo(3), map.Name);
            }
        }

        [Test]
        public void Map2EscapeDistances()
        {
            var map = Maps.Map2();
            Assert.That(map.Spawns, Is.EqualTo(new[] { new Int2(15, 17), new Int2(11, 11), new Int2(15, 9) }));
            AssertEscapeDistances(map, new[]
            {
                new[] { 79, 91, 123, 139 },
                new[] { 73, 85, 117, 133 },
                new[] { 67, 79, 111, 127 }, // en yakın üst, sonra sol
            });
        }

        [Test]
        public void Map3EscapeDistances()
        {
            var map = Maps.Map3();
            Assert.That(map.Spawns, Is.EqualTo(new[] { new Int2(11, 13), new Int2(17, 11), new Int2(13, 9) }));
            AssertEscapeDistances(map, new[]
            {
                new[] { 123, 147, 99, 71 },
                new[] { 131, 155, 107, 79 },
                new[] { 125, 149, 101, 73 }, // en yakın alt, sonra sağ
            });
        }

        [Test]
        public void ThereAreAsManyMapsAsTheModelExpects()
        {
            // Modelin girdisinde harita kimliği one-hot (ObservationBuilder.MapCount); harita sayısı onunla aynı olmalı.
            Assert.That(Maps.All().Count, Is.EqualTo(ObservationBuilder.MapCount));
        }

        static void AssertEscapeDistances(MapData map, int[][] expected)
        {
            var field = new DistanceField(map.Width, map.Height);
            for (int s = 0; s < map.Spawns.Count; s++)
            {
                field.Compute(map.Spawns[s], map.IsWall);
                for (int e = 0; e < map.Exits.Count; e++)
                    Assert.That(field[map.Exits[e]], Is.EqualTo(expected[s][e]), map.Name + " spawn " + map.Spawns[s] + ", çıkış " + e);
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
