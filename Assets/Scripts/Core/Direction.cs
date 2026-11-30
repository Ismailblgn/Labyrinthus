using System;

namespace Labyrinthus.Core
{
    /// <summary>Oyuncu girdisi ve hareket yönü. None = tuşa basılmıyor.</summary>
    public enum Direction
    {
        None = 0,
        Up = 1,
        Down = 2,
        Left = 3,
        Right = 4,
    }

    public static class DirectionExtensions
    {
        public static Int2 ToInt2(this Direction d)
        {
            switch (d)
            {
                case Direction.Up: return Int2.Up;
                case Direction.Down: return Int2.Down;
                case Direction.Left: return Int2.Left;
                case Direction.Right: return Int2.Right;
                case Direction.None: return Int2.Zero;
                default: throw new ArgumentOutOfRangeException(nameof(d), d, null);
            }
        }

        /// <summary>Ters yön. Ters tuş etkisi ve bot bunu kullanıyor. None'ın tersi None.</summary>
        public static Direction Opposite(this Direction d)
        {
            switch (d)
            {
                case Direction.Up: return Direction.Down;
                case Direction.Down: return Direction.Up;
                case Direction.Left: return Direction.Right;
                case Direction.Right: return Direction.Left;
                case Direction.None: return Direction.None;
                default: throw new ArgumentOutOfRangeException(nameof(d), d, null);
            }
        }

        /// <summary>Birim komşu farkından yön. Komşu değilse None.</summary>
        public static Direction FromDelta(Int2 delta)
        {
            if (delta == Int2.Up) return Direction.Up;
            if (delta == Int2.Down) return Direction.Down;
            if (delta == Int2.Left) return Direction.Left;
            if (delta == Int2.Right) return Direction.Right;
            return Direction.None;
        }
    }
}
