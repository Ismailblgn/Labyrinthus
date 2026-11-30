using System;

namespace Labyrinthus.Core
{
    // Sahibi: Yasir (feature/wizard-walls, feature/wizard-spike, feature/ice-orb, feature/reverse-controls).
    // Büyücünün aksiyonları, cooldown'lar, duvar, diken, küre, buz ve ters tuş burada.
    // Şimdilik iskelet: bütün aksiyonlar Invalid, sadece Wait Ok.
    public sealed partial class Sim
    {
        public bool IsReversed { get; private set; }

        /// <summary>Oyuncunun karesi (PlayerCurrentTile) buzlu mu.</summary>
        public bool IsOnIce => false; // TODO(Yasir): buz katmanı (feature/ice-orb)

        /// <summary>Kılıçla kesilen küre sayısı (ödül için).</summary>
        public int OrbsCut { get; private set; }

        public int WallCount => 0;          // TODO(Yasir): feature/wizard-walls
        /// <summary>En eski büyücü duvarının çıkış sırası, duvar yoksa -1.</summary>
        public int OldestWallExit => -1;    // TODO(Yasir): feature/wizard-walls

        void InitWizard()
        {
        }

        /// <summary>Büyücünün aksiyonu. DQN de test tuşları da buradan geçer.</summary>
        public ActionResult Execute(WizardAction action)
        {
            if (action == WizardAction.Wait) return ActionResult.Ok;
            // TODO(Yasir): duvar, diken, küre, ters tuş.
            return ActionResult.Invalid;
        }

        public bool IsExitClosed(int exitIndex) => false; // TODO(Yasir): feature/wizard-walls

        /// <summary>Aksiyonun kalan cooldown'u (sn). Bütün duvarlar tek bir cooldown'u paylaşır.</summary>
        public float CooldownLeft(WizardAction action) => 0f; // TODO(Yasir)

        /// <summary>Aksiyonun bu zorluktaki cooldown süresi (sn): temel süre × CooldownMultiplier. Wait için 0.</summary>
        public float CooldownDuration(WizardAction action)
        {
            float baseCooldown;
            switch (action)
            {
                case WizardAction.WallExit0:
                case WizardAction.WallExit1:
                case WizardAction.WallExit2:
                case WizardAction.WallExit3: baseCooldown = Config.WallCooldown; break;
                case WizardAction.Spike: baseCooldown = Config.SpikeCooldown; break;
                case WizardAction.IceOrb: baseCooldown = Config.OrbCooldown; break;
                case WizardAction.ReverseControls: baseCooldown = Config.ReverseCooldown; break;
                case WizardAction.Wait: return 0f;
                default: throw new ArgumentOutOfRangeException(nameof(action), action, null);
            }
            return baseCooldown * Config.CooldownMultiplier;
        }

        bool IsWizardWall(Int2 p) => false; // TODO(Yasir): feature/wizard-walls

        /// <summary>Kılıç küreye yetişiyorsa küreyi keser. İsmail'in StepSword'u çağırır.</summary>
        bool TryCutOrb() => false; // TODO(Yasir): feature/ice-orb

        void TickWizardTimers(float dt)
        {
            // TODO(Yasir): aksiyon cooldown'ları, ters tuş süresi.
        }

        void StepOrb(float dt)
        {
            // TODO(Yasir): feature/ice-orb
        }

        void StepSpikes(float dt)
        {
            // TODO(Yasir): feature/wizard-spike
        }

        void StepIce(float dt)
        {
            // TODO(Yasir): buzun erimesi (feature/ice-orb)
        }
    }
}
