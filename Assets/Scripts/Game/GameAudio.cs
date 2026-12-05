using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>PlayerPrefs ile ayar kaydı (WebGL'de tarayıcıda kalıcı).</summary>
    public sealed class PlayerPrefsStore : ISettingsStore
    {
        public bool TryGetFloat(string key, out float value)
        {
            bool has = PlayerPrefs.HasKey(key);
            value = has ? PlayerPrefs.GetFloat(key) : 0f;
            return has;
        }

        public void SetFloat(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Sahneler arasında yaşayan ses nesnesi: arka plan müziği (menü / oyun, geçişte yumuşak) ve menü sesleri.
    /// Ses seviyeleri menüdeki Ayarlar'dan (VolumeSettings). Müzikler kodla üretildi (telifsiz), Resources/Audio altında.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        public const string MenuMusic = "music_menu";
        public const string GameMusic = "music_game";
        const float FadeSeconds = 1.2f;

        static GameAudio instance;
        static VolumeSettings settings;

        /// <summary>Müzik ve efekt seviyesi (kaydediliyor).</summary>
        public static VolumeSettings Settings => settings ?? (settings = new VolumeSettings(new PlayerPrefsStore()));

        AudioSource current, previous, ui;
        string currentTrack;
        float fade = 1f;

        static GameAudio Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("GameAudio");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<GameAudio>();
                }
                return instance;
            }
        }

        /// <summary>Editor'de "Reload Domain" kapalı; önceki Play'den kalan statikler temizlensin.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            settings = null;
        }

        void Awake()
        {
            current = NewSource(loop: true);
            previous = NewSource(loop: true);
            ui = NewSource(loop: false);
        }

        AudioSource NewSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            return source;
        }

        /// <summary>Müziği değiştirir; aynı parça çalıyorsa dokunmaz (menüye dönünce baştan başlamasın).</summary>
        public static void PlayMusic(string track) => Instance.SwitchTo(track);

        /// <summary>Menü sesi (düğme, ayar denemesi); efekt seviyesiyle.</summary>
        public static void PlayUi(string file, float volume = 1f)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + file);
            if (clip != null) Instance.ui.PlayOneShot(clip, volume * Settings.Effects);
        }

        void SwitchTo(string track)
        {
            if (track == currentTrack) return;
            var clip = Resources.Load<AudioClip>("Audio/" + track);
            if (clip == null)
            {
                Debug.LogWarning("Labyrinthus: müzik bulunamadı: Audio/" + track);
                return;
            }

            (current, previous) = (previous, current);
            current.clip = clip;
            current.volume = 0f;
            current.Play();
            currentTrack = track;
            fade = 0f;
        }

        void Update()
        {
            fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / FadeSeconds);
            float music = Settings.Music;
            current.volume = music * fade;
            previous.volume = music * (1f - fade);
            if (fade >= 1f && previous.isPlaying) previous.Stop();
        }
    }
}
