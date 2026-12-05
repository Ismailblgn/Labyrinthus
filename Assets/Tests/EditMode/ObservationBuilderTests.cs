using System;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class ObservationBuilderTests
    {
        // TestMaps.FourExits: çıkışlar 0 üst (4,8), 1 sol (0,4), 2 sağ (8,4), 3 alt (4,0); başlangıç (4,4), her çıkışa 4 kare.
        const int MaxDistance = 9; // üst çıkıştan (1,2)'ye: (4,8)→(4,2)→(1,2)

        static Sim NewSim(SimConfig config = null, MapData map = null) =>
            new Sim(map ?? TestMaps.FourExits(), config ?? TestMaps.NoWallDistanceRule(), TestMaps.FourExitsSpawn, new Random(1));

        static void Hold(Sim sim, Direction dir, int steps)
        {
            for (int i = 0; i < steps; i++) sim.Step(sim.Config.StepDt, dir);
        }

        static float[] Build(ObservationBuilder builder, Sim sim)
        {
            var o = new float[ObservationBuilder.Size];
            builder.Build(sim, o);
            return o;
        }

        static float[] Slice(float[] o, int start, int count)
        {
            var s = new float[count];
            Array.Copy(o, start, s, 0, count);
            return s;
        }

        [Test]
        public void MaxExitDistanceIsTheLongestPathFromAnyTileToAnyExit()
        {
            Assert.That(new ObservationBuilder(TestMaps.FourExits()).MaxExitDistance, Is.EqualTo(MaxDistance));
            Assert.That(new ObservationBuilder(Maps.Map1()).MaxExitDistance, Is.GreaterThan(24));
        }

        [Test]
        public void InitialObservation()
        {
            var sim = NewSim();
            var o = Build(new ObservationBuilder(sim.Map), sim);

            Assert.That(o.Length, Is.EqualTo(37));
            Assert.That(Slice(o, ObservationBuilder.PositionIndex, 2), Is.EqualTo(new[] { 0.5f, 0.5f }));
            Assert.That(Slice(o, ObservationBuilder.DirectionIndex, 4), Is.EqualTo(new float[4]), "Hiç hareket yok.");
            Assert.That(Slice(o, ObservationBuilder.MapIndex, 3), Is.EqualTo(new[] { 1f, 0f, 0f }));
            Assert.That(Slice(o, ObservationBuilder.ExitDistanceIndex, 4), Is.EqualTo(new[] { 4f / 9, 4f / 9, 4f / 9, 4f / 9 }));
            Assert.That(Slice(o, ObservationBuilder.ExitDeltaIndex, 4), Is.EqualTo(new[] { 0.5f, 0.5f, 0.5f, 0.5f }));
            Assert.That(Slice(o, ObservationBuilder.ExitClosedIndex, 4), Is.EqualTo(new float[4]));
            Assert.That(Slice(o, ObservationBuilder.OldestWallIndex, 4), Is.EqualTo(new float[4]));
            Assert.That(Slice(o, ObservationBuilder.CooldownIndex, 4), Is.EqualTo(new float[4]));
            Assert.That(Slice(o, ObservationBuilder.StatusIndex, 3), Is.EqualTo(new float[3]));
            Assert.That(Slice(o, ObservationBuilder.PlayerIndex, 3), Is.EqualTo(new[] { 1f, 1f, 1f }));
        }

        [Test]
        public void ApproachingAnExitLowersItsChange()
        {
            var sim = NewSim();
            var builder = new ObservationBuilder(sim.Map);
            Build(builder, sim);

            Hold(sim, Direction.Up, 4);   // 0,8 kare
            Hold(sim, Direction.None, 1); // kareyi tamamlar: (4,5)
            Assert.That(sim.PlayerCurrentTile, Is.EqualTo(new Int2(4, 5)));
            var o = Build(builder, sim);

            Assert.That(builder.ExitDistance(0), Is.EqualTo(3));
            Assert.That(builder.ExitDistance(3), Is.EqualTo(5));
            Assert.That(o[ObservationBuilder.ExitDeltaIndex + 0], Is.EqualTo(0.25f), "Yaklaşıyor: 0,5'in altında.");
            Assert.That(o[ObservationBuilder.ExitDeltaIndex + 3], Is.EqualTo(0.75f));
            Assert.That(o[ObservationBuilder.ExitDistanceIndex + 0], Is.EqualTo(3f / 9));
            Assert.That(Slice(o, ObservationBuilder.DirectionIndex, 4), Is.EqualTo(new[] { 1f, 0f, 0f, 0f }), "Yukarı");
            Assert.That(o[ObservationBuilder.PositionIndex + 1], Is.EqualTo(5f / 8));
            Assert.That(builder.NearestOpenExitDistance, Is.EqualTo(3));

            // Değişim yoksa yine 0,5.
            o = Build(builder, sim);
            Assert.That(o[ObservationBuilder.ExitDeltaIndex + 0], Is.EqualTo(0.5f));
        }

        [Test]
        public void ChangeIsClampedToTwoTiles()
        {
            var sim = NewSim();
            var builder = new ObservationBuilder(sim.Map);
            Build(builder, sim);

            Hold(sim, Direction.Up, 12); // 2,4 kare → 3 kareye tamamlar
            Hold(sim, Direction.None, 5);
            Assert.That(sim.PlayerCurrentTile, Is.EqualTo(new Int2(4, 7)));
            var o = Build(builder, sim);
            Assert.That(o[ObservationBuilder.ExitDeltaIndex + 0], Is.EqualTo(0f));
            Assert.That(o[ObservationBuilder.ExitDeltaIndex + 3], Is.EqualTo(1f));
        }

        [Test]
        public void ClosedExitReadsOneAndNeutralChange()
        {
            var sim = NewSim();
            var builder = new ObservationBuilder(sim.Map);
            Build(builder, sim);

            Assert.That(sim.Execute(WizardAction.WallExit0), Is.EqualTo(ActionResult.Ok));
            var o = Build(builder, sim);

            Assert.That(o[ObservationBuilder.ExitDistanceIndex + 0], Is.EqualTo(1f));
            Assert.That(o[ObservationBuilder.ExitDeltaIndex + 0], Is.EqualTo(0.5f));
            Assert.That(o[ObservationBuilder.ExitClosedIndex + 0], Is.EqualTo(1f));
            Assert.That(Slice(o, ObservationBuilder.OldestWallIndex, 4), Is.EqualTo(new[] { 1f, 0f, 0f, 0f }));
            Assert.That(o[ObservationBuilder.CooldownIndex + 0], Is.EqualTo(1f), "Duvar cooldown'u yeni başladı.");
            Assert.That(builder.ExitDistance(0), Is.EqualTo(-1));
            Assert.That(builder.NearestOpenExitDistance, Is.EqualTo(4));

            // Kapalıyken bir sonraki girdide de değişim 0,5.
            Hold(sim, Direction.Up, 5);
            o = Build(builder, sim);
            Assert.That(o[ObservationBuilder.ExitDeltaIndex + 0], Is.EqualTo(0.5f));
        }

        [Test]
        public void CooldownsStatusAndPlayer()
        {
            var sim = NewSim();
            var builder = new ObservationBuilder(sim.Map);

            Assert.That(sim.Execute(WizardAction.ReverseControls), Is.EqualTo(ActionResult.Ok));
            Assert.That(sim.Execute(WizardAction.IceOrb), Is.EqualTo(ActionResult.Ok));
            Assert.That(sim.TryDamage(), Is.True);
            Hold(sim, Direction.None, 10); // 0,5 sn

            var o = Build(builder, sim);
            Assert.That(o[ObservationBuilder.CooldownIndex + 2], Is.EqualTo(5.5f / 6).Within(1e-4), "Küre");
            Assert.That(o[ObservationBuilder.CooldownIndex + 3], Is.EqualTo(9.5f / 10).Within(1e-4), "Ters tuş");
            Assert.That(o[ObservationBuilder.CooldownIndex + 1], Is.EqualTo(0f), "Diken kullanılmadı.");
            Assert.That(o[ObservationBuilder.StatusIndex + 0], Is.EqualTo(1f), "Küre var");
            Assert.That(o[ObservationBuilder.StatusIndex + 2], Is.EqualTo(1f), "Ters tuş aktif");
            Assert.That(o[ObservationBuilder.PlayerIndex], Is.EqualTo(2f / 3), "Can");
            Assert.That(o[ObservationBuilder.PlayerIndex + 2], Is.EqualTo(179.5f / 180).Within(1e-4), "Süre");
        }

        [Test]
        public void NearestSpikeDistanceAndPhase()
        {
            var sim = NewSim();
            var builder = new ObservationBuilder(sim.Map);
            var o = Build(builder, sim);
            Assert.That(Slice(o, ObservationBuilder.SpikeIndex, 2), Is.EqualTo(new[] { 0f, 0f }), "Diken yok.");

            Assert.That(sim.Execute(WizardAction.Spike), Is.EqualTo(ActionResult.Ok)); // oyuncunun karesine (4,4)
            o = Build(builder, sim);
            Assert.That(o[ObservationBuilder.SpikeIndex], Is.EqualTo(1f), "Üstünde.");
            Assert.That(o[ObservationBuilder.SpikeIndex + 1], Is.EqualTo(0.2f).Within(1e-5), "Uyarı yeni başladı.");

            Hold(sim, Direction.None, 10); // uyarının yarısı
            o = Build(builder, sim);
            Assert.That(o[ObservationBuilder.SpikeIndex + 1], Is.EqualTo(0.5f).Within(1e-4));

            Hold(sim, Direction.Up, 10); // 2 kare
            Hold(sim, Direction.None, 5); // diken açıldı
            Assert.That(sim.PlayerCurrentTile, Is.EqualTo(new Int2(4, 6)));
            o = Build(builder, sim);
            Assert.That(o[ObservationBuilder.SpikeIndex], Is.EqualTo(0.5f), "1 − 2/4");
            Assert.That(o[ObservationBuilder.SpikeIndex + 1], Is.EqualTo(1f), "Açık.");
        }

        [Test]
        public void MapIdIsOneHot()
        {
            var map = MapData.Parse(2, "t", TestMaps.FourExitsRows);
            var sim = NewSim(map: map);
            var o = Build(new ObservationBuilder(map), sim);
            Assert.That(Slice(o, ObservationBuilder.MapIndex, 3), Is.EqualTo(new[] { 0f, 0f, 1f }));
        }

        [Test]
        public void ResetMakesTheNextChangeNeutral()
        {
            var sim = NewSim();
            var builder = new ObservationBuilder(sim.Map);
            Build(builder, sim);
            Hold(sim, Direction.Up, 5);

            builder.Reset();
            var o = Build(builder, sim);
            Assert.That(Slice(o, ObservationBuilder.ExitDeltaIndex, 4), Is.EqualTo(new[] { 0.5f, 0.5f, 0.5f, 0.5f }));
        }

        [Test]
        public void AllValuesStayBetweenZeroAndOneInRandomGames()
        {
            var rng = new Random(3);
            var o = new float[ObservationBuilder.Size];
            int checkedSteps = 0;

            // Oyuncu çoğu oyunda erken ölüyor ya da kaçıyor; binlerce adım için çok oyun.
            for (int game = 0; game < 40; game++)
            {
                var config = new SimConfig { CooldownMultiplier = game % 2 == 0 ? 0.3f : 1.5f };
                var sim = new Sim(Maps.Map1(), config, rng);
                var builder = new ObservationBuilder(sim.Map);
                var dir = Direction.None;

                for (int step = 0; step < 4000 && !sim.IsOver; step++)
                {
                    if (step % 8 == 0) dir = (Direction)rng.Next(5);
                    if (step % 10 == 0) sim.Execute((WizardAction)rng.Next(WizardActions.Count));
                    sim.Step(config.StepDt, dir, rng.Next(10) == 0);

                    builder.Build(sim, o);
                    checkedSteps++;
                    for (int i = 0; i < o.Length; i++)
                        Assert.That(o[i] >= 0f && o[i] <= 1f, Is.True, "Oyun " + game + ", adım " + step + ", girdi " + i + " = " + o[i]);
                }
            }
            Assert.That(checkedSteps, Is.GreaterThan(5000));
        }

        [Test]
        public void InvalidUseIsRejected()
        {
            var sim = NewSim();
            var builder = new ObservationBuilder(Maps.Map1());
            Assert.Throws<ArgumentException>(() => builder.Build(sim, new float[ObservationBuilder.Size]), "Başka harita");
            Assert.Throws<ArgumentException>(() => new ObservationBuilder(sim.Map).Build(sim, new float[ObservationBuilder.Size - 1]));
            Assert.Throws<ArgumentNullException>(() => new ObservationBuilder(null));
        }
    }
}
