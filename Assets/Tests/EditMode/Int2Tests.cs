using System.Collections.Generic;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class Int2Tests
    {
        [Test]
        public void Arithmetic()
        {
            var a = new Int2(2, 3);
            var b = new Int2(-1, 5);
            Assert.That(a + b, Is.EqualTo(new Int2(1, 8)));
            Assert.That(a - b, Is.EqualTo(new Int2(3, -2)));
            Assert.That(-a, Is.EqualTo(new Int2(-2, -3)));
            Assert.That(a * 3, Is.EqualTo(new Int2(6, 9)));
            Assert.That(a.SqrMagnitude, Is.EqualTo(13));
            Assert.That(Int2.Dot(a, b), Is.EqualTo(13));
            Assert.That(Int2.Manhattan(a, b), Is.EqualTo(5));
        }

        [Test]
        public void EqualityAndHashing()
        {
            Assert.That(new Int2(1, 2) == new Int2(1, 2), Is.True);
            Assert.That(new Int2(1, 2) != new Int2(2, 1), Is.True);

            var set = new HashSet<Int2> { new Int2(1, 2), new Int2(1, 2), new Int2(2, 1) };
            Assert.That(set.Count, Is.EqualTo(2));
        }

        [Test]
        public void NeighborsAreTheFourUnitDirections()
        {
            Assert.That(Int2.Neighbors4, Is.EqualTo(new[] { Int2.Up, Int2.Down, Int2.Left, Int2.Right }));
            foreach (var d in Int2.Neighbors4) Assert.That(d.SqrMagnitude, Is.EqualTo(1));
        }

        [Test]
        public void DirectionConversions()
        {
            Assert.That(Direction.Up.ToInt2(), Is.EqualTo(new Int2(0, 1)));
            Assert.That(Direction.Right.ToInt2(), Is.EqualTo(new Int2(1, 0)));
            Assert.That(Direction.None.ToInt2(), Is.EqualTo(Int2.Zero));

            Assert.That(Direction.Up.Opposite(), Is.EqualTo(Direction.Down));
            Assert.That(Direction.Left.Opposite(), Is.EqualTo(Direction.Right));
            Assert.That(Direction.None.Opposite(), Is.EqualTo(Direction.None));

            foreach (var d in new[] { Direction.Up, Direction.Down, Direction.Left, Direction.Right })
                Assert.That(DirectionExtensions.FromDelta(d.ToInt2()), Is.EqualTo(d));
            Assert.That(DirectionExtensions.FromDelta(new Int2(1, 1)), Is.EqualTo(Direction.None));
        }
    }
}
