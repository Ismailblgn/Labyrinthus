using Labyrinthus.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Oyun sahnesinin ana bileşeni: bir tur (Sim) kurar, klavyeyi okur, Sim'i sabit adımla ilerletir ve çizer.
    /// Sahnede "Game" adlı boş bir GameObject'e eklenir.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        [Tooltip("0 ise her açılışta farklı; başka bir sayı aynı başlangıç noktasını verir (test için).")]
        [SerializeField] int seed = 0;

        [Tooltip("1–7 ve H test tuşları. Son sürümde kapatılacak.")]
        [SerializeField] bool debugKeysEnabled = true;

        static readonly Color BackgroundColor = new Color32(0x14, 0x11, 0x18, 0xFF);

        // Takılma (ör. pencere sürüklenirken) sonrası simülasyonun bir anda çok adım atmaması için üst sınır.
        const float MaxAccumulator = 0.25f;

        System.Random rng;
        MazeRenderer maze;
        PlayerView player;
        WizardView wizard;
        EffectsView effects;
        SoundPlayer sounds;
        bool roundEndSoundPlayed;
        WizardAI wizardAI;
        readonly KeyboardInput input = new KeyboardInput();
        readonly DebugKeys debugKeys = new DebugKeys();

        public DebugKeys DebugKeys => debugKeysEnabled ? debugKeys : null;

        /// <summary>Test tuşları açık mı. Start'tan önce kapatılırsa test paneli de eklenmez (WizardAI kapatıyor).</summary>
        public bool DebugKeysEnabled { get => debugKeysEnabled; set => debugKeysEnabled = value; }

        /// <summary>Her Sim.Step'ten hemen sonra (turu bitiren adımda da). WizardAI büyücünün kararlarını buradan veriyor.</summary>
        public event System.Action<Sim> Stepped;

        // Sabit adım: Sim 20 Hz'de (0,05 sn) ilerliyor, ekran ise iki adım arasını yumuşatıyor (lerp).
        float accumulator;
        Vector2 previousPosition;
        Vector2 currentPosition;

        public Sim Sim { get; private set; }

        public const string MainMenuSceneName = "MainMenu";

        /// <summary>
        /// Duraklatıldı mı (ESC ya da P). Duraklatılınca Sim adım atmıyor; büyücü de karar vermiyor,
        /// dolayısıyla Çırak'ın eğitimi de duruyor (WizardAI kararlarını Stepped olayından veriyor).
        /// </summary>
        public bool IsPaused { get; private set; }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            input.Clear(); // duraklatırken basılı kalan tuşlar devam edince yürümesin
            accumulator = 0f;
        }

        public void QuitToMainMenu() => SceneManager.LoadScene(MainMenuSceneName);

        /// <summary>
        /// Editor'de "Reload Domain" kapalı; statik seçim bir önceki Play'den kalmasın diye her Play başında sıfırlanıyor.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSessionOnPlay() => GameSession.Clear();

        void Awake()
        {
            // Ana menüdeki seçim WizardAI.Start'tan önce yazılmalı, çünkü model Start'ta yükleniyor.
            var ai = GetComponent<WizardAI>();
            if (ai != null) ai.Mode = GameSession.ModeOr(ai.Mode);
        }

        void Start()
        {
            rng = seed == 0 ? new System.Random() : new System.Random(seed);
            wizardAI = GetComponent<WizardAI>();
            maze = new MazeRenderer(transform);
            player = new PlayerView(transform);
            wizard = new WizardView(transform);
            effects = new EffectsView(transform);
            sounds = new SoundPlayer(gameObject);
            GameAudio.PlayMusic(GameAudio.GameMusic);
            if (GetComponent<HudView>() == null) gameObject.AddComponent<HudView>();
            if (GetComponent<RoundEndView>() == null) gameObject.AddComponent<RoundEndView>();
            if (GetComponent<PauseMenuView>() == null) gameObject.AddComponent<PauseMenuView>();
            if (debugKeysEnabled && GetComponent<DebugPanel>() == null) gameObject.AddComponent<DebugPanel>();
            StartRound();
        }

        void StartRound()
        {
            var maps = Maps.All();
            var map = maps[rng.Next(maps.Count)];
            // Zorluk büyücünün cooldown'larını değiştiriyor (Kolay ×1,5, Orta ×1, Zor ×0,7); epsilonu WizardAI ayarlıyor.
            Sim = new Sim(map, SimConfig.ForDifficulty(CurrentDifficulty), rng);

            maze.Build(map);
            FitCamera(map);

            input.Clear();
            accumulator = 0f;
            previousPosition = currentPosition = PlayerPosition();
            player.SetPosition(currentPosition);
            wizard.Clear();
            wizard.Attach(Sim);
            effects.Attach(Sim);
            sounds.Attach(Sim);
            roundEndSoundPlayed = false;
        }

        void Update()
        {
            if (Sim == null) return;

            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame))
                SetPaused(!IsPaused);
            if (IsPaused) return;

            input.Poll();

            // Tur bitince R ile yeni tur (harita ve başlangıç noktası yeniden seçilir).
            if (Sim.IsOver)
            {
                if (!roundEndSoundPlayed)
                {
                    sounds.PlayRoundEnd(Sim.Outcome);
                    roundEndSoundPlayed = true;
                }
                if (keyboard != null && keyboard.rKey.wasPressedThisFrame) StartRound();
                UpdateCamera(currentPosition);
                player.SetBlinking(false, Time.time);
                return;
            }

            if (debugKeysEnabled) debugKeys.Poll(Sim);

            float dt = Sim.Config.StepDt;
            accumulator = Mathf.Min(accumulator + Time.deltaTime, MaxAccumulator);
            while (accumulator >= dt)
            {
                previousPosition = currentPosition;
                Sim.Step(dt, input.Direction, input.ConsumeSword());
                Stepped?.Invoke(Sim);
                currentPosition = PlayerPosition();
                accumulator -= dt;
            }

            var shownPosition = Vector2.Lerp(previousPosition, currentPosition, accumulator / dt);
            player.SetPosition(shownPosition);
            player.Animate(Sim.LastMoveDirection, Sim.IsMoving, Time.deltaTime);
            player.SetBlinking(Sim.IsInvulnerable, Time.time);
            wizard.Sync(Sim, shownPosition);
            effects.Tick(Time.deltaTime, shownPosition, Sim.LastMoveDirection);
            UpdateCamera(shownPosition);
        }

        /// <summary>Yapay zekâ varsa onun zorluğu (ana menüden gelecek), yoksa Orta.</summary>
        Difficulty CurrentDifficulty => wizardAI != null ? wizardAI.Difficulty : Difficulty.Normal;

        Vector2 PlayerPosition() => new Vector2(Sim.PlayerX, Sim.PlayerY);

        // ---- Kamera: oyuncuyu yakından takip eder; Tab basılıyken ya da tur bitince tüm harita ----
        const float FollowHalfHeight = 5.5f;    // takipte yaklaşık 11 kare yükseklik görünür
        const float CameraSharpness = 8f;       // ne kadar çabuk yetişsin
        const float HudSpace = 1.5f;            // tüm harita görünümünde üstte can/süre için boşluk (kare)
        MapData cameraMap;
        float overviewSize;
        Vector3 overviewPosition;
        bool snapCamera;

        /// <summary>Yeni turda: tüm harita görünümünü hesaplar (Tab ve tur sonu için), kamerayı oyuncuya atlatır.</summary>
        void FitCamera(MapData map)
        {
            var cam = Camera.main;
            if (cam == null) return;

            const float margin = 1f;
            cam.orthographic = true;
            cam.backgroundColor = BackgroundColor;
            cameraMap = map;
            overviewPosition = new Vector3((map.Width - 1) / 2f, (map.Height - 1) / 2f + HudSpace / 2f, -10f);
            float halfHeight = map.Height / 2f + margin + HudSpace / 2f;
            float halfWidth = map.Width / 2f + margin;
            overviewSize = Mathf.Max(halfHeight, halfWidth / cam.aspect);
            snapCamera = true; // yeni turda kamera oyuncuya atlasın, haritanın öbür ucundan kaymasın
        }

        /// <summary>Tüm haritayı mı gösteriyoruz: Tab basılıyken ya da tur bitince.</summary>
        bool ShowWholeMap()
        {
            var keyboard = Keyboard.current;
            return Sim.IsOver || (keyboard != null && keyboard.tabKey.isPressed);
        }

        void UpdateCamera(Vector2 focus)
        {
            var cam = Camera.main;
            if (cam == null || cameraMap == null) return;

            float targetSize;
            Vector3 targetPosition;
            if (ShowWholeMap())
            {
                targetSize = overviewSize;
                targetPosition = overviewPosition;
            }
            else
            {
                targetSize = FollowHalfHeight;
                var (x, y) = CameraFraming.Clamp(focus.x, focus.y, FollowHalfHeight * cam.aspect, FollowHalfHeight, cameraMap.Width, cameraMap.Height);
                targetPosition = new Vector3(x, y, -10f);
            }

            float k = snapCamera ? 1f : CameraFraming.SmoothFactor(CameraSharpness, Time.unscaledDeltaTime);
            snapCamera = false;
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, k);
            cam.transform.position = Vector3.Lerp(cam.transform.position, targetPosition, k);
        }
    }
}
