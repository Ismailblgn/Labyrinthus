namespace Labyrinthus.Core
{
    /// <summary>
    /// Büyücünün buz küresi. Kare tabanlı hareket ediyor ve oyuncuyu flow field ile takip ediyor.
    /// Sim değiştirir, dışarıdan sadece okunur.
    /// </summary>
    public sealed class IceOrb
    {
        public Int2 MoveFrom { get; internal set; }
        public Int2 MoveTo { get; internal set; }
        /// <summary>0–1 arası, MoveFrom'dan MoveTo'ya ilerleme.</summary>
        public float MoveProgress { get; internal set; }
        public bool IsMoving { get; internal set; }

        /// <summary>Kalan takip süresi (sn). 0 olunca küre kendi karesinde patlar.</summary>
        public float LifeLeft { get; internal set; }

        /// <summary>Yolun yarısı geçilince hedef kare. Patlama merkezi buna göre seçilir.</summary>
        public Int2 CurrentTile => IsMoving && MoveProgress >= 0.5f ? MoveTo : MoveFrom;

        /// <summary>Çizim için kare cinsinden kesirli konum.</summary>
        public float X => MoveFrom.X + (MoveTo.X - MoveFrom.X) * MoveProgress;
        public float Y => MoveFrom.Y + (MoveTo.Y - MoveFrom.Y) * MoveProgress;

        internal IceOrb(Int2 tile, float lifetime)
        {
            MoveFrom = tile;
            MoveTo = tile;
            LifeLeft = lifetime;
        }

        /// <summary>Küre bu kareyi kaplıyor mu (durduğu ya da girdiği kare).</summary>
        internal bool Occupies(Int2 tile) => MoveFrom == tile || (IsMoving && MoveTo == tile);

        public override string ToString() => "IceOrb (" + X + ", " + Y + ") " + LifeLeft;
    }
}
