using Labyrinthus.Core;
using UnityEngine.InputSystem;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Test tuşları: büyücünün aksiyonlarını elle tetikler (DQN gelene kadar ve görselleri denemek için).
    /// 1–4: çıkışlara duvar, 5: diken, 6: buz küresi, 7: ters tuş, H: oyuncuya test hasarı.
    /// Gün 5'te son sürümden kaldırılacak (feature/release-cleanup).
    /// </summary>
    public sealed class DebugKeys
    {
        static readonly WizardAction[] NumberKeyActions =
        {
            WizardAction.WallExit0, WizardAction.WallExit1, WizardAction.WallExit2, WizardAction.WallExit3,
            WizardAction.Spike, WizardAction.IceOrb, WizardAction.ReverseControls,
        };

        /// <summary>Son basılan tuşun sonucu, test panelinde gösterilir (ör. "1 Duvar: Ok").</summary>
        public string LastResult { get; private set; } = "";

        /// <summary>Her karede (Update) bir kez çağrılır. Tur bittiyse hiçbir şey yapmaz.</summary>
        public void Poll(Sim sim)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || sim == null || sim.IsOver) return;

            for (int i = 0; i < NumberKeyActions.Length; i++)
            {
                if (!keyboard[Key.Digit1 + i].wasPressedThisFrame) continue;
                var action = NumberKeyActions[i];
                LastResult = (i + 1) + " " + action + ": " + sim.Execute(action);
            }

            if (keyboard.hKey.wasPressedThisFrame)
                LastResult = "H hasar: " + (sim.TryDamage() ? "alındı" : "dokunulmaz");
        }
    }
}
