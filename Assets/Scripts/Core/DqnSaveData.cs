using System;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Modelin kayıt dosyası (fresh.json, pretrained.json). Game tarafında <c>JsonUtility</c> ile yazılıp okunuyor;
    /// <c>JsonUtility</c> iç içe dizileri desteklemediği için hepsi düz dizi, alanlar public (bölüm 8).
    /// </summary>
    [Serializable]
    public sealed class DqnSaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int[] layerSizes;
        public float[] parameters;
        public float[] adamM;
        public float[] adamV;
        public int adamStep;

        /// <summary>Toplam karar adımı; eğitim epsilonu buna göre hesaplanıyor.</summary>
        public long totalSteps;

        /// <summary>Oynanan tur sayısı.</summary>
        public int episodes;
    }
}
