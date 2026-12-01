using System.Collections.Generic;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Oyundaki haritalar. Hepsi MapRules kurallarına uyuyor (MapsTests).
    /// Haritalar Prototipten Öğrenilenler bölüm 11'deki üreticiyle bir kez üretilip buraya yapıştırıldı.
    /// </summary>
    public static class Maps
    {
        /// <summary>
        /// Harita 1: seed 37, %5 döngü. Çıkışlar okuma sırasıyla: üst (11,24), sol (0,13), sağ (24,11), alt (13,0).
        /// Başlangıç noktalarından en kısa kaçış 61–67 kare (~16 sn).
        /// </summary>
        public static readonly string[] Map1Rows =
        {
            "###########E#############",
            "#.......#...#.......#...#",
            "#.###.#.#.#######.#.#.###",
            "#.#...#.#.........#.#...#",
            "#.#.###.#.#########.###.#",
            "#.#.#.....#.......#.....#",
            "#.#.#######.#####.#####.#",
            "#.#.....#.....#...#...#.#",
            "#.#####.#.#####.###.#.#.#",
            "#.#.....#..S#...#...#.#.#",
            "#.#.#.###.#.#.###.###.#.#",
            "E.#.#.#S....#...#.#.#.#.#",
            "###.###.#######.#.#.#.#.#",
            "#.....#...#...#.......#.E",
            "#.###.###.###.#.#####.###",
            "#...#...#S#.#.#.#.#.....#",
            "#.#.#.#.#.#.#.#.#.#.###.#",
            "#.#.#.#.#...#.#...#...#.#",
            "#.#.#.#####.#.###.###.#.#",
            "#.#.#.....#.#.#.....#.#.#",
            "#.#.#####.#.#.#######.#.#",
            "#.#.........#...#...#...#",
            "#.###.#.#####.#.#.#.#.#.#",
            "#.....#.....#.#...#...#.#",
            "#############E###########",
        };

        public static MapData Map1() => MapData.Parse(0, "Harita 1", Map1Rows);

        /// <summary>Oyunda kullanılan bütün haritalar. Harita kimliği (Id) listedeki sırayla aynı.</summary>
        public static IReadOnlyList<MapData> All() => new[] { Map1() };
    }
}
