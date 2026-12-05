using System;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Kamera takibinin hesabı (Unity'siz, testli): kamera oyuncuya bakar ama labirentin dışını göstermez.
    /// Kare (x, y) dünyada (x, y) merkezli, 1x1; harita [-0,5, Genişlik-0,5] aralığını kaplıyor.
    /// </summary>
    public static class CameraFraming
    {
        /// <summary>
        /// İstenen merkezi, görüş alanı haritanın dışına taşmayacak şekilde kaydırır (kenarda <paramref name="margin"/> kadar pay).
        /// Görüş alanı haritadan genişse o eksende haritayı ortalar.
        /// </summary>
        public static (float x, float y) Clamp(float targetX, float targetY, float halfWidth, float halfHeight,
                                               int mapWidth, int mapHeight, float margin = 0.5f)
        {
            return (ClampAxis(targetX, halfWidth, mapWidth, margin), ClampAxis(targetY, halfHeight, mapHeight, margin));
        }

        static float ClampAxis(float target, float half, int size, float margin)
        {
            float min = -0.5f - margin + half;
            float max = size - 0.5f + margin - half;
            if (min > max) return (size - 1) / 2f; // görüş haritadan geniş: ortala
            return Math.Max(min, Math.Min(max, target));
        }

        /// <summary>Kare hızından bağımsız yumuşak yaklaşma katsayısı (0–1): her karede kalan yolun bu kadarı gidilir.</summary>
        public static float SmoothFactor(float sharpness, float deltaTime) => 1f - (float)Math.Exp(-sharpness * deltaTime);
    }
}
