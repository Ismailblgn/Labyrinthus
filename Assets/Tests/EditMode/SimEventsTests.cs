using System;
using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    /// <summary>
    /// Görseller ve sesler sadece SimEvent'leri dinleyecek. Bu testler, sadece olaylardan kurulan bir kopyanın
    /// rastgele oyunlarda Sim'in gerçek durumuyla her adımda aynı kaldığını ve olayların Tile/Value'larının
    /// SimEventType'ta yazdığı gibi olduğunu kontrol ediyor.
    /// </summary>
    public class SimEventsTests
    {
        /// <summary>Sadece olaylarla güncellenen kopya: bir görselin bilebileceği her şey.</summary>
        sealed class EventMirror
        {
            readonly Sim sim;
            public readonly HashSet<int> ClosedExits = new HashSet<int>();
            public readonly Dictionary<Int2, bool> Spikes = new Dictionary<Int2, bool>(); // kare → açık mı
            public readonly HashSet<Int2> Ice = new HashSet<Int2>();
            public bool HasOrb, Reversed;
            public int Lives;
            public readonly HashSet<SimEventType> Seen = new HashSet<SimEventType>();

            public EventMirror(Sim sim)
            {
                this.sim = sim;
                Lives = sim.Lives;
                sim.Events += OnEvent;
            }

            void OnEvent(SimEvent e)
            {
                Seen.Add(e.Type);
                switch (e.Type)
                {
                    case SimEventType.PlayerDamaged:
                        Assert.That(e.Value, Is.EqualTo(Lives - 1), "Value kalan can olmalı.");
                        Lives = e.Value;
                        break;
                    case SimEventType.WallPlaced:
                        Assert.That(e.Tile, Is.EqualTo(sim.Map.ExitFronts[e.Value]));
                        Assert.That(ClosedExits.Add(e.Value), Is.True, "Kapalı çıkışa ikinci duvar olayı.");
                        break;
                    case SimEventType.WallRemoved:
                        Assert.That(e.Tile, Is.EqualTo(sim.Map.ExitFronts[e.Value]));
                        Assert.That(ClosedExits.Remove(e.Value), Is.True, "Olmayan duvar yıkıldı.");
                        break;
                    case SimEventType.SpikeWarning:
                        Assert.That(Spikes.ContainsKey(e.Tile), Is.False, "Önceki diken kalkmadan yeni uyarı.");
                        Spikes[e.Tile] = false;
                        break;
                    case SimEventType.SpikeRaised:
                        Assert.That(Spikes[e.Tile], Is.False);
                        Spikes[e.Tile] = true;
                        break;
                    case SimEventType.SpikeRetracted:
                        Assert.That(Spikes.Remove(e.Tile), Is.True, "Olmayan diken kalktı.");
                        break;
                    case SimEventType.OrbSpawned:
                        Assert.That(HasOrb, Is.False, "Aynı anda iki küre.");
                        HasOrb = true;
                        break;
                    case SimEventType.OrbExploded:
                        Assert.That(HasOrb, Is.True);
                        Assert.That(Enum.IsDefined(typeof(OrbEndReason), e.Value), Is.True);
                        HasOrb = false;
                        break;
                    case SimEventType.IceAdded:
                        Assert.That(e.Value, Is.InRange(0, sim.Config.IceRadius));
                        Assert.That(sim.IsBlocked(e.Tile), Is.False, "Duvara buz.");
                        Ice.Add(e.Tile);
                        break;
                    case SimEventType.IceMelted:
                        Assert.That(Ice.Remove(e.Tile), Is.True, "Olmayan buz eridi.");
                        break;
                    case SimEventType.ReverseStarted:
                        Assert.That(Reversed, Is.False, "Süre yenilenince ReverseStarted tekrar gelmemeli.");
                        Reversed = true;
                        break;
                    case SimEventType.ReverseEnded:
                        Assert.That(Reversed, Is.True);
                        Reversed = false;
                        break;
                    case SimEventType.SwordSwing:
                        Assert.That(e.Tile, Is.EqualTo(sim.PlayerCurrentTile));
                        break;
                }
            }

            public void AssertMatches(string where)
            {
                Assert.That(Lives, Is.EqualTo(sim.Lives), where + ": can");
                for (int i = 0; i < sim.Map.Exits.Count; i++)
                    Assert.That(ClosedExits.Contains(i), Is.EqualTo(sim.IsExitClosed(i)), where + ": çıkış " + i);

                Assert.That(Spikes.Count, Is.EqualTo(sim.Spikes.Count), where + ": diken sayısı");
                foreach (var spike in sim.Spikes)
                {
                    Assert.That(Spikes.TryGetValue(spike.Tile, out bool raised), Is.True, where + ": diken " + spike.Tile);
                    Assert.That(raised, Is.EqualTo(spike.IsRaised), where + ": diken açık mı " + spike.Tile);
                }

                Assert.That(HasOrb, Is.EqualTo(sim.Orb != null), where + ": küre");
                Assert.That(Ice.Count, Is.EqualTo(sim.IceTiles.Count), where + ": buz sayısı");
                foreach (var tile in sim.IceTiles.Keys)
                    Assert.That(Ice.Contains(tile), Is.True, where + ": buz " + tile);
                Assert.That(Reversed, Is.EqualTo(sim.IsReversed), where + ": ters tuş");
            }
        }

        static readonly Direction[] Moves = { Direction.Up, Direction.Down, Direction.Left, Direction.Right, Direction.None };

        [Test]
        public void EventsAloneTrackTheSimStateInRandomGames()
        {
            var rng = new Random(12345);
            var seenTypes = new HashSet<SimEventType>();

            for (int game = 0; game < 30; game++)
            {
                // Kısa cooldown'lar: aksiyonlar sık ve üst üste gelsin (yenileme, yer değiştirme, FIFO).
                // Kısa küre süresi: küre oyuncuya yetişmeden süresi dolsun (normalde nadir).
                var config = new SimConfig
                {
                    CooldownMultiplier = game % 2 == 0 ? 0.3f : 1f,
                    OrbLifetime = game % 3 == 0 ? 0.4f : 3f,
                };
                var sim = new Sim(Maps.Map1(), config, new Random(game));
                var mirror = new EventMirror(sim);
                var input = Direction.None;

                for (int step = 0; step < 1200 && !sim.IsOver; step++)
                {
                    if (step % 8 == 0) input = Moves[rng.Next(Moves.Length)];
                    if (step % 5 == 0)
                    {
                        var action = (WizardAction)rng.Next(WizardActions.Count);
                        sim.Execute(action);
                        mirror.AssertMatches("oyun " + game + ", adım " + step + ", " + action);
                    }

                    sim.Step(config.StepDt, input, rng.Next(4) == 0);
                    mirror.AssertMatches("oyun " + game + ", adım " + step);
                }

                seenTypes.UnionWith(mirror.Seen);
            }

            foreach (SimEventType type in Enum.GetValues(typeof(SimEventType)))
                Assert.That(seenTypes.Contains(type), Is.True, type + " rastgele oyunlarda hiç görülmedi.");
        }

        [Test]
        public void NoEventsAfterTheRoundEnds()
        {
            var sim = new Sim(TestMaps.Open(9, 9), new SimConfig { RoundTime = 0.5f, CooldownMultiplier = 0.01f }, new Int2(4, 4));
            sim.Execute(WizardAction.Spike);
            sim.Execute(WizardAction.IceOrb);
            sim.Execute(WizardAction.ReverseControls);
            for (int i = 0; i < 10; i++) sim.Step(0.05f, Direction.None);
            Assert.That(sim.IsOver, Is.True);

            var events = new List<SimEvent>();
            sim.Events += events.Add;
            for (int i = 0; i < 200; i++)
            {
                sim.Step(0.05f, Direction.Right, true);
                sim.Execute((WizardAction)(i % WizardActions.Count));
            }

            Assert.That(events, Is.Empty);
        }
    }
}
