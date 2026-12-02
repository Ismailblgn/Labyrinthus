using System.Text;
using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Sol altta test paneli: büyücünün aksiyonlarının kalan cooldown'ları, son test tuşunun sonucu ve büyücünün etkileri.
    /// Sadece test tuşları açıkken görünür. Gün 3'te DQN gelince yerini debug paneli (tur, epsilon, son aksiyon) alacak.
    /// </summary>
    public sealed class DebugPanel : MonoBehaviour
    {
        static readonly Color Background = new Color(0f, 0f, 0f, 0.55f);
        static readonly Color TextColor = new Color32(0xF2, 0xEC, 0xDC, 0xFF);

        static readonly WizardAction[] Shown =
        {
            WizardAction.WallExit0, WizardAction.Spike, WizardAction.IceOrb, WizardAction.ReverseControls,
        };

        GameController game;
        GUIStyle style;
        readonly StringBuilder text = new StringBuilder();

        void Awake()
        {
            game = GetComponent<GameController>();
        }

        void OnGUI()
        {
            var sim = game != null ? game.Sim : null;
            var keys = game != null ? game.DebugKeys : null;
            if (sim == null || keys == null) return;

            float scale = Screen.height / 600f;
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft };
            style.fontSize = Mathf.RoundToInt(13f * scale);
            style.normal.textColor = style.hover.textColor = TextColor;

            text.Clear();
            text.AppendLine("TEST  1–4 duvar  5 diken  6 küre  7 ters  H hasar");
            foreach (var action in Shown)
            {
                string name = action == WizardAction.WallExit0 ? "Duvar" : action.ToString();
                float left = sim.CooldownLeft(action);
                text.Append(name).Append(": ").AppendLine(left > 0f ? left.ToString("0.0") + " sn" : "hazır");
            }
            text.Append("Duvar sayısı: ").Append(sim.WallCount)
                .Append("   Diken: ").Append(sim.Spikes.Count)
                .Append("   Buz: ").Append(sim.IceTiles.Count).AppendLine(" kare");
            text.Append("Küre: ").Append(sim.Orb != null ? "var" : "yok")
                .Append("   Ters tuş: ").Append(sim.IsReversed ? sim.ReverseLeft.ToString("0.0") + " sn" : "yok")
                .Append("   Buzda: ").AppendLine(sim.IsOnIce ? "evet" : "hayır");
            text.Append("Son: ").Append(keys.LastResult);

            float margin = 10f * scale;
            float width = 360f * scale;
            float height = 120f * scale;
            var rect = new Rect(margin, Screen.height - height - margin, width, height);

            var old = GUI.color;
            GUI.color = Background;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(rect.x + 6f * scale, rect.y + 4f * scale, rect.width, rect.height), text.ToString(), style);
        }
    }
}
