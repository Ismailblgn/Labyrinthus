using System;

namespace Labyrinthus.Core
{
    public enum Difficulty
    {
        Easy,
        Normal,
        Hard,
    }

    /// <summary>
    /// Bir turun bütün sayıları (Prototipten Öğrenilenler, bölüm 2). Değerler Orta zorluk için.
    /// Süreler saniye, hızlar kare/sn, mesafeler kare cinsinden.
    /// </summary>
    public sealed class SimConfig
    {
        // Simülasyon
        public float StepDt = 0.05f;

        // Oyuncu ve tur
        public float PlayerSpeed = 4f;
        public float IceSpeedMultiplier = 0.5f;
        public int MaxLives = 3;
        public float RoundTime = 180f;
        public float InvulnerabilityTime = 1f;
        public float SwordCooldown = 0.8f;   // zorluktan etkilenmez
        public float SwordRange = 1.25f;     // merkezden merkeze

        // Büyücü: duvar
        public float WallCooldown = 4f;

        /// <summary>
        /// Aynı anda en fazla duvar; en az iki çıkış hep açık. 3 duvarla büyücü sadece kapı kapatıp süreyi dolduruyordu.
        /// </summary>
        public int MaxWalls = 2;

        /// <summary>
        /// Oyuncu bir çıkışın ön karesine bu kadar kareden (yol mesafesi) yakınsa o çıkışa duvar konamaz (Invalid).
        /// Yoksa büyücü oyuncunun yöneldiği kapıyı her seferinde son anda kapatabiliyordu. 0: sadece eski kural
        /// (oyuncunun durduğu ya da girmekte olduğu kare). Deney (6000 tur, hatalı bot, 2 duvar): 4 sn + 3 kare büyücüye
        /// bota karşı ~%41 kazanma, yarısı öldürerek; 6 sn ya da 5 kare büyücüyü %17–26'ya düşürdü.
        /// </summary>
        public int WallBlockedNearPlayer = 3;

        // Büyücü: diken
        public float SpikeCooldown = 3f;
        public float SpikeWarningTime = 1f;
        public float SpikeActiveTime = 2f;

        // Büyücü: buz küresi ve buz
        public float OrbCooldown = 6f;
        public float OrbSpeed = 3f;
        public float OrbLifetime = 3f;
        public int OrbSpawnDistance = 3;
        public float OrbHitDistance = 0.6f;
        public int IceRadius = 2;
        public float IceMeltTime = 5f;

        // Büyücü: ters tuş
        public float ReverseDuration = 4f;
        public float ReverseCooldown = 10f;

        /// <summary>Büyücünün 4 aksiyonunun cooldown çarpanı: Kolay ×1,5, Orta ×1, Zor ×0,7.</summary>
        public float CooldownMultiplier = 1f;

        public static float CooldownMultiplierFor(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return 1.5f;
                case Difficulty.Normal: return 1f;
                case Difficulty.Hard: return 0.7f;
                default: throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, null);
            }
        }

        public static SimConfig ForDifficulty(Difficulty difficulty)
        {
            return new SimConfig { CooldownMultiplier = CooldownMultiplierFor(difficulty) };
        }

        public SimConfig Clone() => (SimConfig)MemberwiseClone();
    }
}
