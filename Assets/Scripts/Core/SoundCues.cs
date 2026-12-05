namespace Labyrinthus.Core
{
    /// <summary>Oyundaki ses efektleri. Game tarafında her birinin bir .wav dosyası var (Resources/Audio).</summary>
    public enum SoundCue
    {
        None,
        WallPlace,
        WallRemove,
        SpikeWarning,
        SpikeRaise,
        OrbSpawn,
        OrbExplode,
        OrbCut,
        SwordSwing,
        ReverseStart,
        ReverseEnd,
        HurtSpike,
        HurtOrb,
        Win,
        Lose,
        TimeUp,
    }

    /// <summary>
    /// Sim olaylarını ses efektlerine çeviriyor. Sesler Unity'de çalıyor; hangi olayda hangi sesin çalacağı
    /// burada, Unity'siz test edilebiliyor (SoundCuesTests).
    /// Hasarın kaynağı olayda yok: küre çarpınca önce OrbExploded(HitPlayer), aradaki buz olaylarından sonra PlayerDamaged geliyor.
    /// Bu sırayı izleyip küre hasarını diken hasarından ayırıyoruz.
    /// </summary>
    public sealed class SoundCueMapper
    {
        bool orbJustHitPlayer;

        public SoundCue OnEvent(SimEvent e)
        {
            if (e.Type == SimEventType.IceAdded) return SoundCue.None; // patlama ile hasar arasında geliyor, bayrağı bozmasın

            bool orbHit = orbJustHitPlayer;
            orbJustHitPlayer = false;

            switch (e.Type)
            {
                case SimEventType.WallPlaced: return SoundCue.WallPlace;
                case SimEventType.WallRemoved: return SoundCue.WallRemove;
                case SimEventType.SpikeWarning: return SoundCue.SpikeWarning;
                case SimEventType.SpikeRaised: return SoundCue.SpikeRaise;
                case SimEventType.OrbSpawned: return SoundCue.OrbSpawn;
                case SimEventType.OrbExploded:
                    var reason = (OrbEndReason)e.Value;
                    if (reason == OrbEndReason.Cut) return SoundCue.OrbCut;
                    orbJustHitPlayer = reason == OrbEndReason.HitPlayer;
                    return SoundCue.OrbExplode;
                case SimEventType.ReverseStarted: return SoundCue.ReverseStart;
                case SimEventType.ReverseEnded: return SoundCue.ReverseEnd;
                case SimEventType.SwordSwing: return SoundCue.SwordSwing;
                case SimEventType.PlayerDamaged: return orbHit ? SoundCue.HurtOrb : SoundCue.HurtSpike;
                default: return SoundCue.None; // diken kalkması, buz erimesi: sessiz
            }
        }

        /// <summary>Tur bitişinin sesi; tur sürüyorsa None.</summary>
        public static SoundCue OnRoundEnd(Outcome outcome)
        {
            switch (outcome)
            {
                case Outcome.Escaped: return SoundCue.Win;
                case Outcome.Died: return SoundCue.Lose;
                case Outcome.TimeUp: return SoundCue.TimeUp;
                default: return SoundCue.None;
            }
        }
    }
}
