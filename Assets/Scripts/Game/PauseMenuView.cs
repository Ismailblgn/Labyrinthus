using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Duraklatma menüsü (ESC ya da P): devam et / ana menüye dön.
    /// Duraklatma mantığı GameController'da (Sim adım atmıyor); burası sadece ekran.
    /// Şimdilik OnGUI ile; görseller Gün 4–5'te.
    /// </summary>
    public sealed class PauseMenuView : MonoBehaviour
    {
        static readonly Color Overlay = new Color(0f, 0f, 0f, 0.7f);
        static readonly Color TitleColor = new Color32(0xE8, 0xB8, 0x3A, 0xFF);
        static readonly Color DimColor = new Color32(0xA8, 0x9F, 0x94, 0xFF);

        GameController game;
        GUIStyle titleStyle, dimStyle, buttonStyle;
        float stylesScale;

        void Awake()
        {
            game = GetComponent<GameController>();
        }

        readonly StoneButtons stone = new StoneButtons();

        void Update() => stone.Tick();

        void OnGUI()
        {
            DrawMenu();
            stone.DrawDebris();
        }

        void DrawMenu()
        {
            if (game == null || !game.IsPaused) return;

            float scale = Screen.height / 600f;
            EnsureStyles(scale);

            // Panelin altındaki her şeyi karart; OnGUI sırası yüzünden en son çizilsin diye depth düşük.
            GUI.depth = -10;
            var old = GUI.color;
            GUI.color = Overlay;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;

            float width = 300f * scale;
            float x = (Screen.width - width) / 2f;
            float y = Screen.height * 0.3f;

            GUI.Label(new Rect(0f, y, Screen.width, 50f * scale), "Duraklatıldı", titleStyle);
            y += 50f * scale;
            GUI.Label(new Rect(0f, y, Screen.width, 22f * scale), "Büyücü de bekliyor, süre ve eğitim durdu.", dimStyle);
            y += 44f * scale;

            stone.Button(new Rect(x, y, width, 42f * scale), "Devam et (ESC)", buttonStyle, () => game.SetPaused(false));
            y += 52f * scale;

            stone.Button(new Rect(x, y, width, 42f * scale), "Ana menüye dön", buttonStyle, game.QuitToMainMenu);
        }

        void EnsureStyles(float scale)
        {
            if (titleStyle != null && Mathf.Approximately(stylesScale, scale)) return;
            stylesScale = scale;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(34f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
            };
            titleStyle.normal.textColor = titleStyle.hover.textColor = TitleColor;

            dimStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(14f * scale),
                alignment = TextAnchor.MiddleCenter,
            };
            dimStyle.normal.textColor = dimStyle.hover.textColor = DimColor;

            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(18f * scale), fontStyle = FontStyle.Bold };
        }
    }
}
