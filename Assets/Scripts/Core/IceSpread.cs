using System;
using System.Collections.Generic;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Buz alanı: patlama karesinden sınırlı flood fill.
    /// Duvar yayılmayı kestiği için buz duvarın arkasına geçmiyor.
    /// Açık alanda alan eşkenar dörtgen (|dx| + |dy| ≤ yarıçap): yarıçap 2 → 13 kare.
    /// Adım sınırı daire kontrolünden önce devreye girdiği için SqrMagnitude kontrolü açık alanda kare elemiyor;
    /// dokümandaki algoritmayla aynı kalsın diye duruyor.
    /// Not: kısa bir duvarın ucu yakındaysa buz etrafından dolanıp arkasına geçebilir (bilinen ve kabul edilen durum).
    /// </summary>
    public static class IceSpread
    {
        /// <summary>
        /// Buzlanacak kareler ve merkezden adım sayıları (BFS sırasıyla, önce merkez).
        /// isBlocked: duvar veya harita dışı ise true. Merkez kapalıysa boş liste.
        /// </summary>
        public static List<(Int2 tile, int step)> GetIceTiles(Int2 center, int radius, Func<Int2, bool> isBlocked)
        {
            if (isBlocked == null) throw new ArgumentNullException(nameof(isBlocked));
            if (radius < 0) throw new ArgumentOutOfRangeException(nameof(radius));

            var result = new List<(Int2, int)>();
            if (isBlocked(center)) return result;

            var visited = new HashSet<Int2> { center };
            var queue = new Queue<(Int2 pos, int step)>();
            queue.Enqueue((center, 0));
            int radiusSqr = radius * radius;

            while (queue.Count > 0)
            {
                var (p, step) = queue.Dequeue();
                result.Add((p, step));
                if (step == radius) continue;

                foreach (var d in Int2.Neighbors4)
                {
                    var n = p + d;
                    if (visited.Contains(n) || isBlocked(n)) continue;
                    if ((n - center).SqrMagnitude > radiusSqr) continue;
                    visited.Add(n);
                    queue.Enqueue((n, step + 1));
                }
            }
            return result;
        }
    }
}
