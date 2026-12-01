using System;
using System.Collections.Generic;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Bir kaynaktan bütün kareler için BFS mesafesi (4 komşu, her adım 1).
    /// Kürenin takibi (flow field), kürenin doğduğu yer ve modelin çıkış mesafeleri bunu kullanıyor.
    /// Diziler bir kez ayrılıyor; Compute tekrar çağrıldığında aynı bellek kullanılıyor.
    /// </summary>
    public sealed class DistanceField
    {
        public const int Unreachable = -1;

        readonly int[] dist;   // [y * Width + x]
        readonly int[] queue;

        public int Width { get; }
        public int Height { get; }
        public Int2 Source { get; private set; }

        /// <summary>Ulaşılabilen en uzak karenin mesafesi. Kaynak kapalıysa 0.</summary>
        public int MaxDistance { get; private set; }

        public DistanceField(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width), "Boyutlar pozitif olmalı.");
            Width = width;
            Height = height;
            dist = new int[width * height];
            queue = new int[width * height];
            for (int i = 0; i < dist.Length; i++) dist[i] = Unreachable;
        }

        public bool InBounds(Int2 p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        /// <summary>Kaynaktan mesafe. Ulaşılamıyorsa ya da harita dışıysa Unreachable (-1).</summary>
        public int this[Int2 p] => InBounds(p) ? dist[p.Y * Width + p.X] : Unreachable;

        public bool IsReachable(Int2 p) => this[p] != Unreachable;

        /// <summary>
        /// Mesafeleri yeniden hesaplar. isBlocked: geçilemeyen kare (duvar) ise true.
        /// Harita dışı kareler zaten hiç ziyaret edilmiyor. Kaynak kapalıysa her yer ulaşılamaz.
        /// </summary>
        public void Compute(Int2 source, Func<Int2, bool> isBlocked)
        {
            if (isBlocked == null) throw new ArgumentNullException(nameof(isBlocked));

            for (int i = 0; i < dist.Length; i++) dist[i] = Unreachable;
            Source = source;
            MaxDistance = 0;
            if (!InBounds(source) || isBlocked(source)) return;

            int head = 0, tail = 0;
            int start = source.Y * Width + source.X;
            dist[start] = 0;
            queue[tail++] = start;

            while (head < tail)
            {
                int index = queue[head++];
                var p = new Int2(index % Width, index / Width);
                int next = dist[index] + 1;

                foreach (var d in Int2.Neighbors4)
                {
                    var n = p + d;
                    if (!InBounds(n)) continue;
                    int ni = n.Y * Width + n.X;
                    if (dist[ni] != Unreachable || isBlocked(n)) continue;
                    dist[ni] = next;
                    if (next > MaxDistance) MaxDistance = next;
                    queue[tail++] = ni;
                }
            }
        }

        /// <summary>Mesafesi tam d olan kareler (aşağıdan yukarı, soldan sağa).</summary>
        public List<Int2> TilesAtDistance(int d)
        {
            var result = new List<Int2>();
            if (d < 0) return result;
            for (int i = 0; i < dist.Length; i++)
                if (dist[i] == d) result.Add(new Int2(i % Width, i / Width));
            return result;
        }

        /// <summary>
        /// Flow field adımı: from'un komşuları arasında mesafesi from'dan küçük olan en yakın kare.
        /// Eşitlikte Int2.Neighbors4 sırası (yukarı, aşağı, sol, sağ) geçerli, böylece sonuç tekrarlanabilir.
        /// from ulaşılamıyorsa ya da zaten kaynaksa false.
        /// </summary>
        public bool TryStepToward(Int2 from, out Int2 next)
        {
            next = from;
            int current = this[from];
            if (current <= 0) return false;

            int best = current;
            foreach (var d in Int2.Neighbors4)
            {
                var n = from + d;
                int nd = this[n];
                if (nd != Unreachable && nd < best)
                {
                    best = nd;
                    next = n;
                }
            }
            return best < current;
        }

        public static DistanceField Compute(int width, int height, Int2 source, Func<Int2, bool> isBlocked)
        {
            var field = new DistanceField(width, height);
            field.Compute(source, isBlocked);
            return field;
        }
    }
}
