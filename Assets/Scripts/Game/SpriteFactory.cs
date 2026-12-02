using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Pixel art gelene kadar her şey düz renkli karelerle çiziliyor.
    /// 1 birim = 1 kare olacak şekilde beyaz bir kare sprite üretir; rengi SpriteRenderer.color veriyor.
    /// </summary>
    public static class SpriteFactory
    {
        static Sprite square;

        public static Sprite Square
        {
            get
            {
                if (square != null) return square;
                var texture = new Texture2D(1, 1) { filterMode = FilterMode.Point };
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                square = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                square.name = "Square";
                return square;
            }
        }

        public static SpriteRenderer CreateSquare(string name, Transform parent, Color color, int sortingOrder, float size = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(size, size, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Square;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }
    }
}
