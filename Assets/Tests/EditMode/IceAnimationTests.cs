using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class IceAnimationTests
    {
        [Test]
        public void TilesAppearRingByRing()
        {
            var anim = new IceAnimation();
            var center = new Int2(4, 4);
            var ring1 = new Int2(5, 4);
            var ring2 = new Int2(6, 4);
            anim.OnIceAdded(center, 0, 10f);
            anim.OnIceAdded(ring1, 1, 10f);
            anim.OnIceAdded(ring2, 2, 10f);

            // Merkez hemen büyümeye başlıyor, 1. halka 0,05 sn, 2. halka 0,1 sn sonra.
            Assert.That(anim.Scale(center, 10f), Is.EqualTo(0f));
            Assert.That(anim.Scale(center, 10.1f), Is.EqualTo(0.5f).Within(1e-4));
            Assert.That(anim.Scale(ring1, 10.04f), Is.EqualTo(0f));
            Assert.That(anim.Scale(ring1, 10.15f), Is.EqualTo(0.5f).Within(1e-4));
            Assert.That(anim.Scale(ring2, 10.09f), Is.EqualTo(0f));
            Assert.That(anim.Scale(ring2, 10.2f), Is.EqualTo(0.5f).Within(1e-4));

            float done = 10f + 2 * IceAnimation.RingDelay + IceAnimation.GrowTime + 0.01f;
            Assert.That(anim.Scale(center, done), Is.EqualTo(1f));
            Assert.That(anim.Scale(ring2, done), Is.EqualTo(1f));
        }

        [Test]
        public void RefreshedIceDoesNotGrowAgain()
        {
            var anim = new IceAnimation();
            var tile = new Int2(2, 2);
            anim.OnIceAdded(tile, 1, 0f);
            Assert.That(anim.Scale(tile, 1f), Is.EqualTo(1f));

            anim.OnIceAdded(tile, 2, 3f); // ikinci küre aynı kareyi yeniledi
            Assert.That(anim.Scale(tile, 3f), Is.EqualTo(1f), "Görünen buz kaybolup yeniden büyümemeli.");
        }

        [Test]
        public void UnknownTileIsFullSize()
        {
            Assert.That(new IceAnimation().Scale(new Int2(1, 1), 0f), Is.EqualTo(1f));
        }

        [Test]
        public void MeltingFadesOutInTheLastSecond()
        {
            Assert.That(IceAnimation.Alpha(5f), Is.EqualTo(1f));
            Assert.That(IceAnimation.Alpha(1f), Is.EqualTo(1f));
            Assert.That(IceAnimation.Alpha(0.5f), Is.EqualTo(0.5f).Within(1e-5));
            Assert.That(IceAnimation.Alpha(0f), Is.EqualTo(0f));
        }

        [Test]
        public void FollowsTheSimIceEvents()
        {
            var sim = new Sim(TestMaps.Open(9, 9), new SimConfig(), new Int2(0, 0), new System.Random(1));
            var anim = new IceAnimation();
            var steps = new Dictionary<Int2, int>();
            sim.Events += e =>
            {
                if (e.Type != SimEventType.IceAdded) return;
                anim.OnIceAdded(e.Tile, e.Value, sim.ElapsedTime);
                steps[e.Tile] = e.Value;
            };

            sim.SpreadIce(new Int2(4, 4));
            Assert.That(anim.TrackedCount, Is.EqualTo(sim.IceTiles.Count));
            Assert.That(steps[new Int2(4, 4)], Is.EqualTo(0));
            Assert.That(steps[new Int2(6, 4)], Is.EqualTo(2));
            Assert.That(anim.Scale(new Int2(4, 4), 0.1f), Is.GreaterThan(anim.Scale(new Int2(6, 4), 0.1f)), "Merkez önde.");

            // Eriyince kayıt temizleniyor.
            for (int i = 0; i < 200 && sim.IceTiles.Count > 0; i++) sim.Step(sim.Config.StepDt, Direction.None);
            Assert.That(sim.IceTiles, Is.Empty);
            anim.Prune(sim.IceTiles);
            Assert.That(anim.TrackedCount, Is.EqualTo(0));
        }
    }
}
