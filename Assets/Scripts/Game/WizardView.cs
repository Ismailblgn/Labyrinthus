using System.Collections.Generic;
using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Büyücünün dünyadaki etkilerini çizer: çıkışlardaki duvarlar, dikenler, buz alanı (halka halka yayılarak), buz küresi, ters tuş
    /// (oyuncunun ayağının altında mor halka + başının üstünde simge) ve büyü yaparken ara sıra beliren büyücü silüeti.
    /// Sim'e hiçbir şey yazmaz: her karede durumunu okur (Sync), silüet için olaylarını dinler (Attach).
    /// Sprite'lar yoksa düz renkli karelere düşer.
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
        const int WallSortingOrder = 10;
        const int SilhouetteSortingOrder = 15;
        const int ReverseRingSortingOrder = 19; // oyuncunun (20) hemen altında
        const int OrbSortingOrder = 25;
        const int ReverseIconSortingOrder = 26;
        const float SpikeWarningSize = 0.5f;
        const float SpikeRaisedSize = 0.8f;
        const float OrbSize = 0.5f;
        const float ReverseSize = 0.95f;
        const float AnimFramesPerSecond = 6f;

        // Büyücü silüeti: büyü yaptığında bu olasılıkla oyuncunun 3–6 kare yakınında bir an belirir.
        const float SilhouetteChance = 0.35f;
        const float SilhouetteFadeIn = 0.3f, SilhouetteHold = 0.7f, SilhouetteFadeOut = 0.5f;
        const float SilhouetteMaxAlpha = 0.85f;

        readonly Transform root;
        readonly Pool walls;
        readonly Pool spikes;
        readonly Pool iceTiles;
        readonly SpriteRenderer orb;
        readonly SpriteRenderer reverseRing;
        readonly SpriteRenderer reverseIcon;
        readonly SpriteRenderer silhouette;
        readonly Sprite wallSprite, spikeWarningSprite, spikeRaisedSprite, iceSprite;
        readonly Sprite[] orbFrames, ringFrames;
        readonly System.Random random = new System.Random();
        readonly IceAnimation iceAnimation = new IceAnimation();

        Sim attached;
        float silhouetteAge = -1f;

        public WizardView(Transform parent)
        {
            root = new GameObject("Wizard").transform;
            root.SetParent(parent, false);

            wallSprite = Art.Get("wizard_wall");
            spikeWarningSprite = Art.Get("spike_warning");
            spikeRaisedSprite = Art.Get("spike_raised");
            iceSprite = Art.Get("ice");
            orbFrames = new[] { Art.Get("orb_0"), Art.Get("orb_1") };
            ringFrames = new[] { Art.Get("reverse_ring_0"), Art.Get("reverse_ring_1") };

            walls = new Pool("Wall", root, WallSortingOrder);
            spikes = new Pool("Spike", root, SpikeSortingOrder);
            iceTiles = new Pool("Ice", root, IceSortingOrder);

            orb = Art.Create("Orb", "orb_0", root, OrbSortingOrder, OrbColor);
            if (orbFrames[0] == null) orb.transform.localScale = new Vector3(OrbSize, OrbSize, 1f);

            reverseRing = Art.Create("Reverse ring", "reverse_ring_0", root, ReverseRingSortingOrder, ReverseColor);
            if (ringFrames[0] == null) reverseRing.transform.localScale = new Vector3(ReverseSize, ReverseSize, 1f);
            reverseIcon = Art.Create("Reverse icon", "reverse_icon", root, ReverseIconSortingOrder, ReverseColor);
            reverseIcon.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

            silhouette = Art.Create("Wizard silhouette", "wizard_silhouette", root, SilhouetteSortingOrder, new Color(0.1f, 0.05f, 0.2f));

            orb.gameObject.SetActive(false);
            reverseRing.gameObject.SetActive(false);
            reverseIcon.gameObject.SetActive(false);
            silhouette.gameObject.SetActive(false);
        }

        /// <summary>Yeni turun Sim'i: büyü olaylarında silüet belirebilsin.</summary>
        public void Attach(Sim sim)
        {
            attached = sim;
            silhouetteAge = -1f;
            silhouette.gameObject.SetActive(false);
            iceAnimation.Clear();
            sim.Events += e =>
            {
                if (sim != attached) return;
                if (e.Type == SimEventType.IceAdded) iceAnimation.OnIceAdded(e.Tile, e.Value, sim.ElapsedTime);
                bool spell = e.Type == SimEventType.WallPlaced || e.Type == SimEventType.SpikeWarning
                          || e.Type == SimEventType.OrbSpawned || e.Type == SimEventType.ReverseStarted;
                if (spell && silhouetteAge < 0f && random.NextDouble() < SilhouetteChance) ShowSilhouette(sim);
            };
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
            TickSilhouette(Time.deltaTime);
        }

        public void Clear()
        {
            silhouetteAge = -1f;
            silhouette.gameObject.SetActive(false);
            iceAnimation.Clear();
            Sync(null, Vector2.zero);
        }

        static int Frame(int count) => (int)(Time.time * AnimFramesPerSecond) % count;

        void SyncWalls(Sim sim)
        {
            var fronts = sim.Map.ExitFronts;
            for (int i = 0; i < fronts.Count; i++)
                if (sim.IsExitClosed(i)) walls.Next(fronts[i], wallSprite, WallColor, 1f);
        }

        void SyncSpikes(Sim sim)
        {
            foreach (var spike in sim.Spikes)
            {
                if (spike.IsRaised) spikes.Next(spike.Tile, spikeRaisedSprite, SpikeRaisedColor, SpikeRaisedSize);
                else spikes.Next(spike.Tile, spikeWarningSprite, SpikeWarningColor, SpikeWarningSize);
            }
        }

        /// <summary>Buz merkezden halka halka büyüyerek beliriyor, erirken saydamlaşıyor (IceAnimation).</summary>
        void SyncIce(Sim sim)
        {
            float now = sim.ElapsedTime;
            iceAnimation.Prune(sim.IceTiles);
            foreach (var pair in sim.IceTiles)
            {
                float scale = iceAnimation.Scale(pair.Key, now);
                if (scale <= 0f) continue;
                var item = iceTiles.Next(pair.Key, iceSprite, IceColor, 1f);
                item.transform.localScale *= scale;
                var c = item.color;
                c.a *= IceAnimation.Alpha(pair.Value);
                item.color = c;
            }
        }

        void SyncOrb(Sim sim)
        {
            var current = sim != null ? sim.Orb : null;
            orb.gameObject.SetActive(current != null);
            if (current == null) return;
            orb.transform.localPosition = new Vector3(current.X, current.Y, 0f);
            if (orbFrames[0] != null) orb.sprite = orbFrames[Frame(2)] ?? orbFrames[0];
        }

        void SyncReverse(Sim sim, Vector2 playerPosition)
        {
            bool active = sim != null && sim.IsReversed;
            reverseRing.gameObject.SetActive(active);
            reverseIcon.gameObject.SetActive(active);
            if (!active) return;

            if (ringFrames[0] != null)
            {
                // Ayağın altında, yere yatık (basık) bir halka; iki kare arasında yanıp sönüyor.
                reverseRing.sprite = ringFrames[Frame(2)] ?? ringFrames[0];
                reverseRing.transform.localPosition = new Vector3(playerPosition.x, playerPosition.y - 0.38f, 0f);
                reverseRing.transform.localScale = new Vector3(1.1f, 0.55f, 1f);
            }
            else
            {
                reverseRing.transform.localPosition = new Vector3(playerPosition.x, playerPosition.y, 0f);
                var c = ReverseColor;
                c.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 4f));
                reverseRing.color = c;
            }

            // Başın üstünde hafifçe süzülen simge.
            float bob = Mathf.Sin(Time.time * 5f) * 0.06f;
            reverseIcon.transform.localPosition = new Vector3(playerPosition.x, playerPosition.y + 0.8f + bob, 0f);
        }

        void ShowSilhouette(Sim sim)
        {
            var player = sim.PlayerCurrentTile;
            for (int attempt = 0; attempt < 30; attempt++)
            {
                var tile = new Int2(player.X + random.Next(-6, 7), player.Y + random.Next(-6, 7));
                int dist = System.Math.Abs(tile.X - player.X) + System.Math.Abs(tile.Y - player.Y);
                if (dist < 3 || !sim.Map.InBounds(tile) || sim.Map.IsWall(tile)) continue;

                silhouette.transform.localPosition = new Vector3(tile.X, tile.Y, 0f);
                silhouetteAge = 0f;
                silhouette.gameObject.SetActive(true);
                SetSilhouetteAlpha(0f);
                return;
            }
        }

        void TickSilhouette(float deltaTime)
        {
            if (silhouetteAge < 0f) return;
            silhouetteAge += deltaTime;
            float a;
            if (silhouetteAge < SilhouetteFadeIn) a = silhouetteAge / SilhouetteFadeIn;
            else if (silhouetteAge < SilhouetteFadeIn + SilhouetteHold) a = 1f;
            else a = 1f - (silhouetteAge - SilhouetteFadeIn - SilhouetteHold) / SilhouetteFadeOut;

            if (a <= 0f && silhouetteAge > SilhouetteFadeIn)
            {
                silhouetteAge = -1f;
                silhouette.gameObject.SetActive(false);
                return;
            }
            SetSilhouetteAlpha(Mathf.Clamp01(a) * SilhouetteMaxAlpha);
        }

        void SetSilhouetteAlpha(float alpha)
        {
            var c = silhouette.color;
            c.a = alpha;
            silhouette.color = c;
        }

        /// <summary>Aynı türden kareleri her karede yeniden yaratmamak için basit havuz.</summary>
        sealed class Pool
        {
            readonly string name;
            readonly Transform parent;
            readonly int sortingOrder;
            readonly List<SpriteRenderer> items = new List<SpriteRenderer>();
            int used;

            public Pool(string name, Transform parent, int sortingOrder)
            {
                this.name = name;
                this.parent = parent;
                this.sortingOrder = sortingOrder;
            }

            public void BeginFrame() => used = 0;

            /// <summary>Sprite varsa onu 1 kare boyutunda çizer; yoksa verilen renk ve boyutta düz kare.</summary>
            public SpriteRenderer Next(Int2 tile, Sprite sprite, Color fallbackTint, float fallbackSize)
            {
                if (used == items.Count)
                    items.Add(SpriteFactory.CreateSquare(name + " " + items.Count, parent, Color.white, sortingOrder));
                var item = items[used++];
                item.gameObject.SetActive(true);
                item.transform.localPosition = new Vector3(tile.X, tile.Y, 0f);
                if (sprite != null)
                {
                    item.sprite = sprite;
                    item.color = Color.white;
                    item.transform.localScale = Vector3.one;
                }
                else
                {
                    item.sprite = SpriteFactory.Square;
                    item.color = fallbackTint;
                    item.transform.localScale = new Vector3(fallbackSize, fallbackSize, 1f);
                }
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
