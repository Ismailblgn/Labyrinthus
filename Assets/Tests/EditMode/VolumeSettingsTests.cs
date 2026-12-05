using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class VolumeSettingsTests
    {
        sealed class MemoryStore : ISettingsStore
        {
            public readonly Dictionary<string, float> Values = new Dictionary<string, float>();
            public bool TryGetFloat(string key, out float value) => Values.TryGetValue(key, out value);
            public void SetFloat(string key, float value) => Values[key] = value;
        }

        [Test]
        public void StartsWithDefaultsWhenNothingSaved()
        {
            var settings = new VolumeSettings(new MemoryStore());
            Assert.That(settings.Music, Is.EqualTo(VolumeSettings.DefaultMusic));
            Assert.That(settings.Effects, Is.EqualTo(VolumeSettings.DefaultEffects));
        }

        [Test]
        public void ChangesAreSavedAndReadBack()
        {
            var store = new MemoryStore();
            var settings = new VolumeSettings(store) { Music = 0.25f, Effects = 0.9f };

            var reopened = new VolumeSettings(store); // oyunu kapatıp açmak gibi
            Assert.That(reopened.Music, Is.EqualTo(0.25f));
            Assert.That(reopened.Effects, Is.EqualTo(0.9f));
        }

        [TestCase(-0.5f, 0f)]
        [TestCase(1.7f, 1f)]
        [TestCase(float.NaN, 0f)]
        public void ValuesStayBetweenZeroAndOne(float input, float expected)
        {
            var store = new MemoryStore();
            var settings = new VolumeSettings(store) { Music = input, Effects = input };
            Assert.That(settings.Music, Is.EqualTo(expected));
            Assert.That(settings.Effects, Is.EqualTo(expected));
            Assert.That(store.Values[VolumeSettings.MusicKey], Is.EqualTo(expected));
        }

        [Test]
        public void BrokenSavedValueIsClamped()
        {
            var store = new MemoryStore();
            store.Values[VolumeSettings.MusicKey] = 5f;
            Assert.That(new VolumeSettings(store).Music, Is.EqualTo(1f));
        }
    }
}
