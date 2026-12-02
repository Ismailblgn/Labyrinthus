using System;
using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Büyücüyü yapay zekâya bağlayan bileşen (5 günlük plan, Gün 3). GameController ile aynı GameObject'e eklenir.
    /// - Açılışta modeli yükler: Çırak → fresh.json (yoksa sıfırdan), Usta → Resources/pretrained.json.
    /// - GameController her Sim.Step'ten sonra Stepped olayını yayınlıyor; burada WizardSession → WizardBrain.Tick çağrılıyor.
    /// - Çırak modunda her tur bitince (son deneyim eklendikten sonra) model fresh.json'a kaydediliyor.
    /// - Yapay zekâ açıkken test tuşları kapanıyor (ikisi aynı anda aksiyon vermesin).
    /// Mod ve zorluk Start'tan önce ayarlanmalı (Inspector ya da ana menünün oturum ayarı).
    /// </summary>
    [RequireComponent(typeof(GameController))]
    public sealed class WizardAI : MonoBehaviour
    {
        [SerializeField] WizardMode mode = WizardMode.Apprentice;
        [SerializeField] Difficulty difficulty = Difficulty.Normal;
        [Tooltip("Sağ altta yapay zekâ paneli (tur, epsilon, son aksiyon).")]
        [SerializeField] bool showDebugPanel = true;

        GameController game;

        public WizardMode Mode { get => mode; set => mode = value; }
        public Difficulty Difficulty { get => difficulty; set => difficulty = value; }

        public WizardSession Session { get; private set; }

        /// <summary>Son kaydetme denemesinin hatası (debug paneli için), yoksa null.</summary>
        public string SaveError { get; private set; }

        void Awake()
        {
            game = GetComponent<GameController>();
            // GameController.Start'tan önce: test tuşları ve test paneli hiç açılmasın.
            game.DebugKeysEnabled = false;
        }

        void Start()
        {
            string json = mode == WizardMode.Apprentice ? ModelStorage.LoadFreshOrNull() : ModelStorage.LoadPretrainedOrNull();
            Session = new WizardSession(mode, difficulty, ModelJson.FromJsonOrNull(json), new System.Random());
            Session.RoundCompleted += OnRoundCompleted;

            if (mode == WizardMode.Master && !Session.LoadedFromSave)
                Debug.LogWarning("Labyrinthus: pretrained.json yok ya da okunamadı, Usta Büyücü eğitimsiz ağla oynuyor.");
            if (Session.LoadError != null)
                Debug.LogWarning("Labyrinthus: kayıtlı model yüklenemedi, sıfırdan başlanıyor. " + Session.LoadError);

            game.Stepped += OnStepped;
            if (showDebugPanel && GetComponent<WizardDebugPanel>() == null) gameObject.AddComponent<WizardDebugPanel>();
        }

        void OnDestroy()
        {
            if (game != null) game.Stepped -= OnStepped;
            if (Session != null) Session.RoundCompleted -= OnRoundCompleted;
        }

        void OnStepped(Sim sim) => Session.AfterStep(sim);

        void OnRoundCompleted()
        {
            if (!Session.IsTraining) return;
            try
            {
                ModelStorage.SaveFresh(ModelJson.ToJson(Session.ToSaveData()));
                SaveError = null;
            }
            catch (Exception e)
            {
                // Kayıt yazılamasa da oyun sürsün; bir sonraki turda yeniden denenir.
                SaveError = e.Message;
                Debug.LogException(e);
            }
        }
    }
}
