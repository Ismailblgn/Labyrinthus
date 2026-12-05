using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class CameraFramingTests
    {
        // 25x25 harita, görüş 16x10 kare (yarı genişlik 8, yarı yükseklik 5), kenarda 0,5 pay.
        const int Size = 25;
        const float HalfW = 8f, HalfH = 5f;

        [Test]
        public void FollowsPlayerInTheMiddle()
        {
            var (x, y) = CameraFraming.Clamp(12f, 12f, HalfW, HalfH, Size, Size);
            Assert.That(x, Is.EqualTo(12f));
            Assert.That(y, Is.EqualTo(12f));
        }

        [Test]
        public void StopsAtTheBottomLeftCorner()
        {
            var (x, y) = CameraFraming.Clamp(0f, 0f, HalfW, HalfH, Size, Size);
            Assert.That(x, Is.EqualTo(-1f + HalfW)); // -0,5 kenar - 0,5 pay + yarı genişlik
            Assert.That(y, Is.EqualTo(-1f + HalfH));
        }

        [Test]
        public void StopsAtTheTopRightCorner()
        {
            var (x, y) = CameraFraming.Clamp(24f, 24f, HalfW, HalfH, Size, Size);
            Assert.That(x, Is.EqualTo(25f - HalfW)); // 24,5 kenar + 0,5 pay - yarı genişlik
            Assert.That(y, Is.EqualTo(25f - HalfH));
        }

        [Test]
        public void ViewWiderThanMapCentersIt()
        {
            var (x, y) = CameraFraming.Clamp(3f, 20f, 20f, 20f, Size, Size);
            Assert.That(x, Is.EqualTo(12f));
            Assert.That(y, Is.EqualTo(12f));
        }

        [Test]
        public void SmoothFactorIsBetweenZeroAndOneAndGrowsWithTime()
        {
            float small = CameraFraming.SmoothFactor(8f, 0.01f);
            float big = CameraFraming.SmoothFactor(8f, 0.1f);
            Assert.That(small, Is.GreaterThan(0f).And.LessThan(big));
            Assert.That(big, Is.LessThan(1f));
            Assert.That(CameraFraming.SmoothFactor(8f, 0f), Is.EqualTo(0f));
        }
    }
}
