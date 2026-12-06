using System.Collections.Generic;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Buz alanının görünüşü (sadece görsel; oyun kuralı Sim'de, buz Sim'de hemen etkili).
    /// - Yayılma: her kare IceAdded olayındaki adım × <see cref="RingDelay"/> sn sonra belirip
    ///   <see cref="GrowTime"/> sn'de büyüyor; buz merkezden halka halka açılıyor.
    /// - Erime: son <see cref="MeltFadeTime"/> sn'de saydamlaşıyor.
    /// Saat olarak Sim.ElapsedTime kullanılıyor: oyun duraklayınca animasyon da duruyor.
    /// </summary>
    public sealed class IceAnimation
    {
        public const float RingDelay = 0.05f;
        public const float GrowTime = 0.2f;
        public const float MeltFadeTime = 1f;

        readonly Dictionary<Int2, float> appearAt = new Dictionary<Int2, float>();
        readonly List<Int2> stale = new List<Int2>();

        /// <summary>IceAdded olayı. Zaten görünen bir kare (süresi yenilenen buz) yeniden büyümüyor.</summary>
        public void OnIceAdded(Int2 tile, int step, float now)
        {
            if (appearAt.TryGetValue(tile, out float at) && at <= now) return;
            appearAt[tile] = now + step * RingDelay;
        }

        /// <summary>Karenin boyutu (0–1): belirmeden önce 0, büyüme bitince 1. Olayı görülmemiş kare 1.</summary>
        public float Scale(Int2 tile, float now)
        {
            if (!appearAt.TryGetValue(tile, out float at)) return 1f;
            return Clamp01((now - at) / GrowTime);
        }

        /// <summary>Saydamlık çarpanı (0–1): erimeye <see cref="MeltFadeTime"/> sn'den az kalınca azalıyor.</summary>
        public static float Alpha(float meltLeft) => Clamp01(meltLeft / MeltFadeTime);

        /// <summary>Artık buzlu olmayan karelerin kaydını siler (her karede çağrılabilir).</summary>
        public void Prune(IReadOnlyDictionary<Int2, float> iceTiles)
        {
            stale.Clear();
            foreach (var tile in appearAt.Keys)
                if (!iceTiles.ContainsKey(tile)) stale.Add(tile);
            foreach (var tile in stale) appearAt.Remove(tile);
        }

        public void Clear() => appearAt.Clear();

        /// <summary>Kayıtlı kare sayısı (testler için).</summary>
        public int TrackedCount => appearAt.Count;

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
