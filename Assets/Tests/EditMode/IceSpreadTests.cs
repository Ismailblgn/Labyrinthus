using System.Linq;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class IceSpreadTests
    {
        [Test]
        public void RadiusTwoInOpenAreaIsThirteenTiles()
        {
            var map = TestMaps.Open(9, 9);
            var center = new Int2(4, 4);
            var tiles = IceSpread.GetIceTiles(center, 2, map.IsWall);

            Assert.That(tiles.Count, Is.EqualTo(13));
            Assert.That(tiles[0], Is.EqualTo((center, 0)));
            Assert.That(tiles.Count(t => t.step == 1), Is.EqualTo(4));
            Assert.That(tiles.Count(t => t.step == 2), Is.EqualTo(8));
            Assert.That(tiles.Select(t => t.tile).Distinct().Count(), Is.EqualTo(13));
            foreach (var (tile, _) in tiles) Assert.That((tile - center).SqrMagnitude, Is.LessThanOrEqualTo(4));
        }

        [Test]
        public void StepsAreNonDecreasing()
        {
            var tiles = IceSpread.GetIceTiles(new Int2(4, 4), 2, TestMaps.Open(9, 9).IsWall);
            for (int i = 1; i < tiles.Count; i++)
                Assert.That(tiles[i].step, Is.GreaterThanOrEqualTo(tiles[i - 1].step));
        }

        [Test]
        public void DoesNotPassBehindAWall()
        {
            // x = 4'te boydan boya duvar. Merkez (3,3); duvarın sağı yarıçap içinde olsa da buzlanmamalı.
            var map = MapData.Parse(0, "t",
                "....#....",
                "....#....",
                "....#....",
                "....#....",
                "....#....",
                "....#....",
                "....#....");
            var tiles = IceSpread.GetIceTiles(new Int2(3, 3), 2, map.IsWall);
            Assert.That(tiles, Is.Not.Empty);
            foreach (var (tile, _) in tiles) Assert.That(tile.X, Is.LessThan(4));
        }

        [Test]
        public void DoesNotPassBehindAWizardWall()
        {
            // Büyücünün duvarı haritada değil, isBlocked üzerinden geliyor (Sim.IsBlocked gibi).
            var map = MapData.Parse(0, "t",
                "#######",
                "#.....#",
                "#######");
            var wizardWall = new Int2(3, 1);
            var tiles = IceSpread.GetIceTiles(new Int2(2, 1), 2, p => map.IsWall(p) || p == wizardWall);
            Assert.That(tiles.Select(t => t.tile), Is.EquivalentTo(new[] { new Int2(2, 1), new Int2(1, 1) }));
        }

        [Test]
        public void BlockedCenterGivesNothing()
        {
            var map = TestMaps.FourExits();
            Assert.That(IceSpread.GetIceTiles(new Int2(0, 0), 2, map.IsWall), Is.Empty);
        }

        [Test]
        public void StaysInsideTheMap()
        {
            var map = TestMaps.Open(9, 9);
            var tiles = IceSpread.GetIceTiles(new Int2(0, 0), 2, map.IsWall);
            Assert.That(tiles.Count, Is.EqualTo(6)); // (0,0), (1,0), (0,1), (2,0), (1,1), (0,2)
            foreach (var (tile, _) in tiles) Assert.That(map.InBounds(tile), Is.True);
        }

        [Test]
        public void ZeroRadiusIsOnlyTheCenter()
        {
            var tiles = IceSpread.GetIceTiles(new Int2(4, 4), 0, TestMaps.Open(9, 9).IsWall);
            Assert.That(tiles, Is.EqualTo(new[] { (new Int2(4, 4), 0) }));
        }

        [Test]
        public void OpenAreaShapeIsADiamond()
        {
            // Adım sınırı (en fazla radius adım) daire kontrolünden önce devreye giriyor;
            // açık alanda sonuç |dx| + |dy| ≤ radius olan kareler.
            var center = new Int2(5, 5);
            var tiles = IceSpread.GetIceTiles(center, 3, TestMaps.Open(11, 11).IsWall).Select(t => t.tile).ToList();
            Assert.That(tiles.Count, Is.EqualTo(25));
            foreach (var t in tiles) Assert.That(Int2.Manhattan(t, center), Is.LessThanOrEqualTo(3));
            Assert.That(tiles, Does.Contain(center + new Int2(3, 0)));
            Assert.That(tiles, Does.Contain(center + new Int2(2, 1)));
            Assert.That(tiles, Does.Not.Contain(center + new Int2(2, 2)));
        }
    }
}
