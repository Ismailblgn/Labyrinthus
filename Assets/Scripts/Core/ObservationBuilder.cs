using System;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Modelin 37 girdisi, hepsi 0–1 (Prototipten Öğrenilenler, bölüm 6). Bir tur için kuruluyor; çıkış mesafesi
    /// değişimi için önceki girdideki mesafeleri hatırlıyor.
    ///
    /// | 0–1   | oyuncunun karesi: x / (genişlik − 1), y / (yükseklik − 1)                         |
    /// | 2–5   | son hareket yönü one-hot: yukarı, aşağı, sol, sağ (hareket yoksa 0)                |
    /// | 6–8   | harita kimliği one-hot (3 harita)                                                  |
    /// | 9–12  | çıkışa BFS mesafesi: açıksa min(d / Dmax, 1), kapalı ya da ulaşılamazsa 1          |
    /// | 13–16 | mesafe değişimi: (clamp(Δ, −2, 2) + 2) / 4; 0,5 = değişim yok, düşük = yaklaşıyor   |
    /// | 17–20 | kapalı çıkışlar 0/1                                                                |
    /// | 21–24 | en eski duvar one-hot (duvar yoksa 0)                                              |
    /// | 25–28 | kalan cooldown / cooldown süresi: duvar, diken, küre, ters tuş                     |
    /// | 29–31 | küre var mı, oyuncu buzda mı, ters tuş aktif mi                                    |
    /// | 32–34 | can / azami can, kılıç hazır mı, kalan süre / tur süresi                           |
    /// | 35    | en yakın dikene yakınlık: 1 − min(d, 4) / 4 (BFS; üstündeyse 1, diken yoksa 0)      |
    /// | 36    | o dikenin evresi: yoksa 0, uyarıda 0,2 → 0,8 (açılmaya yaklaştıkça), açık 1          |
    ///
    /// 35–36 kombolar için: model dikeni görmeden "oyuncu dikenin yanında, şimdi ters tuş" anını ayırt edemiyordu.
    /// </summary>
    public sealed class ObservationBuilder
    {
        public const int Size = 37;
        public const int SpikeRange = 4;
        public const int ExitCount = 4;
        public const int MapCount = 3;

        public const int PositionIndex = 0;
        public const int DirectionIndex = 2;
        public const int MapIndex = 6;
        public const int ExitDistanceIndex = 9;
        public const int ExitDeltaIndex = 13;
        public const int ExitClosedIndex = 17;
        public const int OldestWallIndex = 21;
        public const int CooldownIndex = 25;
        public const int StatusIndex = 29;
        public const int PlayerIndex = 32;
        public const int SpikeIndex = 35;

        static readonly WizardAction[] CooldownActions =
            { WizardAction.WallExit0, WizardAction.Spike, WizardAction.IceOrb, WizardAction.ReverseControls };

        readonly MapData map;
        readonly DistanceField field;
        readonly int[] distances = new int[ExitCount];         // son Build'deki mesafeler (-1: kapalı/ulaşılamaz/çıkış yok)
        readonly int[] previousDistances = new int[ExitCount];
        bool hasPrevious;

        public ObservationBuilder(MapData map)
        {
            this.map = map ?? throw new ArgumentNullException(nameof(map));
            field = new DistanceField(map.Width, map.Height);
            MaxExitDistance = ComputeMaxExitDistance(map, field);
            for (int i = 0; i < ExitCount; i++) distances[i] = previousDistances[i] = -1;
        }

        /// <summary>
        /// Dmax: büyücünün duvarları yokken herhangi bir kareden herhangi bir çıkışa en uzun BFS mesafesi
        /// (harita başında bir kez hesaplanıyor, en az 1).
        /// </summary>
        public int MaxExitDistance { get; }

        /// <summary>Son <see cref="Build"/>'deki BFS mesafesi; kapalı, ulaşılamaz ya da çıkış yoksa -1.</summary>
        public int ExitDistance(int exitIndex) => distances[exitIndex];

        /// <summary>Son <see cref="Build"/>'de en yakın açık çıkışın mesafesi; hiç yoksa -1. Mesafe ödülü buna bakıyor.</summary>
        public int NearestOpenExitDistance
        {
            get
            {
                int best = -1;
                foreach (int d in distances)
                    if (d >= 0 && (best < 0 || d < best)) best = d;
                return best;
            }
        }

        /// <summary>Yeni tur: mesafe değişimi bir sonraki girdide yine 0,5 başlar.</summary>
        public void Reset()
        {
            hasPrevious = false;
            for (int i = 0; i < ExitCount; i++) distances[i] = previousDistances[i] = -1;
        }

        /// <summary>Girdileri <paramref name="output"/>'a (<see cref="Size"/>) yazar ve mesafeleri bir sonraki değişim için hatırlar.</summary>
        public void Build(Sim sim, float[] output)
        {
            if (sim == null) throw new ArgumentNullException(nameof(sim));
            if (sim.Map != map) throw new ArgumentException("Sim başka bir haritada.", nameof(sim));
            if (output == null || output.Length != Size)
                throw new ArgumentException("Girdi dizisi " + Size + " uzunlukta olmalı.", nameof(output));
            Array.Clear(output, 0, Size);

            // Oyuncu
            var tile = sim.PlayerCurrentTile;
            output[PositionIndex] = Ratio(tile.X, map.Width - 1);
            output[PositionIndex + 1] = Ratio(tile.Y, map.Height - 1);

            int dir = DirectionSlot(sim.LastMoveDirection);
            if (dir >= 0) output[DirectionIndex + dir] = 1f;

            if (map.Id >= 0 && map.Id < MapCount) output[MapIndex + map.Id] = 1f;

            // Çıkışlar: oyuncunun karesinden tek BFS, 4 çıkışın değeri okunuyor.
            Array.Copy(distances, previousDistances, ExitCount);
            field.Compute(tile, sim.IsBlocked);
            for (int i = 0; i < ExitCount; i++)
            {
                bool exists = i < map.Exits.Count;
                bool closed = exists && sim.IsExitClosed(i);
                int d = exists && !closed ? field[map.Exits[i]] : DistanceField.Unreachable;
                distances[i] = d;

                output[ExitDistanceIndex + i] = d >= 0 ? Math.Min((float)d / MaxExitDistance, 1f) : 1f;

                float delta = 0.5f;
                if (hasPrevious && d >= 0 && previousDistances[i] >= 0)
                {
                    int change = Clamp(d - previousDistances[i], -2, 2);
                    delta = (change + 2) / 4f;
                }
                output[ExitDeltaIndex + i] = delta;

                if (closed) output[ExitClosedIndex + i] = 1f;
            }
            hasPrevious = true;

            // En yakın diken (aynı BFS'ten)
            Spike nearest = null;
            int spikeDistance = int.MaxValue;
            foreach (var spike in sim.Spikes)
            {
                int d = field[spike.Tile];
                if (d >= 0 && d < spikeDistance)
                {
                    spikeDistance = d;
                    nearest = spike;
                }
            }
            if (nearest != null)
            {
                output[SpikeIndex] = 1f - Math.Min(spikeDistance, SpikeRange) / (float)SpikeRange;
                float warning = sim.Config.SpikeWarningTime;
                output[SpikeIndex + 1] = nearest.IsRaised ? 1f
                    : 0.2f + 0.6f * (warning > 0f ? Clamp01(1f - nearest.PhaseLeft / warning) : 1f);
            }

            int oldest = sim.OldestWallExit;
            if (oldest >= 0 && oldest < ExitCount) output[OldestWallIndex + oldest] = 1f;

            // Cooldown'lar
            for (int i = 0; i < CooldownActions.Length; i++)
            {
                float duration = sim.CooldownDuration(CooldownActions[i]);
                output[CooldownIndex + i] = duration > 0f ? Clamp01(sim.CooldownLeft(CooldownActions[i]) / duration) : 0f;
            }

            // Durum
            output[StatusIndex] = sim.Orb != null ? 1f : 0f;
            output[StatusIndex + 1] = sim.IsOnIce ? 1f : 0f;
            output[StatusIndex + 2] = sim.IsReversed ? 1f : 0f;

            output[PlayerIndex] = Ratio(sim.Lives, sim.Config.MaxLives);
            output[PlayerIndex + 1] = sim.SwordReady ? 1f : 0f;
            output[PlayerIndex + 2] = Ratio(sim.TimeLeft, sim.Config.RoundTime);
        }

        static int ComputeMaxExitDistance(MapData map, DistanceField field)
        {
            int max = 1;
            foreach (var exit in map.Exits)
            {
                field.Compute(exit, map.IsWall);
                if (field.MaxDistance > max) max = field.MaxDistance;
            }
            return max;
        }

        static int DirectionSlot(Direction d)
        {
            switch (d)
            {
                case Direction.Up: return 0;
                case Direction.Down: return 1;
                case Direction.Left: return 2;
                case Direction.Right: return 3;
                default: return -1;
            }
        }

        static float Ratio(float value, float max) => max > 0f ? Clamp01(value / max) : 0f;
        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
    }
}
