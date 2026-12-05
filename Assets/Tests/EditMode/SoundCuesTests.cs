using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class SoundCuesTests
    {
        static SimEvent E(SimEventType type, int value = 0) => new SimEvent(type, new Int2(4, 4), value);

        [TestCase(SimEventType.WallPlaced, SoundCue.WallPlace)]
        [TestCase(SimEventType.WallRemoved, SoundCue.WallRemove)]
        [TestCase(SimEventType.SpikeWarning, SoundCue.SpikeWarning)]
        [TestCase(SimEventType.SpikeRaised, SoundCue.SpikeRaise)]
        [TestCase(SimEventType.OrbSpawned, SoundCue.OrbSpawn)]
        [TestCase(SimEventType.ReverseStarted, SoundCue.ReverseStart)]
        [TestCase(SimEventType.ReverseEnded, SoundCue.ReverseEnd)]
        [TestCase(SimEventType.SwordSwing, SoundCue.SwordSwing)]
        [TestCase(SimEventType.SpikeRetracted, SoundCue.None)]
        [TestCase(SimEventType.IceAdded, SoundCue.None)]
        [TestCase(SimEventType.IceMelted, SoundCue.None)]
        public void EachEventHasItsSound(SimEventType type, SoundCue expected)
        {
            Assert.That(new SoundCueMapper().OnEvent(E(type)), Is.EqualTo(expected));
        }

        [TestCase(OrbEndReason.Cut, SoundCue.OrbCut)]
        [TestCase(OrbEndReason.HitPlayer, SoundCue.OrbExplode)]
        [TestCase(OrbEndReason.Expired, SoundCue.OrbExplode)]
        [TestCase(OrbEndReason.Crushed, SoundCue.OrbExplode)]
        public void OrbExplosionSoundDependsOnReason(OrbEndReason reason, SoundCue expected)
        {
            Assert.That(new SoundCueMapper().OnEvent(E(SimEventType.OrbExploded, (int)reason)), Is.EqualTo(expected));
        }

        [Test]
        public void DamageWithoutOrbIsSpikeDamage()
        {
            Assert.That(new SoundCueMapper().OnEvent(E(SimEventType.PlayerDamaged, 2)), Is.EqualTo(SoundCue.HurtSpike));
        }

        [Test]
        public void DamageRightAfterOrbHitIsOrbDamageEvenWithIceInBetween()
        {
            var mapper = new SoundCueMapper();
            mapper.OnEvent(E(SimEventType.OrbExploded, (int)OrbEndReason.HitPlayer));
            mapper.OnEvent(E(SimEventType.IceAdded));
            mapper.OnEvent(E(SimEventType.IceAdded, 1));

            Assert.That(mapper.OnEvent(E(SimEventType.PlayerDamaged, 2)), Is.EqualTo(SoundCue.HurtOrb));
            Assert.That(mapper.OnEvent(E(SimEventType.PlayerDamaged, 1)), Is.EqualTo(SoundCue.HurtSpike), "Sonraki hasar artık küreden değil.");
        }

        [Test]
        public void OrbHitMemoryEndsAtTheNextOtherEvent()
        {
            // Oyuncu dokunulmazken küre çarparsa hasar gelmez; sonraki diken hasarı küre sayılmamalı.
            var mapper = new SoundCueMapper();
            mapper.OnEvent(E(SimEventType.OrbExploded, (int)OrbEndReason.HitPlayer));
            mapper.OnEvent(E(SimEventType.SpikeRaised));

            Assert.That(mapper.OnEvent(E(SimEventType.PlayerDamaged, 2)), Is.EqualTo(SoundCue.HurtSpike));
        }

        [Test]
        public void RealOrbHitInSimGivesOrbDamageSound()
        {
            // Gerçek Sim'de olay sırası: küre oyuncuya değince HurtOrb çalmalı.
            var sim = new Sim(TestMaps.Open(9, 9), new SimConfig(), new Int2(4, 4));
            var mapper = new SoundCueMapper();
            var cues = new List<SoundCue>();
            sim.Events += e => cues.Add(mapper.OnEvent(e));

            Assert.That(sim.Execute(WizardAction.IceOrb), Is.EqualTo(ActionResult.Ok));
            for (int i = 0; i < 200 && sim.Lives == 3; i++) sim.Step(sim.Config.StepDt, Direction.None, false);

            Assert.That(cues, Has.Member(SoundCue.OrbSpawn));
            Assert.That(cues, Has.Member(SoundCue.HurtOrb));
            Assert.That(cues, Has.No.Member(SoundCue.HurtSpike));
        }

        [TestCase(Outcome.Escaped, SoundCue.Win)]
        [TestCase(Outcome.Died, SoundCue.Lose)]
        [TestCase(Outcome.TimeUp, SoundCue.TimeUp)]
        [TestCase(Outcome.Running, SoundCue.None)]
        public void RoundEndSounds(Outcome outcome, SoundCue expected)
        {
            Assert.That(SoundCueMapper.OnRoundEnd(outcome), Is.EqualTo(expected));
        }
    }
}
