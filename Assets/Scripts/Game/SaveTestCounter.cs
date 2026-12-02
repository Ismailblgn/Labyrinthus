using System.Globalization;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Kayıt testi (5 günlük plan, Gün 2): oyun her açıldığında sayacı 1 artırıp kaydeder ve köşede gösterir.
    /// WebGL'de sayfa yenilenince ya da itch.io'ya yeni build yüklenince sayı artmaya devam ediyorsa kayıt çalışıyor.
    /// Herhangi bir sahnedeki bir nesneye eklenmesi yeterli. Son sürümden kaldırılacak.
    /// </summary>
    public sealed class SaveTestCounter : MonoBehaviour
    {
        const string FileName = "save_test_counter.txt";

        int count;
        string error;

        void Start()
        {
            try
            {
                string text = ModelStorage.Store.ReadOrNull(FileName);
                int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out count);
                count++;
                ModelStorage.Store.Write(FileName, count.ToString(CultureInfo.InvariantCulture));
            }
            catch (System.Exception e)
            {
                error = e.Message;
                Debug.LogException(e);
            }
        }

        void OnGUI()
        {
            string text = error == null
                ? "Kayıt testi: " + count + ". açılış (" + ModelStorage.StorageDirectory + ")"
                : "Kayıt testi HATA: " + error;
            GUI.Label(new Rect(10, 10, 600, 25), text);
        }
    }
}
