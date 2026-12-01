using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>Oyuncunun görüntüsü. Şimdilik açık renkli bir kare; gladyatör sprite'ı Gün 4'te.</summary>
    public sealed class PlayerView
    {
        public static readonly Color PlayerColor = new Color32(0xF2, 0xEC, 0xDC, 0xFF);

        const int SortingOrder = 20;
        const float Size = 0.7f;

        readonly SpriteRenderer renderer;

        public PlayerView(Transform parent)
        {
            renderer = SpriteFactory.CreateSquare("Player", parent, PlayerColor, SortingOrder, Size);
        }

        public void SetPosition(Vector2 tilePosition)
        {
            renderer.transform.localPosition = new Vector3(tilePosition.x, tilePosition.y, 0f);
        }
    }
}
