using System;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Büyücünün Q ağı (Prototipten Öğrenilenler, bölüm 8): tam bağlı katmanlar, gizli katmanlarda ReLU, çıkış doğrusal.
    /// Eğitim: seçilen aksiyonun çıktısı üzerinden Huber kaybı (δ = 1), global norm kırpma (10), Adam (lr 0,001).
    ///
    /// Bütün parametreler tek düz dizide: her katman için önce ağırlıklar <c>[çıkış * girişSayısı + giriş]</c> düzeninde,
    /// sonra bias'lar. Kayıt dosyasına (DqnSaveData) bu dizi olduğu gibi yazılıyor.
    /// Eğitim sırasında bellek ayırmıyor; bütün ara diziler kurulurken bir kez oluşturuluyor.
    /// </summary>
    public sealed class NeuralNet
    {
        public const float LearningRate = 0.001f;
        public const float Beta1 = 0.9f;
        public const float Beta2 = 0.999f;
        public const float AdamEpsilon = 1e-8f;
        public const float HuberDelta = 1f;
        public const float MaxGradientNorm = 10f;

        readonly int[] layerSizes;
        readonly int[] weightOffsets; // katman l'nin ağırlıklarının parameters içindeki başlangıcı
        readonly int[] biasOffsets;

        readonly float[] parameters;
        readonly float[] gradients;
        readonly float[] adamM;
        readonly float[] adamV;

        readonly float[][] activations; // [0] girdi, [son] çıktı; gizli katmanlarda ReLU sonrası
        readonly float[][] deltas;      // kaybın her katmanın çıktısına göre türevi (ReLU türevi uygulanmış)

        public NeuralNet(int[] layerSizes, Random rng)
        {
            if (layerSizes == null || layerSizes.Length < 2)
                throw new ArgumentException("En az giriş ve çıkış katmanı gerekli.", nameof(layerSizes));
            foreach (int size in layerSizes)
                if (size <= 0) throw new ArgumentException("Katman boyutu pozitif olmalı.", nameof(layerSizes));
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            this.layerSizes = (int[])layerSizes.Clone();
            int layers = layerSizes.Length - 1;
            weightOffsets = new int[layers];
            biasOffsets = new int[layers];

            int count = 0;
            for (int l = 0; l < layers; l++)
            {
                weightOffsets[l] = count;
                count += layerSizes[l] * layerSizes[l + 1];
                biasOffsets[l] = count;
                count += layerSizes[l + 1];
            }

            parameters = new float[count];
            gradients = new float[count];
            adamM = new float[count];
            adamV = new float[count];

            activations = new float[layerSizes.Length][];
            deltas = new float[layerSizes.Length][];
            for (int i = 0; i < layerSizes.Length; i++)
            {
                activations[i] = new float[layerSizes[i]];
                deltas[i] = new float[layerSizes[i]];
            }

            // He başlatma: N(0, sqrt(2 / girişSayısı)), bias'lar 0.
            for (int l = 0; l < layers; l++)
            {
                double std = Math.Sqrt(2.0 / layerSizes[l]);
                int end = biasOffsets[l];
                for (int p = weightOffsets[l]; p < end; p++)
                    parameters[p] = (float)(NextGaussian(rng) * std);
            }
        }

        public int InputSize => layerSizes[0];
        public int OutputSize => layerSizes[layerSizes.Length - 1];
        public int ParameterCount => parameters.Length;

        /// <summary>Katman boyutlarının kopyası (ör. 35, 64, 64, 8).</summary>
        public int[] LayerSizes => (int[])layerSizes.Clone();

        /// <summary>Adam'ın attığı adım sayısı.</summary>
        public int AdamStep { get; private set; }

        // Kayıt/yükleme ve testler için (DqnAgent aynı assembly'de). Diziler kopyalanmadan veriliyor.
        internal float[] Parameters => parameters;
        internal float[] AdamM => adamM;
        internal float[] AdamV => adamV;
        internal float[] Gradients => gradients;

        /// <summary>Q değerlerini <paramref name="output"/>'a yazar (uzunluğu OutputSize olmalı).</summary>
        public void Predict(float[] input, float[] output)
        {
            if (output == null || output.Length != OutputSize)
                throw new ArgumentException("Çıktı dizisi " + OutputSize + " uzunlukta olmalı.", nameof(output));
            Forward(input);
            Array.Copy(activations[activations.Length - 1], output, OutputSize);
        }

        /// <summary>Q değerleri (yeni dizi).</summary>
        public float[] Predict(float[] input)
        {
            var output = new float[OutputSize];
            Predict(input, output);
            return output;
        }

        /// <summary>
        /// Bir mini-batch ile bir eğitim adımı: her örnekte sadece <paramref name="actions"/>[i] çıktısı
        /// <paramref name="targets"/>[i]'ye yaklaştırılıyor. Kırpılmadan önceki ortalama Huber kaybını döndürür.
        /// Dizilerin ilk <paramref name="count"/> elemanı kullanılıyor.
        /// </summary>
        public float Train(float[][] states, int[] actions, float[] targets, int count)
        {
            float loss = ComputeGradients(states, actions, targets, count);
            ClipByGlobalNorm(gradients, MaxGradientNorm);
            ApplyAdam();
            return loss;
        }

        /// <summary>Hedef ağ için: parametreleri kopyalar (Adam durumu kopyalanmaz).</summary>
        public void CopyParametersFrom(NeuralNet other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            if (!HasSameShape(other.layerSizes))
                throw new ArgumentException("Ağların katman boyutları farklı.", nameof(other));
            Array.Copy(other.parameters, parameters, parameters.Length);
        }

        public bool HasSameShape(int[] sizes)
        {
            if (sizes == null || sizes.Length != layerSizes.Length) return false;
            for (int i = 0; i < sizes.Length; i++)
                if (sizes[i] != layerSizes[i]) return false;
            return true;
        }

        /// <summary>Kayıttan yükleme: diziler kopyalanıyor. Uzunluklar tutmazsa hiçbir şey değişmeden hata.</summary>
        internal void LoadState(float[] savedParameters, float[] savedAdamM, float[] savedAdamV, int savedAdamStep)
        {
            CheckLength(savedParameters, nameof(savedParameters));
            CheckLength(savedAdamM, nameof(savedAdamM));
            CheckLength(savedAdamV, nameof(savedAdamV));
            if (savedAdamStep < 0) throw new ArgumentException("Adam adımı negatif olamaz.", nameof(savedAdamStep));

            Array.Copy(savedParameters, parameters, parameters.Length);
            Array.Copy(savedAdamM, adamM, adamM.Length);
            Array.Copy(savedAdamV, adamV, adamV.Length);
            AdamStep = savedAdamStep;
        }

        void CheckLength(float[] array, string name)
        {
            if (array == null || array.Length != parameters.Length)
                throw new ArgumentException("Parametre sayısı " + parameters.Length + " olmalı.", name);
        }

        /// <summary>Ortalama Huber kaybı; parametrelere dokunmaz.</summary>
        internal float ComputeLoss(float[][] states, int[] actions, float[] targets, int count)
        {
            CheckBatch(states, actions, targets, count);
            double sum = 0;
            for (int s = 0; s < count; s++)
            {
                Forward(states[s]);
                sum += Huber(activations[activations.Length - 1][actions[s]] - targets[s]);
            }
            return (float)(sum / count);
        }

        /// <summary>Kaybın parametrelere göre türevini <see cref="Gradients"/>'a yazar (kırpmadan); ortalama kaybı döndürür.</summary>
        internal float ComputeGradients(float[][] states, int[] actions, float[] targets, int count)
        {
            CheckBatch(states, actions, targets, count);
            Array.Clear(gradients, 0, gradients.Length);

            int last = layerSizes.Length - 1;
            double sum = 0;
            for (int s = 0; s < count; s++)
            {
                Forward(states[s]);
                float error = activations[last][actions[s]] - targets[s];
                sum += Huber(error);

                // Huber türevi: hata [-δ, δ]'ya kırpılıp batch boyutuna bölünüyor; sadece seçilen aksiyonun deltası sıfırdan farklı.
                Array.Clear(deltas[last], 0, deltas[last].Length);
                deltas[last][actions[s]] = Clamp(error, -HuberDelta, HuberDelta) / count;
                Backward();
            }
            return (float)(sum / count);
        }

        void CheckBatch(float[][] states, int[] actions, float[] targets, int count)
        {
            if (states == null || actions == null || targets == null) throw new ArgumentNullException();
            if (count <= 0 || count > states.Length || count > actions.Length || count > targets.Length)
                throw new ArgumentOutOfRangeException(nameof(count));
            for (int s = 0; s < count; s++)
                if (actions[s] < 0 || actions[s] >= OutputSize)
                    throw new ArgumentOutOfRangeException(nameof(actions), "Geçersiz aksiyon: " + actions[s]);
        }

        void Forward(float[] input)
        {
            if (input == null || input.Length != InputSize)
                throw new ArgumentException("Girdi " + InputSize + " uzunlukta olmalı.", nameof(input));
            Array.Copy(input, activations[0], InputSize);

            int layers = layerSizes.Length - 1;
            for (int l = 0; l < layers; l++)
            {
                float[] inp = activations[l];
                float[] outp = activations[l + 1];
                int inSize = layerSizes[l];
                int w = weightOffsets[l];
                int b = biasOffsets[l];
                bool relu = l < layers - 1;

                for (int j = 0; j < outp.Length; j++)
                {
                    float z = parameters[b + j];
                    int row = w + j * inSize;
                    for (int i = 0; i < inSize; i++) z += parameters[row + i] * inp[i];
                    outp[j] = relu && z < 0f ? 0f : z;
                }
            }
        }

        /// <summary>deltas[son] dolu iken gradyanları biriktirir (son Forward'ın aktivasyonlarıyla).</summary>
        void Backward()
        {
            for (int l = layerSizes.Length - 2; l >= 0; l--)
            {
                float[] inp = activations[l];
                float[] delta = deltas[l + 1];
                int inSize = layerSizes[l];
                int w = weightOffsets[l];
                int b = biasOffsets[l];

                for (int j = 0; j < delta.Length; j++)
                {
                    float d = delta[j];
                    if (d == 0f) continue;
                    gradients[b + j] += d;
                    int row = w + j * inSize;
                    for (int i = 0; i < inSize; i++) gradients[row + i] += d * inp[i];
                }

                if (l == 0) break; // girdinin türevi gerekmiyor

                // Bir önceki katmanın deltası; ReLU türevi: o katmanın çıkışı 0 ise delta 0.
                float[] prevDelta = deltas[l];
                for (int i = 0; i < inSize; i++)
                {
                    if (inp[i] <= 0f) { prevDelta[i] = 0f; continue; }
                    float sum = 0f;
                    for (int j = 0; j < delta.Length; j++) sum += parameters[w + j * inSize + i] * delta[j];
                    prevDelta[i] = sum;
                }
            }
        }

        void ApplyAdam()
        {
            AdamStep++;
            double stepSize = LearningRate * Math.Sqrt(1 - Math.Pow(Beta2, AdamStep)) / (1 - Math.Pow(Beta1, AdamStep));
            float step = (float)stepSize;

            for (int p = 0; p < parameters.Length; p++)
            {
                float g = gradients[p];
                adamM[p] = Beta1 * adamM[p] + (1 - Beta1) * g;
                adamV[p] = Beta2 * adamV[p] + (1 - Beta2) * g * g;
                parameters[p] -= step * adamM[p] / ((float)Math.Sqrt(adamV[p]) + AdamEpsilon);
            }
        }

        /// <summary>Global norm <paramref name="maxNorm"/>'u aşıyorsa bütün gradyanları orantılı küçültür; kırpmadan önceki normu döndürür.</summary>
        internal static float ClipByGlobalNorm(float[] grads, float maxNorm)
        {
            double sq = 0;
            for (int i = 0; i < grads.Length; i++) sq += (double)grads[i] * grads[i];
            double norm = Math.Sqrt(sq);
            if (norm > maxNorm)
            {
                float scale = (float)(maxNorm / norm);
                for (int i = 0; i < grads.Length; i++) grads[i] *= scale;
            }
            return (float)norm;
        }

        static double Huber(float error)
        {
            double a = Math.Abs(error);
            return a <= HuberDelta ? 0.5 * a * a : HuberDelta * (a - 0.5 * HuberDelta);
        }

        static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;

        // Box-Muller. 1 - NextDouble() (0, 1] aralığında, log(0) olmuyor.
        static double NextGaussian(Random rng)
        {
            double u1 = 1.0 - rng.NextDouble();
            double u2 = rng.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }
    }
}
