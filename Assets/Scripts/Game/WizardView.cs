using System.Collections.Generic;
using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Büyücünün dünyadaki etkilerini çizer: çıkışlardaki duvarlar, dikenler, buz alanı, buz küresi ve ters tuş halkası.
    /// Sim'e hiçbir şey yazmaz, her karede sadece durumunu okur (Sync).
    /// Şimdilik düz renkli kareler; pixel art Gün 4'te gelecek.
    /// </summary>
    public sealed class WizardView
    {
        public static readonly Color WallColor = new Color32(0x7B, 0x3F, 0xC4, 0xFF);
        public static readonly Color SpikeWarningColor = new Color32(0xC8, 0x3C, 0x3C, 0x66);
        public static readonly Color SpikeRaisedColor = new Color32(0xE0, 0x30, 0x30, 0xFF);
        public static readonly Color IceColor = new Color32(0x9C, 0xD8, 0xF0, 0x99);
        public static readonly Color OrbColor = new Color32(0xD8, 0xF4, 0xFF, 0xFF);
        public static readonly Color ReverseColor = new Color32(0xC0, 0x5C, 0xE0, 0xFF);

        const int IceSortingOrder = 5;
        const int SpikeSortingOrder = 8;
        const int ReverseSortingOrder = 19; // oyuncunun (20) hemen arkasında, kenarlarından taşan halka
        const int OrbSortingOrder = 25;
        const int WallSortingOrder = 10;
        const float SpikeWarningSize = 0.5f;
        const float SpikeRaisedSize = 0.8f;
        const float OrbSize = 0.5f;
        const float ReverseSize = 0.95f;
        const float ReversePulsePerSecond = 4f;

        readonly Transform root;
        readonly Pool walls;
        readonly Pool spikes;
        readonly Pool iceTiles;
        readonly SpriteRenderer orb;
        readonly SpriteRenderer reverse;

        public WizardView(Transform parent)
        {
            root = new GameObject("Wizard").transform;
            root.SetParent(parent, false);
            walls = new Pool("Wall", root, WallColor, WallSortingOrder);
            spikes = new Pool("Spike", root, SpikeRaisedColor, SpikeSortingOrder);
            iceTiles = new Pool("Ice", root, IceColor, IceSortingOrder);
            orb = SpriteFactory.CreateSquare("Orb", root, OrbColor, OrbSortingOrder, OrbSize);
            reverse = SpriteFactory.CreateSquare("Reverse", root, ReverseColor, ReverseSortingOrder, ReverseSize);
            orb.gameObject.SetActive(false);
            reverse.gameObject.SetActive(false);
        }

        /// <param name="playerPosition">Oyuncunun ekrandaki (yumuşatılmış) konumu; ters tuş halkası onu takip eder.</param>
        public void Sync(Sim sim, Vector2 playerPosition)
        {
            walls.BeginFrame();
            spikes.BeginFrame();
            iceTiles.BeginFrame();
            if (sim != null)
            {
                SyncWalls(sim);
                SyncSpikes(sim);
                SyncIce(sim);
            }
            walls.EndFrame();
            spikes.EndFrame();
            iceTiles.EndFrame();

            SyncOrb(sim);
            SyncReverse(sim, playerPosition);
        }

        public void Clear() => Sync(null, Vector2.zero);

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

        void SyncIce(Sim sim)
        {
            foreach (var tile in sim.IceTiles.Keys)
                iceTiles.Next(tile, IceColor, 1f);
        }

        void SyncOrb(Sim sim)
        {
            var current = sim != null ? sim.Orb : null;
            orb.gameObject.SetActive(current != null);
            if (current != null)
                orb.transform.localPosition = new Vector3(current.X, current.Y, 0f);
        }

        void SyncReverse(Sim sim, Vector2 playerPosition)
        {
            bool active = sim != null && sim.IsReversed;
            reverse.gameObject.SetActive(active);
            if (!active) return;

            reverse.transform.localPosition = new Vector3(playerPosition.x, playerPosition.y, 0f);
            // Halka yanıp söner: oyuncu tuşların ters olduğunu fark etsin.
            var c = ReverseColor;
            c.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * ReversePulsePerSecond));
            reverse.color = c;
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
