using System;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Bir tur. Saf C#, UnityEngine yok; sabit adımlı Step(dt) ile ilerler.
    /// Bot ve insan oyuncu aynı Step çağrısını kullanır, büyücü (DQN ya da test tuşları) Execute'u kullanır.
    ///
    /// Dosyalar:
    ///   Sim.cs         ortak kısım: kurulum, Step sırası, tur sonu, olaylar
    ///   Sim.Player.cs  İsmail: hareket, can, dokunulmazlık, kılıç, süre, girdi katmanı
    ///   Sim.Wizard.cs  Yasir:  büyücünün aksiyonları, cooldown'lar, duvar, diken, küre, buz, ters tuş
    /// </summary>
    public sealed partial class Sim
    {
        public MapData Map { get; }
        public SimConfig Config { get; }

        readonly Random rng;

        public Outcome Outcome { get; private set; } = Outcome.Running;
        public bool IsOver => Outcome != Outcome.Running;

        /// <summary>Oyuncu bir çıkışa ulaştıysa o çıkışın sırası, yoksa -1.</summary>
        public int EscapedExitIndex { get; private set; } = -1;

        /// <summary>Hasar sonrası kalan can.</summary>
        public event Action<int> Damaged;
        public event Action<Outcome> RoundEnded;
        /// <summary>Görsel ve ses için olaylar.</summary>
        public event Action<SimEvent> Events;

        /// <summary>Başlangıç noktası haritanın adaylarından rastgele seçilir.</summary>
        public Sim(MapData map, SimConfig config, Random rng)
            : this(map, config, PickSpawn(map, rng), rng)
        {
        }

        public Sim(MapData map, SimConfig config, Int2 spawn, Random rng = null)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Config = config ?? throw new ArgumentNullException(nameof(config));
            this.rng = rng ?? new Random(0);
            if (map.IsWall(spawn)) throw new ArgumentException("Başlangıç noktası duvar: " + spawn, nameof(spawn));

            InitPlayer(spawn);
            InitWizard();
        }

        static Int2 PickSpawn(MapData map, Random rng)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (map.Spawns.Count == 0) throw new ArgumentException("Haritada başlangıç noktası yok.", nameof(map));
            return map.Spawns[rng.Next(map.Spawns.Count)];
        }

        /// <summary>
        /// Simülasyonu dt kadar ilerletir. Sıra: sayaçlar → ters tuş → hareket → kılıç → küre → diken → buz → süre.
        /// Tur bittiyse hiçbir şey yapmaz.
        /// </summary>
        public void Step(float dt, Direction input, bool swordPressed = false)
        {
            if (IsOver) return;

            TickPlayerTimers(dt);
            TickWizardTimers(dt);
            input = ApplyInputEffects(input);

            StepMovement(dt, input);
            if (IsOver) return;
            StepSword(swordPressed);
            if (IsOver) return;
            StepOrb(dt);
            if (IsOver) return;
            StepSpikes(dt);
            if (IsOver) return;
            StepIce(dt);
            if (IsOver) return;
            StepRoundTimer(dt);
        }

        /// <summary>Harita duvarı, harita dışı ya da büyücünün duvarı ise true.</summary>
        public bool IsBlocked(Int2 p) => Map.IsWall(p) || IsWizardWall(p);

        /// <summary>Turu bitirir. Testler de kullanabilsin diye internal.</summary>
        internal void EndRound(Outcome outcome, int exitIndex = -1)
        {
            if (IsOver) return;
            Outcome = outcome;
            EscapedExitIndex = exitIndex;
            RoundEnded?.Invoke(outcome);
        }

        void Emit(SimEventType type, Int2 tile, int value = 0) => Events?.Invoke(new SimEvent(type, tile, value));

        void RaiseDamaged(int livesLeft) => Damaged?.Invoke(livesLeft);

        /// <summary>Sim'in rastgele sayı üreteci (küre doğma yerindeki eşitlik gibi durumlar için).</summary>
        internal Random Rng => rng;

        /// <summary>
        /// Sayaç azaltma. 0,05'lik adımların toplamı tam 0'a inmediği için 1e-4'ün altı 0 sayılıyor.
        /// Bütün sayaçlar bunu kullanmalı, yoksa testler rastgele kırılıyor.
        /// </summary>
        internal static float CountDown(float value, float dt)
        {
            float left = value - dt;
            return left <= TimeEpsilon ? 0f : left;
        }

        internal const float TimeEpsilon = 1e-4f;
    }
}
