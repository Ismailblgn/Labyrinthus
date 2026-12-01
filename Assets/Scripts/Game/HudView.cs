using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Ekranın üstündeki gösterge: sol üstte canlar (kalpler), ortada kalan süre.
    /// Şimdilik OnGUI ile düz şekiller; kalp sprite'ları ve font Gün 4'te.
    /// Not: WebGL'deki varsayılan fontta ♥ karakteri yok, bu yüzden kalpler kare olarak çiziliyor.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        static readonly Color HeartFull = new Color32(0xE0, 0x3E, 0x52, 0xFF);
        static readonly Color HeartEmpty = new Color32(0x3A, 0x33, 0x40, 0xFF);
        static readonly Color TimeNormal = new Color32(0xF2, 0xEC, 0xDC, 0xFF);
        static readonly Color TimeLow = new Color32(0xE0, 0x3E, 0x52, 0xFF);

        const float LowTimeThreshold = 30f;

        GameController game;
        GUIStyle timeStyle;
        Texture2D white;

        void Awake()
        {
            game = GetComponent<GameController>();
            white = Texture2D.whiteTexture;
        }

        void OnGUI()
        {
            var sim = game != null ? game.Sim : null;
            if (sim == null) return;

            // Ekran boyutuna göre ölçek: 600 px yükseklikte 1.
            float scale = Screen.height / 600f;
            float margin = 12f * scale;

            DrawLives(sim, margin, scale);
            DrawTime(sim, margin, scale);
        }

        void DrawLives(Sim sim, float margin, float scale)
        {
            float size = 22f * scale;
            float gap = 6f * scale;
            var old = GUI.color;
            for (int i = 0; i < sim.Config.MaxLives; i++)
            {
                GUI.color = i < sim.Lives ? HeartFull : HeartEmpty;
                GUI.DrawTexture(new Rect(margin + i * (size + gap), margin, size, size), white);
            }
            GUI.color = old;
        }

        void DrawTime(Sim sim, float margin, float scale)
        {
            if (timeStyle == null)
                timeStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
            timeStyle.fontSize = Mathf.RoundToInt(26f * scale);
            // hover da aynı renk: yoksa fare yazının üstüne gelince renk değişiyor.
            timeStyle.normal.textColor = timeStyle.hover.textColor = sim.TimeLeft <= LowTimeThreshold ? TimeLow : TimeNormal;

            GUI.Label(new Rect(0f, margin * 0.5f, Screen.width, 40f * scale), FormatTime(sim.TimeLeft), timeStyle);
        }

        /// <summary>Saniyeyi "2:45" biçimine çevirir. Yukarı yuvarlanır: 0,2 sn kala "0:01" görünür, 0'da "0:00".</summary>
        public static string FormatTime(float seconds)
        {
            int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return (total / 60) + ":" + (total % 60).ToString("00");
        }
    }
}
