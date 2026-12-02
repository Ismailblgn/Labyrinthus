using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>Oyuncunun görüntüsü. Şimdilik açık renkli bir kare; gladyatör sprite'ı Gün 4'te.</summary>
    public sealed class PlayerView
    {
        public static readonly Color PlayerColor = new Color32(0xF2, 0xEC, 0xDC, 0xFF);

        const int SortingOrder = 20;
        const float Size = 0.7f;

        // Hasardan sonraki dokunulmazlıkta saniyede kaç kez yanıp söneceği.
        const float BlinkPerSecond = 8f;

        readonly SpriteRenderer renderer;

        public PlayerView(Transform parent)
        {
            renderer = SpriteFactory.CreateSquare("Player", parent, PlayerColor, SortingOrder, Size);
        }

        public void SetPosition(Vector2 tilePosition)
        {
            renderer.transform.localPosition = new Vector3(tilePosition.x, tilePosition.y, 0f);
        }

        /// <summary>Dokunulmazken yanıp söner, değilse hep görünür.</summary>
        public void SetBlinking(bool blinking, float time)
        {
            renderer.enabled = !blinking || Mathf.Repeat(time * BlinkPerSecond, 1f) < 0.5f;
        }
    }
}
