using System;
using System.Collections.Generic;

namespace Labyrinthus.Core
{
    /// <summary>Botun ayarları (Prototipten Öğrenilenler, bölüm 10). Testler değiştirebiliyor.</summary>
    public sealed class BotSettings
    {
        public int SpikeCost = 25;            // dikenli (uyarılı ya da açık) kareye girmenin ek maliyeti
        public int IceCost = 2;               // buzlu kareye girmenin ek maliyeti
        public double DetourChance = 0.1;     // kavşakta (3+ açık komşu) yanlış yola sapma olasılığı
        public int DetourMinTiles = 2;
        public int DetourMaxTiles = 5;
        public int ReverseConfusedTiles = 3;  // ters tuş başladıktan sonra şaşırabileceği kare sayısı
        public double ReverseConfusedChance = 0.5;
        public double ReverseConfusedNearSpikeChance = 0.8; // 2 kare içinde diken varken (panik)
        public int ReverseSpikePanicRange = 2;
        public float SwordRange = 1.1f;       // küre bu kadar yakınsa kılıç

        // İnsan gibi hata: kusursuz savunan botla model diken ve küreyi işe yaramaz sanıyordu.
        public double SwordReactChance = 0.5; // her küre için: kılıcı sallayacak mı
        public double SpikeMissChance = 0.3;  // her diken için: uyarıyı görmeyip yolunu ona göre çizmeyecek mi
    }

    /// <summary>
    /// Ön eğitimde büyücünün karşısında oynayan kural tabanlı oyuncu (yapay zekâlı değil).
    /// Her adımda <see cref="Act"/> ile yön ve kılıç kararı verir; aynı <c>Sim.Step</c> çağrısını insan oyuncu gibi kullanır.
    ///
    /// - Yol: hedef çıkıştan geriye Dijkstra. Kareye girmenin maliyeti 1, dikenliyse +25, buzluysa +2. Sadece ortam
    ///   değişince (duvarlar, dikenler, buzlu kare sayısı, hedef) yeniden hesaplanıyor.
    /// - Sim yönü kare merkezinde okuduğu için karar, hareket hâlindeyken varılacak kare (MoveTo) için veriliyor.
    /// - Hedef: tur başında rastgele açık çıkış; kapanırsa başka bir açık çıkış (model tek çıkışı kapatmayı ezberlemesin).
    /// - Kavşakta %10 olasılıkla 2–5 kare yanlış yola sapma (geldiği yöne dönmeden).
    /// - Ters tuş: başladıktan sonraki ilk 3 karede %50 olasılıkla (2 kare içinde diken varsa %80, panik) telafi etmiyor,
    ///   sonra yönü ters gönderiyor.
    /// - Küre 1,1 karenin içine girince kılıç; ama her kürede %50 olasılıkla hiç tepki vermiyor.
    /// - Her dikenin uyarısını %30 olasılıkla görmüyor (o diken yol maliyetine girmiyor).
    /// </summary>
    public sealed class BotPlayer
    {
        const int Infinity = int.MaxValue;

        readonly Sim sim;
        readonly Random rng;
        readonly BotSettings settings;
        readonly int[] costToGo;
        readonly SortedSet<(int cost, int index)> open = new SortedSet<(int cost, int index)>();
        readonly List<int> candidates = new List<int>(4);

        // Ortamın son hesaplandığı hâli
        int pathTarget = -1;
        int pathWallsVersion = -1;
        int pathSpikeSignature;
        int pathIceCount = -1;

        // Karar
        Int2 decidedTile;
        bool hasDecision;
        Int2 cameFrom;
        bool hasCameFrom;
        Direction planned = Direction.None;
        int detourLeft;

        // Ters tuş
        bool wasReversed;
        int confusedLeft;
        bool reverseChoiceMade;
        bool compensate = true;

        // Hatalar: her küre ve diken için bir kez verilen karar
        IceOrb lastOrb;
        bool reactToOrb;
        readonly List<(Spike spike, bool noticed)> knownSpikes = new List<(Spike, bool)>();

        public BotPlayer(Sim sim, Random rng, BotSettings settings = null)
        {
            this.sim = sim ?? throw new ArgumentNullException(nameof(sim));
            this.rng = rng ?? throw new ArgumentNullException(nameof(rng));
            this.settings = settings ?? new BotSettings();
            costToGo = new int[sim.Map.Width * sim.Map.Height];
            TargetExit = PickOpenExit(-1);
        }

        /// <summary>Hedeflenen çıkışın sırası; açık çıkış yoksa -1.</summary>
        public int TargetExit { get; private set; }

        /// <summary>Yanlış yolda mı (test ve debug için).</summary>
        public bool IsDetouring => detourLeft > 0;

