using System;
using System.IO;
using System.Text;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Bir klasördeki metin dosyalarını okuyup yazar (modelin fresh.json'u, kayıt testi sayacı...).
    /// Platforma göre klasörü ve WebGL senkronunu Game tarafındaki ModelStorage veriyor; bu sınıf Unity'siz test ediliyor.
    ///
    /// Yazma güvenli: önce geçici dosyaya yazılıp sonra asıl dosyanın yerine konuyor. Yazma yarıda kesilirse
    /// eski kayıt bozulmuyor; asıl dosya silinip geçici dosya taşınamadan kesildiyse okurken geçici dosyadan kurtarılıyor.
    /// </summary>
    public sealed class FileStore
    {
        const string TempSuffix = ".tmp";
        static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        readonly Action afterChange;

        public string DirectoryPath { get; }

        /// <param name="directoryPath">Dosyaların klasörü (yoksa ilk yazmada oluşturulur).</param>
        /// <param name="afterChange">Her yazma ve silmeden sonra çağrılır (WebGL'de IndexedDB senkronu).</param>
        public FileStore(string directoryPath, Action afterChange = null)
        {
            if (string.IsNullOrEmpty(directoryPath)) throw new ArgumentException("Klasör boş.", nameof(directoryPath));
            DirectoryPath = directoryPath;
            this.afterChange = afterChange;
        }

        /// <summary>Dosyanın tam yolu. Dosya adı klasör içermemeli (ör. "fresh.json").</summary>
        public string PathOf(string fileName)
        {
            // '\' Linux'ta ve WebGL'de ayırıcı sayılmadığı için Path.GetFileName'e bırakılmıyor, ikisi de açıkça reddediliyor.
            if (string.IsNullOrEmpty(fileName) || fileName.IndexOf('/') >= 0 || fileName.IndexOf('\\') >= 0 ||
                fileName == "." || fileName == "..")
                throw new ArgumentException("Geçersiz dosya adı: " + fileName, nameof(fileName));
            return Path.Combine(DirectoryPath, fileName);
        }

        public bool Exists(string fileName)
        {
            string path = PathOf(fileName);
            return File.Exists(path) || File.Exists(path + TempSuffix);
        }

        /// <summary>Dosyayı (UTF-8) yazar, varsa üzerine yazar.</summary>
        public void Write(string fileName, string content)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            string path = PathOf(fileName);
            string temp = path + TempSuffix;

            Directory.CreateDirectory(DirectoryPath);
            File.WriteAllText(temp, content, Utf8NoBom);
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);

            afterChange?.Invoke();
        }

        /// <summary>Dosyanın içeriği, dosya yoksa null.</summary>
        public string ReadOrNull(string fileName)
        {
            string path = PathOf(fileName);
            if (File.Exists(path)) return File.ReadAllText(path, Utf8NoBom);

            // Asıl dosya silinip geçici dosya taşınamadan kesilmiş bir yazma: geçici dosya tam yazılmış durumda.
            string temp = path + TempSuffix;
            if (File.Exists(temp)) return File.ReadAllText(temp, Utf8NoBom);

            return null;
        }

        /// <summary>Dosyayı siler ("Çırağın hafızasını sil"). Dosya yoksa false.</summary>
        public bool Delete(string fileName)
        {
            string path = PathOf(fileName);
            bool existed = false;
            foreach (var p in new[] { path, path + TempSuffix })
            {
                if (!File.Exists(p)) continue;
                File.Delete(p);
                existed = true;
            }

            if (existed) afterChange?.Invoke();
            return existed;
        }
    }
}
