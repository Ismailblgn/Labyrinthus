using System;

namespace Labyrinthus.Core
{
    /// <summary>Ayarların yazıldığı yer. Oyunda PlayerPrefs (WebGL'de de kalıcı), testlerde bellekte bir sözlük.</summary>
    public interface ISettingsStore
    {
        bool TryGetFloat(string key, out float value);
        void SetFloat(string key, float value);
    }

    /// <summary>
    /// Menüdeki "Ayarlar": müzik ve efekt ses seviyesi, 0–1 arası. Değişince hemen kaydediliyor.
    /// Varsayılanlar biraz kısık (efektler bilgisayar sesi düşükken bile yüksek gelebiliyor).
    /// </summary>
    public sealed class VolumeSettings
    {
        public const string MusicKey = "labyrinthus.volume.music";
        public const string EffectsKey = "labyrinthus.volume.effects";
        public const float DefaultMusic = 0.5f;
        public const float DefaultEffects = 0.7f;

        readonly ISettingsStore store;
        float music;
        float effects;

        public VolumeSettings(ISettingsStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            music = Read(MusicKey, DefaultMusic);
            effects = Read(EffectsKey, DefaultEffects);
        }

        public float Music
        {
            get => music;
            set { music = Clamp01(value); store.SetFloat(MusicKey, music); }
        }

        public float Effects
        {
            get => effects;
            set { effects = Clamp01(value); store.SetFloat(EffectsKey, effects); }
        }

        float Read(string key, float fallback) => store.TryGetFloat(key, out var v) ? Clamp01(v) : fallback;

        static float Clamp01(float v) => float.IsNaN(v) ? 0f : v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
