using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Tur bitince ekranın ortasında sonuç ve "R ile yeniden başla" yazısı.
    /// Şimdilik OnGUI ile; menüler Gün 3'te, görseller Gün 4–5'te gelecek.
    /// </summary>
    public sealed class RoundEndView : MonoBehaviour
    {
        static readonly Color Overlay = new Color(0f, 0f, 0f, 0.6f);
        static readonly Color WinColor = new Color32(0xE8, 0xB8, 0x3A, 0xFF);
        static readonly Color LoseColor = new Color32(0xE0, 0x3E, 0x52, 0xFF);
        static readonly Color HintColor = new Color32(0xF2, 0xEC, 0xDC, 0xFF);

        GameController game;
        GUIStyle titleStyle;
        GUIStyle hintStyle;

        void Awake()
        {
            game = GetComponent<GameController>();
        }

        void OnGUI()
        {
            var sim = game != null ? game.Sim : null;
            if (sim == null || !sim.IsOver) return;

            float scale = Screen.height / 600f;
            EnsureStyles();
            titleStyle.fontSize = Mathf.RoundToInt(40f * scale);
            hintStyle.fontSize = Mathf.RoundToInt(20f * scale);

            var old = GUI.color;
            GUI.color = Overlay;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;

            // hover da aynı renk: yoksa fare yazının üstüne gelince renk değişiyor.
            titleStyle.normal.textColor = titleStyle.hover.textColor = sim.Outcome == Outcome.Escaped ? WinColor : LoseColor;
            float center = Screen.height / 2f;
            GUI.Label(new Rect(0f, center - 60f * scale, Screen.width, 60f * scale), Title(sim.Outcome), titleStyle);
            GUI.Label(new Rect(0f, center + 10f * scale, Screen.width, 30f * scale),
                "Süre: " + HudView.FormatTime(sim.ElapsedTime) + "     R: yeniden başla", hintStyle);
        }

        static string Title(Outcome outcome)
        {
            switch (outcome)
            {
                case Outcome.Escaped: return "Kaçtın! Özgürsün.";
                case Outcome.Died: return "Labirentte öldün.";
                case Outcome.TimeUp: return "Kum saati doldu.";
                default: return "";
            }
        }

        void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            hintStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            hintStyle.normal.textColor = hintStyle.hover.textColor = HintColor;
        }
    }
}
