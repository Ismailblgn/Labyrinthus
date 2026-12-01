using System.Collections.Generic;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Oyundaki haritaların kuralları (Prototipten Öğrenilenler, bölüm 11).
    /// MapData.Parse sadece biçimi okur; bir haritanın oyunda kullanılabilir olup olmadığı burada kontrol edilir.
    /// </summary>
    public static class MapRules
    {
        public const int GameSize = 25;
        public const int GameExitCount = 4;

        /// <summary>
        /// Haritadaki kural ihlallerini döndürür. Liste boşsa harita geçerli.
        /// Testlerdeki küçük haritalar için boyut ve çıkış sayısı değiştirilebilir.
        /// </summary>
        public static List<string> Validate(MapData map, int size = GameSize, int exitCount = GameExitCount)
        {
            var errors = new List<string>();

            // 1) Boyut
            if (map.Width != size || map.Height != size)
                errors.Add("Boyut " + map.Width + "x" + map.Height + ", beklenen " + size + "x" + size + ".");

            // 2) Çıkış sayısı ve konumu
            if (map.Exits.Count != exitCount)
                errors.Add("Çıkış sayısı " + map.Exits.Count + ", beklenen " + exitCount + ".");
            foreach (var exit in map.Exits)
                if (!IsOnBorder(map, exit))
                    errors.Add("Çıkış " + exit + " kenarda değil.");

            // 3) Kenarda çıkış dışında zemin olmamalı
            for (int x = 0; x < map.Width; x++)
                for (int y = 0; y < map.Height; y++)
                {
                    var p = new Int2(x, y);
                    if (IsOnBorder(map, p) && map.IsWalkable(p) && !map.IsExit(p))
                        errors.Add("Kenarda çıkış olmayan zemin: " + p + ".");
                }

            // 4) Başlangıç noktası
            if (map.Spawns.Count == 0)
                errors.Add("Başlangıç noktası yok.");

            // 5) Her ön kare çıkmaz uç: çıkış + tek koridor = tam 2 geçilebilir komşu.
            //    Böylece bir çıkışa konan duvar başka çıkışların mesafesini değiştirmez.
            for (int i = 0; i < map.ExitFronts.Count; i++)
            {
                int open = WalkableNeighbors(map, map.ExitFronts[i]);
                if (open != 2)
                    errors.Add("Çıkış " + i + " ön karesi " + map.ExitFronts[i] + ": " + open + " geçilebilir komşu, beklenen 2.");
            }

            // 6) Her zemin karesi başlangıç noktasından ulaşılabilir olmalı
            if (map.Spawns.Count > 0)
            {
                var field = new DistanceField(map.Width, map.Height);
                field.Compute(map.Spawns[0], map.IsWall);
                for (int x = 0; x < map.Width; x++)
                    for (int y = 0; y < map.Height; y++)
                    {
                        var p = new Int2(x, y);
                        if (map.IsWalkable(p) && !field.IsReachable(p))
                            errors.Add("Ulaşılamayan kare: " + p + ".");
                    }
            }

            return errors;
        }

        static bool IsOnBorder(MapData map, Int2 p) =>
            p.X == 0 || p.Y == 0 || p.X == map.Width - 1 || p.Y == map.Height - 1;

        static int WalkableNeighbors(MapData map, Int2 p)
        {
            int count = 0;
            foreach (var d in Int2.Neighbors4)
                if (map.IsWalkable(p + d)) count++;
            return count;
        }
    }
}
