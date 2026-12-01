using System;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class MapDataTests
    {
        [Test]
        public void FirstRowIsTop()
        {
            var map = MapData.Parse(0, "t",
                "#E#",
                "#.#",
                "#S#");
            Assert.That(map.Width, Is.EqualTo(3));
            Assert.That(map.Height, Is.EqualTo(3));
            Assert.That(map.Exits, Is.EqualTo(new[] { new Int2(1, 2) }));
            Assert.That(map.Spawns, Is.EqualTo(new[] { new Int2(1, 0) }));
        }

        [Test]
        public void ExitsAreInReadingOrderWithFronts()
        {
            var map = TestMaps.FourExits();
            Assert.That(map.Exits, Is.EqualTo(new[] { new Int2(4, 8), new Int2(0, 4), new Int2(8, 4), new Int2(4, 0) }));
            Assert.That(map.ExitFronts, Is.EqualTo(new[] { new Int2(4, 7), new Int2(1, 4), new Int2(7, 4), new Int2(4, 1) }));
            for (int i = 0; i < map.Exits.Count; i++)
                Assert.That(map.ExitIndexAt(map.Exits[i]), Is.EqualTo(i));
            Assert.That(map.ExitIndexAt(new Int2(4, 4)), Is.EqualTo(-1));
        }

        [Test]
        public void SpawnsAndExitsAreWalkable()
        {
            var map = TestMaps.FourExits();
            Assert.That(map.Spawns, Is.EqualTo(new[] { TestMaps.FourExitsSpawn }));
            Assert.That(map.IsWalkable(TestMaps.FourExitsSpawn), Is.True);
            foreach (var e in map.Exits) Assert.That(map.IsWalkable(e), Is.True);
            Assert.That(map.IsWall(new Int2(0, 0)), Is.True);
        }

        [Test]
        public void OutsideTheMapIsWall()
        {
            var map = TestMaps.FourExits();
            Assert.That(map.IsWall(new Int2(-1, 4)), Is.True);
            Assert.That(map.IsWall(new Int2(9, 4)), Is.True);
            Assert.That(map.IsWall(new Int2(4, 9)), Is.True);
            Assert.That(map.IsExit(new Int2(-1, 4)), Is.False);
            Assert.That(map.InBounds(new Int2(8, 8)), Is.True);
            Assert.That(map.InBounds(new Int2(9, 8)), Is.False);
        }

        [Test]
        public void RejectsUnequalRows()
        {
            Assert.Throws<FormatException>(() => MapData.Parse(0, "t", "###", "##"));
        }

        [Test]
        public void RejectsUnknownCharacters()
        {
            Assert.Throws<FormatException>(() => MapData.Parse(0, "t", "#E#", "#x#", "###"));
        }

        [Test]
        public void RejectsExitWithoutExactlyOneWalkableNeighbor()
        {
            // Çıkışın iki geçilebilir komşusu var.
            Assert.Throws<FormatException>(() => MapData.Parse(0, "t",
                "#####",
                "#.E.#",
                "#####"));
            // Çıkışın hiç geçilebilir komşusu yok.
            Assert.Throws<FormatException>(() => MapData.Parse(0, "t",
                "#E#",
                "###",
                "#S#"));
        }
    }
}
