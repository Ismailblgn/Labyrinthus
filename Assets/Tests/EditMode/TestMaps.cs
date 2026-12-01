using Labyrinthus.Core;

namespace Labyrinthus.Tests
{
    /// <summary>
    /// Testler için küçük haritalar. Oyundaki haritalar değişince testler bozulmasın diye ayrı tutuluyor.
    /// </summary>
    internal static class TestMaps
    {
        /// <summary>
        /// 9x9, 4 çıkış (oyundaki gibi sıra: üst, sol, sağ, alt), ortada tek başlangıç noktası (4,4).
        /// Her çıkışın ön karesi çıkmaz uç: üst (4,7), sol (1,4), sağ (7,4), alt (4,1).
        /// </summary>
        public static readonly string[] FourExitsRows =
        {
            "####E####", // y = 8
            "####.####", // y = 7
            "#.......#", // y = 6
            "##.....##", // y = 5
            "E...S...E", // y = 4
            "##.....##", // y = 3
            "#.......#", // y = 2
            "####.####", // y = 1
            "####E####", // y = 0
        };

        public static MapData FourExits() => MapData.Parse(0, "test-4-exits", FourExitsRows);

        public static readonly Int2 FourExitsSpawn = new Int2(4, 4);

        /// <summary>Duvarsız, çıkışsız, başlangıç noktasız açık alan.</summary>
        public static MapData Open(int width, int height)
        {
            var rows = new string[height];
            for (int i = 0; i < height; i++) rows[i] = new string('.', width);
            return MapData.Parse(0, "test-open", rows);
        }
    }
}
