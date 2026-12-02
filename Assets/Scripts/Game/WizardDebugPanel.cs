using System.Globalization;
using System.Text;
using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Yapay zekâ paneli (sağ altta): mod, tur, epsilon, son aksiyon ve sonucu, turdaki ödül, eğitim adımı.
    /// WizardAI açıkken görünür. Son sürümde kapatılabilir (WizardAI → Show Debug Panel).
    /// </summary>
    public sealed class WizardDebugPanel : MonoBehaviour
    {
        static readonly Color Background = new Color(0f, 0f, 0f, 0.55f);
        static readonly Color TextColor = new Color32(0xF2, 0xEC, 0xDC, 0xFF);

        WizardAI ai;
        GUIStyle style;
        readonly StringBuilder text = new StringBuilder();

        void Awake()
        {
            ai = GetComponent<WizardAI>();
        }

        void OnGUI()
        {
            var session = ai != null ? ai.Session : null;
            if (session == null) return;

            float scale = Screen.height / 600f;
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft };
            style.fontSize = Mathf.RoundToInt(13f * scale);

            var agent = session.Agent;
            var brain = session.Brain;
            var inv = CultureInfo.InvariantCulture;

            text.Clear();
            text.Append(session.Mode == WizardMode.Apprentice ? "Çırak Büyücü (öğreniyor)" : "Usta Büyücü")
                .Append("  -  ").AppendLine(session.Difficulty.ToString());
            text.Append("Tur: ").Append(agent.Episodes + 1)
                .Append("   Epsilon: ").AppendLine((brain != null ? brain.Epsilon : 0f).ToString("0.000", inv));
            if (brain != null)
            {
                text.Append("Son: ").Append(brain.LastAction).Append(" (").Append(brain.LastResult).AppendLine(")");
                text.Append("Karar: ").Append(brain.Decisions)
                    .Append("   Ödül: ").AppendLine(brain.EpisodeReward.ToString("0.00", inv));
            }
            if (session.IsTraining)
                text.Append("Eğitim: ").Append(agent.TrainSteps).Append(" adım   Kayıp: ")
                    .AppendLine(agent.LastLoss.ToString("0.0000", inv));

            string error = ai.SaveError != null ? "Kayıt hatası: " + ai.SaveError : session.LoadError;
            bool hasError = error != null;
            if (hasError) text.Append(error);

            float margin = 10f * scale;
            float width = 300f * scale;
            float height = (hasError ? 118f : 100f) * scale;
            var rect = new Rect(Screen.width - width - margin, Screen.height - height - margin, width, height);

            var old = GUI.color;
            GUI.color = Background;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;

            style.normal.textColor = style.hover.textColor = TextColor;
            GUI.Label(new Rect(rect.x + 6f * scale, rect.y + 4f * scale, rect.width - 8f * scale, rect.height), text.ToString(), style);
        }
    }
}
