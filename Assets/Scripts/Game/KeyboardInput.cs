using System.Collections.Generic;
using Labyrinthus.Core;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Klavye: ok tuşları ya da WASD ile hareket, Space ile kılıç.
    /// Basılı tutulan yön tuşlarından en son basılanı kazanıyor; köşe dönüşlerini çok rahatlatıyor.
    /// </summary>
    public sealed class KeyboardInput
    {
        // Basılı yönler, basılma sırasıyla. Sonuncusu geçerli yön.
        readonly List<Direction> held = new List<Direction>();
        bool swordQueued;

        /// <summary>Her karede (Update) bir kez çağrılır.</summary>
        public void Poll()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            Track(Direction.Up, keyboard.upArrowKey, keyboard.wKey);
            Track(Direction.Down, keyboard.downArrowKey, keyboard.sKey);
            Track(Direction.Left, keyboard.leftArrowKey, keyboard.aKey);
            Track(Direction.Right, keyboard.rightArrowKey, keyboard.dKey);

            // Simülasyon sabit adımla ilerlediği için basış bir sonraki adıma kadar saklanıyor, kaybolmuyor.
            if (keyboard.spaceKey.wasPressedThisFrame) swordQueued = true;
        }

        public Direction Direction => held.Count > 0 ? held[held.Count - 1] : Direction.None;

        /// <summary>Kılıç basışını bir kez verir ve sıfırlar.</summary>
        public bool ConsumeSword()
        {
            bool pressed = swordQueued;
            swordQueued = false;
            return pressed;
        }

        public void Clear()
        {
            held.Clear();
            swordQueued = false;
        }

        void Track(Direction direction, KeyControl key, KeyControl altKey)
        {
            bool pressed = key.isPressed || altKey.isPressed;
            if (pressed && !held.Contains(direction)) held.Add(direction);
            else if (!pressed) held.Remove(direction);
        }
    }
}
