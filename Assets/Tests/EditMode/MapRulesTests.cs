using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class MapRulesTests
    {
        static void AssertHasError(List<string> errors, string part)
        {
            Assert.That(errors.Exists(e => e.Contains(part)), Is.True,
                "'" + part + "' içeren hata bekleniyordu. Bulunanlar:\n" + string.Join("\n", errors));
        }

        [Test]
        public void TestMapFollowsTheRules()
        {
            var errors = MapRules.Validate(TestMaps.FourExits(), size: 9);
            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        [Test]
        public void WrongSizeIsReported()
        {
            var errors = MapRules.Validate(TestMaps.FourExits()); // 9x9, beklenen 25x25
            AssertHasError(errors, "Boyut");
        }

        [Test]
        public void FrontWithSideCorridorIsRejected()
        {
            // Sol çıkışın ön karesi (1,2) yukarıya da açılıyor: 3 geçilebilir komşu.
            var map = MapData.Parse(0, "t",
                "#####",
                "#...#",
                "E.S.E",
                "##.##",
                "##E##");
            var errors = MapRules.Validate(map, size: 5, exitCount: 3);
            AssertHasError(errors, "ön karesi");
        }

        [Test]
        public void FloorOnBorderIsRejected()
        {
            var map = MapData.Parse(0, "t",
                "##E##",
                "##.##",
                "#.S..",
                "#...#",
                "#####");
            var errors = MapRules.Validate(map, size: 5, exitCount: 1);
            AssertHasError(errors, "Kenarda");
        }

        [Test]
        public void UnreachableFloorIsRejected()
        {
            // (3,1) duvarla çevrili.
            var map = MapData.Parse(0, "t",
                "##E##",
                "##.##",
                "##S##",
                "###.#",
                "#####");
            var errors = MapRules.Validate(map, size: 5, exitCount: 1);
            AssertHasError(errors, "Ulaşılamayan");
        }

        [Test]
        public void MissingSpawnIsRejected()
        {
            var map = MapData.Parse(0, "t",
                "##E##",
                "##.##",
                "#...#",
                "#...#",
                "#####");
            var errors = MapRules.Validate(map, size: 5, exitCount: 1);
            AssertHasError(errors, "Başlangıç");
        }
    }
}
