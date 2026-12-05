using System.Collections.Generic;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Pixel art (Assets/Resources/Art, 32x32, 32 piksel = 1 kare). Bir kısmı kodla çizildi, bir kısmı Gemini ile;
    /// hangisinin hangisi olduğu README'de. Bulunamayan sprite için null döner, çağıran düz renkli kareye düşer.
    /// </summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (cache.TryGetValue(name, out var sprite) && sprite != null) return sprite;
            sprite = Resources.Load<Sprite>("Art/" + name);
            if (sprite == null) Debug.LogWarning("Labyrinthus: sprite bulunamadı: Art/" + name);
            cache[name] = sprite;
            return sprite;
        }

        /// <summary>OnGUI'de çizmek için (kalpler, başlık ekranı).</summary>
        public static Texture2D Texture(string name)
        {
            var sprite = Get(name);
            return sprite != null ? sprite.texture : null;
        }

        /// <summary>Sprite'ı olan bir nesne; sprite yoksa yedek renkli kare.</summary>
        public static SpriteRenderer Create(string name, string sprite, Transform parent, int sortingOrder, Color fallback)
        {
            var renderer = SpriteFactory.CreateSquare(name, parent, fallback, sortingOrder);
            var s = Get(sprite);
            if (s != null)
            {
                renderer.sprite = s;
                renderer.color = Color.white;
            }
            return renderer;
        }

        /// <summary>Karoya göre sabit "rastgele" seçim: aynı kare hep aynı varyasyonu alır (çoğunlukla 0).</summary>
        public static int Variant(int x, int y, int count)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                int roll = (int)(h % 10);
                return roll < 6 ? 0 : 1 + (int)(h / 10 % (uint)(count - 1));
            }
        }
    }
}
