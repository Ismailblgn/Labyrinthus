using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Haritayı kare kare çizer. Kare (x, y) dünyada (x, y) konumunda, 1x1 birim.
    /// Şimdilik düz renkler; pixel art Gün 4'te bu sınıfın yerine geçecek.
    /// </summary>
    public sealed class MazeRenderer
    {
        public static readonly Color WallColor = new Color32(0x2B, 0x24, 0x33, 0xFF);
        public static readonly Color FloorColor = new Color32(0x6B, 0x60, 0x55, 0xFF);
        public static readonly Color SpawnColor = new Color32(0x7A, 0x6E, 0x62, 0xFF);
        public static readonly Color ExitColor = new Color32(0xE8, 0xB8, 0x3A, 0xFF);

        const int SortingOrder = 0;

        readonly Transform root;

        public MazeRenderer(Transform parent)
        {
            root = new GameObject("Maze").transform;
            root.SetParent(parent, false);
        }

        public void Build(MapData map)
        {
            Clear();

            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    var p = new Int2(x, y);
                    var tile = SpriteFactory.CreateSquare("Tile " + x + "," + y, root, ColorOf(map, p), SortingOrder);
                    tile.transform.localPosition = new Vector3(x, y, 0f);
                }
        }

        static Color ColorOf(MapData map, Int2 p)
        {
            if (map.IsExit(p)) return ExitColor;
            if (map.IsWall(p)) return WallColor;
            foreach (var spawn in map.Spawns)
                if (spawn == p) return SpawnColor;
            return FloorColor;
        }

        void Clear()
        {
            for (int i = root.childCount - 1; i >= 0; i--)
                Object.Destroy(root.GetChild(i).gameObject);
        }
    }
}
