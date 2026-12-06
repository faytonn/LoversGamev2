using System.Collections.Generic;
using UnityEngine;

namespace LoversGame
{
    // Everything on screen that isn't the world: HUD, dialogue, minigames, letter, menus, fades.
    // Pixel-art UI: one UI pixel = an integer number of screen pixels (~270 UI pixels tall),
    // chunky 9-slice panels, and the hand-made PixelFont. Nothing is smoothed, so it stays crisp.
    public class GameUI : MonoBehaviour
    {
        public bool HudVisible;
        public float Fade = 1f;
        public float OpeningShade;
        public string OpeningHint;
        public string StoryText;
        public float StoryAlpha;
        public bool StoryHint;
        public bool ShowControls;
        public bool ShowRing;
        public float TitleAlpha;

        // palette
        static readonly Color Ink = Art.Hex("#3b2a3f");
        static readonly Color InkSoft = Art.Hex("#8a7590");
        static readonly Color Cream = Art.Hex("#fff6e9");
        static readonly Color Track = Art.Hex("#ead6bd");
        static readonly Color Pink = Art.Hex("#ff7aa2");
        static readonly Color PinkDark = Art.Hex("#c94a77");
        static readonly Color PinkLight = Art.Hex("#ffc2d6");
        static readonly Color Gold = Art.Hex("#ffcf4d");
        static readonly Color GoodC = Art.Hex("#5fcf6f");
        static readonly Color BadC = Art.Hex("#ff5d5d");
        static readonly Color Shadow = new Color(0.1f, 0.04f, 0.12f, 1f);

        class Floater { public string Text; public Vector3 Pos; public Color Col; public float T; public int Size; }
        class Note { public string Title, Text; public float T; public bool Big; }

        readonly List<Floater> floats = new List<Floater>();
        readonly List<Note> notes = new List<Note>();
        float displayLove;
        int px = 3;       // screen pixels per UI pixel
        float vw = 480f;  // UI width in UI pixels
        float vh = 270f;  // UI height in UI pixels
        float caretTimer;

        static Texture2D panelLight, panelPink, panelPinkHi, panelDark, panelPaper, panelGold, panelShape;
        static Texture2D menuLogo;

        Game G { get { return Game.I; } }

        public void Float(Vector3 world, string text, Color col, int size = 11)
        {
            floats.Add(new Floater { Text = text, Pos = world, Col = col, Size = size });
        }

        public void Notify(string title, string text) { notes.Add(new Note { Title = title, Text = text }); }
        public void Banner(string text) { notes.Add(new Note { Title = "", Text = text, Big = true }); }

        void Update()
        {
            if (G == null) return;
            displayLove = Mathf.MoveTowards(displayLove, G.Love, Time.unscaledDeltaTime * 45f);
            caretTimer += Time.unscaledDeltaTime;
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                floats[i].T += Time.deltaTime;
                if (floats[i].T > 1.4f) floats.RemoveAt(i);
            }
            if (notes.Count > 0)
            {
                notes[0].T += Time.deltaTime;
                if (notes[0].T > (notes[0].Big ? 3.2f : 2.6f)) notes.RemoveAt(0);
            }
        }

        // ================= textures =================

