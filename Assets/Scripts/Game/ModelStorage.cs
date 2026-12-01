using Labyrinthus.Core;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Labyrinthus.Game
{
    /// <summary>
    /// Modelin kaydedildiği yer (Prototipten Öğrenilenler, bölüm 12).
    /// - pretrained.json: Assets/Resources/pretrained.json, Resources.Load ile okunuyor (salt okunur, her platformda çalışıyor).
    /// - fresh.json: PC'de Application.persistentDataPath, WebGL'de sabit /idbfs/labyrinthus. WebGL'de persistentDataPath
    ///   sayfanın adresine bağlı ve itch.io her yüklemede adresi değiştiriyor; sabit klasör olmasa her güncellemede kayıt kaybolurdu.
    /// WebGL'de her yazma ve silmeden sonra FileSync.jslib ile IndexedDB'ye aktarılıyor, yoksa sayfa yenilenince kayıt kayboluyor.
    /// </summary>
    public static class ModelStorage
    {
        public const string FreshModelFile = "fresh.json";
        public const string PretrainedResource = "pretrained";

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void Labyrinthus_SyncFs();

        public static string StorageDirectory => "/idbfs/labyrinthus";
        static void AfterChange() => Labyrinthus_SyncFs();
#else
        public static string StorageDirectory => Application.persistentDataPath;
        static void AfterChange() { }
#endif

        static FileStore store;

        /// <summary>Kayıt klasöründeki dosyalar. Kayıt testi sayacı gibi başka dosyalar da buradan yazılabilir.</summary>
        public static FileStore Store => store ?? (store = new FileStore(StorageDirectory, AfterChange));

        /// <summary>"Çırak Büyücü"nün modeli (tur sonlarında yazılır).</summary>
        public static void SaveFresh(string json) => Store.Write(FreshModelFile, json);

        /// <summary>Kaydedilmiş "Çırak Büyücü" modeli, hiç kaydedilmediyse null (sıfırdan başlanır).</summary>
        public static string LoadFreshOrNull() => Store.ReadOrNull(FreshModelFile);

        /// <summary>"Çırağın hafızasını sil" düğmesi. Kayıt yoksa false.</summary>
        public static bool DeleteFresh() => Store.Delete(FreshModelFile);

        /// <summary>Ön eğitimli "Usta Büyücü" modeli, Resources'ta yoksa null.</summary>
        public static string LoadPretrainedOrNull()
        {
            var asset = Resources.Load<TextAsset>(PretrainedResource);
            return asset != null ? asset.text : null;
        }
    }
}
