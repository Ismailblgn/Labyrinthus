using Labyrinthus.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Ana menü (MainMenu sahnesi): "Çırak Büyücü" (sıfırdan, oynarken öğreniyor) ya da "Usta Büyücü" (ön eğitimli).
    /// Seçim GameSession'a yazılıp oyun sahnesi açılıyor; GameController seçimi WizardAI'ya aktarıyor.
    /// "Çırağın hafızasını sil" fresh.json'ı siliyor (onay ister); bir sonraki Çırak oyunu sıfırdan başlıyor.
    /// "Ayarlar": müzik ve efekt ses seviyesi (GameAudio.Settings, kaydediliyor).
    /// Düğmeler taş gibi: basınca çatlıyor (StoneButtons).
    /// Zorluk menüde yok, oyun hep Orta (Yasir'le verilen karar).
    /// Şimdilik OnGUI ile düz bir menü; görseller Gün 4'te.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        public const string GameSceneName = "GameScene";

        static readonly Color BackgroundColor = new Color32(0x14, 0x11, 0x18, 0xFF);
        static readonly Color TitleColor = new Color32(0xE8, 0xB8, 0x3A, 0xFF);
        static readonly Color TextColor = new Color32(0xF2, 0xEC, 0xDC, 0xFF);
        static readonly Color PanelColor = new Color(0.05f, 0.04f, 0.07f, 0.75f);
        static readonly Color DimColor = new Color32(0xA8, 0x9F, 0x94, 0xFF);

        string apprenticeStatus = "";
        bool hasApprenticeMemory;
        bool confirmingDelete;
        bool showingSettings;
        Texture2D titleScreen;
        float lastPreviewTime = -1f;
        string notice = "";
        GUIStyle titleStyle, textStyle, dimStyle, buttonStyle, smallButtonStyle, headingStyle, leftStyle;
        float stylesScale;

        void Start()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = BackgroundColor;
            }
            titleScreen = Art.Texture("title_screen");
            RefreshApprenticeStatus();
            GameAudio.PlayMusic(GameAudio.MenuMusic);
        }

        /// <summary>Çırağın kayıtlı hafızası: kaç tur oynadığı ya da boş olduğu.</summary>
        void RefreshApprenticeStatus()
        {
            string json = ModelStorage.LoadFreshOrNull();
            hasApprenticeMemory = json != null;
            var saved = ModelJson.FromJsonOrNull(json);
            if (saved == null)
                apprenticeStatus = "Hafızası boş: ilk turdan öğrenmeye başlayacak.";
            else if (!SameShape(saved.layerSizes, DqnAgent.DefaultLayerSizes))
                apprenticeStatus = "Eski bir kayıt var, bu sürümle uyumsuz: sıfırdan başlayacak.";
            else
                apprenticeStatus = "Hafızası: " + saved.episodes + " tur oynadı.";
        }

        /// <summary>Kayıttaki ağ bu sürümün ağıyla aynı boyutta mı (değilse WizardAI kaydı yüklemiyor).</summary>
        static bool SameShape(int[] a, int[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        void DeleteApprenticeMemory()
        {
            try
            {
                ModelStorage.DeleteFresh();
                notice = "Çırağın hafızası silindi. Bir sonraki oyunda sıfırdan başlayacak.";
            }
            catch (System.Exception e)
            {
                notice = "Silinemedi: " + e.Message;
                Debug.LogException(e);
            }
            confirmingDelete = false;
            RefreshApprenticeStatus();
        }

        public static void StartGame(WizardMode mode)
        {
            GameSession.Choose(mode);
            SceneManager.LoadScene(GameSceneName);
        }

        readonly StoneButtons stone = new StoneButtons();

        void Update() => stone.Tick();

        void OnGUI()
        {
            DrawMenu();
            stone.DrawDebris(); // taş kırıntıları her şeyin üstünde
        }

        void DrawMenu()
        {
            float scale = Screen.height / 600f;
            EnsureStyles(scale);

            // Arka plan: başlık ekranı (Gemini ile çizildi). Üstünde "LABYRINTHUS" yazısı zaten var.
            float y;
            if (titleScreen != null)
            {
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), titleScreen, ScaleMode.ScaleAndCrop);
                y = Screen.height * 0.44f;
                var old = GUI.color;
                GUI.color = PanelColor;
                // Düğmelerin arkasında yarı saydam bir kutu: yazılar okunsun, iki yandaki kale görünmeye devam etsin.
                float boxWidth = 600f * scale;
                GUI.DrawTexture(new Rect((Screen.width - boxWidth) / 2f, y - 12f * scale, boxWidth, Screen.height - y - 4f * scale), Texture2D.whiteTexture);
                GUI.color = old;
            }
            else
            {
                y = 70f * scale;
                GUI.Label(new Rect(0f, y, Screen.width, 64f * scale), "Labyrinthus", titleStyle);
                y += 70f * scale;
            }

            float width = 560f * scale;
            float x = (Screen.width - width) / 2f;
            GUI.Label(new Rect(0f, y, Screen.width, 24f * scale), "Büyücünün labirentinden 3 dakika içinde kaç.", dimStyle);
            y += 34f * scale;

            if (showingSettings)
            {
                DrawSettings(x + width * 0.12f, y, width * 0.76f, scale);
                return;
            }

            // Çırak ve Usta yan yana.
            float half = (width - 20f * scale) / 2f;
            float rightX = x + half + 20f * scale;
            stone.Button(new Rect(x, y, half, 46f * scale), "Çırak Büyücü", buttonStyle, () => StartGame(WizardMode.Apprentice));
            stone.Button(new Rect(rightX, y, half, 46f * scale), "Usta Büyücü", buttonStyle, () => StartGame(WizardMode.Master));
            y += 50f * scale;
            GUI.Label(new Rect(x, y, half, 40f * scale), "Sıfırdan başlar, sana karşı\noynadıkça öğrenir.", textStyle);
            GUI.Label(new Rect(rightX, y, half, 40f * scale), "Önceden eğitildi,\nbaştan zor.", textStyle);
            y += 40f * scale;
            GUI.Label(new Rect(x, y, half, 22f * scale), apprenticeStatus, dimStyle);
            y += 34f * scale;

            DrawBottomRow(x, y, width, scale);

            GUI.Label(new Rect(0f, Screen.height - 34f * scale, Screen.width, 24f * scale),
                "Yön tuşları / WASD: yürü     Space: kılıç     ESC: duraklat", dimStyle);
        }

        /// <summary>Ayarlar ve "Çırağın hafızasını sil" yan yana; silmeye basınca yerine onay sorusu geliyor.</summary>
        void DrawBottomRow(float x, float y, float width, float scale)
        {
            float h = 32f * scale;
            float w = width * 0.36f;
            float left = x + width * 0.5f - w - 8f * scale, right = x + width * 0.5f + 8f * scale;
            if (!confirmingDelete)
            {
                stone.Button(new Rect(left, y, w, h), "Ayarlar", smallButtonStyle, () =>
                {
                    showingSettings = true;
                    notice = "";
                });
                GUI.enabled = hasApprenticeMemory;
                stone.Button(new Rect(right, y, w, h), "Çırağın hafızasını sil", smallButtonStyle, () =>
                {
                    confirmingDelete = true;
                    notice = "";
                });
                GUI.enabled = true;
            }
            else
            {
                GUI.Label(new Rect(x, y - 4f * scale, width, 22f * scale), "Emin misin? Çırak öğrendiği her şeyi unutacak.", textStyle);
                y += 22f * scale;
                stone.Button(new Rect(left, y, w, h), "Evet, sil", smallButtonStyle, DeleteApprenticeMemory);
                stone.Button(new Rect(right, y, w, h), "Vazgeç", smallButtonStyle, () => confirmingDelete = false);
            }

            if (notice.Length > 0)
                GUI.Label(new Rect(x, y + h + 4f * scale, width, 22f * scale), notice, dimStyle);
        }

        void DrawSettings(float x, float y, float width, float scale)
        {
            var settings = GameAudio.Settings;
            GUI.Label(new Rect(x, y, width, 30f * scale), "Ayarlar", headingStyle);
            y += 50f * scale;

            settings.Music = VolumeSlider(x, y, width, scale, "Müzik", settings.Music);
            y += 56f * scale;

            float before = settings.Effects;
            settings.Effects = VolumeSlider(x, y, width, scale, "Efektler", before);
            // Efekt seviyesini duyarak ayarla: sürgü oynadıkça arada bir deneme sesi.
            if (!Mathf.Approximately(before, settings.Effects) && Time.unscaledTime - lastPreviewTime > 0.25f)
            {
                lastPreviewTime = Time.unscaledTime;
                GameAudio.PlayUi("orb_cut", 0.8f);
            }
            y += 70f * scale;

            stone.Button(new Rect(x + width * 0.25f, y, width * 0.5f, 36f * scale), "Geri", smallButtonStyle, () => showingSettings = false);
        }

        float VolumeSlider(float x, float y, float width, float scale, string label, float value)
        {
            GUI.Label(new Rect(x, y, width * 0.3f, 24f * scale), label, leftStyle);
            GUI.Label(new Rect(x + width * 0.8f, y, width * 0.2f, 24f * scale), Mathf.RoundToInt(value * 100f) + "%", leftStyle);
            return GUI.HorizontalSlider(new Rect(x + width * 0.3f, y + 8f * scale, width * 0.47f, 20f * scale), value, 0f, 1f);
        }

        void EnsureStyles(float scale)
        {
            if (titleStyle != null && Mathf.Approximately(stylesScale, scale)) return;
            stylesScale = scale;

            titleStyle = Label(42f * scale, TitleColor, FontStyle.Bold);
            textStyle = Label(15f * scale, TextColor, FontStyle.Normal);
            dimStyle = Label(14f * scale, DimColor, FontStyle.Normal);
            headingStyle = Label(24f * scale, TitleColor, FontStyle.Bold);
            leftStyle = Label(16f * scale, TextColor, FontStyle.Normal);
            leftStyle.alignment = TextAnchor.MiddleLeft;

            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(20f * scale),
                fontStyle = FontStyle.Bold,
            };
            smallButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(14f * scale) };
        }

        static GUIStyle Label(float size, Color color, FontStyle fontStyle)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(size),
                fontStyle = fontStyle,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
            };
            style.normal.textColor = style.hover.textColor = color;
            return style;
        }
    }
}
