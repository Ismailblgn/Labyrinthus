namespace Labyrinthus.Core
{
    /// <summary>
    /// Büyücünün dikeni. Önce uyarı (Config.SpikeWarningTime), sonra açık (Config.SpikeActiveTime), sonra çekiliyor.
    /// Açıkken üstündeki oyuncu hasar alıyor. Sim değiştirir, dışarıdan sadece okunur.
    /// </summary>
    public sealed class Spike
    {
        public Int2 Tile { get; }

        /// <summary>false: uyarı (hasar yok, kaçılabilir). true: açık (hasar veriyor).</summary>
        public bool IsRaised { get; internal set; }

        /// <summary>İçinde bulunulan evrenin (uyarı ya da açık) kalan süresi (sn).</summary>
        public float PhaseLeft { get; internal set; }

        internal Spike(Int2 tile, float warningTime)
        {
            Tile = tile;
            PhaseLeft = warningTime;
        }

        public override string ToString() => "Spike " + Tile + (IsRaised ? " açık " : " uyarı ") + PhaseLeft;
    }
}
