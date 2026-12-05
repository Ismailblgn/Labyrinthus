using System;

namespace Labyrinthus.Core
{
    /// <summary>DQN ayarları (bölüm 8). Varsayılanlar oyundakiler; testler küçültüyor.</summary>
    public sealed class DqnSettings
    {
        public float Gamma = 0.975f;
        public int BufferCapacity = 10000;
        public int WarmUp = 1000;           // bellekte bu kadar deneyim birikmeden eğitim yok
        public int BatchSize = 32;
        public int TargetUpdateInterval = 500; // karar adımı
        public float EpsilonMin = 0.05f;
        public long EpsilonDecaySteps = 50000;

        /// <summary>
        /// Double DQN (van Hasselt vd., 2016): hedefte aksiyonu online ağ seçer, değerini hedef ağ verir;
        /// <c>r + γ · Q_hedef(s', argmax_a' Q_online(s', a'))</c>. Q değerlerinin şişmesini azaltır.
        /// Ön eğitim deneyinde (3000 tur, büyük bellekle) en iyi model bota karşı %91 → %99. Kapalıysa klasik DQN.
        /// </summary>
        public bool DoubleDqn = true;
    }

    /// <summary>
    /// Büyücünün öğrenen beyni: online ve hedef ağ, deneyim belleği, epsilon-greedy seçim ve kaydet/yükle.
    /// Ne zaman karar verileceğini, girdileri ve ödülleri bilmiyor; onlar WizardBrain'de.
    ///
    /// Her <see cref="Observe"/> bir karar adımı: deneyim belleğe ekleniyor, ısınma bittiyse bir mini-batch ile
    /// bir eğitim adımı atılıyor, her <see cref="DqnSettings.TargetUpdateInterval"/> adımda hedef ağ güncelleniyor.
    /// Hedef: <c>done ? r : r + γ · Q_hedef(s', argmax_a' Q_online(s', a'))</c> (Double DQN; kapalıysa <c>max_a' Q_hedef</c>).
    /// </summary>
    public sealed class DqnAgent
    {
        public static readonly int[] DefaultLayerSizes = { ObservationBuilder.Size, 64, 64, WizardActions.Count };

        readonly Random rng;
        readonly NeuralNet online;
        readonly NeuralNet target;
        readonly ReplayBuffer buffer;

        // Mini-batch dizileri (her adımda yeniden ayrılmasın diye).
        readonly float[][] batchStates;
        readonly int[] batchActions;
        readonly float[] batchRewards;
        readonly float[][] batchNextStates;
        readonly bool[] batchDones;
        readonly float[] batchTargets;
        readonly float[] qBuffer;
        readonly float[] qBuffer2;

        public DqnAgent(Random rng, DqnSettings settings = null) : this(DefaultLayerSizes, rng, settings) { }

        public DqnAgent(int[] layerSizes, Random rng, DqnSettings settings = null)
        {
            this.rng = rng ?? throw new ArgumentNullException(nameof(rng));
            Settings = settings ?? new DqnSettings();
            if (Settings.BatchSize <= 0 || Settings.WarmUp < Settings.BatchSize || Settings.TargetUpdateInterval <= 0 ||
                Settings.EpsilonDecaySteps <= 0 || Settings.BufferCapacity < Settings.WarmUp)
                throw new ArgumentException("Geçersiz DQN ayarları.", nameof(settings));

            online = new NeuralNet(layerSizes, rng);
            target = new NeuralNet(layerSizes, rng);
            target.CopyParametersFrom(online);
            buffer = new ReplayBuffer(Settings.BufferCapacity, online.InputSize);

            int b = Settings.BatchSize;
            batchStates = new float[b][];
            batchActions = new int[b];
            batchRewards = new float[b];
            batchNextStates = new float[b][];
            batchDones = new bool[b];
            batchTargets = new float[b];
            qBuffer = new float[online.OutputSize];
            qBuffer2 = new float[online.OutputSize];
        }

        public DqnSettings Settings { get; }

        public int StateSize => online.InputSize;
        public int ActionCount => online.OutputSize;

        /// <summary>Toplam karar adımı (kayıtla birlikte saklanıyor).</summary>
        public long TotalSteps { get; private set; }

        /// <summary>Oynanan tur sayısı (kayıtla birlikte saklanıyor).</summary>
        public int Episodes { get; private set; }

        /// <summary>Atılan eğitim adımı sayısı (Adam adımı).</summary>
        public int TrainSteps => online.AdamStep;

        /// <summary>Son eğitim adımının kaybı; henüz eğitim yoksa 0.</summary>
        public float LastLoss { get; private set; }