        /// <summary>Bu adımın girdisi. Her sim.Step'ten önce çağrılır.</summary>
        public Direction Act(out bool sword)
        {
            sword = ShouldSwing();
            if (sim.IsOver) return Direction.None;

            if (TargetExit < 0 || sim.IsExitClosed(TargetExit))
            {
                TargetExit = PickOpenExit(TargetExit);
                hasDecision = false;
            }
            if (TargetExit < 0) return Direction.None;

            if (EnvironmentChanged())
            {
                ComputeCostToGo();
                if (!IsDetouring) hasDecision = false; // yeni duruma göre yeniden planla
            }

            // Sim yönü kare merkezinde okuyor: hareket hâlindeyse varılacak kare için karar ver.
            var tile = sim.IsMoving ? sim.MoveTo : sim.PlayerTile;
            if (!hasDecision || tile != decidedTile)
            {
                if (hasDecision && tile != decidedTile)
                {
                    cameFrom = decidedTile;
                    hasCameFrom = true;
                }
                planned = Plan(tile);
                decidedTile = tile;
                hasDecision = true;
                reverseChoiceMade = false;
            }

            return ApplyReverse(planned);
        }

        bool ShouldSwing()
        {
            var orb = sim.Orb;
            if (orb != lastOrb)
            {
                lastOrb = orb;
                reactToOrb = orb != null && rng.NextDouble() < settings.SwordReactChance;
            }
            if (orb == null || !reactToOrb || !sim.SwordReady) return false;
            float dx = orb.X - sim.PlayerX, dy = orb.Y - sim.PlayerY;
            return dx * dx + dy * dy < settings.SwordRange * settings.SwordRange;
        }

        Direction ApplyReverse(Direction dir)
        {
            bool reversed = sim.IsReversed;
            if (reversed && !wasReversed) confusedLeft = settings.ReverseConfusedTiles;
            wasReversed = reversed;
            if (!reversed || dir == Direction.None) return dir;

            // Duruyorsa girdi bu adımda okunacak: her deneme ayrı karar (duvara takılıp kalmasın).
            if (!sim.IsMoving) reverseChoiceMade = false;
            if (!reverseChoiceMade)
            {
                compensate = true;
                if (confusedLeft > 0)
                {
                    confusedLeft--;
                    double chance = SpikeNear(sim.PlayerCurrentTile, settings.ReverseSpikePanicRange)
                        ? settings.ReverseConfusedNearSpikeChance
                        : settings.ReverseConfusedChance;
                    compensate = rng.NextDouble() >= chance;
                }
                reverseChoiceMade = true;
            }
            return compensate ? dir.Opposite() : dir;
        }

        Direction Plan(Int2 tile)
        {
            // Yanlış yolda devam
            if (detourLeft > 0)
            {
                detourLeft--;
                int next = RandomNeighbor(tile, excludeIndex: -1);
                if (next >= 0) return DirectionTo(tile, next);
                detourLeft = 0;
            }

            int best = BestNeighbor(tile);

            // Kavşakta sapma
            if (best >= 0 && OpenNeighborCount(tile) >= 3 && rng.NextDouble() < settings.DetourChance)
            {
                int wrong = RandomNeighbor(tile, excludeIndex: best);
                if (wrong >= 0)
                {
                    detourLeft = rng.Next(settings.DetourMinTiles, settings.DetourMaxTiles + 1) - 1;
                    return DirectionTo(tile, wrong);
                }
            }

            if (best >= 0) return DirectionTo(tile, best);

            // Hedefe yol yok: rastgele bir açık komşu, çıkmaz sokaktaysa geri.
            int any = RandomNeighbor(tile, excludeIndex: -1);
            if (any < 0 && hasCameFrom && !sim.IsBlocked(cameFrom)) any = Index(cameFrom);
            return any >= 0 ? DirectionTo(tile, any) : Direction.None;
        }

