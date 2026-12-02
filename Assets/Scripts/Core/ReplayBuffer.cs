using System;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Deneyim belleği (Prototipten Öğrenilenler, bölüm 8): <c>(s, a, r, s', done)</c> deneyimleri dairesel dizide.
    /// Dolunca en eski deneyimin üzerine yazılıyor. Bütün diziler kurulurken bir kez ayrılıyor; eklerken bellek ayrılmıyor.
    /// Kaydedilmiyor: oyun yeniden açılınca bellek boş başlıyor, ağ ise kayıttan geliyor.
    /// </summary>
    public sealed class ReplayBuffer
    {
        readonly float[][] states;
        readonly float[][] nextStates;
        readonly int[] actions;
        readonly float[] rewards;
        readonly bool[] dones;
        int next; // sıradaki yazılacak yer

        public ReplayBuffer(int capacity, int stateSize)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (stateSize <= 0) throw new ArgumentOutOfRangeException(nameof(stateSize));

            StateSize = stateSize;
            states = new float[capacity][];
            nextStates = new float[capacity][];
            for (int i = 0; i < capacity; i++)
            {
                states[i] = new float[stateSize];
                nextStates[i] = new float[stateSize];
            }
            actions = new int[capacity];
            rewards = new float[capacity];
            dones = new bool[capacity];
        }

        public int Capacity => actions.Length;
        public int StateSize { get; }
        public int Count { get; private set; }

        /// <summary>Deneyimi kopyalayarak ekler; bellek doluysa en eskisinin yerine yazar.</summary>
        public void Add(float[] state, int action, float reward, float[] nextState, bool done)
        {
            CheckState(state, nameof(state));
            CheckState(nextState, nameof(nextState));

            Array.Copy(state, states[next], StateSize);
            Array.Copy(nextState, nextStates[next], StateSize);
            actions[next] = action;
            rewards[next] = reward;
            dones[next] = done;

            next = (next + 1) % Capacity;
            if (Count < Capacity) Count++;
        }

        /// <summary>
        /// Rastgele (tekrarlı) <paramref name="batchSize"/> deneyim seçer ve dizilere yazar.
        /// Durum dizileri kopyalanmadan belleğin kendi dizilerine işaret ediyor; değiştirilmemeli.
        /// </summary>
        public void Sample(Random rng, int batchSize, float[][] batchStates, int[] batchActions, float[] batchRewards,
            float[][] batchNextStates, bool[] batchDones)
        {
            if (Count == 0) throw new InvalidOperationException("Bellek boş.");
            for (int b = 0; b < batchSize; b++)
            {
                int i = rng.Next(Count);
                batchStates[b] = states[i];
                batchActions[b] = actions[i];
                batchRewards[b] = rewards[i];
                batchNextStates[b] = nextStates[i];
                batchDones[b] = dones[i];
            }
        }

        void CheckState(float[] state, string name)
        {
            if (state == null || state.Length != StateSize)
                throw new ArgumentException("Durum " + StateSize + " uzunlukta olmalı.", name);
        }
    }
}
