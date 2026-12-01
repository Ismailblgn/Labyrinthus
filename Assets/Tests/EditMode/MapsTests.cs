using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class MapsTests
    {
        [Test]
        public void AllGameMapsFollowTheRules()
        {
            foreach (var map in Maps.All())
            {
                var errors = MapRules.Validate(map);
                Assert.That(errors, Is.Empty, map.Name + ":\n" + string.Join("\n", errors));
            }
        }

        [Test]
        public void MapIdsMatchTheirOrder()
        {
            var all = Maps.All();
            for (int i = 0; i < all.Count; i++)
                Assert.That(all[i].Id, Is.EqualTo(i), all[i].Name);
        }

        [Test]
        public void Map1ExitsAreTopLeftRightBottom()
        {
            var map = Maps.Map1();
            Assert.That(map.Exits, Is.EqualTo(new[] { new Int2(11, 24), new Int2(0, 13), new Int2(24, 11), new Int2(13, 0) }));
            Assert.That(map.ExitFronts, Is.EqualTo(new[] { new Int2(11, 23), new Int2(1, 13), new Int2(23, 11), new Int2(13, 1) }));
            Assert.That(map.Spawns.Count, Is.EqualTo(3));
        }
    }
}
