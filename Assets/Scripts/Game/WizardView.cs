using System.Collections.Generic;
using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Büyücünün dünyadaki etkilerini çizer: çıkışlardaki duvarlar ve dikenler.
    /// Sim'e hiçbir şey yazmaz, her karede sadece durumunu okur (Sync).
    /// Şimdilik düz renkli kareler; pixel art Gün 4'te gelecek.
    /// </summary>
    public sealed class WizardView
    {
        public static readonly Color WallColor = new Color32(0x7B, 0x3F, 0xC4, 0xFF);
        public static readonly Color SpikeWarningColor = new Color32(0xC8, 0x3C, 0x3C, 0x66);
        public static readonly Color SpikeRaisedColor = new Color32(0xE0, 0x30, 0x30, 0xFF);

        const int SpikeSortingOrder = 8;
        const int WallSortingOrder = 10;
        const float SpikeWarningSize = 0.5f;
        const float SpikeRaisedSize = 0.8f;

        readonly Transform root;
        readonly Pool walls;
        readonly Pool spikes;

        public WizardView(Transform parent)
        {
            root = new GameObject("Wizard").transform;
            root.SetParent(parent, false);
            walls = new Pool("Wall", root, WallColor, WallSortingOrder);
            spikes = new Pool("Spike", root, SpikeRaisedColor, SpikeSortingOrder);
        }

        public void Sync(Sim sim)
        {
            walls.BeginFrame();
            spikes.BeginFrame();
            if (sim != null)
            {
                SyncWalls(sim);
                SyncSpikes(sim);
            }
            walls.EndFrame();
            spikes.EndFrame();
        }

        public void Clear() => Sync(null);

        void SyncWalls(Sim sim)
        {
            var fronts = sim.Map.ExitFronts;
            for (int i = 0; i < fronts.Count; i++)
            {
                if (!sim.IsExitClosed(i)) continue;
                walls.Next(fronts[i], WallColor, 1f);
            }
        }

        void SyncSpikes(Sim sim)
        {
            foreach (var spike in sim.Spikes)
            {
                if (spike.IsRaised) spikes.Next(spike.Tile, SpikeRaisedColor, SpikeRaisedSize);
                else spikes.Next(spike.Tile, SpikeWarningColor, SpikeWarningSize);
            }
        }

        /// <summary>Aynı türden kareleri her karede yeniden yaratmamak için basit havuz.</summary>
        sealed class Pool
        {
            readonly string name;
            readonly Transform parent;
            readonly Color color;
            readonly int sortingOrder;
            readonly List<SpriteRenderer> items = new List<SpriteRenderer>();
            int used;

            public Pool(string name, Transform parent, Color color, int sortingOrder)
            {
                this.name = name;
                this.parent = parent;
                this.color = color;
                this.sortingOrder = sortingOrder;
            }

            public void BeginFrame() => used = 0;

            public SpriteRenderer Next(Int2 tile, Color tint, float size)
            {
                if (used == items.Count)
                    items.Add(SpriteFactory.CreateSquare(name + " " + items.Count, parent, color, sortingOrder));
                var item = items[used++];
                item.gameObject.SetActive(true);
                item.color = tint;
                item.transform.localPosition = new Vector3(tile.X, tile.Y, 0f);
                item.transform.localScale = new Vector3(size, size, 1f);
                return item;
            }

            public void EndFrame()
            {
                for (int i = used; i < items.Count; i++)
                    items[i].gameObject.SetActive(false);
            }
        }
    }
}
