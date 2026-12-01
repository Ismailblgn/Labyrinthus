using System;
using System.Collections.Generic;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Bir labirent haritası. Değişmez: büyücünün duvarları burada değil, Sim'de tutuluyor.
    ///
    /// Metin biçimi (Prototipten Öğrenilenler, bölüm 11):
    ///   İlk satır haritanın en üstü (y = yükseklik − 1 − satır).
    ///   '#' duvar, '.' zemin, 'S' başlangıç noktası (zemin), 'E' çıkış.
    ///   Çıkışların sırası okuma sırası (yukarıdan aşağı, soldan sağa); "Duvar 1–4" aksiyonlarıyla eşleşir.
    ///
    /// Parse sadece biçimi okur. Oyundaki haritaların kuralları (25x25, tam 4 çıkış,
    /// ön karenin çıkmaz uç olması, ulaşılabilirlik) ayrı bir doğrulamada kontrol edilir.
    /// </summary>
    public sealed class MapData
    {
        public const char WallChar = '#';
        public const char FloorChar = '.';
        public const char SpawnChar = 'S';
        public const char ExitChar = 'E';

        readonly bool[] walls;          // [y * Width + x]
        readonly int[] exitIndexByTile; // [y * Width + x], çıkış değilse -1
        readonly Int2[] exits;
        readonly Int2[] exitFronts;
        readonly Int2[] spawns;

        /// <summary>Harita kimliği (0'dan başlar). Modelin girdisindeki one-hot için.</summary>
        public int Id { get; }
        public string Name { get; }
        public int Width { get; }
        public int Height { get; }

        /// <summary>Çıkışlar, okuma sırasıyla.</summary>
        public IReadOnlyList<Int2> Exits => exits;

        /// <summary>Her çıkışın önündeki kare (büyücünün duvarının konduğu kare). Exits ile aynı sırada.</summary>
        public IReadOnlyList<Int2> ExitFronts => exitFronts;

        /// <summary>Başlangıç noktası adayları, okuma sırasıyla.</summary>
        public IReadOnlyList<Int2> Spawns => spawns;

        MapData(int id, string name, int width, int height, bool[] walls, Int2[] exits, Int2[] exitFronts, Int2[] spawns)
        {
            Id = id;
            Name = name;
            Width = width;
            Height = height;
            this.walls = walls;
            this.exits = exits;
            this.exitFronts = exitFronts;
            this.spawns = spawns;

            exitIndexByTile = new int[width * height];
            for (int i = 0; i < exitIndexByTile.Length; i++) exitIndexByTile[i] = -1;
            for (int i = 0; i < exits.Length; i++) exitIndexByTile[Index(exits[i])] = i;
        }

        public bool InBounds(Int2 p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        /// <summary>Harita duvarı ya da harita dışı ise true.</summary>
        public bool IsWall(Int2 p) => !InBounds(p) || walls[Index(p)];

        public bool IsWalkable(Int2 p) => !IsWall(p);

        public bool IsExit(Int2 p) => ExitIndexAt(p) >= 0;

        /// <summary>Bu kare bir çıkışsa çıkışın sırası, değilse -1.</summary>
        public int ExitIndexAt(Int2 p) => InBounds(p) ? exitIndexByTile[Index(p)] : -1;

        int Index(Int2 p) => p.Y * Width + p.X;

        public static MapData Parse(int id, string name, IReadOnlyList<string> rows)
        {
            if (rows == null || rows.Count == 0) throw new FormatException("Harita boş.");
            int height = rows.Count;
            int width = rows[0].Length;
            if (width == 0) throw new FormatException("Harita satırı boş.");

            var walls = new bool[width * height];
            var exits = new List<Int2>();
            var spawns = new List<Int2>();

            for (int row = 0; row < height; row++)
            {
                string line = rows[row];
                if (line.Length != width)
                    throw new FormatException("Satır " + row + " uzunluğu " + line.Length + ", beklenen " + width + ".");

                int y = height - 1 - row;
                for (int x = 0; x < width; x++)
                {
                    var p = new Int2(x, y);
                    switch (line[x])
                    {
                        case WallChar: walls[y * width + x] = true; break;
                        case FloorChar: break;
                        case SpawnChar: spawns.Add(p); break;
                        case ExitChar: exits.Add(p); break;
                        default:
                            throw new FormatException("Bilinmeyen karakter '" + line[x] + "' (satır " + row + ", sütun " + x + ").");
                    }
                }
            }

            // Ön kare: çıkışın tek geçilebilir komşusu.
            var fronts = new Int2[exits.Count];
            for (int i = 0; i < exits.Count; i++)
            {
                int found = 0;
                foreach (var d in Int2.Neighbors4)
                {
                    var n = exits[i] + d;
                    bool inBounds = n.X >= 0 && n.Y >= 0 && n.X < width && n.Y < height;
                    if (inBounds && !walls[n.Y * width + n.X])
                    {
                        fronts[i] = n;
                        found++;
                    }
                }
                if (found != 1)
                    throw new FormatException("Çıkış " + exits[i] + " için tam 1 geçilebilir komşu olmalı, " + found + " bulundu.");
            }

            return new MapData(id, name, width, height, walls, exits.ToArray(), fronts, spawns.ToArray());
        }

        public static MapData Parse(int id, string name, params string[] rows) => Parse(id, name, (IReadOnlyList<string>)rows);
    }
}
