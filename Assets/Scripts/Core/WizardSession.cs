using System;

namespace Labyrinthus.Core
{
    /// <summary>Ana menüdeki seçim: "Çırak Büyücü" sıfırdan başlayıp oynarken öğreniyor, "Usta Büyücü" ön eğitimli modelle oynuyor.</summary>
    public enum WizardMode
    {
        Apprentice,
        Master,
    }

    /// <summary>
    /// Büyücünün bir oyun oturumu boyunca yaşayan kısmı: ajan (ağ) bütün turlarda aynı, her tur için yeni bir
    /// <see cref="WizardBrain"/> kuruluyor. Oyun tarafı her <c>sim.Step</c>'ten sonra <see cref="AfterStep"/>'i çağırıyor;
    /// yeni bir Sim görünce yeni tur başlıyor. Dosya ve JSON işi Game tarafında (WizardAI, ModelStorage).
    /// </summary>
    public sealed class WizardSession
    {
        readonly DqnAgent agent;
        Sim sim;
        bool roundReported;

        /// <param name="saved">Kayıtlı model (Çırak: fresh.json, Usta: pretrained.json); yoksa null, ağ sıfırdan başlar.</param>
        public WizardSession(WizardMode mode, Difficulty difficulty, DqnSaveData saved, Random rng, DqnSettings settings = null)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            Mode = mode;
            Difficulty = difficulty;
            agent = new DqnAgent(rng, settings);

            if (saved != null)
            {
                try
                {
                    agent.Load(saved);
                    LoadedFromSave = true;
                }
                catch (ArgumentException e)
                {
                    // Bozuk ya da eski bir kayıt oyunu durdurmasın: sıfırdan başlanıyor, sebebi debug panelinde.
                    LoadError = e.Message;
                }
            }
        }

        public WizardMode Mode { get; }
        public Difficulty Difficulty { get; }
        public bool IsTraining => Mode == WizardMode.Apprentice;

        public DqnAgent Agent => agent;

        /// <summary>Şu anki turun beyni; ilk adımdan önce null.</summary>
        public WizardBrain Brain { get; private set; }

        /// <summary>Kayıttan yüklendiyse true.</summary>
        public bool LoadedFromSave { get; }

        /// <summary>Kayıt vardı ama yüklenemediyse sebebi, yoksa null.</summary>
        public string LoadError { get; }

        /// <summary>
        /// Tur bitip son deneyim kaydedildiğinde bir kez çağrılır. Çırak modunda model bu anda kaydedilmeli
        /// (<c>sim.RoundEnded</c> erken kalıyor, son deneyim o anda henüz eklenmemiş).
        /// </summary>
        public event Action RoundCompleted;

        /// <summary>Her sim.Step'ten sonra (tur bittikten sonra da) çağrılır.</summary>
        public void AfterStep(Sim current)
        {
            if (current == null) throw new ArgumentNullException(nameof(current));
            if (current != sim) StartRound(current);

            Brain.Tick();
            if (Brain.RoundFinished && !roundReported)
            {
                roundReported = true;
                RoundCompleted?.Invoke();
            }
        }

        void StartRound(Sim current)
        {
            sim = current;
            roundReported = false;
            Brain = new WizardBrain(current, agent, IsTraining, WizardBrain.EpsilonFor(Difficulty));
        }

        /// <summary>Kaydedilecek model.</summary>
        public DqnSaveData ToSaveData() => agent.ToSaveData();
    }
}
