using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using UnityEngine;

namespace BossHPBar
{
    [BepInPlugin("local.cuphead.bosshpbar", "Boss HP Bar", "1.0.0")]
    public class BossHPBarPlugin : BaseUnityPlugin
    {
        // Layout in a 1920-wide reference frame; scaled to the game camera.
        const float RefWidth = 1920f;
        const float BarWidth = 820f;
        const float BarHeight = 30f;
        const float BarTop = 26f;
        const float Gap = 7f;

        static readonly Color Ink = new Color32(0x24, 0x16, 0x10, 0xFF);
        static readonly Color Cream = new Color32(0xF4, 0xE7, 0xC6, 0xFF);
        static readonly Color Slot = new Color32(0x3A, 0x28, 0x20, 0xE6);
        static readonly Color RedTop = new Color32(0xF0, 0x55, 0x45, 0xFF);
        static readonly Color RedBottom = new Color32(0xA8, 0x1E, 0x1E, 0xFF);
        static readonly Color GoldTop = new Color32(0xFF, 0xD7, 0x6A, 0xFF);
        static readonly Color GoldBottom = new Color32(0xE0, 0x93, 0x2B, 0xFF);
        static readonly Color Ghost = new Color32(0xFF, 0xF3, 0xD6, 0xFF);

        Texture2D roundTex, redGrad, goldGrad, white;
        GUIStyle roundStyle, textStyle;
        float ghostFrac = 1f;
        float alpha;
        Level lastLevel;

        void Awake()
        {
            roundTex = MakeRounded(32, 9f);
            redGrad = MakeGradient(RedTop, RedBottom);
            goldGrad = MakeGradient(GoldTop, GoldBottom);
            white = new Texture2D(1, 1);
            white.SetPixel(0, 0, Color.white);
            white.Apply();
            Logger.LogInfo("Boss HP Bar loaded");
        }

        static Texture2D MakeRounded(int size, float radius)
        {
            var t = new Texture2D(size, size, TextureFormat.ARGB32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            float half = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float py = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    float d = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f)) - radius;
                    float a = Mathf.Clamp01(0.5f - d);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }

        static Texture2D MakeGradient(Color top, Color bottom)
        {
            const int h = 32;
            var t = new Texture2D(1, h, TextureFormat.ARGB32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                float k = y / (float)(h - 1); // y=0 is the bottom row
                Color c = Color.Lerp(bottom, top, k);
                if (y > h * 0.62f && y < h * 0.78f) c = Color.Lerp(c, Color.white, 0.22f); // glossy stripe
                t.SetPixel(0, y, c);
            }
            t.Apply();
            return t;
        }

