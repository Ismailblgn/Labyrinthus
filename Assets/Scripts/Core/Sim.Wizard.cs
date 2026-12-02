using System;
using System.Collections.Generic;

namespace Labyrinthus.Core
{
    // Sahibi: Yasir (feature/wizard-walls, feature/wizard-spike, feature/ice-orb, feature/reverse-controls).
    // Büyücünün aksiyonları, cooldown'lar, duvar, diken, küre, buz ve ters tuş burada.
    public sealed partial class Sim
    {
        // Cooldown grupları. Bütün duvarlar tek bir cooldown'u paylaşıyor.
        const int CdWall = 0, CdSpike = 1, CdOrb = 2, CdReverse = 3, CdCount = 4;
        readonly float[] cooldownLeft = new float[CdCount];

        // Büyücünün duvarları: en eskisi başta (FIFO).
        readonly List<int> wallExits = new List<int>();
        bool[] exitClosed;

        public bool IsReversed { get; private set; }

        /// <summary>Oyuncunun karesi (PlayerCurrentTile) buzlu mu.</summary>
        public bool IsOnIce => false; // TODO(Yasir): buz katmanı (feature/ice-orb)

        /// <summary>Kılıçla kesilen küre sayısı (ödül için).</summary>
        public int OrbsCut { get; private set; }

        /// <summary>Büyücünün duvar sayısı (en fazla Config.MaxWalls).</summary>
        public int WallCount => wallExits.Count;

        /// <summary>En eski büyücü duvarının çıkış sırası, duvar yoksa -1. Bir sonraki duvar bunu yıkacak.</summary>
        public int OldestWallExit => wallExits.Count > 0 ? wallExits[0] : -1;

        /// <summary>Duvarlar her değiştiğinde artar. Çıkış mesafelerini önbellekleyen kod bunu izleyebilir.</summary>
        public int WallsVersion { get; private set; }

        void InitWizard()
        {
            exitClosed = new bool[Map.Exits.Count];
        }

        /// <summary>
        /// Büyücünün aksiyonu. DQN de test tuşları da buradan geçer.
        /// Cooldown'daysa OnCooldown; kurallara uymuyorsa Invalid (ikisinde de cooldown harcanmaz).
        /// </summary>
        public ActionResult Execute(WizardAction action)
        {
            if (IsOver) return ActionResult.Invalid;
            if (action == WizardAction.Wait) return ActionResult.Ok;
            if (cooldownLeft[CooldownGroup(action)] > 0f) return ActionResult.OnCooldown;

            if (action.IsWall()) return PlaceWall(action.WallExitIndex());
            if (action == WizardAction.Spike) return PlaceSpike();

            // TODO(Yasir): küre (feature/ice-orb), ters tuş (feature/reverse-controls).
            return ActionResult.Invalid;
        }

        public bool IsExitClosed(int exitIndex) =>
            exitIndex >= 0 && exitIndex < exitClosed.Length && exitClosed[exitIndex];

        /// <summary>Aksiyonun kalan cooldown'u (sn). Bütün duvarlar tek bir cooldown'u paylaşır. Wait için 0.</summary>
        public float CooldownLeft(WizardAction action) =>
            action == WizardAction.Wait ? 0f : cooldownLeft[CooldownGroup(action)];

        /// <summary>Aksiyonun bu zorluktaki cooldown süresi (sn): temel süre × CooldownMultiplier. Wait için 0.</summary>
        public float CooldownDuration(WizardAction action)
        {
            float baseCooldown;
            switch (action)
            {
                case WizardAction.WallExit0:
                case WizardAction.WallExit1:
                case WizardAction.WallExit2:
                case WizardAction.WallExit3: baseCooldown = Config.WallCooldown; break;
                case WizardAction.Spike: baseCooldown = Config.SpikeCooldown; break;
                case WizardAction.IceOrb: baseCooldown = Config.OrbCooldown; break;
                case WizardAction.ReverseControls: baseCooldown = Config.ReverseCooldown; break;
                case WizardAction.Wait: return 0f;
                default: throw new ArgumentOutOfRangeException(nameof(action), action, null);
            }
            return baseCooldown * Config.CooldownMultiplier;
        }

        static int CooldownGroup(WizardAction action)
        {
            switch (action)
            {
                case WizardAction.WallExit0:
                case WizardAction.WallExit1:
                case WizardAction.WallExit2:
                case WizardAction.WallExit3: return CdWall;
                case WizardAction.Spike: return CdSpike;
                case WizardAction.IceOrb: return CdOrb;
                case WizardAction.ReverseControls: return CdReverse;
                default: throw new ArgumentOutOfRangeException(nameof(action), action, null);
            }
        }

        void StartCooldown(WizardAction action) =>
            cooldownLeft[CooldownGroup(action)] = CooldownDuration(action);

        // ---------------------------------------------------------------- Duvar

