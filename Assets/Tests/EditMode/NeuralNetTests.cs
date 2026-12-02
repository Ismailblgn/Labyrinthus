using System;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class NeuralNetTests
    {
        static readonly int[] GameShape = { 35, 64, 64, 8 };

        static float[] RandomVector(Random rng, int size, float min = 0f, float max = 1f)
        {
            var v = new float[size];
            for (int i = 0; i < size; i++) v[i] = min + (float)rng.NextDouble() * (max - min);
            return v;
        }

        static float[][] RandomStates(Random rng, int count, int size)
        {
            var states = new float[count][];
            for (int i = 0; i < count; i++) states[i] = RandomVector(rng, size);
            return states;
        }

        [Test]
        public void GameNetworkHasTheExpectedShape()
        {
            var net = new NeuralNet(GameShape, new Random(1));

            Assert.That(net.ParameterCount, Is.EqualTo(35 * 64 + 64 + 64 * 64 + 64 + 64 * 8 + 8));
            Assert.That(net.ParameterCount, Is.EqualTo(6984));
            Assert.That(net.InputSize, Is.EqualTo(35));
            Assert.That(net.OutputSize, Is.EqualTo(8));
            Assert.That(net.Predict(new float[35]).Length, Is.EqualTo(8));
            Assert.That(net.LayerSizes, Is.EqualTo(GameShape));
        }

        [Test]
        public void SameSeedGivesTheSameNetwork()
        {
            var input = RandomVector(new Random(5), 35);

            var a = new NeuralNet(GameShape, new Random(42)).Predict(input);
            var b = new NeuralNet(GameShape, new Random(42)).Predict(input);
            var c = new NeuralNet(GameShape, new Random(43)).Predict(input);

            Assert.That(a, Is.EqualTo(b));
            Assert.That(a, Is.Not.EqualTo(c));
        }

        [Test]
        public void HeInitialisationWithZeroBiases()
        {
            var net = new NeuralNet(GameShape, new Random(3));
            var p = net.Parameters;

            // İlk katman: 35*64 ağırlık, sonra 64 bias.
            double sum = 0, sq = 0;
            const int n = 35 * 64;
            for (int i = 0; i < n; i++) { sum += p[i]; sq += (double)p[i] * p[i]; }
            double mean = sum / n;
            double std = Math.Sqrt(sq / n - mean * mean);

            Assert.That(mean, Is.EqualTo(0).Within(0.02));
            Assert.That(std, Is.EqualTo(Math.Sqrt(2.0 / 35)).Within(0.1 * Math.Sqrt(2.0 / 35)));
            for (int i = n; i < n + 64; i++) Assert.That(p[i], Is.EqualTo(0f), "Bias 0 başlamalı");
        }

        [Test]
        public void BackpropagationMatchesTheNumericalGradient()
        {
            // Küçük ağ: her parametre tek tek ±h oynatılıp kayıp farkı ölçülüyor.
            var rng = new Random(11);
            var net = new NeuralNet(new[] { 5, 7, 6, 3 }, rng);
            // Bias'lar 0 başlıyor; onları da oynatıyoruz ki bias türevleri ve ReLU sınırları da sınansın.
            for (int i = 0; i < net.ParameterCount; i++) net.Parameters[i] += (float)(rng.NextDouble() - 0.5) * 0.2f;

            var states = RandomStates(rng, 4, 5);
            var actions = new[] { 0, 2, 1, 2 };
            var q = new float[4];
            for (int s = 0; s < 4; s++) q[s] = net.Predict(states[s])[actions[s]];
            // İki örnekte hata Huber'in doğrusal bölgesinde (|e| > 1), ikisinde kare bölgesinde.
            var targets = new[] { q[0] + 0.3f, q[1] - 0.4f, q[2] + 3f, q[3] - 2.5f };

            net.ComputeGradients(states, actions, targets, 4);
            var analytic = (float[])net.Gradients.Clone();

            const float h = 1e-3f;
            var p = net.Parameters;
            var numerical = new float[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                float original = p[i];
                p[i] = original + h;
                double plus = net.ComputeLoss(states, actions, targets, 4);
                p[i] = original - h;
                double minus = net.ComputeLoss(states, actions, targets, 4);
                p[i] = original;

                numerical[i] = (float)((plus - minus) / (2 * h));
                Assert.That(analytic[i], Is.EqualTo(numerical[i]).Within(2e-3 + 0.02 * Math.Abs(numerical[i])),
                    "Parametre " + i);
            }

            // Adam'ın ilk adımı her parametreyi kaybı azaltan yöne oynatmalı.
            var before = (float[])p.Clone();
            net.Train(states, actions, targets, 4);
            int checkedCount = 0;
            for (int i = 0; i < p.Length; i++)
            {
                if (Math.Abs(numerical[i]) < 1e-2f) continue;
                Assert.That(Math.Sign(p[i] - before[i]), Is.EqualTo(-Math.Sign(numerical[i])), "Parametre " + i);
                checkedCount++;
            }
            // ReLU'su kapalı nöronların türevleri 0; yine de parametrelerin azımsanmayacak kısmı sınanmalı.
            Assert.That(checkedCount, Is.GreaterThan(p.Length / 4), "Türevi sıfırdan farklı parametre çok az.");
        }

        [Test]
        public void OnlyTheChosenActionIsTrainedAndHuberClipsTheError()
        {
            var net = new NeuralNet(new[] { 4, 5, 3 }, new Random(2));
            var states = new[] { new[] { 0.1f, 0.5f, 0.9f, 0.3f } };

            // Hata çok büyük: Huber türevi -1'e kırpılıyor (batch boyutu 1).
            float q = net.Predict(states[0])[1];
            net.ComputeGradients(states, new[] { 1 }, new[] { q + 100f }, 1);

            // Çıkış katmanının bias'ları dizinin sonunda.
            var g = net.Gradients;
            int outBias = net.ParameterCount - 3;
            Assert.That(g[outBias + 0], Is.EqualTo(0f));
            Assert.That(g[outBias + 1], Is.EqualTo(-1f));
            Assert.That(g[outBias + 2], Is.EqualTo(0f));

            // Küçük hatada türev hatanın kendisi, batch boyutuna bölünmüş.
            var two = new[] { states[0], states[0] };
            net.ComputeGradients(two, new[] { 1, 1 }, new[] { q - 0.5f, q - 0.5f }, 2);
            Assert.That(net.Gradients[outBias + 1], Is.EqualTo(0.5f).Within(1e-5));
        }

        [Test]
        public void GlobalNormClipping()
        {
            var big = new[] { 30f, 40f }; // norm 50
            Assert.That(NeuralNet.ClipByGlobalNorm(big, 10f), Is.EqualTo(50f).Within(1e-4));
            Assert.That(big[0], Is.EqualTo(6f).Within(1e-5));
            Assert.That(big[1], Is.EqualTo(8f).Within(1e-5));

            var small = new[] { 3f, 4f }; // norm 5
            NeuralNet.ClipByGlobalNorm(small, 10f);
            Assert.That(small, Is.EqualTo(new[] { 3f, 4f }));
        }

        [Test]
        public void LearnsFixedTargetsInAFewHundredSteps()
        {
            var rng = new Random(7);
            var net = new NeuralNet(GameShape, rng);
            var states = RandomStates(rng, 16, 35);
            var actions = new int[16];
            var targets = new float[16];
            for (int i = 0; i < 16; i++)
            {
                actions[i] = rng.Next(8);
                targets[i] = (float)(rng.NextDouble() * 4 - 2);
            }

            float first = net.ComputeLoss(states, actions, targets, 16);
            float loss = 0;
            for (int step = 0; step < 300; step++) loss = net.Train(states, actions, targets, 16);
            loss = net.ComputeLoss(states, actions, targets, 16);

            Assert.That(net.AdamStep, Is.EqualTo(300));
            Assert.That(loss, Is.LessThan(0.01f), "İlk kayıp " + first);
            Assert.That(loss, Is.LessThan(first * 0.05f));
        }

        [Test]
        public void TargetNetworkCopyGivesTheSameOutput()
        {
            var online = new NeuralNet(GameShape, new Random(1));
            var target = new NeuralNet(GameShape, new Random(2));
            var input = RandomVector(new Random(9), 35);
            Assert.That(target.Predict(input), Is.Not.EqualTo(online.Predict(input)));

            target.CopyParametersFrom(online);
            Assert.That(target.Predict(input), Is.EqualTo(online.Predict(input)));

            // Kopya bağımsız: online eğitilince hedef değişmiyor.
            var before = target.Predict(input);
            online.Train(new[] { input }, new[] { 0 }, new[] { 5f }, 1);
            Assert.That(target.Predict(input), Is.EqualTo(before));
            Assert.That(target.AdamStep, Is.EqualTo(0), "Adam durumu kopyalanmaz.");

            Assert.Throws<ArgumentException>(() => target.CopyParametersFrom(new NeuralNet(new[] { 35, 32, 8 }, new Random(1))));
        }

        [Test]
        public void LoadStateRestoresTrainingExactly()
        {
            var rng = new Random(4);
            var states = RandomStates(rng, 8, 35);
            var actions = new[] { 0, 1, 2, 3, 4, 5, 6, 7 };
            var targets = new[] { 1f, -1f, 0.5f, 2f, 0f, -0.5f, 1.5f, -2f };

            var a = new NeuralNet(GameShape, new Random(1));
            for (int i = 0; i < 5; i++) a.Train(states, actions, targets, 8);

            var b = new NeuralNet(GameShape, new Random(99));
            b.LoadState(a.Parameters, a.AdamM, a.AdamV, a.AdamStep);
            Assert.That(b.AdamStep, Is.EqualTo(5));
            Assert.That(b.Predict(states[0]), Is.EqualTo(a.Predict(states[0])));

            // Aynı Adam durumu: bir sonraki eğitim adımı da aynı.
            a.Train(states, actions, targets, 8);
            b.Train(states, actions, targets, 8);
            Assert.That(b.Parameters, Is.EqualTo(a.Parameters));

            // Yüklenen diziler kopyalanıyor, kaynağa bağlı kalmıyor.
            Assert.That(b.Parameters, Is.Not.SameAs(a.Parameters));
        }

        [Test]
        public void LoadStateRejectsAnotherShape()
        {
            var net = new NeuralNet(GameShape, new Random(1));
            var before = (float[])net.Parameters.Clone();
            var wrong = new float[100];

            Assert.Throws<ArgumentException>(() => net.LoadState(wrong, wrong, wrong, 1));
            Assert.Throws<ArgumentException>(() => net.LoadState(before, wrong, before, 1));
            Assert.That(net.Parameters, Is.EqualTo(before), "Hatalı yükleme hiçbir şeyi değiştirmemeli.");
            Assert.That(net.HasSameShape(new[] { 35, 64, 64, 8 }), Is.True);
            Assert.That(net.HasSameShape(new[] { 35, 64, 8 }), Is.False);
        }

        [Test]
        public void InvalidInputsAreRejected()
        {
            var net = new NeuralNet(new[] { 3, 4, 2 }, new Random(1));
            var s = new[] { new float[3] };

            Assert.Throws<ArgumentException>(() => net.Predict(new float[4]));
            Assert.Throws<ArgumentException>(() => net.Predict(new float[3], new float[3]));
            Assert.Throws<ArgumentOutOfRangeException>(() => net.Train(s, new[] { 2 }, new[] { 0f }, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => net.Train(s, new[] { 0 }, new[] { 0f }, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => net.Train(s, new[] { 0 }, new[] { 0f }, 0));
            Assert.Throws<ArgumentException>(() => new NeuralNet(new[] { 3 }, new Random(1)));
            Assert.Throws<ArgumentException>(() => new NeuralNet(new[] { 3, 0, 2 }, new Random(1)));
        }

        [Test]
        public void LongTrainingStaysFinite()
        {
            var rng = new Random(8);
            var net = new NeuralNet(GameShape, rng);
            var states = new float[32][];
            var actions = new int[32];
            var targets = new float[32];
            for (int step = 0; step < 200; step++)
            {
                for (int i = 0; i < 32; i++)
                {
                    states[i] = RandomVector(rng, 35);
                    actions[i] = rng.Next(8);
                    targets[i] = (float)(rng.NextDouble() * 20 - 10); // gürültülü, büyük hedefler
                }
                float loss = net.Train(states, actions, targets, 32);
                Assert.That(float.IsNaN(loss) || float.IsInfinity(loss), Is.False, "Adım " + step);
            }
            foreach (float p in net.Parameters)
                Assert.That(float.IsNaN(p) || float.IsInfinity(p), Is.False);
        }
    }
}
