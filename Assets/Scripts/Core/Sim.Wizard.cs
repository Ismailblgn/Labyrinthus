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
            if (action == WizardAction.IceOrb) return LaunchOrb();
            if (action == WizardAction.ReverseControls) return StartReverse();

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

            // Oyuncu kapıya yeterince yaklaştıysa artık kapatılamaz: büyücü erken tahmin etmek zorunda.
            if (Config.WallBlockedNearPlayer > 0)
            {
                int d = ComputePlayerField()[front];
                if (d >= 0 && d <= Config.WallBlockedNearPlayer) return ActionResult.Invalid;
            }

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
            // Duvar karesi artık kapalı olduğu için ezilen kürenin patlaması buz bırakmaz.
            if (Orb != null && Orb.Occupies(tile)) Explode(tile, OrbEndReason.Crushed);

            int spike = SpikeIndexAt(tile);
            if (spike >= 0) RetractSpike(spike);

            if (ice.Remove(tile)) Emit(SimEventType.IceMelted, tile);
        }

        bool IsWizardWall(Int2 p)
        {
            for (int i = 0; i < wallExits.Count; i++)
                if (Map.ExitFronts[wallExits[i]] == p) return true;
            return false;
        }

        // ---------------------------------------------------------------- Buz küresi

        /// <summary>Haritadaki küre, yoksa null. Aynı anda en fazla 1 küre olur.</summary>
        public IceOrb Orb { get; private set; }

        /// <summary>Kılıçla kesilen küre sayısı (ödül için).</summary>
        public int OrbsCut { get; private set; }

        // Küre ve doğma yeri için oyuncunun karesinden BFS. Bir kez ayrılıp tekrar kullanılıyor.
        DistanceField playerField;

        DistanceField ComputePlayerField()
        {
            if (playerField == null) playerField = new DistanceField(Map.Width, Map.Height);
            playerField.Compute(PlayerCurrentTile, IsBlocked);
            return playerField;
        }

        /// <summary>
        /// Küre oyuncudan BFS mesafesi Config.OrbSpawnDistance olan bir karede doğar: oyuncunun son hareket yönünün
        /// en tersinde kalan (Dot en küçük), eşitlikte rastgele. O mesafede kare yoksa ulaşılabilen en uzak kare.
        /// Çıkış kareleri aday olmaz. Haritada küre varsa ya da aday yoksa Invalid.
        /// </summary>
        ActionResult LaunchOrb()
        {
            if (Orb != null) return ActionResult.Invalid;

            var field = ComputePlayerField();
            var player = PlayerCurrentTile;
            var dir = LastMoveDirection.ToInt2();

            for (int d = System.Math.Min(Config.OrbSpawnDistance, field.MaxDistance); d >= 1; d--)
            {
                var candidates = field.TilesAtDistance(d);
                candidates.RemoveAll(t => Map.IsExit(t));
                if (candidates.Count == 0) continue;

                int bestDot = int.MaxValue;
                var best = new List<Int2>();
                foreach (var c in candidates)
                {
                    int dot = Int2.Dot(c - player, dir);
                    if (dot < bestDot)
                    {
                        bestDot = dot;
                        best.Clear();
                    }
                    if (dot == bestDot) best.Add(c);
                }

                var tile = best[Rng.Next(best.Count)];
                Orb = new IceOrb(tile, Config.OrbLifetime);
                Emit(SimEventType.OrbSpawned, tile);
                StartCooldown(WizardAction.IceOrb);
                return ActionResult.Ok;
            }

            return ActionResult.Invalid;
        }

        /// <summary>
        /// Süre dolunca küre kendi karesinde patlar. Küre her kareye varınca oyuncunun karesinden BFS yapıp
        /// mesafesi en küçük komşuya geçer (duvardan geçmez, dikenin üstünden geçer). Oyuncuya değince
        /// oyuncunun karesinde patlar.
        /// </summary>
        void StepOrb(float dt)
        {
            if (Orb == null) return;

            Orb.LifeLeft = CountDown(Orb.LifeLeft, dt);
            if (Orb.LifeLeft <= 0f)
            {
                Explode(Orb.CurrentTile, OrbEndReason.Expired);
                return;
            }

            MoveOrb(dt);

            if (OrbDistanceToPlayer() < Config.OrbHitDistance)
                Explode(PlayerCurrentTile, OrbEndReason.HitPlayer);
        }

        void MoveOrb(float dt)
        {
            float remaining = dt;
            for (int i = 0; i < MaxTilesPerStep && remaining > TimeEpsilon; i++)
            {
                if (!Orb.IsMoving)
                {
                    if (!ComputePlayerField().TryStepToward(Orb.MoveFrom, out var next)) return;
                    Orb.MoveTo = next;
                    Orb.MoveProgress = 0f;
                    Orb.IsMoving = true;
                }

                float timeToArrive = (1f - Orb.MoveProgress) / Config.OrbSpeed;
                if (remaining + TimeEpsilon < timeToArrive)
                {
                    Orb.MoveProgress += remaining * Config.OrbSpeed;
                    return;
                }

                remaining -= timeToArrive;
                Orb.MoveFrom = Orb.MoveTo;
                Orb.MoveProgress = 0f;
                Orb.IsMoving = false;
            }
        }

        float OrbDistanceToPlayer()
        {
            float dx = Orb.X - PlayerX, dy = Orb.Y - PlayerY;
            return (float)System.Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Kılıç küreye yetişiyorsa (merkezden merkeze Config.SwordRange) küreyi keser. İsmail'in StepSword'u çağırır.</summary>
        bool TryCutOrb()
        {
            if (Orb == null || OrbDistanceToPlayer() >= Config.SwordRange) return false;
            OrbsCut++;
            Explode(Orb.CurrentTile, OrbEndReason.Cut);
            return true;
        }

        /// <summary>
        /// Kürenin bütün patlamaları buradan geçer: küre kalkar, merkezden Config.IceRadius kadar buz yayılır.
        /// Değdiyse oyuncu hasar alır (dokunulmazsa almaz, küre yine patlar).
        /// </summary>
        void Explode(Int2 center, OrbEndReason reason)
        {
            Orb = null;
            Emit(SimEventType.OrbExploded, center, (int)reason);
            SpreadIce(center);
            if (reason == OrbEndReason.HitPlayer) TryDamage();
        }

        // ---------------------------------------------------------------- Buz

        readonly Dictionary<Int2, float> ice = new Dictionary<Int2, float>();
        readonly List<Int2> meltBuffer = new List<Int2>();

        /// <summary>Buzlu kareler ve erimelerine kalan süre (sn).</summary>
        public IReadOnlyDictionary<Int2, float> IceTiles => ice;

        /// <summary>Oyuncunun karesi (PlayerCurrentTile) buzlu mu.</summary>
        public bool IsOnIce => ice.ContainsKey(PlayerCurrentTile);

        /// <summary>
        /// Merkezden buz yayar. Buz duvarın (büyücününki dahil) arkasına geçmez. Zaten buzlu karede erime süresi
        /// yenilenir, üst üste binmez. IceAdded olayının Value'su merkezden adım sayısı.
        /// </summary>
        internal void SpreadIce(Int2 center)
        {
            foreach (var (tile, step) in IceSpread.GetIceTiles(center, Config.IceRadius, IsBlocked))
            {
                ice[tile] = Config.IceMeltTime;
                Emit(SimEventType.IceAdded, tile, step);
            }
        }

        void StepIce(float dt)
        {
            if (ice.Count == 0) return;

            meltBuffer.Clear();
            meltBuffer.AddRange(ice.Keys);
            foreach (var tile in meltBuffer)
            {
                float left = CountDown(ice[tile], dt);
                if (left > 0f)
                {
                    ice[tile] = left;
                }
                else
                {
                    ice.Remove(tile);
                    Emit(SimEventType.IceMelted, tile);
                }
            }
        }

        // ---------------------------------------------------------------- Ters tuş

        /// <summary>Oyuncunun yön tuşları ters mi. Çevirme İsmail'in girdi katmanında (ApplyInputEffects).</summary>
        public bool IsReversed => ReverseLeft > 0f;

        /// <summary>Ters tuşun kalan süresi (sn), etkin değilse 0.</summary>
        public float ReverseLeft { get; private set; }

        /// <summary>
        /// Yönleri Config.ReverseDuration boyunca ters çevirir. Etki sürerken tekrar seçilirse süre yenilenir,
        /// ReverseStarted tekrar yayınlanmaz.
        /// </summary>
        ActionResult StartReverse()
        {
            bool wasReversed = IsReversed;
            ReverseLeft = Config.ReverseDuration;
            if (!wasReversed) Emit(SimEventType.ReverseStarted, PlayerCurrentTile);
            StartCooldown(WizardAction.ReverseControls);
            return ActionResult.Ok;
        }

        // ---------------------------------------------------------------- Sayaçlar

        void TickWizardTimers(float dt)
        {
            for (int i = 0; i < CdCount; i++) cooldownLeft[i] = CountDown(cooldownLeft[i], dt);

            if (ReverseLeft > 0f)
            {
                ReverseLeft = CountDown(ReverseLeft, dt);
                if (ReverseLeft <= 0f) Emit(SimEventType.ReverseEnded, PlayerCurrentTile);
            }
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
            if (old >= 0) RetractSpike(old); // Her SpikeWarning'in bir SpikeRetracted'ı olsun diye.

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
    }
}