        ActionResult PlaceWall(int exitIndex)
        {
            if (exitIndex < 0 || exitIndex >= Map.Exits.Count) return ActionResult.Invalid;
            if (exitClosed[exitIndex]) return ActionResult.Invalid;

            // Oyuncunun durduğu ya da girmekte olduğu kareye duvar konmuyor.
            var front = Map.ExitFronts[exitIndex];
            if (front == MoveFrom || front == MoveTo) return ActionResult.Invalid;

            // FIFO: sınır doluysa en eski duvar yıkılıyor. 4 çıkış ve en fazla 3 duvar → en az 1 çıkış hep açık.
            if (wallExits.Count >= Config.MaxWalls) RemoveOldestWall();

            wallExits.Add(exitIndex);
            exitClosed[exitIndex] = true;
            WallsVersion++;
            OnWallPlaced(front);
            Emit(SimEventType.WallPlaced, front, exitIndex);
            StartCooldown((WizardAction)exitIndex);
            return ActionResult.Ok;
        }

        void RemoveOldestWall()
        {
            int exitIndex = wallExits[0];
            wallExits.RemoveAt(0);
            exitClosed[exitIndex] = false;
            WallsVersion++;
            Emit(SimEventType.WallRemoved, Map.ExitFronts[exitIndex], exitIndex);
        }

        /// <summary>Duvarın konduğu karedeki şeyler: küre orada patlar (Crushed), diken iptal olur, buz silinir.</summary>
        void OnWallPlaced(Int2 tile)
        {
            int spike = SpikeIndexAt(tile);
            if (spike >= 0) RetractSpike(spike);
            // TODO(Yasir): küre (feature/ice-orb), buz (feature/ice-orb).
        }

        bool IsWizardWall(Int2 p)
        {
            for (int i = 0; i < wallExits.Count; i++)
                if (Map.ExitFronts[wallExits[i]] == p) return true;
            return false;
        }

        // ---------------------------------------------------------------- Diğerleri

        /// <summary>Kılıç küreye yetişiyorsa küreyi keser. İsmail'in StepSword'u çağırır.</summary>
        bool TryCutOrb() => false; // TODO(Yasir): feature/ice-orb

        void TickWizardTimers(float dt)
        {
            for (int i = 0; i < CdCount; i++) cooldownLeft[i] = CountDown(cooldownLeft[i], dt);
            // TODO(Yasir): ters tuş süresi (feature/reverse-controls).
        }

        void StepOrb(float dt)
        {
            // TODO(Yasir): feature/ice-orb
        }

        // ---------------------------------------------------------------- Diken

        readonly List<Spike> spikes = new List<Spike>();

        /// <summary>Haritadaki dikenler (uyarıda ya da açık), atılma sırasıyla.</summary>
        public IReadOnlyList<Spike> Spikes => spikes;

        /// <summary>Karede diken (uyarıda ya da açık) var mı. Bot dikenli kareden kaçarken kullanır.</summary>
        public bool HasSpikeAt(Int2 tile) => SpikeIndexAt(tile) >= 0;

        /// <summary>Oyuncunun karesine (PlayerCurrentTile) diken atar. Aynı karede diken varsa yerini alır.</summary>
        ActionResult PlaceSpike()
        {
            var tile = PlayerCurrentTile;
            int old = SpikeIndexAt(tile);
            if (old >= 0) spikes.RemoveAt(old); // Yerini alan diken için "çekildi" olayı yok, yeni uyarı geliyor.

            spikes.Add(new Spike(tile, Config.SpikeWarningTime));
            Emit(SimEventType.SpikeWarning, tile);
            StartCooldown(WizardAction.Spike);
            return ActionResult.Ok;
        }

        /// <summary>
        /// Uyarı bitince diken açılır, açık kalma süresi bitince çekilir. Açık dikenin üstündeki oyuncu hasar alır;
        /// dokunulmazlık 1 sn, açık kalma 2 sn olduğu için bir diken en fazla 2 can götürür.
        /// </summary>
        void StepSpikes(float dt)
        {
            for (int i = spikes.Count - 1; i >= 0; i--)
            {
                var spike = spikes[i];
                spike.PhaseLeft = CountDown(spike.PhaseLeft, dt);
                if (spike.PhaseLeft > 0f) continue;

                if (spike.IsRaised)
                {
                    RetractSpike(i);
                }
                else
                {
                    spike.IsRaised = true;
                    spike.PhaseLeft = Config.SpikeActiveTime;
                    Emit(SimEventType.SpikeRaised, spike.Tile);
                }
            }

            var playerTile = PlayerCurrentTile;
            for (int i = 0; i < spikes.Count; i++)
            {
                if (spikes[i].IsRaised && spikes[i].Tile == playerTile)
                {
                    TryDamage();
                    break; // Bir karede tek diken olabilir.
                }
            }
        }

        void RetractSpike(int index)
        {
            var tile = spikes[index].Tile;
            spikes.RemoveAt(index);
            Emit(SimEventType.SpikeRetracted, tile);
        }

        int SpikeIndexAt(Int2 tile)
        {
            for (int i = 0; i < spikes.Count; i++)
                if (spikes[i].Tile == tile) return i;
            return -1;
        }

        void StepIce(float dt)
        {
            // TODO(Yasir): buzun erimesi (feature/ice-orb)
        }
    }
}