        static Texture2D Nine(string hexOutline, string hexHi, string hexFill, string hexShade, bool shape = false)
        {
            string[] m =
            {
                "..KKKKK..",
                ".KHHHHHK.",
                "KFFFFFFFK",
                "KFFFFFFFK",
                "KFFFFFFFK",
                "KFFFFFFFK",
                "KSSSSSSSK",
                ".KSSSSSK.",
                "..KKKKK..",
            };
            Color32 k = Art.Hex(hexOutline), h = Art.Hex(hexHi), f = Art.Hex(hexFill), s = Art.Hex(hexShade);
            var t = new Texture2D(9, 9, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pix = new Color32[81];
            for (int r = 0; r < 9; r++)
                for (int c = 0; c < 9; c++)
                {
                    char ch = m[r][c];
                    Color32 col = new Color32(0, 0, 0, 0);
                    if (ch != '.') col = shape ? new Color32(255, 255, 255, 255) : ch == 'K' ? k : ch == 'H' ? h : ch == 'F' ? f : s;
                    pix[(8 - r) * 9 + c] = col;
                }
            t.SetPixels32(pix);
            t.Apply();
            return t;
        }

        static void EnsureTextures()
        {
            if (panelLight != null) return;
            menuLogo = Resources.Load<Texture2D>("MenuLogo");
            panelLight = Nine("#3b2a3f", "#ffffff", "#fff6e9", "#ead6bd");
            panelPink = Nine("#7a2a4f", "#ffc2d6", "#ff7aa2", "#d9567f");
            panelPinkHi = Nine("#7a2a4f", "#ffe3ec", "#ff9cbb", "#e8739a");
            panelDark = Nine("#120c18", "#4a3b5a", "#2e2338", "#221a2b");
            panelPaper = Nine("#8a6a4a", "#ffffff", "#fffaf0", "#efe0c6");
            panelGold = Nine("#6b4a12", "#fff0b0", "#ffcf4d", "#e0a830");
            panelShape = Nine("#000000", "#000000", "#000000", "#000000", true);
        }

        // ================= primitives (all in UI pixels) =================

        Rect R(float x, float y, float w, float h)
        {
            return new Rect(Mathf.Round(x) * px, Mathf.Round(y) * px, Mathf.Round(w) * px, Mathf.Round(h) * px);
        }

        void Box(float x, float y, float w, float h, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
            GUI.DrawTexture(R(x, y, w, h), Art.White);
            GUI.color = old;
        }

        void Slice(Rect r, Texture2D tex, Color c)
        {
            float b = 3 * px;
            var old = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
            float[] xs = { r.x, r.x + b, r.xMax - b };
            float[] ws = { b, Mathf.Max(0f, r.width - 2f * b), b };
            float[] ys = { r.y, r.y + b, r.yMax - b };
            float[] hs = { b, Mathf.Max(0f, r.height - 2f * b), b };
            const float t = 1f / 3f;
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                    if (ws[col] > 0f && hs[row] > 0f)
                        GUI.DrawTextureWithTexCoords(new Rect(xs[col], ys[row], ws[col], hs[row]), tex, new Rect(col * t, (2 - row) * t, t, t));
            GUI.color = old;
        }

        void Panel(float x, float y, float w, float h, Texture2D tex, bool shadow = true)
        {
            if (shadow) Slice(R(x, y + 2, w, h), panelShape, new Color(0.1f, 0.04f, 0.12f, 0.3f));
            Slice(R(x, y, w, h), tex, Color.white);
        }

        void Icon(float x, float y, Sprite sp, int scale = 1, Color? tint = null)
        {
            if (sp == null) return;
            var t = sp.texture;
            var tr = sp.textureRect;
            var uv = new Rect(tr.x / t.width, tr.y / t.height, tr.width / t.width, tr.height / t.height);
            var old = GUI.color;
            Color c = tint ?? Color.white;
            GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
            GUI.DrawTextureWithTexCoords(R(x, y, tr.width * scale, tr.height * scale), t, uv);
            GUI.color = old;
        }

        int TW(string s, int scale = 1) { return PixelFont.Width(s) * scale; }

        void Glyphs(float x, float y, string s, Color c, int scale)
        {
            if (string.IsNullOrEmpty(s)) return;
            var tex = PixelFont.Tex;
            var old = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
            float cx = Mathf.Round(x), cy = Mathf.Round(y);
            foreach (char ch in s)
            {
                var g = PixelFont.Get(ch);
                if (!g.Empty)
                    GUI.DrawTextureWithTexCoords(new Rect(cx * px, cy * px, g.W * scale * px, PixelFont.Height * scale * px), tex, g.Uv);
                cx += (g.W + 1) * scale;
            }
            GUI.color = old;
        }

        // style: 0 plain, 1 drop shadow, 2 outline
        void Text(float x, float y, string s, Color c, int scale = 1, int style = 0)
        {
            var sh = new Color(Shadow.r, Shadow.g, Shadow.b, c.a * 0.85f);
            if (style == 1) Glyphs(x, y + scale, s, sh, scale);
            if (style == 2)
            {
                Glyphs(x - scale, y, s, sh, scale);
                Glyphs(x + scale, y, s, sh, scale);
                Glyphs(x, y - scale, s, sh, scale);
                Glyphs(x, y + scale, s, sh, scale);
            }
            Glyphs(x, y, s, c, scale);
        }

        void TextC(float cx, float y, string s, Color c, int scale = 1, int style = 0)
        {
            Text(Mathf.Round(cx - TW(s, scale) / 2f), y, s, c, scale, style);
        }

        void TextR(float right, float y, string s, Color c, int scale = 1, int style = 0)
        {
            Text(right - TW(s, scale), y, s, c, scale, style);
        }

        // returns number of lines drawn
        int TextWrap(float x, float y, float maxW, string s, Color c, int scale = 1, bool center = false, int style = 0)
        {
            var lines = PixelFont.Wrap(s, Mathf.FloorToInt(maxW / scale));
            for (int i = 0; i < lines.Count; i++)
            {
                float ly = y + i * PixelFont.LineHeight * scale;
                if (center) TextC(x + maxW / 2f, ly, lines[i], c, scale, style);
                else Text(x, ly, lines[i], c, scale, style);
            }
            return lines.Count;
        }

        int Lines(string s, float maxW, int scale = 1) { return PixelFont.Wrap(s, Mathf.FloorToInt(maxW / scale)).Count; }

        void Bar(float x, float y, float w, float h, float frac, Color fill)
        {
            Box(x, y, w, h, Ink);
            Box(x + 1, y + 1, w - 2, h - 2, Track);
            float fw = Mathf.Round((w - 2) * Mathf.Clamp01(frac));
            if (fw > 0)
            {
                Box(x + 1, y + 1, fw, h - 2, fill);
                Box(x + 1, y + 1, fw, 1, Color.Lerp(fill, Color.white, 0.45f));
            }
        }

        float KeyCap(float x, float y, string label)
        {
            float w = TW(label) + 8;
            Panel(x, y, w, 14, panelLight, false);
            Text(x + 4, y + 2, label, Ink);
            return w;
        }

        bool Button(float x, float y, float w, float h, string label, bool primary, bool enabled = true)
        {
            var r = R(x, y, w, h);
            var e = Event.current;
            bool hover = enabled && r.Contains(e.mousePosition);
            var old = GUI.color;
            if (!enabled) GUI.color = new Color(1f, 1f, 1f, 0.5f);
            Texture2D tex = hover ? panelPinkHi : primary ? panelPink : panelLight;
            float press = hover && MouseHeld() ? 1 : 0;
            Panel(x, y + press, w, h, tex);
            float ty = y + press + Mathf.Floor((h - 3 - PixelFont.Height) / 2f) + 1;
            bool light = primary || hover;
            TextC(x + w / 2f, ty, label, light ? Color.white : Ink, 1, light ? 1 : 0);
            GUI.color = old;
            if (hover && e.type == EventType.MouseDown && e.button == 0)
            {
                e.Use();
                Sfx.Play("select");
                return true;
            }
            return false;
        }

        static bool MouseHeld()
        {
            var m = UnityEngine.InputSystem.Mouse.current;
            return m != null && m.leftButton.isPressed;
        }

        Vector2 W2G(Vector3 world)
        {
            var sp = G.Cam.WorldToScreenPoint(world);
            return new Vector2(Mathf.Round(sp.x / px), Mathf.Round((Screen.height - sp.y) / px));
        }

        // ================= frame =================

        void OnGUI()
        {
            if (G == null || G.Cam == null || G.UI != this) return;
            px = Mathf.Max(1, Mathf.RoundToInt(Screen.height / 270f));
            vw = Mathf.Floor(Screen.width / (float)px);
            vh = Mathf.Floor(Screen.height / (float)px);
            EnsureTextures();

            bool playing = G.State == GameState.Playing;
            bool worldUi = playing && HudVisible && Fade < 0.5f;

            if (OpeningShade > 0f) Box(0, 0, vw + 1, vh + 1, new Color(0.13f, 0.16f, 0.29f, OpeningShade));
            if (worldUi) DrawWorldLabels();
            DrawFloaters();
            if ((worldUi || (G.InOpeningRoom && Fade < 0.5f)) && !G.Busy && !G.Paused) DrawPrompt();
            if (HudVisible && playing) DrawHud();
            if (G.Flower != null) DrawFlowerGame();
            if (G.DanceG != null) DrawDanceGame();
            if (ShowRing) DrawRing();
            if (G.Dlg.Active && Fade <= 0.5f) DrawDialogue();
            if (G.LetterOpen) DrawLetter();
            DrawNotes();
            if (TitleAlpha > 0f) DrawTitleCard();

            if (Fade > 0f) Box(0, 0, vw + 1, vh + 1, new Color(0f, 0f, 0f, Fade));
            if (!string.IsNullOrEmpty(StoryText)) DrawStory();
            if (!G.Paused && !string.IsNullOrEmpty(OpeningHint) && G.Focus == null)
                TextC(vw / 2f, vh - 20, OpeningHint, Cream, 1, 2);
            if (G.Dlg.Active && Fade > 0.5f) DrawDialogue();

            if (G.State == GameState.MainMenu) DrawMainMenu();
            else if (G.State == GameState.Completed) DrawCompleted();
            if (G.Paused) DrawPause();
        }

        // ================= world-space UI =================

        void DrawWorldLabels()
        {
            var target = G.QuestTarget();
            if (target != null && target != G.CatI && target != G.Focus && target.Available)
            {
                float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 5f) * 1.5f);
                var p = W2G(target.Pos + new Vector2(0f, target.MarkerHeight + 0.1f));
                Panel(p.x - 5, p.y - 16 + bob, 11, 15, panelGold);
                Text(p.x, p.y - 13 + bob, "!", Ink);
            }
        }

        void DrawFloaters()
        {
            foreach (var f in floats)
            {
                var p = W2G(f.Pos + new Vector3(0f, f.T * 0.9f, 0f));
                float a = 1f - Mathf.Clamp01((f.T - 0.8f) / 0.6f);
                var c = new Color(f.Col.r, f.Col.g, f.Col.b, f.Col.a * a);
                int scale = f.Size >= 13 ? 2 : 1;
                TextC(p.x, p.y - 5 * scale, f.Text, c, scale, 2);
            }
        }

        void DrawPrompt()
        {
            var f = G.Focus;
            if (f == null) return;
            var p = W2G(f.Pos + new Vector2(0f, f.MarkerHeight));
            float w = TW(f.Prompt) + 25;
            float x = Mathf.Round(p.x - w / 2f), y = p.y - 18;
            Panel(x, y, w, 16, panelLight);
            Panel(x + 3, y + 2, 11, 11, panelPink, false);
            Text(x + 6, y + 3, "E", Color.white);
            Text(x + 17, y + 3, f.Prompt, Ink);
        }

        // ================= HUD =================

        void DrawHud()
        {
            // love
            Panel(4, 4, 118, 29, panelLight);
            Icon(9, 10, Art.Heart);
            Text(23, 8, "Love", InkSoft);
            TextR(116, 8, Mathf.RoundToInt(displayLove) + "/100", Ink);
            Bar(23, 19, 93, 7, displayLove / 100f, Pink);

            // money
            string money = "$" + G.Money;
            float mw = TW(money) + 27;
            Panel(4, 36, mw, 20, panelLight);
            Icon(9, 41, Art.Coin);
            Text(21, 41, money, Ink);

            // quest
            string desc = Quests.Describe(G.Quest);
            if (!string.IsNullOrEmpty(desc))
            {
                int cur, target;
                bool prog = G.QuestProgress(out cur, out target);
                bool letterHint = G.Quest == Quest.WriteLoveLetter && !G.LetterOpen && !G.Busy;
                float qw = Mathf.Min(160f, Mathf.Floor(vw * 0.36f)), qx = vw - qw - 4;
                int lines = Lines(desc, qw - 16);
                float qh = 25 + lines * PixelFont.LineHeight + (prog ? 13 : 0) + (letterHint ? 11 : 0);
                Panel(qx, 4, qw, qh, panelLight);
                Box(qx + 8, 10, 3, 3, Pink);
                Text(qx + 14, 8, "QUEST", PinkDark);
                float y = 20;
                TextWrap(qx + 8, y, qw - 16, desc, Ink);
                y += lines * PixelFont.LineHeight + 1;
                if (prog)
                {
                    string t = "$" + Mathf.Min(cur, target) + "/$" + target;
                    float bw = qw - 22 - TW(t);
                    Bar(qx + 8, y + 1, bw, 7, cur / (float)target, Gold);
                    TextR(qx + qw - 8, y, t, Ink);
                    y += 13;
                }
                if (letterHint) Text(qx + 8, y, "Press L to write it", PinkDark);
            }
        }

        // ================= dialogue =================

        void DrawDialogue()
        {
            var d = G.Dlg;
            float w = Mathf.Min(380f, vw - 16f), h = 54f;
            float x = Mathf.Floor((vw - w) / 2f), y = vh - h - 6f;
            Panel(x, y, w, h, panelLight);
            if (!string.IsNullOrEmpty(d.Speaker))
            {
                float nw = TW(d.Speaker) + 12;
                Panel(x + 8, y - 9, nw, 15, panelPink);
                Text(x + 14, y - 6, d.Speaker, Color.white, 1, 1);
            }
            int shown = Mathf.Clamp(d.Shown, 0, d.Text.Length);
            bool narration = d.Speaker == "";
            TextWrap(x + 10, y + 11, w - 22, d.Text.Substring(0, shown), narration ? InkSoft : Ink);
            bool done = shown >= d.Text.Length;
            if (done && d.Choices == null && (int)(Time.unscaledTime * 3f) % 2 == 0)
                Icon(x + w - 17, y + h - 18, Art.Arrows[1], 1, Pink);

            if (done && d.Choices != null)
            {
                float cw = 0;
                foreach (var c in d.Choices) cw = Mathf.Max(cw, TW(c) + 16);
                cw = Mathf.Min(cw, w - 16);
                const float gap = 3;
                float cx = x + w - cw;
                float yy = y - 14;
                var heights = new float[d.Choices.Length];
                for (int i = 0; i < d.Choices.Length; i++)
                {
                    heights[i] = 5 + Lines(d.Choices[i], cw - 16) * PixelFont.LineHeight;
                    yy -= heights[i] + gap;
                }
                var e = Event.current;
                for (int i = 0; i < d.Choices.Length; i++)
                {
                    float ch = heights[i];
                    var r = R(cx, yy, cw, ch);
                    bool hover = r.Contains(e.mousePosition);
                    if (hover && e.type == EventType.MouseMove) d.Hover = i;
                    bool sel = d.Hover == i;
                    Panel(cx, yy, cw, ch, sel ? panelPink : panelLight);
                    TextWrap(cx + 8, yy + 3, cw - 16, d.Choices[i], sel ? Color.white : Ink, style: sel ? 1 : 0);
                    if (hover && e.type == EventType.MouseDown && e.button == 0 && !G.Paused)
                    {
                        d.Hover = i;
                        d.Picked = i;
                        e.Use();
                    }
                    yy += ch + gap;
                }
            }
        }

        // ================= minigames =================

        void DrawFlowerGame()
        {
            var f = G.Flower;
            float w = 200, h = 98, x = Mathf.Floor((vw - w) / 2f), y = 34;
            Panel(x, y, w, h, panelLight);
            TextC(x + w / 2f, y + 7, "Pick the flowers", Ink);
            TextC(x + w / 2f, y + 18, "Stop inside the green zone", InkSoft);

            float iw = f.Needed * 20 - 4;
            for (int i = 0; i < f.Needed; i++)
            {
                bool got = i < f.Hits;
                Icon(x + Mathf.Floor((w - iw) / 2f) + i * 20, y + 28, Art.Flowers[i % Art.Flowers.Length], 1,
                     got ? Color.white : new Color(0.3f, 0.2f, 0.35f, 0.35f));
            }

            float bx = x + 16, by = y + 52, bw = w - 32, bh = 10;
            Box(bx - 1, by - 1, bw + 2, bh + 2, Ink);
            Box(bx, by, bw, bh, Track);
            float zx = Mathf.Round(bx + f.ZoneStart * bw), zw = Mathf.Max(4f, Mathf.Round(f.ZoneWidth * bw));
            Box(zx, by, zw, bh, GoodC);
            Box(zx, by, zw, 2, Color.Lerp(GoodC, Color.white, 0.45f));
            if (f.Flash > 0f) Box(bx, by, bw, bh, new Color(f.FlashColor.r, f.FlashColor.g, f.FlashColor.b, Mathf.Min(0.7f, f.Flash * 2f)));
            float mx = Mathf.Round(bx + f.Pos * bw);
            Box(mx - 2, by - 4, 5, bh + 8, Ink);
            Box(mx - 1, by - 3, 3, bh + 6, Color.white);

            string msg = string.IsNullOrEmpty(f.Message) ? "Press SPACE" : f.Message;
            TextC(x + w / 2f, y + 70, msg, f.Flash > 0f ? f.FlashColor : InkSoft);
            TextC(x + w / 2f, y + 81, f.Hits + " / " + f.Needed, Ink);
        }

        void DrawDanceGame()
        {
            var g = G.DanceG;
            float w = 180, h = 102, x = Mathf.Floor((vw - w) / 2f), y = 30;
            Panel(x, y, w, h, panelLight);
            Text(x + 8, y + 7, "Dance!", Ink);
            TextR(x + w - 8, y + 7, Mathf.Min(g.Index + 1, g.Total) + "/" + g.Total, InkSoft);

            if (g.Countdown != null)
            {
                TextC(x + w / 2f, y + 32, g.Countdown, Pink, 4, 1);
            }
            else
            {
                if (g.Arrow >= 0)
                {
                    float ax = x + Mathf.Floor(w / 2f) - 21, ay = y + 21;
                    Panel(ax, ay, 43, 43, g.ShowingResult ? panelDark : panelPink);
                    Icon(ax + 5, ay + 4, Art.Arrows[g.Arrow], 3, g.ShowingResult ? g.ResultColor : Color.white);
                    if (!g.ShowingResult)
                    {
                        float frac = Mathf.Clamp01(g.TimeLeft / g.Window);
                        Bar(x + w / 2f - 50, y + 70, 100, 6, frac, frac > 0.35f ? GoodC : BadC);
                    }
                }
                Color fc = g.ShowingResult ? g.ResultColor : Ink;
                TextC(x + w / 2f, y + 80, g.Feedback, fc);
            }
            TextC(x + w / 2f, y + h - 13, "Arrow keys", InkSoft);
        }

        void DrawRing()
        {
            float w = 56, h = 56, x = Mathf.Floor((vw - w) / 2f), y = 40;
            Panel(x, y, w, h, panelLight);
            float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 3f) * 1.5f);
            Icon(x + 10, y + 9 + bob, Art.Ring, 4);
            bool tw = (int)(Time.unscaledTime * 3f) % 2 == 0;
            Icon(x + 5, y + 5, Art.Sparkle, 1, new Color(1f, 1f, 1f, tw ? 1f : 0.3f));
            Icon(x + w - 10, y + h - 14, Art.Sparkle, 1, new Color(1f, 1f, 1f, tw ? 0.3f : 1f));
        }

        // ================= letter (custom pixel text input) =================

        const int LetterTextWidth = 236;
        const int LetterMaxLines = 9;

        void HandleLetterInput()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown) return;
            string t = G.LetterDraft ?? "";
            bool used = false;
            if (e.keyCode == KeyCode.Backspace)
            {
                if (t.Length > 0) t = t.Substring(0, t.Length - 1);
                used = true;
            }
            else if ((e.control || e.command) && e.keyCode == KeyCode.V)
            {
                foreach (char c in GUIUtility.systemCopyBuffer ?? "") t = TryAdd(t, c);
                used = true;
            }
            else if (e.character != '\0' && !e.control && !e.command)
            {
                char c = e.character == '\r' ? '\n' : e.character;
                t = TryAdd(t, c);
                used = true;
            }
            if (used)
            {
                G.LetterDraft = t;
                caretTimer = 0f;
                e.Use();
            }
        }

        string TryAdd(string t, char c)
        {
            if (t.Length >= Tuning.LetterMaxChars) return t;
            if (c == '\t' || (c < ' ' && c != '\n')) return t;
            string n = t + c;
            if (PixelFont.Wrap(n, LetterTextWidth).Count > LetterMaxLines) return t;
            return n;
        }

        void DrawLetter()
        {
            float w = 260, h = 206;
            float x = Mathf.Floor((vw - w) / 2f), y = Mathf.Max(4f, Mathf.Floor((vh - h) / 2f) - 6f);
            Box(0, 0, vw + 1, vh + 1, new Color(0.05f, 0.02f, 0.08f, 0.45f));
            Panel(x, y, w, h, panelPaper);
            Text(x + 12, y + 9, "Dear Clara...", Ink, 2);
            Icon(x + w - 21, y + 12, Art.Heart);

            float tx = x + 12, ty = y + 34;
            for (int i = 0; i < LetterMaxLines; i++) Box(tx, ty + i * PixelFont.LineHeight + 9, LetterTextWidth, 1, Art.Hex("#efe0c6"));

            bool enabled = !G.Paused;
            if (enabled) HandleLetterInput();

            string draft = G.LetterDraft ?? "";
            var lines = PixelFont.Wrap(draft, LetterTextWidth);
            for (int i = 0; i < lines.Count; i++) Text(tx, ty + i * PixelFont.LineHeight, lines[i], Ink);
            if (enabled && (int)(caretTimer * 2f) % 2 == 0)
            {
                int li = Mathf.Max(0, lines.Count - 1);
                float cx = tx + (lines.Count > 0 ? TW(lines[li]) + 1 : 0);
                Box(cx, ty + li * PixelFont.LineHeight, 1, PixelFont.Height - 2, PinkDark);
            }

            float by = y + h - 46;
            Text(x + 12, by, draft.Length + "/" + Tuning.LetterMaxChars, InkSoft);
            TextR(x + w - 12, by, "With love, me", Ink);
            bool ok = !string.IsNullOrWhiteSpace(draft);
            if (Button(x + w / 2f - 50, y + h - 32, 100, 20, "Send ♥", true, ok && enabled)) G.SubmitLetter();
            if (!ok) TextC(x + w / 2f, by, "Write something", PinkDark);
        }

        // ================= banners =================

        void DrawNotes()
        {
            if (notes.Count == 0) return;
            var n = notes[0];
            float life = n.Big ? 3.2f : 2.6f;
            if (n.T < 0.04f || life - n.T < 0.04f) return;
            float slide = n.T < 0.12f ? -4f : 0f;
            if (n.Big)
            {
                int scale = TW(n.Text, 2) + 50 < vw ? 2 : 1;
                float w = TW(n.Text, scale) + 44, h = 13 + 9 * scale;
                float x = Mathf.Floor((vw - w) / 2f), y = 62 + slide;
                Panel(x, y, w, h, panelPink);
                float iy = y + Mathf.Floor((h - 3 - 8) / 2f);
                Icon(x + 8, iy, Art.Heart);
                Icon(x + w - 17, iy, Art.Heart);
                TextC(x + w / 2f, y + 5, n.Text, Color.white, scale, 1);
            }
            else
            {
                float w = Mathf.Max(120f, TW(n.Text) + 20), h = 31;
                float x = Mathf.Floor((vw - w) / 2f), y = 36 + slide;
                Panel(x, y, w, h, panelLight);
                TextC(x + w / 2f, y + 5, n.Title.ToUpper(), PinkDark);
                TextC(x + w / 2f, y + 16, n.Text, Ink);
            }
        }

        void DrawTitleCard()
        {
            const string subtitle = "IF YOU MARRY";
            string title = GameTitle.ToUpperInvariant();
            float top = Mathf.Floor(vh * 0.12f);
            int scale = TW(title, 2) <= vw - 12 ? 2 : 1;
            var accent = PinkLight;
            accent.a = TitleAlpha;
            TextC(vw / 2f, top, title, new Color(1f, 1f, 1f, TitleAlpha), scale, 2);
            TextC(vw / 2f, top + 12 * scale, subtitle, accent, scale + 1, 2);
        }

        void DrawStory()
        {
            if (StoryAlpha <= 0f) return;
            float opacity = Mathf.SmoothStep(0f, 1f, StoryAlpha);
            var c = new Color(1f, 0.96f, 0.9f, opacity);
            float width = vw - 60;
            int scale = width < 140f ? 1 : 2;
            int lines = Lines(StoryText, width, scale);
            float y = Mathf.Floor((vh - lines * PixelFont.LineHeight * scale) / 2f);
            TextWrap(30, y, width, StoryText, c, scale, true);
            if (StoryHint)
            {
                const string label = "Continue";
                float kx = vw - 16 - TW(label) - 44;
                float kw = KeyCap(kx, vh - 24, "Space");
                Text(kx + kw + 4, vh - 22, label, Cream);
            }
        }

        // ================= menus =================

        const string GameTitle = "Everything's Gonna Be Okay";

        void DrawTitle(float y, int scale = 2)
        {
            const string subtitle = "If You Marry";
            TextC(vw / 2f, y, GameTitle, Color.white, scale, 2);
            float tw = TW(subtitle, scale + 1);
            TextC(vw / 2f, y + 12 * scale, subtitle, Pink, scale + 1, 2);
            if (tw + 52 <= vw)
            {
                Icon(Mathf.Floor(vw / 2f - tw / 2f) - 26, y + 12 * scale + 6, Art.Heart, 2);
                Icon(Mathf.Floor(vw / 2f + tw / 2f) + 8, y + 12 * scale + 6, Art.Heart, 2);
            }
        }

        void DrawMainMenu()
        {
            Box(0, 0, vw + 1, vh + 1, new Color(0.1f, 0.05f, 0.14f, 0.4f));
            float top = Mathf.Floor(vh * 0.16f);
            if (menuLogo != null)
            {
                float width = Mathf.Min(416f, vw - 24f);
                float height = width * menuLogo.height / menuLogo.width;
                GUI.DrawTexture(R((vw - width) / 2f, top + (60f - height) / 2f, width, height), menuLogo, ScaleMode.ScaleToFit);
            }
            float bw = 120, bx = Mathf.Floor((vw - bw) / 2f);
            if (!ShowControls)
            {
                float y = top + 76;
                if (Button(bx, y, bw, 22, "Play", true)) G.StartGame();
                y += 28;
                if (Button(bx, y, bw, 20, "Controls", false)) ShowControls = true;
                y += 26;
                if (Application.platform != RuntimePlatform.WebGLPlayer && Button(bx, y, bw, 20, "Quit", false)) Application.Quit();
            }
            else DrawControls(top + 64);
        }

        void DrawControls(float y)
        {
            float w = 190, h = 122, x = Mathf.Floor((vw - w) / 2f);
            Panel(x, y, w, h, panelLight);
            TextC(x + w / 2f, y + 7, "Controls", PinkDark);
            string[,] rows =
            {
                { "WASD", "Move" }, { "E", "Talk / use" }, { "Space", "Confirm" },
                { "Arrows", "Dance" }, { "1-3", "Choices" }, { "Esc", "Pause" }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float yy = y + 19 + i * 13;
                KeyCap(x + 12, yy, rows[i, 0]);
                Text(x + 82, yy + 2, rows[i, 1], Ink);
            }
            if (Button(x + w / 2f - 40, y + h - 24, 80, 18, "Back", false)) ShowControls = false;
        }

        void DrawPause()
        {
            Box(0, 0, vw + 1, vh + 1, new Color(0.06f, 0.03f, 0.1f, 0.6f));
            float w = 150, h = 158, x = Mathf.Floor((vw - w) / 2f), y = Mathf.Floor((vh - h) / 2f);
            Panel(x, y, w, h, panelLight);
            TextC(x + w / 2f, y + 9, "Paused", Ink, 2);
            float bx = x + 20, bw = w - 40;
            if (Button(bx, y + 34, bw, 20, "Resume", true)) G.SetPaused(false);
            if (Button(bx, y + 59, bw, 20, "Restart", false)) G.RequestRestart(true);
            if (Button(bx, y + 84, bw, 20, "Main menu", false)) G.RequestRestart(false);

            Text(x + 14, y + 112, "Volume", InkSoft);
            TextR(x + w - 14, y + 112, Mathf.RoundToInt(AudioListener.volume * 100f) + "%", Ink);
            float sx = x + 14, sy = y + 126, sw = w - 28;
            Bar(sx, sy, sw, 7, AudioListener.volume, Pink);
            float kx = Mathf.Round(sx + (sw - 7) * AudioListener.volume);
            Panel(kx, sy - 3, 7, 13, panelPink, false);
            var e = Event.current;
            var r = R(sx - 4, sy - 6, sw + 8, 19);
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && r.Contains(e.mousePosition))
            {
                AudioListener.volume = Mathf.Clamp01((e.mousePosition.x / px - sx) / sw);
                e.Use();
            }
            TextC(x + w / 2f, y + h - 15, "Esc to resume", InkSoft);
        }

        void DrawCompleted()
        {
            const string heading = "Congratulations!", message = "You and Clara got married. Everything really is going to be okay.", caption = "Clara framed your letter";
            float w = Mathf.Min(260f, vw - 16f), x = Mathf.Floor((vw - w) / 2f);
            string letter = G.LetterText?.Replace('\n', ' ') ?? "";
            if (letter.Length > 90) letter = letter.Substring(0, 87) + "...";
            int messageHeight = Lines(message, w - 24) * PixelFont.LineHeight;
            int captionHeight = Lines(caption, w - 34) * PixelFont.LineHeight;
            int letterHeight = letter.Length == 0 ? 0 : 14 + captionHeight + Lines("\"" + letter + "\"", w - 34) * PixelFont.LineHeight;
            float h = 70 + messageHeight + letterHeight;
            int titleScale = TW(GameTitle, 2) <= vw - 12 ? 2 : 1;
            float titleHeight = titleScale == 2 ? 62 : 40;
            float top = Mathf.Max(4f, Mathf.Floor((vh - titleHeight - h) / 2f));
            float y = top + titleHeight;
            DrawTitle(top, titleScale);
            Panel(x, y, w, h, panelLight);
            int headingScale = TW(heading, 2) <= w - 16 ? 2 : 1;
            TextC(vw / 2f, y + 8, heading, PinkDark, headingScale);
            TextWrap(x + 12, y + 30, w - 24, message, Ink, 1, true);
            if (letterHeight > 0)
            {
                float qy = y + 32 + messageHeight;
                Panel(x + 10, qy, w - 20, letterHeight, panelPaper, false);
                TextWrap(x + 17, qy + 5, w - 34, caption, PinkDark);
                TextWrap(x + 17, qy + 7 + captionHeight, w - 34, "\"" + letter + "\"", Ink);
            }
            float bw = Mathf.Min(100f, (w - 20f) / 2f);
            if (Button(vw / 2f - bw - 4, y + h - 28, bw, 20, "Play again", true)) G.RequestRestart(true);
            if (Button(vw / 2f + 4, y + h - 28, bw, 20, "Main menu", false)) G.RequestRestart(false);
        }
    }
}