        static FieldInfo typeField = typeof(Level).GetField("type", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        static PropertyInfo typeProp = typeof(Level).GetProperty("type", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        static bool IsBattle(Level level)
        {
            object v = typeField != null ? typeField.GetValue(level) : (typeProp != null ? typeProp.GetValue(level, null) : null);
            return v is Level.Type && (Level.Type)v == Level.Type.Battle;
        }

        static bool TryGetBoss(out Level level, out float health, out float damage, out List<float> cuts)
        {
            level = Level.Current;
            health = damage = 0f;
            cuts = null;
            if (level == null || !IsBattle(level) || level.timeline == null) return false;
            health = level.timeline.health;
            if (health <= 0f) return false;
            damage = Mathf.Clamp(level.timeline.damage, 0f, health);
            cuts = new List<float>();
            var events = level.timeline.events;
            if (events != null)
                for (int i = 0; i < events.Count; i++)
                {
                    float p = events[i].percentage;
                    if (p > 0.001f && p < 0.999f) cuts.Add(p);
                }
            cuts.Sort();
            return true;
        }

        void Update()
        {
            Level level; float health, damage; List<float> cuts;
            bool show = TryGetBoss(out level, out health, out damage, out cuts);
            if (show && level != lastLevel)
            {
                ghostFrac = 1f;
                lastLevel = level;
            }
            float target = show ? 1f : 0f;
            alpha = Mathf.MoveTowards(alpha, target, Time.unscaledDeltaTime * 3f);
            if (show)
            {
                float frac = (health - damage) / health;
                if (ghostFrac < frac) ghostFrac = frac;
                else ghostFrac = Mathf.MoveTowards(ghostFrac, frac, Time.unscaledDeltaTime * 0.35f);
            }
        }

        Rect R(Rect cam, float scale, float x, float y, float w, float h)
        {
            return new Rect(cam.x + x * scale, Screen.height - cam.yMax + y * scale, w * scale, h * scale);
        }

        void DrawRound(Rect r, Color c)
        {
            if (r.width <= 0.5f) return;
            Color old = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * alpha);
            roundStyle.Draw(r, GUIContent.none, false, false, false, false);
            GUI.color = old;
        }

        void DrawTex(Rect r, Texture2D tex, Color tint)
        {
            if (r.width <= 0.5f) return;
            Color old = GUI.color;
            GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * alpha);
            GUI.DrawTexture(r, tex, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        void Outlined(Rect r, string s, int size, Color fill, TextAnchor anchor)
        {
            textStyle.fontSize = size;
            textStyle.alignment = anchor;
            Color old = GUI.color;
            GUI.color = new Color(Ink.r, Ink.g, Ink.b, alpha);
            float o = Mathf.Max(1f, size / 14f);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                        GUI.Label(new Rect(r.x + dx * o, r.y + dy * o, r.width, r.height), s, textStyle);
            GUI.color = new Color(fill.r, fill.g, fill.b, alpha);
            GUI.Label(r, s, textStyle);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (alpha <= 0.001f) return;
            Level level; float health, damage; List<float> cuts;
            if (!TryGetBoss(out level, out health, out damage, out cuts)) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            if (roundStyle == null)
            {
                roundStyle = new GUIStyle();
                roundStyle.normal.background = roundTex;
                roundStyle.border = new RectOffset(10, 10, 10, 10);
                textStyle = new GUIStyle(GUI.skin.label);
                textStyle.fontStyle = FontStyle.Bold;
                textStyle.normal.textColor = Color.white;
                textStyle.wordWrap = false;
                textStyle.clipping = TextClipping.Overflow;
            }

            GUI.depth = -100;
            Rect cr = cam.pixelRect;
            float scale = cr.width / RefWidth;
            float left = (RefWidth - BarWidth) / 2f;
            float frac = (health - damage) / health;

            // Segment boundaries in remaining-health fractions: 0, cuts..., 1.
            var b = new List<float>();
            b.Add(0f);
            b.AddRange(cuts);
            b.Add(1f);
            int segCount = b.Count - 1;
            float usable = BarWidth - Gap * (segCount - 1);

            int phase = 1; // phases are counted from full health downward
            for (int i = 0; i < cuts.Count; i++)
                if (frac < cuts[i]) phase++;
            phase = Mathf.Min(phase, segCount);

            // Frame: shadow, dark outline, cream rim.
            float pad = 7f;
            DrawRound(R(cr, scale, left - pad + 4f, BarTop - pad + 5f, BarWidth + pad * 2f, BarHeight + pad * 2f), new Color(0f, 0f, 0f, 0.45f));
            DrawRound(R(cr, scale, left - pad, BarTop - pad, BarWidth + pad * 2f, BarHeight + pad * 2f), Ink);
            DrawRound(R(cr, scale, left - pad + 3f, BarTop - pad + 3f, BarWidth + pad * 2f - 6f, BarHeight + pad * 2f - 6f), Cream);
            DrawRound(R(cr, scale, left - 2f, BarTop - 2f, BarWidth + 4f, BarHeight + 4f), Ink);

            float x = left;
            for (int s = 0; s < segCount; s++)
            {
                float lo = b[s], hi = b[s + 1];
                float w = usable * (hi - lo);
                Rect seg = R(cr, scale, x, BarTop, w, BarHeight);
                DrawRound(seg, Slot);

                bool active = frac > lo && frac <= hi;
                float fillPart = Mathf.Clamp01((frac - lo) / (hi - lo));
                float ghostPart = Mathf.Clamp01((ghostFrac - lo) / (hi - lo));

                if (ghostPart > fillPart)
                    DrawTex(R(cr, scale, x + 2f, BarTop + 2f, (w - 4f) * ghostPart, BarHeight - 4f), white, Ghost);
                if (fillPart > 0f)
                {
                    DrawTex(R(cr, scale, x + 2f, BarTop + 2f, (w - 4f) * fillPart, BarHeight - 4f), redGrad, Color.white);
                    if (active)
                    {
                        // Pulsing gold edge on the phase being fought.
                        float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 6f);
                        float edgeX = x + 2f + (w - 4f) * fillPart - 4f;
                        DrawTex(R(cr, scale, Mathf.Max(x + 2f, edgeX), BarTop + 2f, 4f, BarHeight - 4f), goldGrad, new Color(1f, 1f, 1f, pulse));
                    }
                }
                x += w + Gap;
            }

            // Numbers in the bar, phase caption under it.
            string hp = Mathf.CeilToInt(health - damage) + " / " + Mathf.RoundToInt(health);
            Outlined(R(cr, scale, left, BarTop - 1f, BarWidth, BarHeight), hp, Mathf.RoundToInt(22f * scale), Cream, TextAnchor.MiddleCenter);
            if (segCount > 1)
            {
                string cap = "ФАЗА " + phase + " / " + segCount;
                Outlined(R(cr, scale, left, BarTop + BarHeight + 8f, BarWidth, 26f), cap, Mathf.RoundToInt(18f * scale), Cream, TextAnchor.MiddleCenter);
            }
        }
    }
}
