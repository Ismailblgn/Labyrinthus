using System;
using System.Collections.Generic;
using UnityEngine;

namespace Labyrinthus.Game
{
    /// <summary>
    /// Taş düğmeler: tıklanınca düğmenin üstünde, tıklanan noktadan bir çatlak yayılır, düğme hafifçe sarsılır,
    /// birkaç taş kırıntısı saçılır ve taş çatlama sesi çalar; işlem <see cref="Delay"/> saniye sonra yapılır.
    /// OnGUI içinde GUI.Button yerine kullanılır; Tick() her karede (Update) çağrılmalı.
    /// </summary>
    public sealed class StoneButtons
    {
        public const float Delay = 0.25f;
        const float ShakeSeconds = 0.18f;
        const float CrackFadeAfter = 0.35f;
        const int DebrisCount = 7;

        static readonly Color DebrisColor = new Color32(0xA8, 0x9C, 0x88, 0xFF);

        struct Debris { public Vector2 Pos, Vel; public float Size; }

        Texture2D[] cracks; // ilk basışta yüklenir: Unity, MonoBehaviour alan başlatıcısında Resources.Load'a izin vermiyor
        readonly List<Debris> debris = new List<Debris>();
        readonly System.Random random = new System.Random();

        string pendingId;
        Action pendingAction;
        float pressedAt;
        Vector2 clickPoint;
        Texture2D crack;
        float crackAngle;
        bool done;


        /// <summary>Bir düğme basılmış ve işlemini bekliyorsa true (diğer düğmeler bu sırada tepki vermez).</summary>
        public bool Busy => pendingId != null && !done;

        public void Button(Rect rect, string label, GUIStyle style, Action onPress, string id = null)
        {
            id = id ?? label;
            bool isPending = pendingId == id;
            float age = Time.unscaledTime - pressedAt;

            var drawRect = rect;
            if (isPending && age < ShakeSeconds)
            {
                float fade = 1f - age / ShakeSeconds;
                drawRect.x += Mathf.Sin(age * 90f) * 3f * fade;
                drawRect.y += Mathf.Cos(age * 70f) * 1.5f * fade;
            }

            bool enabled = GUI.enabled;
            if (Busy) GUI.enabled = false;
            bool pressed = GUI.Button(drawRect, label, style);
            GUI.enabled = enabled;

            if (pressed && !Busy)
            {
                pendingId = id;
                pendingAction = onPress;
                pressedAt = Time.unscaledTime;
                clickPoint = Event.current.mousePosition;
                if (cracks == null) cracks = new[] { Art.Texture("crack_0"), Art.Texture("crack_1"), Art.Texture("crack_2") };
                crack = cracks[random.Next(cracks.Length)];
                crackAngle = random.Next(0, 4) * 90f + (float)(random.NextDouble() * 30 - 15);
                done = false;
                SpawnDebris(clickPoint, rect.height / 46f);
                GameAudio.PlayUi("ui_crack");
                isPending = true;
                age = 0f;
            }

            if (isPending) DrawCrack(drawRect, age);
        }

        /// <summary>Her karede: kırıntıları ilerletir, süresi dolan işlemi yapar.</summary>
        public void Tick()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = debris.Count - 1; i >= 0; i--)
            {
                var d = debris[i];
                d.Vel.y += 900f * dt;
                d.Pos += d.Vel * dt;
                d.Size -= 4f * dt;
                if (d.Size <= 0.5f) debris.RemoveAt(i);
                else debris[i] = d;
            }

            if (pendingId != null && !done && Time.unscaledTime - pressedAt >= Delay)
            {
                done = true;
                var action = pendingAction;
                pendingAction = null;
                action?.Invoke();
            }
            if (done && Time.unscaledTime - pressedAt > Delay + CrackFadeAfter) pendingId = null;
        }

        /// <summary>Kırıntılar en son, her şeyin üstüne çizilsin diye OnGUI'nin sonunda çağrılır.</summary>
        public void DrawDebris()
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = DebrisColor;
            foreach (var d in debris)
                GUI.DrawTexture(new Rect(d.Pos.x, d.Pos.y, d.Size, d.Size), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void DrawCrack(Rect rect, float age)
        {
            if (crack == null || Event.current.type != EventType.Repaint) return;
            float alpha = age < Delay ? 1f : Mathf.Clamp01(1f - (age - Delay) / CrackFadeAfter);
            float size = rect.height * 1.5f;
            var old = GUI.color;
            var matrix = GUI.matrix;
            GUI.BeginClip(rect);
            var local = clickPoint - rect.position;
            GUIUtility.RotateAroundPivot(crackAngle, local);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(local.x - size / 2f, local.y - size / 2f, size, size), crack);
            GUI.EndClip();
            GUI.matrix = matrix;
            GUI.color = old;
        }

        void SpawnDebris(Vector2 at, float scale)
        {
            for (int i = 0; i < DebrisCount; i++)
            {
                float angle = (float)(random.NextDouble() * Math.PI * 2);
                float speed = (float)(120 + random.NextDouble() * 160) * scale;
                debris.Add(new Debris
                {
                    Pos = at,
                    Vel = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed - 150f * scale),
                    Size = (float)(3 + random.NextDouble() * 3) * scale,
                });
            }
        }
    }
}
