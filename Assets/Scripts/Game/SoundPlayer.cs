using System.Collections.Generic;
using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Ses efektlerini çalar. Hangi olayda hangi ses: Core'daki SoundCueMapper (testli).
    /// Sesler Assets/Resources/Audio altında, kodla üretildi (telifsiz). Sim'e hiçbir şey yazmaz.
    /// </summary>
    public sealed class SoundPlayer
    {
        /// <summary>Ses dosyası adı ve ses seviyesi: sık çalanlar (diken uyarısı, kılıç) daha kısık.</summary>
        static readonly Dictionary<SoundCue, (string file, float volume)> Clips = new Dictionary<SoundCue, (string, float)>
        {
            { SoundCue.WallPlace, ("wall_place", 0.8f) },
            { SoundCue.WallRemove, ("wall_remove", 0.6f) },
            { SoundCue.SpikeWarning, ("spike_warning", 0.4f) },
            { SoundCue.SpikeRaise, ("spike_raise", 0.6f) },
            { SoundCue.OrbSpawn, ("orb_spawn", 0.6f) },
            { SoundCue.OrbExplode, ("orb_explode", 0.7f) },
            { SoundCue.OrbCut, ("orb_cut", 0.8f) },
            { SoundCue.SwordSwing, ("sword_swing", 0.5f) },
            { SoundCue.ReverseStart, ("reverse_start", 0.7f) },
            { SoundCue.ReverseEnd, ("reverse_end", 0.5f) },
            { SoundCue.HurtSpike, ("hurt_spike", 1f) },
            { SoundCue.HurtOrb, ("hurt_orb", 1f) },
            { SoundCue.Win, ("win", 0.8f) },
            { SoundCue.Lose, ("lose", 0.8f) },
            { SoundCue.TimeUp, ("time_up", 0.8f) },
        };

        public const string UiClickFile = "ui_click";

        readonly AudioSource source;
        readonly Dictionary<SoundCue, AudioClip> loaded = new Dictionary<SoundCue, AudioClip>();
        readonly SoundCueMapper mapper = new SoundCueMapper();

        public SoundPlayer(GameObject host)
        {
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            foreach (var pair in Clips)
            {
                var clip = Resources.Load<AudioClip>("Audio/" + pair.Value.file);
                if (clip != null) loaded[pair.Key] = clip;
                else Debug.LogWarning("Labyrinthus: ses bulunamadı: Audio/" + pair.Value.file);
            }
        }

        /// <summary>Yeni turun Sim'ini dinlemeye başlar.</summary>
        public void Attach(Sim sim) => sim.Events += e => Play(mapper.OnEvent(e));

        public void PlayRoundEnd(Outcome outcome) => Play(SoundCueMapper.OnRoundEnd(outcome));

        public void Play(SoundCue cue)
        {
            if (cue == SoundCue.None || !loaded.TryGetValue(cue, out var clip)) return;
            source.PlayOneShot(clip, Clips[cue].volume * GameAudio.Settings.Effects);
        }
    }
}
