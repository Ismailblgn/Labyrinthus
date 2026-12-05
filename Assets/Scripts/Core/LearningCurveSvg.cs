using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Öğrenme grafiği (bölüm 10): bağımlılıksız SVG, string olarak üretiliyor; GitHub README'de doğrudan görünüyor.
    /// Üst panel: tur no / toplam ödül (ham noktalar soluk, hareketli ortalama çizgi).
    /// Alt panel: tur no / büyücünün kazanma oranı (%, hareketli ortalama).
    /// </summary>
    public static class LearningCurveSvg
    {
        public const int DefaultWindow = 50;

        const float Width = 800f;
        const float PanelHeight = 220f;
        const float Left = 60f, Right = 20f, Top = 50f, Gap = 60f, Bottom = 40f;
        const float Height = Top + PanelHeight + Gap + PanelHeight + Bottom;

        const string Background = "#ffffff";
        const string Ink = "#222222";
        const string Grid = "#e3e3e3";
        const string RewardColor = "#3a6ea5";
        const string WinColor = "#b04a5a";
        const string ValidationColor = "#2f7d4f";

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <param name="validations">Doğrulama sınavları (alt panelde yeşil çizgi, en iyisi halkalı); null ise çizilmez.</param>
        public static string Build(IReadOnlyList<EpisodeStats> stats, IReadOnlyList<ValidationResult> validations = null,
            int window = DefaultWindow)
        {
            if (stats == null) throw new ArgumentNullException(nameof(stats));
            if (window <= 0) throw new ArgumentOutOfRangeException(nameof(window));

            var sb = new StringBuilder();
            sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"").Append(F(Width)).Append("\" height=\"").Append(F(Height))
              .Append("\" viewBox=\"0 0 ").Append(F(Width)).Append(' ').Append(F(Height))
              .Append("\" font-family=\"sans-serif\" font-size=\"12\">\n");
            sb.Append("<rect width=\"100%\" height=\"100%\" fill=\"").Append(Background).Append("\"/>\n");

            int n = stats.Count;
            int w = Math.Min(100, n);
            ValidationResult best = null;
            if (validations != null)
                foreach (var v in validations)
                    if (best == null || v.WinRate > best.WinRate || (v.WinRate == best.WinRate && v.AverageReward > best.AverageReward))
                        best = v; // Pretrainer ile aynı kural

            string subtitle = n == 0
                ? "Veri yok"
                : string.Format(Inv, "{0} tur · eğitimde kazanma oranı ilk {1} tur %{2:0} → son {1} tur %{3:0}",
                    n, w, 100f * Pretrainer.WizardWinRate(stats, 0, w), 100f * Pretrainer.WizardWinRate(stats, n - w, w));
            if (best != null)
                subtitle += string.Format(Inv, " · en iyi doğrulama %{0:0} (tur {1}, kaydedilen model)", 100f * best.WinRate, best.Episode);

            Text(sb, Width / 2, 24, "Labyrinthus ön eğitim: büyücü (DQN) bota karşı", "middle", 15, "bold");
            Text(sb, Width / 2, 40, subtitle, "middle", 12, "normal");

            var rewards = new float[n];
            var wins = new float[n];
            for (int i = 0; i < n; i++)
            {
                rewards[i] = stats[i].TotalReward;
                wins[i] = stats[i].WizardWon ? 100f : 0f;
            }

            float rMin = 0f, rMax = 1f;
            if (n > 0)
            {
                rMin = float.MaxValue;
                rMax = float.MinValue;
                foreach (float r in rewards) { rMin = Math.Min(rMin, r); rMax = Math.Max(rMax, r); }
                if (rMax - rMin < 1e-3f) { rMin -= 1f; rMax += 1f; }
            }

            float top1 = Top, top2 = Top + PanelHeight + Gap;
            Panel(sb, top1, rMin, rMax, n, "Toplam ödül (tur başına; çizgi: " + window + " turluk ortalama)", false);
            if (n > 0)
            {
                for (int i = 0; i < n; i++)
                    sb.Append("<circle cx=\"").Append(F(X(i, n))).Append("\" cy=\"").Append(F(Y(rewards[i], rMin, rMax, top1)))
                      .Append("\" r=\"1.6\" fill=\"").Append(RewardColor).Append("\" fill-opacity=\"0.22\"/>\n");
                Line(sb, MovingAverage(rewards, window), n, rMin, rMax, top1, RewardColor);
            }

            string winTitle = "Büyücünün kazanma oranı, % (kırmızı: eğitimde, " + window + " turluk ortalama" +
                              (validations != null && validations.Count > 0 ? "; yeşil: doğrulama sınavı, rastgelelik yok)" : ")");
            Panel(sb, top2, 0f, 100f, n, winTitle, true);
            if (n > 0) Line(sb, MovingAverage(wins, window), n, 0f, 100f, top2, WinColor);
            if (n > 0 && validations != null && validations.Count > 0)
            {
                var xs = new float[validations.Count];
                var ys = new float[validations.Count];
                sb.Append("<polyline fill=\"none\" stroke=\"").Append(ValidationColor).Append("\" stroke-width=\"1.5\" points=\"");
                for (int i = 0; i < validations.Count; i++)
                {
                    xs[i] = X(Math.Max(0, validations[i].Episode - 1), n);
                    ys[i] = Y(100f * validations[i].WinRate, 0f, 100f, top2);
                    if (i > 0) sb.Append(' ');
                    sb.Append(F(xs[i])).Append(',').Append(F(ys[i]));
                }
                sb.Append("\"/>\n");
                for (int i = 0; i < validations.Count; i++)
                {
                    sb.Append("<circle cx=\"").Append(F(xs[i])).Append("\" cy=\"").Append(F(ys[i])).Append("\" r=\"2.5\" fill=\"")
                      .Append(ValidationColor).Append("\"/>\n");
                    if (validations[i] == best)
                        sb.Append("<circle cx=\"").Append(F(xs[i])).Append("\" cy=\"").Append(F(ys[i])).Append("\" r=\"6\" fill=\"none\" stroke=\"")
                          .Append(ValidationColor).Append("\" stroke-width=\"1.5\"/>\n");
                }
            }

            Text(sb, Left + (Width - Left - Right) / 2, Height - 8, "Tur", "middle", 12, "normal");
            sb.Append("</svg>\n");
            return sb.ToString();
        }

        /// <summary>i. değer: [i − window + 1, i] aralığının ortalaması (baştaki turlarda eldeki kadarının).</summary>
        public static float[] MovingAverage(float[] values, int window)
        {
            var result = new float[values.Length];
            double sum = 0;
            for (int i = 0; i < values.Length; i++)
            {
                sum += values[i];
                if (i >= window) sum -= values[i - window];
                result[i] = (float)(sum / Math.Min(i + 1, window));
            }
            return result;
        }

        static void Panel(StringBuilder sb, float top, float min, float max, int n, string title, bool percent)
        {
            float x0 = Left, x1 = Width - Right, y1 = top + PanelHeight;
            Text(sb, x0, top - 8, title, "start", 12, "bold");

            for (int k = 0; k <= 4; k++)
            {
                float v = min + (max - min) * k / 4f;
                float y = Y(v, min, max, top);
                sb.Append("<line x1=\"").Append(F(x0)).Append("\" y1=\"").Append(F(y)).Append("\" x2=\"").Append(F(x1))
                  .Append("\" y2=\"").Append(F(y)).Append("\" stroke=\"").Append(Grid).Append("\"/>\n");
                Text(sb, x0 - 6, y + 4, percent ? v.ToString("0", Inv) : v.ToString("0.#", Inv), "end", 11, "normal");
            }

            if (n > 0)
                for (int k = 0; k <= 4; k++)
                {
                    int episode = Math.Max(1, (int)Math.Round(1 + (n - 1) * k / 4.0));
                    Text(sb, X(episode - 1, n), y1 + 16, episode.ToString(Inv), "middle", 11, "normal");
                }

            sb.Append("<rect x=\"").Append(F(x0)).Append("\" y=\"").Append(F(top)).Append("\" width=\"").Append(F(x1 - x0))
              .Append("\" height=\"").Append(F(PanelHeight)).Append("\" fill=\"none\" stroke=\"").Append(Ink).Append("\"/>\n");
        }

        static void Line(StringBuilder sb, float[] values, int n, float min, float max, float top, string color)
        {
            sb.Append("<polyline fill=\"none\" stroke=\"").Append(color).Append("\" stroke-width=\"2\" points=\"");
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(F(X(i, n))).Append(',').Append(F(Y(values[i], min, max, top)));
            }
            sb.Append("\"/>\n");
        }

        static void Text(StringBuilder sb, float x, float y, string text, string anchor, int size, string weight)
        {
            sb.Append("<text x=\"").Append(F(x)).Append("\" y=\"").Append(F(y)).Append("\" text-anchor=\"").Append(anchor)
              .Append("\" font-size=\"").Append(size.ToString(Inv)).Append("\" font-weight=\"").Append(weight)
              .Append("\" fill=\"").Append(Ink).Append("\">").Append(Escape(text)).Append("</text>\n");
        }

        static float X(int i, int n) => n <= 1 ? Left : Left + (Width - Left - Right) * i / (n - 1f);

        static float Y(float v, float min, float max, float top) => top + PanelHeight * (1f - (v - min) / (max - min));

        static string F(float v) => v.ToString("0.##", Inv);

        static string Escape(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }
}
