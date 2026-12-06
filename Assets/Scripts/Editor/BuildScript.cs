using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Labyrinthus.Editor
{
    /// <summary>
    /// WebGL build'i (Prototipten Öğrenilenler, bölüm 12 ve 15).
    /// Menüden: Labyrinthus → WebGL Build. Komut satırından (Unity kapalıyken):
    /// Unity.exe -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod Labyrinthus.Editor.BuildScript.BuildWebGL -logFile build.log
    /// Çıktı: Builds/WebGL (repoya girmiyor). itch.io'ya bu klasörün İÇİNDEKİLER zip'lenip yükleniyor.
    /// </summary>
    public static class BuildScript
    {
        public const string OutputPath = "Builds/WebGL";

        [MenuItem("Labyrinthus/WebGL Build")]
        public static void BuildWebGL()
        {
            ConfigureWebGL();

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
                throw new BuildFailedException("Build Settings'te açık sahne yok.");

            Directory.CreateDirectory(OutputPath);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });

            var summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("WebGL build başarısız: " + summary.result + ", " + summary.totalErrors + " hata.");

            Debug.Log("WebGL build tamam: " + Path.GetFullPath(OutputPath) + " (" + (summary.totalSize / (1024 * 1024)) + " MB, " +
                      summary.totalTime.TotalMinutes.ToString("0.0") + " dk)");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(Path.Combine(OutputPath, "index.html"));
        }

        /// <summary>itch.io için WebGL ayarları. itch.io sıkıştırılmış dosyalar için doğru başlıkları göndermediğinden fallback açık.</summary>
        public static void ConfigureWebGL()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.defaultWebScreenWidth = 960;
            PlayerSettings.defaultWebScreenHeight = 600;
            PlayerSettings.productName = "Labyrinthus";
            // Unity'nin sade şablonu: alttaki "Unity / Labyrinthus" çubuğu yok (itch.io'da kesik görünüyordu); tam ekran düğmesini itch.io veriyor.
            PlayerSettings.WebGL.template = "APPLICATION:Minimal";
        }
    }
}
