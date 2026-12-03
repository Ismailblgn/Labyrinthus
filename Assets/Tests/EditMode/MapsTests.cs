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
            // 15x15'te kaçış 15–20 kare (~5 sn) sürüyordu ve büyücü 1–2 duvar koyabiliyordu. İlk 25x25 haritalarda 60+ kareydi
            // ama büyücü her kapıyı kapatabiliyordu. Yeni haritalarda (ortada meydan, %20 döngü) en az 23 kare (~6 sn) istiyoruz.
            foreach (var map in Maps.All())
            {
                var field = new DistanceField(map.Width, map.Height);
                foreach (var spawn in map.Spawns)
                {
                    field.Compute(spawn, map.IsWall);
                    int shortest = int.MaxValue;
                    foreach (var exit in map.Exits)
                        if (field[exit] < shortest) shortest = field[exit];
                    Assert.That(shortest, Is.GreaterThanOrEqualTo(23), map.Name + " " + spawn);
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
                new[] { 31, 43, 27, 27 }, // (11,17): sağ ve alt eşit
                new[] { 37, 37, 33, 31 }, // (7,15): dört çıkış da 31–37
                new[] { 45, 29, 35, 27 }, // (7,7): alt, sonra sol
            };
            Assert.That(map.Spawns, Is.EqualTo(new[] { new Int2(11, 17), new Int2(7, 15), new Int2(7, 7) }));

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
            Assert.That(map.Spawns, Is.EqualTo(new[] { new Int2(13, 13), new Int2(17, 11), new Int2(11, 7) }));
            AssertEscapeDistances(map, new[]
            {
                new[] { 25, 25, 33, 29 }, // üst ve sol eşit
                new[] { 29, 31, 27, 31 },
                new[] { 29, 25, 25, 25 }, // üç çıkış eşit
            });
        }

        [Test]
        public void Map3EscapeDistances()
        {
            var map = Maps.Map3();
            Assert.That(map.Spawns, Is.EqualTo(new[] { new Int2(11, 17), new Int2(17, 13), new Int2(9, 7) }));
            AssertEscapeDistances(map, new[]
            {
                new[] { 23, 23, 39, 35 }, // üst ve sol eşit
                new[] { 29, 29, 49, 37 },
                new[] { 31, 23, 43, 23 }, // sol ve alt eşit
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
