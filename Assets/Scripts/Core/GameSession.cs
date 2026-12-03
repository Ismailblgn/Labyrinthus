namespace Labyrinthus.Core
{
    /// <summary>
    /// Ana menüden oyun sahnesine taşınan seçim (Çırak / Usta). Statik olduğu için sahne değişince de korunuyor.
    /// Menüden geçilmeden oyun sahnesi açılırsa (ör. Editor'de doğrudan GameScene'de Play) seçim yok;
    /// o zaman WizardAI'nın Inspector'daki ayarı geçerli.
    /// </summary>
    public static class GameSession
    {
        /// <summary>Menüde seçilen mod, seçim yapılmadıysa null.</summary>
        public static WizardMode? ChosenMode { get; private set; }

        public static void Choose(WizardMode mode) => ChosenMode = mode;

        public static void Clear() => ChosenMode = null;

        /// <summary>Seçim varsa o, yoksa verilen varsayılan.</summary>
        public static WizardMode ModeOr(WizardMode fallback) => ChosenMode ?? fallback;
    }
}
