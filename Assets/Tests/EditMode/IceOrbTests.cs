using System;
using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class IceOrbTests
    {
        // Küre: 3 kare/sn, 3 sn takip, oyuncudan BFS mesafesi 3'te doğar, < 0,6 kare değer. Kılıç menzili 1,25.
        static Sim OpenSim(SimConfig config = null, Int2? spawn = null) =>
            new Sim(TestMaps.Open(9, 9), config ?? new SimConfig(), spawn ?? new Int2(4, 4), new Random(1));

        /// <summary>Oyuncu (3,4)'ten sağa yürüyüp (4,4)'e geliyor; küre tam arkasında (1,4)'te, düz çizgide.</summary>
        static Sim SimWithOrbBehind(SimConfig config = null)
        {
            var sim = OpenSim(config, new Int2(3, 4));
            Hold(sim, Direction.Right, 5);
            Assert.That(sim.Execute(WizardAction.IceOrb), Is.EqualTo(ActionResult.Ok));
            Assert.That(sim.Orb.MoveFrom, Is.EqualTo(new Int2(1, 4)));
            return sim;
        }

        static void Hold(Sim sim, Direction dir, int steps, bool sword = false)
        {
            for (int i = 0; i < steps; i++) sim.Step(sim.Config.StepDt, dir, sword);
        }

        static List<SimEvent> Record(Sim sim, params SimEventType[] types)
        {
            var events = new List<SimEvent>();
            sim.Events += e => { if (Array.IndexOf(types, e.Type) >= 0) events.Add(e); };
            return events;
        }

        static float OrbDistance(Sim sim)
        {
            float dx = sim.Orb.X - sim.PlayerX, dy = sim.Orb.Y - sim.PlayerY;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        // ---------------------------------------------------------------- Doğma

        [Test]
        public void OrbSpawnsThreeTilesBehindThePlayer()
        {
            var sim = OpenSim(spawn: new Int2(3, 4));
            Hold(sim, Direction.Right, 5); // (4,4), son yön sağ
            var events = Record(sim, SimEventType.OrbSpawned);

            Assert.That(sim.Execute(WizardAction.IceOrb), Is.EqualTo(ActionResult.Ok));

            Assert.That(sim.Orb, Is.Not.Null);
            Assert.That(sim.Orb.MoveFrom, Is.EqualTo(new Int2(1, 4)));
            Assert.That(sim.CooldownLeft(WizardAction.IceOrb), Is.EqualTo(6f));
            Assert.That(events, Is.EqualTo(new[] { new SimEvent(SimEventType.OrbSpawned, new Int2(1, 4)) }));
        }

        [Test]
        public void WithoutMoveDirectionOrbSpawnsAtDistanceThree()
        {
            var sim = OpenSim();
            sim.Execute(WizardAction.IceOrb);
            Assert.That(Int2.Manhattan(sim.Orb.MoveFrom, new Int2(4, 4)), Is.EqualTo(3));
        }

        [Test]
        public void ExitIsNotASpawnCandidate()
        {
            // Oyuncu (4,1), çıkış (4,4): mesafe 3'teki tek kare çıkış, küre mesafe 2'de doğmalı.
            var map = MapData.Parse(0, "t",
                "####E####",
                "####.####",
                "####.####",
                "####S####",
                "#########");
            var sim = new Sim(map, new SimConfig(), new Int2(4, 1));

            Assert.That(sim.Execute(WizardAction.IceOrb), Is.EqualTo(ActionResult.Ok));
            Assert.That(sim.Orb.MoveFrom, Is.EqualTo(new Int2(4, 3)));
        }

        [Test]
        public void OnlyOneOrbAtATime()
        {
            var sim = OpenSim(new SimConfig { OrbCooldown = 0.1f });
            sim.Execute(WizardAction.IceOrb);
            Hold(sim, Direction.None, 2);

            Assert.That(sim.CooldownLeft(WizardAction.IceOrb), Is.EqualTo(0f));
            Assert.That(sim.Execute(WizardAction.IceOrb), Is.EqualTo(ActionResult.Invalid));
        }

        [Test]
        public void OrbHasCooldown()
        {
            var sim = OpenSim();
            sim.Execute(WizardAction.IceOrb);
            Assert.That(sim.Execute(WizardAction.IceOrb), Is.EqualTo(ActionResult.OnCooldown));
        }

        // ---------------------------------------------------------------- Patlama

        [Test]
        public void HittingThePlayerExplodesOnPlayerTileWithIceAndDamage()
        {
            var sim = SimWithOrbBehind();
            var events = Record(sim, SimEventType.OrbExploded, SimEventType.PlayerDamaged);

            Hold(sim, Direction.None, 15); // 2,25 kare yol, aradaki mesafe 0,75: henüz değmedi
            Assert.That(sim.Orb, Is.Not.Null);
            Hold(sim, Direction.None, 2); // 2,55 kare, mesafe 0,45

            Assert.That(sim.Orb, Is.Null);
            Assert.That(sim.Lives, Is.EqualTo(2));
            Assert.That(sim.IsOnIce, Is.True);
            Assert.That(sim.IceTiles.Count, Is.EqualTo(13), "Açık alanda yarıçap 2 → 13 kare.");
            Assert.That(events, Is.EqualTo(new[]
            {
                new SimEvent(SimEventType.OrbExploded, new Int2(4, 4), (int)OrbEndReason.HitPlayer),
                new SimEvent(SimEventType.PlayerDamaged, new Int2(4, 4), 2),
            }));
        }

        [Test]
        public void InvulnerablePlayerTakesNoDamageButOrbStillExplodes()
        {
            var sim = SimWithOrbBehind();
            sim.TryDamage();
            Hold(sim, Direction.None, 17);

            Assert.That(sim.Orb, Is.Null);
            Assert.That(sim.Lives, Is.EqualTo(2));
            Assert.That(sim.IsOnIce, Is.True);
        }

        [Test]
        public void ExpiredOrbExplodesOnItsOwnTile()
        {
            var sim = SimWithOrbBehind(new SimConfig { OrbLifetime = 0.25f });
            var events = Record(sim, SimEventType.OrbExploded);

            Hold(sim, Direction.None, 5);

            Assert.That(sim.Orb, Is.Null);
            Assert.That(sim.Lives, Is.EqualTo(3));
            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].Value, Is.EqualTo((int)OrbEndReason.Expired));
            Assert.That(events[0].Tile, Is.EqualTo(new Int2(2, 4)), "0,2 sn'de 0,6 kare gitti: yarıyı geçti.");
            Assert.That(sim.IceTiles.ContainsKey(events[0].Tile), Is.True);
        }

        [Test]
        public void SwordCutsTheOrbOnItsOwnTile()
        {
            var sim = SimWithOrbBehind();
            var events = Record(sim, SimEventType.OrbExploded);

            while (OrbDistance(sim) >= sim.Config.SwordRange) Hold(sim, Direction.None, 1);
            var orbTile = sim.Orb.CurrentTile;
            Hold(sim, Direction.None, 1, sword: true);

            Assert.That(sim.Orb, Is.Null);
            Assert.That(sim.OrbsCut, Is.EqualTo(1));
            Assert.That(sim.Lives, Is.EqualTo(3));
            Assert.That(events, Is.EqualTo(new[] { new SimEvent(SimEventType.OrbExploded, orbTile, (int)OrbEndReason.Cut) }));
        }

        [Test]
        public void SwordOutOfRangeDoesNotCut()
        {
            var sim = OpenSim();
            sim.Execute(WizardAction.IceOrb);
            Hold(sim, Direction.None, 1, sword: true);

            Assert.That(sim.Orb, Is.Not.Null);
            Assert.That(sim.OrbsCut, Is.EqualTo(0));
        }

        [Test]
        public void OrbGoesAroundWalls()
        {
            // Oyuncu (1,1), küre (3,1): arada duvar var, yol 6 kare (yukarıdan dolanıyor).
            var map = MapData.Parse(0, "t",
                "#####",
                "#...#",
                "#.#.#",
                "#.#.#",
                "#####");
            var sim = new Sim(map, new SimConfig { OrbSpawnDistance = 6 }, new Int2(1, 1));
            sim.Execute(WizardAction.IceOrb);
            Assert.That(sim.Orb.MoveFrom, Is.EqualTo(new Int2(3, 1)));

            var visited = new List<Int2>();
            while (sim.Orb != null)
            {
                if (!visited.Contains(sim.Orb.MoveFrom)) visited.Add(sim.Orb.MoveFrom);
                Assert.That(sim.IsBlocked(sim.Orb.MoveTo), Is.False);
                Hold(sim, Direction.None, 1);
            }

            Assert.That(visited, Is.EqualTo(new[]
            {
                new Int2(3, 1), new Int2(3, 2), new Int2(3, 3), new Int2(2, 3), new Int2(1, 3), new Int2(1, 2),
            }));
            Assert.That(sim.Lives, Is.EqualTo(2));
        }

        [Test]
        public void WallOnTheOrbCrushesIt()
        {
            // FourExits: oyuncu (5,4)'ten sola yürüyüp (4,4)'e geliyor; küre sağ çıkışın ön karesi (7,4)'te doğuyor.
            var sim = new Sim(TestMaps.FourExits(), TestMaps.NoWallDistanceRule(), new Int2(5, 4));
            Hold(sim, Direction.Left, 5);
            sim.Execute(WizardAction.IceOrb);
            Assert.That(sim.Orb.MoveFrom, Is.EqualTo(new Int2(7, 4)));
            var events = Record(sim, SimEventType.OrbExploded, SimEventType.WallPlaced, SimEventType.IceAdded);

            Assert.That(sim.Execute(WizardAction.WallExit2), Is.EqualTo(ActionResult.Ok));

            Assert.That(sim.Orb, Is.Null);
            Assert.That(sim.IceTiles, Is.Empty, "Duvar karesinde patlayan küre buz bırakmaz.");
            Assert.That(events, Is.EqualTo(new[]
            {
                new SimEvent(SimEventType.OrbExploded, new Int2(7, 4), (int)OrbEndReason.Crushed),
                new SimEvent(SimEventType.WallPlaced, new Int2(7, 4), 2),
            }));
        }

        [Test]
        public void OrbPassesOverSpikes()
        {
            // (2,4)'e diken, oyuncu (4,4)'e yürüyor; küre (1,4)'te doğup dikenin üstünden geçerek oyuncuya ulaşıyor.
            var sim = OpenSim(spawn: new Int2(2, 4));
            sim.Execute(WizardAction.Spike);
            Hold(sim, Direction.Right, 10);
            sim.Execute(WizardAction.IceOrb);
            Assert.That(sim.Orb.MoveFrom, Is.EqualTo(new Int2(1, 4)));

            bool crossedSpike = false;
            while (sim.Orb != null)
            {
                if (sim.Orb.MoveFrom == new Int2(2, 4) && sim.HasSpikeAt(new Int2(2, 4))) crossedSpike = true;
                Hold(sim, Direction.None, 1);
            }

            Assert.That(crossedSpike, Is.True);
            Assert.That(sim.Lives, Is.EqualTo(2), "Küre oyuncuya değdi.");
        }

        // ---------------------------------------------------------------- Buz

        [Test]
        public void IceSlowsThePlayerAndSpeedReturnsAfterLeaving()
        {
            var sim = OpenSim(new SimConfig { IceRadius = 0 });
            sim.SpreadIce(new Int2(4, 4));
            Assert.That(sim.IsOnIce, Is.True);
            Assert.That(sim.SpeedMultiplier, Is.EqualTo(0.5f));

            Hold(sim, Direction.Right, 5); // buzda 2 kare/sn: 0,5 kare
            Assert.That(sim.PlayerX, Is.EqualTo(4.5f).Within(1e-4f));
            Assert.That(sim.IsOnIce, Is.False, "Yarıyı geçince (5,4) sayılıyor, orada buz yok.");
            Assert.That(sim.SpeedMultiplier, Is.EqualTo(1f));

            Hold(sim, Direction.Right, 1); // normal hız: 0,2 kare
            Assert.That(sim.PlayerX, Is.EqualTo(4.7f).Within(1e-4f));
        }

        [Test]
        public void IceMeltsAfterFiveSeconds()
        {
            var sim = OpenSim(new SimConfig { IceRadius = 0 });
            var melted = Record(sim, SimEventType.IceMelted);
            sim.SpreadIce(new Int2(4, 4));

            Hold(sim, Direction.None, 99);
            Assert.That(sim.IceTiles.ContainsKey(new Int2(4, 4)), Is.True);
            Hold(sim, Direction.None, 1);
            Assert.That(sim.IceTiles, Is.Empty);
            Assert.That(melted, Is.EqualTo(new[] { new SimEvent(SimEventType.IceMelted, new Int2(4, 4)) }));
        }

        [Test]
        public void NewIceRenewsTheMeltTime()
        {
            var sim = OpenSim();
            sim.SpreadIce(new Int2(4, 4));
            Hold(sim, Direction.None, 60); // 3 sn
            sim.SpreadIce(new Int2(4, 4));

            Assert.That(sim.IceTiles.Count, Is.EqualTo(13), "Üst üste binmiyor.");
            Assert.That(sim.IceTiles[new Int2(4, 4)], Is.EqualTo(5f));
            Hold(sim, Direction.None, 60); // ilk buzun eriyeceği an geçti
            Assert.That(sim.IceTiles.Count, Is.EqualTo(13));
        }

        [Test]
        public void IceDoesNotPassTheWizardWall()
        {
            // FourExits: üst çıkışın ön karesi (4,7). Duvar konunca (4,6)'dan yayılan buz (4,7) ve (4,8)'e geçmemeli.
            var sim = new Sim(TestMaps.FourExits(), TestMaps.NoWallDistanceRule(), TestMaps.FourExitsSpawn);
            sim.Execute(WizardAction.WallExit0);
            sim.SpreadIce(new Int2(4, 6));

            Assert.That(sim.IceTiles.ContainsKey(new Int2(4, 7)), Is.False);
            Assert.That(sim.IceTiles.ContainsKey(new Int2(4, 8)), Is.False);
            Assert.That(sim.IceTiles.ContainsKey(new Int2(4, 6)), Is.True);
        }

        [Test]
        public void WallRemovesIceOnItsTile()
        {
            var sim = new Sim(TestMaps.FourExits(), TestMaps.NoWallDistanceRule(), TestMaps.FourExitsSpawn);
            sim.SpreadIce(new Int2(4, 6));
            Assert.That(sim.IceTiles.ContainsKey(new Int2(4, 7)), Is.True);
            var melted = Record(sim, SimEventType.IceMelted);

            sim.Execute(WizardAction.WallExit0);

            Assert.That(sim.IceTiles.ContainsKey(new Int2(4, 7)), Is.False);
            Assert.That(melted, Is.EqualTo(new[] { new SimEvent(SimEventType.IceMelted, new Int2(4, 7)) }));
        }

        [Test]
        public void IceEventsCarryTheStepFromTheCenter()
        {
            var sim = OpenSim();
            var added = Record(sim, SimEventType.IceAdded);
            sim.SpreadIce(new Int2(4, 4));

            Assert.That(added.Count, Is.EqualTo(13));
            Assert.That(added[0], Is.EqualTo(new SimEvent(SimEventType.IceAdded, new Int2(4, 4), 0)));
            Assert.That(added.FindAll(e => e.Value == 1).Count, Is.EqualTo(4));
            Assert.That(added.FindAll(e => e.Value == 2).Count, Is.EqualTo(8));
        }
    }
}
