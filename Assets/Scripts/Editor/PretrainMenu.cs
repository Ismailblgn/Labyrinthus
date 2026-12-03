using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Labyrinthus.Core;
using Labyrinthus.Game;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Labyrinthus.Editor
{
    /// <summary>
    /// Ön eğitimi Unity'den çalıştırır ve çıktıları yazar (Prototipten Öğrenilenler, bölüm 10):
    ///   Assets/Resources/pretrained.json  ("Usta Büyücü")
    ///   Training/pretrain_log.csv
    ///   Training/learning_curve.svg
    ///   Training/validation_log.csv
    /// Kaydedilen model son model değil, doğrulama sınavında en iyi sonucu alan model (Pretrainer.BestModel).
    /// Menü: Labyrinthus → Ön Eğitim (ilerleme çubuğu + iptal; iptal edilirse hiçbir dosya yazılmaz).
    /// Komut satırı (Unity kapalıyken):
    ///   Unity.exe -batchmode -nographics -projectPath . -executeMethod Labyrinthus.Editor.PretrainMenu.RunFromCommandLine
    ///             -episodes 3000 -seed 12345 -logFile pretrain.log
    /// </summary>
    public static class PretrainMenu
    {
        public const string ModelPath = "Assets/Resources/pretrained.json";
        public const string LogPath = "Training/pretrain_log.csv";
        public const string CurvePath = "Training/learning_curve.svg";
        public const string ValidationPath = "Training/validation_log.csv";
        public const int DefaultEpisodes = 1000;

        static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        [MenuItem("Labyrinthus/Ön Eğitim/100 tur (deneme)")]
        static void Run100() => RunWithProgressBar(100);

        [MenuItem("Labyrinthus/Ön Eğitim/1000 tur")]
        static void Run1000() => RunWithProgressBar(1000);

        [MenuItem("Labyrinthus/Ön Eğitim/3000 tur")]
        static void Run3000() => RunWithProgressBar(3000);

        static void RunWithProgressBar(int episodes)
        {
            var settings = new PretrainSettings();
            var trainer = new Pretrainer(Maps.All(), settings);
            var watch = Stopwatch.StartNew();
            bool cancelled = false;

            try
            {
                trainer.Run(episodes, stats =>
                {
                    float progress = (float)stats.Episode / episodes;
                    string info = string.Format(CultureInfo.InvariantCulture,
                        "Tur {0}/{1} · epsilon {2:0.000} · büyücünün son 100 turda kazanma oranı %{3:0}",
                        stats.Episode, episodes, stats.Epsilon,
                        100f * Pretrainer.WizardWinRate(trainer.History, trainer.History.Count - 100, 100));
                    cancelled = EditorUtility.DisplayCancelableProgressBar("Labyrinthus ön eğitim", info, progress);
                    return !cancelled;
                });
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            if (cancelled)
            {
                Debug.LogWarning("Labyrinthus: ön eğitim iptal edildi (" + trainer.History.Count + " tur). Dosyalar yazılmadı.");
                return;
            }

            Save(trainer, settings);
            Debug.Log("Labyrinthus: ön eğitim bitti (" + watch.Elapsed.TotalSeconds.ToString("0", CultureInfo.InvariantCulture) + " sn). " +
                      trainer.Report());
        }

        /// <summary>-executeMethod ile. Argümanlar: -episodes N (varsayılan 1000), -seed S (varsayılan 12345).</summary>
        public static void RunFromCommandLine()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                var settings = new PretrainSettings
                {
                    Seed = IntArg(args, "-seed", new PretrainSettings().Seed),
                };
                int episodes = IntArg(args, "-episodes", DefaultEpisodes);

                var trainer = new Pretrainer(Maps.All(), settings);
                var watch = Stopwatch.StartNew();
                trainer.Run(episodes, stats =>
                {
                    if (stats.Episode % 100 == 0)
                        Debug.Log(string.Format(CultureInfo.InvariantCulture, "Labyrinthus ön eğitim: {0}/{1} tur, {2:0} sn, {3}",
                            stats.Episode, episodes, watch.Elapsed.TotalSeconds, trainer.Report()));
                    return true;
                });

                Save(trainer, settings);
                Debug.Log("Labyrinthus: ön eğitim bitti. " + trainer.Report());
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static void Save(Pretrainer trainer, PretrainSettings settings)
        {
            WriteText(ModelPath, ModelJson.ToJson(trainer.BestModel));
            WriteText(LogPath, PretrainLog.Build(trainer.History));
            WriteText(CurvePath, LearningCurveSvg.Build(trainer.History, trainer.Validations));
            WriteText(ValidationPath, PretrainLog.BuildValidation(trainer.Validations));
            AssetDatabase.Refresh();
            Debug.Log("Labyrinthus: yazıldı → " + ModelPath + ", " + LogPath + ", " + CurvePath + ", " + ValidationPath +
                      " (seed " + settings.Seed.ToString(CultureInfo.InvariantCulture) + ")");
        }

        /// <summary>Yollar proje klasörüne göre (Assets'in bir üstü).</summary>
        static void WriteText(string relativePath, string content)
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string path = Path.Combine(projectRoot, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, content, Utf8NoBom);
        }

        static int IntArg(string[] args, string name, int fallback)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name && int.TryParse(args[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int v))
                    return v;
            return fallback;
        }
    }
}
