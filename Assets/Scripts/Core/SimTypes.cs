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

    /// <summary>
    /// Görsel ve ses için olaylar. Her olayın Tile'ı ve Value'su aşağıda yazıyor (Value yazmıyorsa 0).
    /// Sadece bu olayları dinleyen bir görsel Sim'in durumunu doğru takip edebilir (SimEventsTests):
    /// her SpikeWarning'in bir SpikeRetracted'ı, her OrbSpawned'ın bir OrbExploded'ı, her WallPlaced'in
    /// (yıkılırsa) bir WallRemoved'ı, her ReverseStarted'ın bir ReverseEnded'ı var. Tur bitince olay gelmez,
    /// o an sahnede kalan etkiler RoundEnded ile temizlenmeli.
    /// </summary>
    public enum SimEventType
    {
        /// <summary>Oyuncu hasar aldı. Tile: oyuncunun karesi. Value: kalan can.</summary>
        PlayerDamaged,
        /// <summary>Büyücü duvar koydu. Tile: çıkışın ön karesi. Value: çıkış sırası (0–3).</summary>
        WallPlaced,
        /// <summary>En eski duvar yıkıldı (FIFO). Yeni duvarın WallPlaced'inden önce gelir. Tile: ön kare. Value: çıkış sırası.</summary>
        WallRemoved,
        /// <summary>Diken uyarısı başladı (hasar yok). Tile: dikenin karesi.</summary>
        SpikeWarning,
        /// <summary>Diken açıldı, artık hasar veriyor. Tile: dikenin karesi.</summary>
        SpikeRaised,
        /// <summary>
        /// Diken kalktı: süresi doldu, üstüne duvar kondu ya da aynı kareye yeni diken atıldı
        /// (o durumda hemen ardından yeni SpikeWarning gelir). Tile: dikenin karesi.
        /// </summary>
        SpikeRetracted,
        /// <summary>Buz küresi doğdu. Tile: doğduğu kare. Konumu her karede Sim.Orb.X/Y'den okunur.</summary>
        OrbSpawned,
        /// <summary>Küre patladı. Tile: patlama merkezi. Value: (int)OrbEndReason (değdi, süre doldu, kesildi, ezildi).</summary>
        OrbExploded,
        /// <summary>
        /// Kare buzlandı ya da buzu yenilendi (aynı karede tekrar gelebilir). Tile: buzlu kare.
        /// Value: patlama merkezinden adım sayısı (halka halka yayılma efekti için: adım × 0,05 sn gecikme).
        /// </summary>
        IceAdded,
        /// <summary>Buz eridi ya da üstüne duvar kondu. Tile: kare.</summary>
        IceMelted,
        /// <summary>Ters tuş başladı. Süre yenilenince tekrar gelmez. Tile: oyuncunun karesi.</summary>
        ReverseStarted,
        /// <summary>Ters tuş bitti. Tile: oyuncunun karesi.</summary>
        ReverseEnded,
        /// <summary>Oyuncu kılıç salladı (küreye değse de değmese de). Tile: oyuncunun karesi.</summary>
        SwordSwing,
    }

    /// <summary>
    /// Görsel ve ses için olay. Simülasyon kodu değişmeden animasyon ve ses bunlara bağlanıyor.
    /// Tile ve Value'nun anlamı için SimEventType'a bakın.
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
