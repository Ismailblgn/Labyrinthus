using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class DistanceFieldTests
    {
        static DistanceField FieldFor(MapData map, Int2 source) =>
            DistanceField.Compute(map.Width, map.Height, source, map.IsWall);

        [Test]
        public void StraightCorridor()
        {
            var map = MapData.Parse(0, "t",
                "#######",
                "#.....#",
                "#######");
            var field = FieldFor(map, new Int2(1, 1));
            for (int x = 1; x <= 5; x++) Assert.That(field[new Int2(x, 1)], Is.EqualTo(x - 1));
            Assert.That(field.MaxDistance, Is.EqualTo(4));
        }

        [Test]
        public void GoesAroundWalls()
        {
            // (1,3)'ten (3,3)'e: aradaki duvar yüzünden aşağıdan dolaşmak gerekiyor.
            var map = MapData.Parse(0, "t",
                "#####",
                "#.#.#", // y = 3
                "#.#.#", // y = 2
                "#...#", // y = 1
                "#####");
            var field = FieldFor(map, new Int2(1, 3));
            Assert.That(Int2.Manhattan(new Int2(1, 3), new Int2(3, 3)), Is.EqualTo(2));
            Assert.That(field[new Int2(3, 3)], Is.EqualTo(6));
            Assert.That(field[new Int2(2, 3)], Is.EqualTo(DistanceField.Unreachable)); // duvar
        }

        [Test]
        public void BlockedSourceMakesEverythingUnreachable()
        {
            var map = TestMaps.FourExits();
            var field = FieldFor(map, new Int2(0, 0)); // duvar
            Assert.That(field.IsReachable(TestMaps.FourExitsSpawn), Is.False);
            Assert.That(field.IsReachable(new Int2(0, 0)), Is.False);
            Assert.That(field.MaxDistance, Is.EqualTo(0));
        }

        [Test]
        public void EnclosedAreaIsUnreachable()
        {
            var map = MapData.Parse(0, "t",
                "#######",
                "#..#..#",
                "#######");
            var field = FieldFor(map, new Int2(1, 1));
            Assert.That(field[new Int2(2, 1)], Is.EqualTo(1));
            Assert.That(field.IsReachable(new Int2(4, 1)), Is.False);
            Assert.That(field.IsReachable(new Int2(5, 1)), Is.False);
        }

        [Test]
        public void OutsideTheMapIsUnreachable()
        {
            var map = TestMaps.Open(5, 5);
            var field = FieldFor(map, new Int2(0, 0));
            Assert.That(field[new Int2(-1, 0)], Is.EqualTo(DistanceField.Unreachable));
            Assert.That(field[new Int2(0, 5)], Is.EqualTo(DistanceField.Unreachable));
            Assert.That(field[new Int2(4, 4)], Is.EqualTo(8));
        }

        [Test]
        public void DistancesToExitsOnTestMap()
        {
            var map = TestMaps.FourExits();
            var field = FieldFor(map, TestMaps.FourExitsSpawn);
            foreach (var exit in map.Exits) Assert.That(field[exit], Is.EqualTo(4));
        }

        [Test]
        public void RecomputeReusesTheFieldAndResetsOldValues()
        {
            var map = MapData.Parse(0, "t",
                "#######",
                "#.....#",
                "#######");
            var field = FieldFor(map, new Int2(1, 1));
            Assert.That(field[new Int2(5, 1)], Is.EqualTo(4));

            // Ortadaki kare artık kapalı: sağ taraf ulaşılamaz olmalı, eski değer kalmamalı.
            var blocked = new Int2(3, 1);
            field.Compute(new Int2(1, 1), p => map.IsWall(p) || p == blocked);
            Assert.That(field.Source, Is.EqualTo(new Int2(1, 1)));
            Assert.That(field.IsReachable(new Int2(5, 1)), Is.False);
            Assert.That(field.MaxDistance, Is.EqualTo(1));
        }

        [Test]
        public void TilesAtDistance()
        {
            var field = FieldFor(TestMaps.Open(5, 5), new Int2(2, 2));
            Assert.That(field.TilesAtDistance(0), Is.EqualTo(new[] { new Int2(2, 2) }));
            Assert.That(field.TilesAtDistance(1).Count, Is.EqualTo(4));
            Assert.That(field.TilesAtDistance(2).Count, Is.EqualTo(8));
            foreach (var t in field.TilesAtDistance(3)) Assert.That(Int2.Manhattan(t, new Int2(2, 2)), Is.EqualTo(3));
            Assert.That(field.TilesAtDistance(9), Is.Empty);
            Assert.That(field.TilesAtDistance(-1), Is.Empty);
        }

        [Test]
        public void StepTowardFollowsTheShortestPathToTheSource()
        {
            var map = MapData.Parse(0, "t",
                "#####",
                "#.#.#",
                "#.#.#",
                "#...#",
                "#####");
            var target = new Int2(1, 3);
            var field = FieldFor(map, target);

            var p = new Int2(3, 3);
            int steps = 0;
            while (field.TryStepToward(p, out var next))
            {
                Assert.That(Int2.Manhattan(p, next), Is.EqualTo(1));
                Assert.That(map.IsWall(next), Is.False);
                Assert.That(field[next], Is.EqualTo(field[p] - 1));
                p = next;
                steps++;
            }
            Assert.That(p, Is.EqualTo(target));
            Assert.That(steps, Is.EqualTo(6));
        }

        [Test]
        public void StepTowardFailsAtSourceAndWhenUnreachable()
        {
            var map = MapData.Parse(0, "t",
                "#######",
                "#..#..#",
                "#######");
            var field = FieldFor(map, new Int2(1, 1));
            Assert.That(field.TryStepToward(new Int2(1, 1), out _), Is.False);
            Assert.That(field.TryStepToward(new Int2(5, 1), out _), Is.False);
        }

        [Test]
        public void StepTowardBreaksTiesInNeighborOrder()
        {
            // (3,3)'ten (2,2)'ye: aşağı ve sol eşit; sıra yukarı, aşağı, sol, sağ → aşağı.
            var field = FieldFor(TestMaps.Open(5, 5), new Int2(2, 2));
            Assert.That(field.TryStepToward(new Int2(3, 3), out var next), Is.True);
            Assert.That(next, Is.EqualTo(new Int2(3, 2)));
        }
    }
}
