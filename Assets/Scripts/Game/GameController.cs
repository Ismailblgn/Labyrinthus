using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Oyun sahnesinin ana bileşeni: bir tur (Sim) kurar ve haritayı çizer.
    /// Sahnede "Game" adlı boş bir GameObject'e eklenir.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        [Tooltip("0 ise her açılışta farklı; başka bir sayı aynı başlangıç noktasını verir (test için).")]
        [SerializeField] int seed = 0;

        static readonly Color BackgroundColor = new Color32(0x14, 0x11, 0x18, 0xFF);

        System.Random rng;
        MazeRenderer maze;

        public Sim Sim { get; private set; }

        void Start()
        {
            rng = seed == 0 ? new System.Random() : new System.Random(seed);
            maze = new MazeRenderer(transform);
            StartRound();
        }

        void StartRound()
        {
            var maps = Maps.All();
            var map = maps[rng.Next(maps.Count)];
            Sim = new Sim(map, new SimConfig(), rng);

            maze.Build(map);
            FitCamera(map);
        }

        /// <summary>Kamerayı haritanın ortasına alır ve haritanın tamamı ekrana sığacak şekilde büyütür.</summary>
        void FitCamera(MapData map)
        {
            var cam = Camera.main;
            if (cam == null) return;

            const float margin = 1f;
            cam.orthographic = true;
            cam.backgroundColor = BackgroundColor;
            cam.transform.position = new Vector3((map.Width - 1) / 2f, (map.Height - 1) / 2f, -10f);

            float halfHeight = map.Height / 2f + margin;
            float halfWidth = map.Width / 2f + margin;
            cam.orthographicSize = Mathf.Max(halfHeight, halfWidth / cam.aspect);
        }
    }
}
