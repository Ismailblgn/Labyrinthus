using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Labyrinthus.Core
{
    /// <summary>Bir ön eğitim turunun özeti (log satırı ve öğrenme grafiği için).</summary>
    public sealed class EpisodeStats
    {
        public int Episode;          // 1'den başlıyor
        public int MapId;
        public float CooldownMultiplier;
        public Outcome Outcome;
        public float Duration;       // sn
        public float TotalReward;    // büyücünün turdaki toplam ödülü
        public float Epsilon;        // tur sonundaki eğitim epsilonu
        public int[] ActionCounts = new int[WizardActions.Count];

        /// <summary>Büyücü kazandı: oyuncu öldü ya da süre bitti.</summary>
        public bool WizardWon => Outcome == Outcome.Died || Outcome == Outcome.TimeUp;
    }

    /// <summary>Ön eğitim ayarları (Prototipten Öğrenilenler, bölüm 10).</summary>
    public sealed class PretrainSettings
    {
        public int Seed = 12345;
        public float[] CooldownMultipliers = { 0.7f, 1f, 1.5f };
        public BotSettings Bot;   // null: varsayılan bot
        public DqnSettings Dqn;   // null: oyundaki ayarlar

        /// <summary>Güvenlik sınırı: tur süresi dolmadan bitmeyen bir tur olmamalı (180 sn = 3600 adım).</summary>
        public int MaxStepsPerEpisode = 5000;
    }

    /// <summary>
    /// Ön eğitim: büyücü (DQN, eğitim modunda) kural tabanlı bota karşı turlar oynuyor.
    /// Her tur rastgele harita, rastgele cooldown çarpanı (0,7 / 1 / 1,5) ve rastgele başlangıç noktası.
    /// Döngü: <c>bot.Act → sim.Step → brain.Tick</c>, <c>brain.RoundFinished</c> olana kadar. Çizim yok, Unity yok;
    /// Editor menüsü ve komut satırı (PretrainMenu) bunu çağırıp sonuçları dosyalara yazıyor.
    /// Aynı seed ve aynı haritalarla aynı sonuç.
    /// </summary>
    public sealed class Pretrainer
    {
        readonly IReadOnlyList<MapData> maps;
        readonly PretrainSettings settings;
        readonly Random rng;
        readonly List<EpisodeStats> history = new List<EpisodeStats>();

        /// <param name="start">Önceki bir eğitimden devam etmek için; null ise sıfırdan.</param>
        public Pretrainer(IReadOnlyList<MapData> maps, PretrainSettings settings = null, DqnSaveData start = null)
        {
            if (maps == null || maps.Count == 0) throw new ArgumentException("En az bir harita gerekli.", nameof(maps));
            this.maps = maps;
            this.settings = settings ?? new PretrainSettings();
            if (this.settings.CooldownMultipliers == null || this.settings.CooldownMultipliers.Length == 0)
                throw new ArgumentException("En az bir cooldown çarpanı gerekli.", nameof(settings));

            rng = new Random(this.settings.Seed);
            Agent = new DqnAgent(rng, this.settings.Dqn);
            if (start != null) Agent.Load(start);
        }

        public DqnAgent Agent { get; }
        public IReadOnlyList<EpisodeStats> History => history;

        /// <summary>Bir tur oynar ve özetini döndürür.</summary>
        public EpisodeStats RunEpisode()
        {
            var map = maps[rng.Next(maps.Count)];
            float multiplier = settings.CooldownMultipliers[rng.Next(settings.CooldownMultipliers.Length)];
            var config = new SimConfig { CooldownMultiplier = multiplier };

            var sim = new Sim(map, config, rng);
            var bot = new BotPlayer(sim, rng, settings.Bot);
            var brain = new WizardBrain(sim, Agent, true);

            for (int step = 0; !brain.RoundFinished; step++)
            {
                if (step >= settings.MaxStepsPerEpisode)
                    throw new InvalidOperationException("Tur " + settings.MaxStepsPerEpisode + " adımda bitmedi.");
                var dir = bot.Act(out bool sword);
                sim.Step(config.StepDt, dir, sword);
                brain.Tick();
            }

            var stats = new EpisodeStats
            {
                Episode = history.Count + 1,
                MapId = map.Id,
                CooldownMultiplier = multiplier,
                Outcome = sim.Outcome,
                Duration = sim.ElapsedTime,
                TotalReward = brain.EpisodeReward,
                Epsilon = Agent.TrainingEpsilon,
            };
            for (int a = 0; a < WizardActions.Count; a++) stats.ActionCounts[a] = brain.ActionCount((WizardAction)a);

            history.Add(stats);
            return stats;
        }

        /// <summary>
        /// <paramref name="episodes"/> tur oynar. <paramref name="onEpisode"/> her turdan sonra çağrılır;
        /// false döndürürse durur (iptal). Oynanan tur sayısını döndürür.
        /// </summary>
        public int Run(int episodes, Func<EpisodeStats, bool> onEpisode = null)
        {
            if (episodes < 0) throw new ArgumentOutOfRangeException(nameof(episodes));
            for (int i = 0; i < episodes; i++)
            {
                var stats = RunEpisode();
                if (onEpisode != null && !onEpisode(stats)) return i + 1;
            }
            return episodes;
        }

        /// <summary>Turların [from, from + count) aralığında büyücünün kazanma oranı (0–1); aralık boşsa 0.</summary>
        public static float WizardWinRate(IReadOnlyList<EpisodeStats> stats, int from, int count)
        {
            int end = Math.Min(stats.Count, from + count);
            from = Math.Max(0, from);
            if (end <= from) return 0f;
            int wins = 0;
            for (int i = from; i < end; i++) if (stats[i].WizardWon) wins++;
            return (float)wins / (end - from);
        }

        /// <summary>Turların [from, from + count) aralığında ortalama ödül; aralık boşsa 0.</summary>
        public static float AverageReward(IReadOnlyList<EpisodeStats> stats, int from, int count)
        {
            int end = Math.Min(stats.Count, from + count);
            from = Math.Max(0, from);
            if (end <= from) return 0f;
            double sum = 0;
            for (int i = from; i < end; i++) sum += stats[i].TotalReward;
            return (float)(sum / (end - from));
        }

        /// <summary>İlk ve son 100 turun özeti (Editor konsolu ve README için).</summary>
        public static string Summary(IReadOnlyList<EpisodeStats> stats)
        {
            int n = stats.Count;
            int window = Math.Min(100, n);
            var inv = CultureInfo.InvariantCulture;
            return string.Format(inv,
                "{0} tur. Büyücünün kazanma oranı: ilk {1} tur %{2:0}, son {1} tur %{3:0}. Ortalama ödül: {4:0.00} → {5:0.00}.",
                n, window,
                100f * WizardWinRate(stats, 0, window), 100f * WizardWinRate(stats, n - window, window),
                AverageReward(stats, 0, window), AverageReward(stats, n - window, window));
        }
    }

    /// <summary>pretrain_log.csv (bölüm 10). Sayılar InvariantCulture ile: Türkçe Windows'ta ondalık virgül CSV'yi bozuyor.</summary>
    public static class PretrainLog
    {
        public const string Header =
            "episode,map,cooldown_mult,outcome,winner,duration_s,total_reward,epsilon," +
            "wall_1,wall_2,wall_3,wall_4,spike,ice_orb,reverse,wait";

        /// <summary>Bir satır. map: harita numarası (1'den), winner: wizard / player.</summary>
        public static string Row(EpisodeStats s)
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append(s.Episode.ToString(inv)).Append(',')
              .Append((s.MapId + 1).ToString(inv)).Append(',')
              .Append(s.CooldownMultiplier.ToString("0.0##", inv)).Append(',')
              .Append(s.Outcome).Append(',')
              .Append(s.WizardWon ? "wizard" : "player").Append(',')
              .Append(s.Duration.ToString("0.00", inv)).Append(',')
              .Append(s.TotalReward.ToString("0.000", inv)).Append(',')
              .Append(s.Epsilon.ToString("0.0000", inv));
            foreach (int c in s.ActionCounts) sb.Append(',').Append(c.ToString(inv));
            return sb.ToString();
        }

        public static string Build(IReadOnlyList<EpisodeStats> stats)
        {
            var sb = new StringBuilder();
            sb.Append(Header).Append('\n');
            foreach (var s in stats) sb.Append(Row(s)).Append('\n');
            return sb.ToString();
        }
    }
}
