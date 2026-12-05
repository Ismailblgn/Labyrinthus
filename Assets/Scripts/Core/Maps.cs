using System.Collections.Generic;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Oyundaki haritalar. Hepsi MapRules kurallarına uyuyor (MapsTests).
    ///
    /// Gün 4'te yeniden üretildi: ilk haritalar (%5 döngü) neredeyse ağaç yapısındaydı, kaçış 61–79 kareydi ve çıkışların
    /// yolları en baştan ayrılıyordu; büyücü oyuncunun yöneldiği kapıyı her seferinde kapatabiliyordu. Yeni üretici:
    /// recursive backtracker + ortada 5x5 açık meydan + %20 döngü. Ortadaki meydan geç karar noktası, döngüler alternatif yol,
    /// çıkmaz sokak az. Çıkışlar ve ön kareleri eskisiyle aynı yerde (büyücünün "Duvar 1–4" aksiyonları bunlara bağlı):
    /// okuma sırasıyla üst (11,24), sol (0,13), sağ (24,11), alt (13,0).
    /// 2000 seed denenip puanlandı (kaçış ~45'e yakın, başlangıçlar dengeli, en yakın iki çıkış yakın, az çıkmaz);
    /// birbirine benzemeyen adaylar arasından üçü görsel olarak seçildi.
    /// </summary>
    public static class Maps
    {
        /// <summary>Harita 1: seed 187. Başlangıç noktalarından en kısa kaçış 27–31 kare, 6 çıkmaz uç.</summary>
        public static readonly string[] Map1Rows =
        {
            "###########E#############",
            "#.....#.....#.#.......#.#",
            "#.#.#.#.#.###.#.#.###.#.#",
            "#...#...#.......#...#...#",
            "#.###.#.###.#.#####.#####",
            "#.#.......#...#...#.....#",
            "#.#.###########.#.#.#.#.#",
            "#.#...#....S........#...#",
            "#.###.#.#.#.#####.#.#.###",
            "#.....#S#.#.....#.......#",
            "###.#.#.#......##.#.###.#",
            "E.....#.#...........#...#",
            "#####.#.##......#.#.#.###",
            "#...#.#.#.......#...#.#.E",
            "#.###.#.#.......#####.#.#",
            "#.....#...#...#.#...#...#",
            "#.#####.###.###.#.#.#.#.#",
            "#.#...#S#...#...#.#.....#",
            "#.#.#.#.#.#.#.###.###.#.#",
            "#...#...#.#.........#...#",
            "###.#####.#######.#.#####",
            "#.........#.....#.......#",
            "#.###.###.#.#.#.#######.#",
            "#...#.......#.#.........#",
            "#############E###########",
        };

        public static MapData Map1() => MapData.Parse(0, "Harita 1", Map1Rows);

        /// <summary>Harita 2: seed 1384. Başlangıç noktalarından en kısa kaçış 25–27 kare, 4 çıkmaz uç.</summary>
        public static readonly string[] Map2Rows =
        {
            "###########E#############",
            "#.......#...#...#.....#.#",
            "#.#####.#.###.#.#.#.#.#.#",
            "#...#.....#...#.....#...#",
            "#.#.#.###.#.#.###.#.###.#",
            "#.#.#.......#.#.......#.#",
            "###.#.#.###.#.#.#.###.#.#",
            "#...#.......#...#.......#",
            "#.###.#########.#.#####.#",
            "#...#.....#.....#.....#.#",
            "###.#####......######.#.#",
            "E.#.#...#....S......#...#",
            "#.#.#.#.##......#.###.###",
            "#...#.#.........#S#...#.E",
            "#.#.#.###......##.#.###.#",
            "#.......#.#.#.#...#.#...#",
            "#.#####.#.#.###.###.#.#.#",
            "#...#...#.#S........#.#.#",
            "###.#.###.###.#.#.###.#.#",
            "#...#.#.............#...#",
            "#.#.#.#.#.#########.#.#.#",
            "#.....#.#.#.......#...#.#",
            "#.#####.#.#.###.#.###.#.#",
            "#...........#...#.......#",
            "#############E###########",
        };

        public static MapData Map2() => MapData.Parse(1, "Harita 2", Map2Rows);

        /// <summary>Harita 3: seed 1774. Başlangıç noktalarından en kısa kaçış 23–29 kare, 9 çıkmaz uç.</summary>
        public static readonly string[] Map3Rows =
        {
            "###########E#############",
            "#.....#...#.......#.....#",
            "#.#.#.#.#####.###.#####.#",
            "#.#.#.#.............#...#",
            "#.#.#.#.###.#######.#.#.#",
            "#...#.....#...........#.#",
            "#.#####.#.#######.#.#.#.#",
            "#.#...#...#S..........#.#",
            "#.#.#.#.###.###########.#",
            "#.....#...........#...#.#",
            "#.###.#.##......#.#.#.#.#",
            "E.#...#.#.......#S#.....#",
            "###.#.###......##.#.#####",
            "#...............#.#...#.E",
            "#.###.####......#.#.#.#.#",
            "#.....#...#.......#.....#",
            "###.#.#.#.#.#.#######.#.#",
            "#.#...#.#S..#.#.....#...#",
            "#.#####.#.#.###.#.###.###",
            "#...#...#...#...#.....#.#",
            "#.#.#.#.#####.###.#.#.#.#",
            "#.#...#...#.....#.#.#...#",
            "#.###.###.#.#.#.#.#.#.#.#",
            "#...........#.#.#.....#.#",
            "#############E###########",
        };

        public static MapData Map3() => MapData.Parse(2, "Harita 3", Map3Rows);

        /// <summary>Oyunda kullanılan bütün haritalar. Harita kimliği (Id) listedeki sırayla aynı.</summary>
        public static IReadOnlyList<MapData> All() => new[] { Map1(), Map2(), Map3() };
    }
}
