using System;
using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class ReplayBufferTests
    {
        static float[] State(float v) => new[] { v, v };

        [Test]
        public void CountGrowsUpToCapacity()
        {
            var buffer = new ReplayBuffer(3, 2);
            Assert.That(buffer.Capacity, Is.EqualTo(3));
            Assert.That(buffer.Count, Is.EqualTo(0));

            for (int i = 0; i < 5; i++) buffer.Add(State(i), 0, i, State(i), false);
            Assert.That(buffer.Count, Is.EqualTo(3));
        }

        [Test]
        public void FullBufferOverwritesTheOldest()
        {
            var buffer = new ReplayBuffer(3, 2);
            for (int i = 0; i < 5; i++) buffer.Add(State(i), i, i * 10, State(i + 100), i == 4);

            // 0 ve 1 silinmiş; 2, 3, 4 kalmış.
            var rewards = new HashSet<float>(SampledRewards(buffer, 300));
            Assert.That(rewards, Is.EquivalentTo(new[] { 20f, 30f, 40f }));
        }

        [Test]
        public void SampleReturnsWholeExperiences()
        {
            var buffer = new ReplayBuffer(10, 2);
            for (int i = 0; i < 10; i++) buffer.Add(State(i), i % 8, i * 10, State(i + 100), i % 2 == 0);

            var s = new float[50][];
            var a = new int[50];
            var r = new float[50];
            var s2 = new float[50][];
            var d = new bool[50];
            buffer.Sample(new Random(1), 50, s, a, r, s2, d);

            for (int b = 0; b < 50; b++)
            {
                int i = (int)s[b][0];
                Assert.That(a[b], Is.EqualTo(i % 8));
                Assert.That(r[b], Is.EqualTo(i * 10f));
                Assert.That(s2[b][0], Is.EqualTo(i + 100f));
                Assert.That(d[b], Is.EqualTo(i % 2 == 0));
            }
        }

        [Test]
        public void AddCopiesTheStates()
        {
            var buffer = new ReplayBuffer(2, 2);
            var state = State(1);
            var next = State(2);
            buffer.Add(state, 0, 0, next, false);
            state[0] = 99;
            next[0] = 99;

            var s = new float[1][];
            var s2 = new float[1][];
            buffer.Sample(new Random(1), 1, s, new int[1], new float[1], s2, new bool[1]);
            Assert.That(s[0][0], Is.EqualTo(1f));
            Assert.That(s2[0][0], Is.EqualTo(2f));
        }

        [Test]
        public void SameSeedSamplesTheSameExperiences()
        {
            var buffer = new ReplayBuffer(100, 2);
            for (int i = 0; i < 100; i++) buffer.Add(State(i), 0, i, State(i), false);

            Assert.That(SampledRewards(buffer, 20, 5), Is.EqualTo(SampledRewards(buffer, 20, 5)));
        }

        [Test]
        public void InvalidUseIsRejected()
        {
            var buffer = new ReplayBuffer(2, 2);
            Assert.Throws<InvalidOperationException>(() => SampledRewards(buffer, 1));
            Assert.Throws<ArgumentException>(() => buffer.Add(new float[3], 0, 0, State(0), false));
            Assert.Throws<ArgumentException>(() => buffer.Add(State(0), 0, 0, null, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ReplayBuffer(0, 2));
        }

        static float[] SampledRewards(ReplayBuffer buffer, int n, int seed = 1)
        {
            var r = new float[n];
            buffer.Sample(new Random(seed), n, new float[n][], new int[n], r, new float[n][], new bool[n]);
            return r;
        }
    }
}
