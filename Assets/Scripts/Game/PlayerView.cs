using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Oyuncunun (gladyatör) görüntüsü: 4 yön × 3 kare (duruş + 2 adım). Yürürken adım kareleri sırayla döner,
    /// dururken duruş karesi. Sprite'lar yoksa açık renkli bir kare.
    /// </summary>
    public sealed class PlayerView
    {
        public static readonly Color PlayerColor = new Color32(0xF2, 0xEC, 0xDC, 0xFF);

        const int SortingOrder = 20;
        const float FallbackSize = 0.7f;

        // Hasardan sonraki dokunulmazlıkta saniyede kaç kez yanıp söneceği.
        const float BlinkPerSecond = 8f;
        // Yürürken saniyedeki adım karesi (oyuncu saniyede 4 kare gidiyor: kare başına 2 adım).
        const float StepsPerSecond = 8f;

        static readonly int[] WalkCycle = { 1, 0, 2, 0 };

        readonly SpriteRenderer renderer;
        readonly Sprite[][] frames; // [yön][kare]
        Direction facing = Direction.Down;
        float walkTime;

        public PlayerView(Transform parent)
        {
            renderer = SpriteFactory.CreateSquare("Player", parent, PlayerColor, SortingOrder, FallbackSize);

            frames = new Sprite[5][];
            foreach (var dir in new[] { Direction.Down, Direction.Up, Direction.Left, Direction.Right })
            {
                string name = dir.ToString().ToLowerInvariant();
                frames[(int)dir] = new[] { Art.Get("player_" + name + "_0"), Art.Get("player_" + name + "_1"), Art.Get("player_" + name + "_2") };
            }
            if (frames[(int)Direction.Down][0] != null)
            {
                renderer.transform.localScale = Vector3.one;
                renderer.color = Color.white;
                renderer.sprite = frames[(int)Direction.Down][0];
            }
        }

        public void SetPosition(Vector2 tilePosition)
        {
            renderer.transform.localPosition = new Vector3(tilePosition.x, tilePosition.y, 0f);
        }

        /// <summary>Yöne ve yürüyüp yürümediğine göre kareyi seçer. Yön None ise son yön korunur.</summary>
        public void Animate(Direction direction, bool moving, float deltaTime)
        {
            if (direction != Direction.None) facing = direction;
            var set = frames[(int)facing];
            if (set == null || set[0] == null) return;

            if (moving)
            {
                walkTime += deltaTime;
                int step = (int)(walkTime * StepsPerSecond) % WalkCycle.Length;
                renderer.sprite = set[WalkCycle[step]] ?? set[0];
            }
            else
            {
                walkTime = 0f;
                renderer.sprite = set[0];
            }
        }

        /// <summary>Dokunulmazken yanıp söner, değilse hep görünür.</summary>
        public void SetBlinking(bool blinking, float time)
        {
            renderer.enabled = !blinking || Mathf.Repeat(time * BlinkPerSecond, 1f) < 0.5f;
        }
    }
}
