using System;
using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>DqnSaveData ↔ JSON (JsonUtility; Core Unity'ye bağlı olmadığı için burada).</summary>
    public static class ModelJson
    {
        public static string ToJson(DqnSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            return JsonUtility.ToJson(data);
        }

        /// <summary>JSON boş ya da okunamıyorsa null (bozuk kayıt oyunu durdurmasın; ağ sıfırdan başlar).</summary>
        public static DqnSaveData FromJsonOrNull(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                return JsonUtility.FromJson<DqnSaveData>(json);
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning("Labyrinthus: model kaydı okunamadı, sıfırdan başlanıyor. " + e.Message);
                return null;
            }
        }
    }
}
