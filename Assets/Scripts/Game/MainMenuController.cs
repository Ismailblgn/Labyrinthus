using Labyrinthus.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Ana menü (MainMenu sahnesi): "Çırak Büyücü" (sıfırdan, oynarken öğreniyor) ya da "Usta Büyücü" (ön eğitimli).
    /// Seçim GameSession'a yazılıp oyun sahnesi açılıyor; GameController seçimi WizardAI'ya aktarıyor.
    /// Zorluk menüde yok, oyun hep Orta (Yasir'le verilen karar).
    /// Şimdilik OnGUI ile düz bir menü; görseller Gün 4'te.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        public const string GameSceneName = "GameScene";

        static readonly Color BackgroundColor = new Color32(0x14, 0x11, 0x18, 0xFF);
        static readonly Color TitleColor = new Color32(0xE8, 0xB8, 0x3A, 0xFF);
        static readonly Color TextColor = new Color32(0xF2, 0xEC, 0xDC, 0xFF);
        static readonly Color DimColor = new Color32(0xA8, 0x9F, 0x94, 0xFF);

        string apprenticeStatus = "";
        GUIStyle titleStyle, textStyle, dimStyle, buttonStyle;
        float stylesScale;

        void Start()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = BackgroundColor;
            }
            RefreshApprenticeStatus();
        }

        /// <summary>Çırağın kayıtlı hafızası: kaç tur oynadığı ya da boş olduğu.</summary>
        void RefreshApprenticeStatus()
        {
            var saved = ModelJson.FromJsonOrNull(ModelStorage.LoadFreshOrNull());
            apprenticeStatus = saved == null
                ? "Hafızası boş: ilk turdan öğrenmeye başlayacak."
                : "Hafızası: " + saved.episodes + " tur oynadı.";
        }

        public static void StartGame(WizardMode mode)
        {
            GameSession.Choose(mode);
            SceneManager.LoadScene(GameSceneName);
        }

        void OnGUI()
        {
            float scale = Screen.height / 600f;
            EnsureStyles(scale);

            float width = 420f * scale;
            float x = (Screen.width - width) / 2f;
            float y = 70f * scale;

            GUI.Label(new Rect(0f, y, Screen.width, 64f * scale), "Labyrinthus", titleStyle);
            y += 64f * scale;
            GUI.Label(new Rect(0f, y, Screen.width, 24f * scale), "Büyücünün labirentinden 3 dakika içinde kaç.", dimStyle);
            y += 60f * scale;

            if (GUI.Button(new Rect(x, y, width, 46f * scale), "Çırak Büyücü", buttonStyle))
                StartGame(WizardMode.Apprentice);
            y += 50f * scale;
            GUI.Label(new Rect(x, y, width, 22f * scale), "Sıfırdan başlar, sana karşı oynadıkça öğrenir.", textStyle);
            y += 22f * scale;
            GUI.Label(new Rect(x, y, width, 22f * scale), apprenticeStatus, dimStyle);
            y += 46f * scale;

            if (GUI.Button(new Rect(x, y, width, 46f * scale), "Usta Büyücü", buttonStyle))
                StartGame(WizardMode.Master);
            y += 50f * scale;
            GUI.Label(new Rect(x, y, width, 22f * scale), "Önceden eğitildi, baştan zor.", textStyle);

            GUI.Label(new Rect(0f, Screen.height - 44f * scale, Screen.width, 24f * scale),
                "Yön tuşları / WASD: yürü     Space: kılıç", dimStyle);
        }

        void EnsureStyles(float scale)
        {
            if (titleStyle != null && Mathf.Approximately(stylesScale, scale)) return;
            stylesScale = scale;

            titleStyle = Label(42f * scale, TitleColor, FontStyle.Bold);
            textStyle = Label(15f * scale, TextColor, FontStyle.Normal);
            dimStyle = Label(14f * scale, DimColor, FontStyle.Normal);

            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(20f * scale),
                fontStyle = FontStyle.Bold,
            };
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