        /// <summary>Sıfırdan modda kullanılan epsilon: <c>max(min, 1 − adım / azalmaAdımı)</c>.</summary>
        public float TrainingEpsilon
        {
            get
            {
                double eps = 1.0 - (double)TotalSteps / Settings.EpsilonDecaySteps;
                return (float)Math.Max(Settings.EpsilonMin, eps);
            }
        }

        public ReplayBuffer Buffer => buffer;

        // Testler için.
        internal NeuralNet Online => online;
        internal NeuralNet Target => target;

        /// <summary>Q değerlerini <paramref name="output"/>'a yazar.</summary>
        public void QValues(float[] state, float[] output) => online.Predict(state, output);

        /// <summary>En yüksek Q değerli aksiyon (eşitlikte küçük olan).</summary>
        public int GreedyAction(float[] state)
        {
            online.Predict(state, qBuffer);
            return ArgMax(qBuffer);
        }

        /// <summary>Epsilon-greedy: <paramref name="epsilon"/> olasılıkla rastgele, yoksa en iyi aksiyon.</summary>
        public int SelectAction(float[] state, float epsilon)
        {
            if (rng.NextDouble() < epsilon) return rng.Next(ActionCount);
            return GreedyAction(state);
        }

        /// <summary>
        /// Bir karar adımının deneyimini kaydeder ve (ısınma bittiyse) bir eğitim adımı atar.
        /// Eğitimli modda (eğitim kapalı) hiç çağrılmamalı.
        /// </summary>
        public void Observe(float[] state, int action, float reward, float[] nextState, bool done)
        {
            if (action < 0 || action >= ActionCount) throw new ArgumentOutOfRangeException(nameof(action));

            buffer.Add(state, action, reward, nextState, done);
            TotalSteps++;

            if (buffer.Count >= Settings.WarmUp) TrainBatch();
            if (TotalSteps % Settings.TargetUpdateInterval == 0) target.CopyParametersFrom(online);
        }

        /// <summary>Tur bitince çağrılır (tur sayacı).</summary>
        public void EndEpisode() => Episodes++;

        void TrainBatch()
        {
            int n = Settings.BatchSize;
            buffer.Sample(rng, n, batchStates, batchActions, batchRewards, batchNextStates, batchDones);
            for (int i = 0; i < n; i++)
                batchTargets[i] = TargetFor(batchRewards[i], batchNextStates[i], batchDones[i]);
            LastLoss = online.Train(batchStates, batchActions, batchTargets, n);
        }

        /// <summary>Eğitim hedefi: <c>done ? r : r + γ · max Q_hedef(s')</c>.</summary>
        internal float TargetFor(float reward, float[] nextState, bool done)
        {
            if (done) return reward;
            target.Predict(nextState, qBuffer);
            if (!Settings.DoubleDqn) return reward + Settings.Gamma * qBuffer[ArgMax(qBuffer)];

            online.Predict(nextState, qBuffer2);
            return reward + Settings.Gamma * qBuffer[ArgMax(qBuffer2)];
        }

        static int ArgMax(float[] values)
        {
            int best = 0;
            for (int i = 1; i < values.Length; i++)
                if (values[i] > values[best]) best = i;
            return best;
        }

        /// <summary>Kaydedilecek veri (diziler kopya).</summary>
        public DqnSaveData ToSaveData()
        {
            return new DqnSaveData
            {
                version = DqnSaveData.CurrentVersion,
                layerSizes = online.LayerSizes,
                parameters = (float[])online.Parameters.Clone(),
                adamM = (float[])online.AdamM.Clone(),
                adamV = (float[])online.AdamV.Clone(),
                adamStep = online.AdamStep,
                totalSteps = TotalSteps,
                episodes = Episodes,
            };
        }

        /// <summary>
        /// Kayıttan yükler (oyun açılırken, yeni ajana); hedef ağ da yüklenen ağın kopyası olur.
        /// Deneyim belleği kayıtta yok, boş başlıyor. Sürüm ya da katman boyutları farklıysa, diziler eksikse hiçbir şey değişmeden <see cref="ArgumentException"/>.
        /// </summary>
        public void Load(DqnSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (data.version != DqnSaveData.CurrentVersion)
                throw new ArgumentException("Desteklenmeyen kayıt sürümü: " + data.version, nameof(data));
            if (!online.HasSameShape(data.layerSizes))
                throw new ArgumentException("Kayıttaki ağın katman boyutları farklı.", nameof(data));
            if (data.totalSteps < 0 || data.episodes < 0)
                throw new ArgumentException("Kayıttaki sayaçlar negatif.", nameof(data));

            online.LoadState(data.parameters, data.adamM, data.adamV, data.adamStep);
            target.CopyParametersFrom(online);
            TotalSteps = data.totalSteps;
            Episodes = data.episodes;
        }
    }
}
