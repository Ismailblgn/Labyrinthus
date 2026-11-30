namespace Labyrinthus.Core
{
    public enum Outcome
    {
        Running,
        Escaped,
        Died,
        TimeUp,
    }

    /// <summary>Büyücünün 8 aksiyonu. Sıra modelin çıktı sırasıyla aynı, değiştirmeyin.</summary>
    public enum WizardAction
    {
        WallExit0 = 0,
        WallExit1 = 1,
        WallExit2 = 2,
        WallExit3 = 3,
        Spike = 4,
        IceOrb = 5,
        ReverseControls = 6,
        Wait = 7,
    }

    public static class WizardActions
    {
        public const int Count = 8;

        public static bool IsWall(this WizardAction a) => a >= WizardAction.WallExit0 && a <= WizardAction.WallExit3;

        /// <summary>Duvar aksiyonunun çıkış sırası (0–3). Duvar değilse -1.</summary>
        public static int WallExitIndex(this WizardAction a) => a.IsWall() ? (int)a : -1;
    }

    public enum ActionResult
    {
        Ok,
        OnCooldown,
        Invalid,
    }

    public enum OrbEndReason
    {
        HitPlayer,
        Expired,
        Cut,
        Crushed,
    }

    public enum SimEventType
    {
        PlayerDamaged,
        WallPlaced,
        WallRemoved,
        SpikeWarning,
        SpikeRaised,
        SpikeRetracted,
        OrbSpawned,
        OrbExploded,
        IceAdded,
        IceMelted,
        ReverseStarted,
        ReverseEnded,
        SwordSwing,
    }

    /// <summary>
    /// Görsel ve ses için olay. Simülasyon kodu değişmeden animasyon ve ses bunlara bağlanıyor.
    /// Value'nun anlamı olaya göre değişir: PlayerDamaged → kalan can, WallPlaced/WallRemoved → çıkış sırası,
    /// OrbExploded → (int)OrbEndReason, IceAdded → merkezden adım sayısı.
    /// </summary>
    public readonly struct SimEvent
    {
        public readonly SimEventType Type;
        public readonly Int2 Tile;
        public readonly int Value;

        public SimEvent(SimEventType type, Int2 tile, int value = 0)
        {
            Type = type;
            Tile = tile;
            Value = value;
        }

        public override string ToString() => Type + " " + Tile + " " + Value;
    }
}
