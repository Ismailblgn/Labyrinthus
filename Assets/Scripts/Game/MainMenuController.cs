using Labyrinthus.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Ana menü (MainMenu sahnesi): "Çırak Büyücü" (sıfırdan, oynarken öğreniyor) ya da "Usta Büyücü" (ön eğitimli).
    /// Seçim GameSession'a yazılıp oyun sahnesi açılıyor; GameController seçimi WizardAI'ya aktarıyor.
    /// "Çırağın hafızasını sil" fresh.json'ı siliyor (onay ister); bir sonraki Çırak oyunu sıfırdan başlıyor.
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
        bool hasApprenticeMemory;
        bool confirmingDelete;
        string notice = "";
        GUIStyle titleStyle, textStyle, dimStyle, buttonStyle, smallButtonStyle;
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
            string json = ModelStorage.LoadFreshOrNull();
            hasApprenticeMemory = json != null;
            var saved = ModelJson.FromJsonOrNull(json);
            apprenticeStatus = saved == null
                ? "Hafızası boş: ilk turdan öğrenmeye başlayacak."
                : "Hafızası: " + saved.episodes + " tur oynadı.";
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
            y += 52f * scale;

            DrawDeleteMemory(x, y, width, scale);

            GUI.Label(new Rect(0f, Screen.height - 44f * scale, Screen.width, 24f * scale),
                "Yön tuşları / WASD: yürü     Space: kılıç", dimStyle);
        }

        void DrawDeleteMemory(float x, float y, float width, float scale)
        {
            float h = 32f * scale;
            if (!confirmingDelete)
            {
                GUI.enabled = hasApprenticeMemory;
                if (GUI.Button(new Rect(x + width * 0.2f, y, width * 0.6f, h), "Çırağın hafızasını sil", smallButtonStyle))
                {
                    confirmingDelete = true;
                    notice = "";
                }
                GUI.enabled = true;
            }
            else
            {
                GUI.Label(new Rect(x, y - 2f * scale, width, 22f * scale), "Emin misin? Çırak öğrendiği her şeyi unutacak.", textStyle);
                y += 24f * scale;
                float half = width * 0.3f;
                if (GUI.Button(new Rect(x + width * 0.2f, y, half - 4f * scale, h), "Evet, sil", smallButtonStyle))
                    DeleteApprenticeMemory();
                if (GUI.Button(new Rect(x + width * 0.5f + 4f * scale, y, half - 4f * scale, h), "Vazgeç", smallButtonStyle))
                    confirmingDelete = false;
            }

            if (notice.Length > 0)
                GUI.Label(new Rect(x, y + h + 6f * scale, width, 22f * scale), notice, dimStyle);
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
