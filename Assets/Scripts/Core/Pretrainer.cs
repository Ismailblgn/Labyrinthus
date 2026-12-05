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

        /// <summary>Turların temel ayarları; her turda kopyalanıp cooldown çarpanı rastgele seçiliyor.</summary>
        public SimConfig Sim = new SimConfig();

        /// <summary>
        /// Ön eğitimde deneyim belleği 100.000 (oyundaki Çırak 10.000). 10.000'lik bellek uzun turlarda sadece son ~70 turu
        /// tutuyor ve büyücü zirveden sonra öğrendiğini unutuyordu (3000 turluk deney: son model %20 → %81).
        /// </summary>
        public DqnSettings Dqn = new DqnSettings { BufferCapacity = 100000 };

        /// <summary>Kaç turda bir doğrulama sınavı yapılacağı; 0 ise hiç (o zaman en iyi model = son model).</summary>
        public int ValidateEvery = 100;

        /// <summary>
        /// Doğrulama sınavı oyundaki koşullarda: Usta oyunda Orta zorlukta (epsilon 0,1, çarpan 1) oynuyor.
        /// Epsilon 0'lık sınav, %10 rastgele aksiyonla çöken kırılgan bir duvar döngüsünü (eps 0'da %82, oyunda %19) seçiyordu.
        /// 3 harita × 3 başlangıç × çarpanlar × bot seed'leri = 54 tur.
        /// </summary>
        public float ValidationEpsilon = 0.1f;
        public float[] ValidationMultipliers = { 1f };
        public int[] ValidationBotSeeds = { 1, 2, 3, 4, 5, 6 };

        /// <summary>Güvenlik sınırı: tur süresi dolmadan bitmeyen bir tur olmamalı (180 sn = 3600 adım).</summary>
        public int MaxStepsPerEpisode = 5000;
    }

    /// <summary>Bir doğrulama sınavının sonucu.</summary>
    public sealed class ValidationResult
    {
        public int Episode;         // kaçıncı eğitim turundan sonra
        public float WinRate;       // büyücünün kazanma oranı (0–1)
        public float AverageReward;
        public int Rounds;
    }

    /// <summary>
    /// Ön eğitim: büyücü (DQN, eğitim modunda) kural tabanlı bota karşı turlar oynuyor.
    /// Her tur rastgele harita, rastgele cooldown çarpanı (0,7 / 1 / 1,5) ve rastgele başlangıç noktası.
    /// Döngü: <c>bot.Act → sim.Step → brain.Tick</c>, <c>brain.RoundFinished</c> olana kadar. Çizim yok, Unity yok;
    /// Editor menüsü ve komut satırı (PretrainMenu) bunu çağırıp sonuçları dosyalara yazıyor.
    /// Aynı seed ve aynı haritalarla aynı sonuç.
    ///
    /// En iyi model: DQN zirveye çıktıktan sonra bozulabiliyor, bu yüzden son model değil en iyisi kaydediliyor.
    /// Her <see cref="PretrainSettings.ValidateEvery"/> turda oyundaki koşullarda sabit bir sınav (eğitim yok) oynatılıyor;
    /// en yüksek kazanma oranını (eşitlikte ödülü) alan modelin kopyası <see cref="BestModel"/>.
    /// </summary>
    public sealed class Pretrainer
    {
        static readonly float[] ValidationMultipliers = { 0.7f, 1f, 1.5f };

        readonly IReadOnlyList<MapData> maps;
        readonly PretrainSettings settings;
        readonly Random rng;
        readonly List<EpisodeStats> history = new List<EpisodeStats>();
        readonly List<ValidationResult> validations = new List<ValidationResult>();
        DqnSaveData best;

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
        public IReadOnlyList<ValidationResult> Validations => validations;

        /// <summary>En iyi doğrulama sonucu; henüz sınav yapılmadıysa null.</summary>
        public ValidationResult BestValidation { get; private set; }

        /// <summary>Kaydedilecek model: en iyi doğrulamadaki model; hiç sınav yapılmadıysa şu anki model.</summary>
        public DqnSaveData BestModel => best ?? Agent.ToSaveData();

        /// <summary>Bir tur oynar ve özetini döndürür.</summary>
        public EpisodeStats RunEpisode()
        {
            var map = maps[rng.Next(maps.Count)];
            float multiplier = settings.CooldownMultipliers[rng.Next(settings.CooldownMultipliers.Length)];
            var config = (settings.Sim ?? new SimConfig()).Clone();
            config.CooldownMultiplier = multiplier;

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
                if (settings.ValidateEvery > 0 && stats.Episode % settings.ValidateEvery == 0) Validate();
                if (onEpisode != null && !onEpisode(stats)) return i + 1;
            }
            return episodes;
        }

        /// <summary>Eğitimin özeti ve en iyi doğrulama (Editor konsolu için).</summary>
        public string Report()
        {
            string report = Summary(history);
            if (BestValidation == null) return report + " Doğrulama sınavı yapılmadı; kaydedilecek model son model.";
            return report + string.Format(CultureInfo.InvariantCulture,
                " En iyi doğrulama: %{0:0} (tur {1}, ortalama ödül {2:0.00}); kaydedilecek model bu.",
                100f * BestValidation.WinRate, BestValidation.Episode, BestValidation.AverageReward);
        }

        /// <summary>Doğrulama sınavı yapar; şimdiye kadarkinden iyiyse modeli en iyi olarak saklar.</summary>
        public ValidationResult Validate()
        {
            var result = Evaluate(Agent, maps, settings.ValidationBotSeeds, settings.Bot, settings.Sim,
                settings.ValidationMultipliers, settings.ValidationEpsilon);
            result.Episode = history.Count;
            validations.Add(result);

            if (BestValidation == null || result.WinRate > BestValidation.WinRate ||
                (result.WinRate == BestValidation.WinRate && result.AverageReward > BestValidation.AverageReward))
            {
                BestValidation = result;
                best = Agent.ToSaveData();
            }
            return result;
        }

        /// <summary>
        /// Sabit sınav: her harita × başlangıç noktası × cooldown çarpanı (varsayılan 0,7 / 1 / 1,5) × bot seed'i için bir tur.
        /// Büyücü öğrenmiyor. Rastgele aksiyonlar (epsilon) turun kendi seed'li rastgelesinden; aynı ajan ve aynı seed'lerle
        /// aynı sonuç.
        /// </summary>
        public static ValidationResult Evaluate(DqnAgent agent, IReadOnlyList<MapData> maps, int[] botSeeds, BotSettings bot = null,
            SimConfig baseConfig = null, float[] multipliers = null, float epsilon = 0f)
        {
            if (agent == null) throw new ArgumentNullException(nameof(agent));
            if (botSeeds == null || botSeeds.Length == 0) throw new ArgumentException("En az bir bot seed'i gerekli.", nameof(botSeeds));

            int rounds = 0, wins = 0;
            double reward = 0;
            foreach (var map in maps)
                foreach (var spawn in map.Spawns)
                    foreach (float multiplier in multipliers ?? ValidationMultipliers)
                        foreach (int seed in botSeeds)
                        {
                            var config = (baseConfig ?? new SimConfig()).Clone();
                            config.CooldownMultiplier = multiplier;
                            var sim = new Sim(map, config, spawn, new Random(seed * 7919 + map.Id));
                            var player = new BotPlayer(sim, new Random(seed), bot);
                            var brain = new WizardBrain(sim, agent, false, 0f);
                            if (epsilon > 0f)
                            {
                                var explore = new Random(seed * 104729 + map.Id);
                                brain.PolicyOverride = state => explore.NextDouble() < epsilon
                                    ? explore.Next(WizardActions.Count)
                                    : agent.SelectAction(state, 0f);
                            }
                            for (int step = 0; !brain.RoundFinished && step < 5000; step++)
                            {
                                var dir = player.Act(out bool sword);
                                sim.Step(config.StepDt, dir, sword);
                                brain.Tick();
                            }
                            rounds++;
                            if (sim.Outcome == Outcome.Died || sim.Outcome == Outcome.TimeUp) wins++;
                            reward += brain.EpisodeReward;
                        }

            return new ValidationResult
            {
                WinRate = rounds > 0 ? (float)wins / rounds : 0f,
                AverageReward = rounds > 0 ? (float)(reward / rounds) : 0f,
                Rounds = rounds,
            };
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

        public const string ValidationHeader = "episode,win_rate,average_reward,rounds";

        /// <summary>validation_log.csv: her doğrulama sınavı bir satır.</summary>
        public static string BuildValidation(IReadOnlyList<ValidationResult> validations)
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append(ValidationHeader).Append('\n');
            foreach (var v in validations)
                sb.Append(v.Episode.ToString(inv)).Append(',')
                  .Append(v.WinRate.ToString("0.000", inv)).Append(',')
                  .Append(v.AverageReward.ToString("0.000", inv)).Append(',')
                  .Append(v.Rounds.ToString(inv)).Append('\n');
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