        int BestNeighbor(Int2 tile)
        {
            int best = -1;
            long bestCost = long.MaxValue;
            foreach (var d in Int2.Neighbors4)
            {
                var n = tile + d;
                if (sim.IsBlocked(n)) continue;
                int i = Index(n);
                if (costToGo[i] == Infinity) continue;
                long c = (long)EnterCost(n) + costToGo[i];
                if (c < bestCost)
                {
                    bestCost = c;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>Geldiği kare ve <paramref name="excludeIndex"/> dışındaki rastgele açık komşu; yoksa -1.</summary>
        int RandomNeighbor(Int2 tile, int excludeIndex)
        {
            candidates.Clear();
            foreach (var d in Int2.Neighbors4)
            {
                var n = tile + d;
                if (sim.IsBlocked(n)) continue;
                if (hasCameFrom && n == cameFrom) continue;
                int i = Index(n);
                if (i == excludeIndex) continue;
                candidates.Add(i);
            }
            return candidates.Count > 0 ? candidates[rng.Next(candidates.Count)] : -1;
        }

        int OpenNeighborCount(Int2 tile)
        {
            int count = 0;
            foreach (var d in Int2.Neighbors4)
                if (!sim.IsBlocked(tile + d)) count++;
            return count;
        }

        int PickOpenExit(int except)
        {
            candidates.Clear();
            for (int i = 0; i < sim.Map.Exits.Count; i++)
                if (i != except && !sim.IsExitClosed(i)) candidates.Add(i);
            return candidates.Count > 0 ? candidates[rng.Next(candidates.Count)] : -1;
        }

        bool EnvironmentChanged()
        {
            int spikes = SpikeSignature();
            int iceCount = sim.IceTiles.Count;
            if (pathTarget == TargetExit && pathWallsVersion == sim.WallsVersion &&
                pathSpikeSignature == spikes && pathIceCount == iceCount) return false;

            pathTarget = TargetExit;
            pathWallsVersion = sim.WallsVersion;
            pathSpikeSignature = spikes;
            pathIceCount = iceCount;
            return true;
        }

        /// <summary>Görülen dikenlerin imzası; yeni dikenler için görüp görmeme kararını da burada veriyor.</summary>
        int SpikeSignature()
        {
            for (int i = knownSpikes.Count - 1; i >= 0; i--)
                if (!Contains(sim.Spikes, knownSpikes[i].spike)) knownSpikes.RemoveAt(i);
            foreach (var s in sim.Spikes)
                if (KnownIndex(s) < 0) knownSpikes.Add((s, rng.NextDouble() >= settings.SpikeMissChance));

            unchecked
            {
                int h = 0;
                foreach (var k in knownSpikes)
                    if (k.noticed) h = h * 31 + Index(k.spike.Tile) + 1;
                return h;
            }
        }

        static bool Contains(IReadOnlyList<Spike> list, Spike s)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == s) return true;
            return false;
        }

        int KnownIndex(Spike s)
        {
            for (int i = 0; i < knownSpikes.Count; i++) if (knownSpikes[i].spike == s) return i;
            return -1;
        }

        /// <summary>Kareye (Manhattan) <paramref name="range"/> içinde diken var mı (görülsün görülmesin).</summary>
        bool SpikeNear(Int2 tile, int range)
        {
            foreach (var s in sim.Spikes)
                if (Math.Abs(s.Tile.X - tile.X) + Math.Abs(s.Tile.Y - tile.Y) <= range) return true;
            return false;
        }

        bool NoticedSpikeAt(Int2 tile)
        {
            foreach (var k in knownSpikes)
                if (k.noticed && k.spike.Tile == tile) return true;
            return false;
        }

        /// <summary>Hedef çıkıştan geriye Dijkstra: her karenin hedefe kalan maliyeti.</summary>
        void ComputeCostToGo()
        {
            for (int i = 0; i < costToGo.Length; i++) costToGo[i] = Infinity;
            var exit = sim.Map.Exits[TargetExit];
            if (sim.IsBlocked(exit)) return;

            open.Clear();
            costToGo[Index(exit)] = 0;
            open.Add((0, Index(exit)));

            while (open.Count > 0)
            {
                var (cost, index) = open.Min;
                open.Remove(open.Min);
                var p = new Int2(index % sim.Map.Width, index / sim.Map.Width);
                int viaP = cost + EnterCost(p); // komşudan p'ye girmenin maliyeti

                foreach (var d in Int2.Neighbors4)
                {
                    var n = p + d;
                    if (sim.IsBlocked(n)) continue;
                    int ni = Index(n);
                    if (viaP >= costToGo[ni]) continue;
                    if (costToGo[ni] != Infinity) open.Remove((costToGo[ni], ni));
                    costToGo[ni] = viaP;
                    open.Add((viaP, ni));
                }
            }
        }

        int EnterCost(Int2 tile)
        {
            int cost = 1;
            if (NoticedSpikeAt(tile)) cost += settings.SpikeCost;
            if (sim.IceTiles.ContainsKey(tile)) cost += settings.IceCost;
            return cost;
        }

        int Index(Int2 p) => p.Y * sim.Map.Width + p.X;

        Direction DirectionTo(Int2 from, int toIndex)
        {
            var to = new Int2(toIndex % sim.Map.Width, toIndex / sim.Map.Width);
            return DirectionExtensions.FromDelta(to - from);
        }

        /// <summary>Testler için: karenin hedef çıkışa kalan maliyeti (ulaşılamıyorsa int.MaxValue).</summary>
        internal int CostToGo(Int2 tile) => costToGo[Index(tile)];
    }
}
