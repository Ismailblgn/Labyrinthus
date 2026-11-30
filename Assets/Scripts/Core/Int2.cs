using System;

namespace Labyrinthus.Core
{
    /// <summary>
    /// Kare koordinatı. Core, UnityEngine'e bağlı olmadığı için Vector2Int yerine bu kullanılıyor.
    /// x sağa, y yukarı doğru artar.
    /// </summary>
    public readonly struct Int2 : IEquatable<Int2>
    {
        public readonly int X;
        public readonly int Y;

        public Int2(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static readonly Int2 Zero = new Int2(0, 0);
        public static readonly Int2 Up = new Int2(0, 1);
        public static readonly Int2 Down = new Int2(0, -1);
        public static readonly Int2 Left = new Int2(-1, 0);
        public static readonly Int2 Right = new Int2(1, 0);

        /// <summary>4 komşu yön: yukarı, aşağı, sol, sağ. Değiştirmeyin.</summary>
        public static readonly Int2[] Neighbors4 = { Up, Down, Left, Right };

        public int SqrMagnitude => X * X + Y * Y;

        public static int Dot(Int2 a, Int2 b) => a.X * b.X + a.Y * b.Y;

        public static int Manhattan(Int2 a, Int2 b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

        public static Int2 operator +(Int2 a, Int2 b) => new Int2(a.X + b.X, a.Y + b.Y);
        public static Int2 operator -(Int2 a, Int2 b) => new Int2(a.X - b.X, a.Y - b.Y);
        public static Int2 operator -(Int2 a) => new Int2(-a.X, -a.Y);
        public static Int2 operator *(Int2 a, int k) => new Int2(a.X * k, a.Y * k);
        public static bool operator ==(Int2 a, Int2 b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Int2 a, Int2 b) => !(a == b);

        public bool Equals(Int2 other) => this == other;
        public override bool Equals(object obj) => obj is Int2 other && this == other;
        public override int GetHashCode() => unchecked((X * 397) ^ Y);
        public override string ToString() => "(" + X + ", " + Y + ")";
    }
}
