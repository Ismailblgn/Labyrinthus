using System.Collections.Generic;
using Labyrinthus.Core;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Kısa süreli görsel efektler: kılıç savurunca oyuncunun etrafında parlama, küre patlayınca patlama.
    /// Sim'in olaylarını (Events) dinler; Sim'e hiçbir şey yazmaz.
    /// Şimdilik solan düz kareler; animasyonlu sprite'lar Gün 4'te gelecek.
    /// </summary>
    public sealed class EffectsView
    {
        public static readonly Color SwordColor = new Color32(0xFF, 0xF4, 0xC8, 0xFF);
        public static readonly Color OrbCutColor = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        public static readonly Color OrbHitColor = new Color32(0xE0, 0x40, 0x40, 0xFF);
        public static readonly Color OrbFadeColor = new Color32(0x9C, 0xD8, 0xF0, 0xFF);

        const int SortingOrder = 30; // her şeyin üstünde
        const float SwordDuration = 0.15f;
        const float SwordStartSize = 1.2f;
        const float SwordEndSize = 2.5f; // kılıç menzili (1,25 kare) kadar yarıçap
        const float BurstDuration = 0.3f;
        const float BurstStartSize = 0.6f;
        const float BurstEndSize = 1.8f;

        sealed class Flash
        {
            public SpriteRenderer Renderer;
            public Color Color;
            public float Age;
            public float Duration;
            public float StartSize;
            public float EndSize;
            public bool FollowsPlayer;
        }

        readonly Transform root;
        readonly List<Flash> flashes = new List<Flash>();

        public EffectsView(Transform parent)
        {
            root = new GameObject("Effects").transform;
            root.SetParent(parent, false);
        }

        /// <summary>Yeni turun Sim'ini dinlemeye başlar (eski Sim zaten atılıyor).</summary>
        public void Attach(Sim sim)
        {
            Clear();
            sim.Events += OnSimEvent;
        }

        void OnSimEvent(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.SwordSwing:
                    Start(SwordColor, Vector2.zero, SwordDuration, SwordStartSize, SwordEndSize, followsPlayer: true);
                    break;
                case SimEventType.OrbExploded:
                    var reason = (OrbEndReason)e.Value;
                    var color = reason == OrbEndReason.Cut ? OrbCutColor
                              : reason == OrbEndReason.HitPlayer ? OrbHitColor
                              : OrbFadeColor;
                    Start(color, new Vector2(e.Tile.X, e.Tile.Y), BurstDuration, BurstStartSize, BurstEndSize, followsPlayer: false);
                    break;
            }
        }

        /// <summary>Her karede: efektleri büyütüp soldurur, bitenleri gizler.</summary>
        public void Tick(float deltaTime, Vector2 playerPosition)
        {
            foreach (var flash in flashes)
            {
                if (!flash.Renderer.gameObject.activeSelf) continue;

                flash.Age += deltaTime;
                float t = flash.Age / flash.Duration;
                if (t >= 1f)
                {
                    flash.Renderer.gameObject.SetActive(false);
                    continue;
                }

                if (flash.FollowsPlayer)
                    flash.Renderer.transform.localPosition = new Vector3(playerPosition.x, playerPosition.y, 0f);

                float size = Mathf.Lerp(flash.StartSize, flash.EndSize, t);
                flash.Renderer.transform.localScale = new Vector3(size, size, 1f);
                var c = flash.Color;
                c.a = 0.7f * (1f - t);
                flash.Renderer.color = c;
            }
        }

        public void Clear()
        {
            foreach (var flash in flashes)
                flash.Renderer.gameObject.SetActive(false);
        }

        void Start(Color color, Vector2 position, float duration, float startSize, float endSize, bool followsPlayer)
        {
            Flash flash = null;
            foreach (var f in flashes)
                if (!f.Renderer.gameObject.activeSelf) { flash = f; break; }
            if (flash == null)
            {
                flash = new Flash { Renderer = SpriteFactory.CreateSquare("Flash " + flashes.Count, root, color, SortingOrder) };
                flashes.Add(flash);
            }

            flash.Color = color;
            flash.Age = 0f;
            flash.Duration = duration;
            flash.StartSize = startSize;
            flash.EndSize = endSize;
            flash.FollowsPlayer = followsPlayer;
            flash.Renderer.gameObject.SetActive(true);
            flash.Renderer.transform.localPosition = new Vector3(position.x, position.y, 0f);
            flash.Renderer.transform.localScale = new Vector3(startSize, startSize, 1f);
            flash.Renderer.color = color;
        }
    }
}
