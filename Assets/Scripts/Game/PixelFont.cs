using System.Collections.Generic;
using UnityEngine;

namespace LoversGame
{
    // Small hand-drawn bitmap font (9px tall cell: 7px caps, 2px descenders), built into one texture.
    // Spec format: "row:pixels|pixels|..." where row is the first row the glyph starts on.
    public static class PixelFont
    {
        public const int Height = 9;
        public const int LineHeight = 11;

        public struct Glyph { public int W; public Rect Uv; public bool Empty; }

        static Texture2D tex;
        static Dictionary<char, Glyph> map;

        static readonly Dictionary<char, string> Specs = new Dictionary<char, string>
        {
            { ' ', "0:..." },
            { 'A', "0:.###.|#...#|#...#|#####|#...#|#...#|#...#" },
            { 'B', "0:####.|#...#|#...#|####.|#...#|#...#|####." },
            { 'C', "0:.###.|#...#|#....|#....|#....|#...#|.###." },
            { 'D', "0:####.|#...#|#...#|#...#|#...#|#...#|####." },
            { 'E', "0:#####|#....|#....|####.|#....|#....|#####" },
            { 'F', "0:#####|#....|#....|####.|#....|#....|#...." },
            { 'G', "0:.###.|#...#|#....|#.###|#...#|#...#|.###." },
            { 'H', "0:#...#|#...#|#...#|#####|#...#|#...#|#...#" },
            { 'I', "0:###|.#.|.#.|.#.|.#.|.#.|###" },
            { 'J', "0:...#|...#|...#|...#|#..#|#..#|.##." },
            { 'K', "0:#...#|#..#.|#.#..|##...|#.#..|#..#.|#...#" },
            { 'L', "0:#...|#...|#...|#...|#...|#...|####" },
            { 'M', "0:#...#|##.##|#.#.#|#.#.#|#...#|#...#|#...#" },
            { 'N', "0:#...#|##..#|#.#.#|#..##|#...#|#...#|#...#" },
            { 'O', "0:.###.|#...#|#...#|#...#|#...#|#...#|.###." },
            { 'P', "0:####.|#...#|#...#|####.|#....|#....|#...." },
            { 'Q', "0:.###.|#...#|#...#|#...#|#.#.#|#..#.|.##.#" },
            { 'R', "0:####.|#...#|#...#|####.|#.#..|#..#.|#...#" },
            { 'S', "0:.####|#....|#....|.###.|....#|....#|####." },
            { 'T', "0:#####|..#..|..#..|..#..|..#..|..#..|..#.." },
            { 'U', "0:#...#|#...#|#...#|#...#|#...#|#...#|.###." },
            { 'V', "0:#...#|#...#|#...#|#...#|#...#|.#.#.|..#.." },
            { 'W', "0:#...#|#...#|#...#|#.#.#|#.#.#|#.#.#|.#.#." },
            { 'X', "0:#...#|#...#|.#.#.|..#..|.#.#.|#...#|#...#" },
            { 'Y', "0:#...#|#...#|.#.#.|..#..|..#..|..#..|..#.." },
            { 'Z', "0:#####|....#|...#.|..#..|.#...|#....|#####" },

            { 'a', "2:.##.|...#|.###|#..#|.###" },
            { 'b', "0:#...|#...|###.|#..#|#..#|#..#|###." },
            { 'c', "2:.###|#...|#...|#...|.###" },
            { 'd', "0:...#|...#|.###|#..#|#..#|#..#|.###" },
            { 'e', "2:.##.|#..#|####|#...|.###" },
            { 'f', "0:..##|.#..|####|.#..|.#..|.#..|.#.." },
            { 'g', "2:.###|#..#|#..#|#..#|.###|...#|.##." },
            { 'h', "0:#...|#...|###.|#..#|#..#|#..#|#..#" },
            { 'i', "0:#|.|#|#|#|#|#" },
            { 'j', "0:..#|...|..#|..#|..#|..#|..#|..#|##." },
            { 'k', "0:#...|#...|#..#|#.#.|##..|#.#.|#..#" },
            { 'l', "0:#.|#.|#.|#.|#.|#.|.#" },
            { 'm', "2:####.|#.#.#|#.#.#|#.#.#|#.#.#" },
            { 'n', "2:###.|#..#|#..#|#..#|#..#" },
            { 'o', "2:.##.|#..#|#..#|#..#|.##." },
            { 'p', "2:###.|#..#|#..#|#..#|###.|#...|#..." },
            { 'q', "2:.###|#..#|#..#|#..#|.###|...#|...#" },
            { 'r', "2:#.##|##..|#...|#...|#..." },
            { 's', "2:.###|#...|.##.|...#|###." },
            { 't', "0:.#.|.#.|###|.#.|.#.|.#.|..#" },
            { 'u', "2:#..#|#..#|#..#|#..#|.###" },
            { 'v', "2:#...#|#...#|.#.#.|.#.#.|..#.." },
            { 'w', "2:#...#|#.#.#|#.#.#|#.#.#|.#.#." },
            { 'x', "2:#..#|#..#|.##.|#..#|#..#" },
            { 'y', "2:#..#|#..#|#..#|#..#|.###|...#|.##." },
            { 'z', "2:####|...#|.##.|#...|####" },

            { '0', "0:.###.|#...#|#..##|#.#.#|##..#|#...#|.###." },
            { '1', "0:.#.|##.|.#.|.#.|.#.|.#.|###" },
            { '2', "0:.###.|#...#|....#|...#.|..#..|.#...|#####" },
            { '3', "0:####.|....#|....#|.###.|....#|....#|####." },
            { '4', "0:#...#|#...#|#...#|#####|....#|....#|....#" },
            { '5', "0:#####|#....|#....|####.|....#|....#|####." },
            { '6', "0:.###.|#....|#....|####.|#...#|#...#|.###." },
            { '7', "0:#####|....#|...#.|..#..|..#..|..#..|..#.." },
            { '8', "0:.###.|#...#|#...#|.###.|#...#|#...#|.###." },
            { '9', "0:.###.|#...#|#...#|.####|....#|....#|.###." },

            { '.', "6:#" },
            { ',', "6:.#|#." },
            { '!', "0:#|#|#|#|#|.|#" },
            { '?', "0:.###.|#...#|....#|...#.|..#..|.....|..#.." },
            { '\'', "0:#|#" },
            { '"', "0:#.#|#.#" },
            { ':', "3:#|.|.|#" },
            { ';', "3:.#|..|..|.#|#." },
            { '-', "3:###" },
            { '+', "2:.#.|###|.#." },
            { '=', "2:###|...|###" },
            { '/', "0:..#|..#|.#.|.#.|.#.|#..|#.." },
            { '\\', "0:#..|#..|.#.|.#.|.#.|..#|..#" },
            { '(', "0:.#|#.|#.|#.|#.|#.|.#" },
            { ')', "0:#.|.#|.#|.#|.#|.#|#." },
            { '[', "0:##|#.|#.|#.|#.|#.|##" },
            { ']', "0:##|.#|.#|.#|.#|.#|##" },
            { '{', "0:.##|.#.|.#.|#..|.#.|.#.|.##" },
            { '}', "0:##.|.#.|.#.|..#|.#.|.#.|##." },
            { '|', "0:#|#|#|#|#|#|#" },
            { '*', "1:#.#|.#.|#.#" },
            { '$', "0:..#..|.####|#.#..|.###.|..#.#|####.|..#.." },
            { '%', "0:##..#|##.#.|...#.|..#..|.#...|.#.##|#..##" },
            { '&', "0:.##..|#..#.|#.#..|.#...|#.#.#|#..#.|.##.#" },
            { '#', "0:.#.#.|#####|.#.#.|.#.#.|#####|.#.#." },
            { '@', "0:.###.|#...#|#.###|#.#.#|#.###|#....|.###." },
            { '_', "7:####" },
            { '<', "1:..#|.#.|#..|.#.|..#" },
            { '>', "1:#..|.#.|..#|.#.|#.." },
            { '^', "0:.#.|#.#" },
            { '`', "0:#.|.#" },
            { '~', "2:.#...|#.#.#|...#." },
            { '♥', "1:.#.#.|#####|#####|.###.|..#.." },
            { '·', "3:#" },
        };

        public static Texture2D Tex { get { Init(); return tex; } }

        static void Init()
        {
            if (tex != null) return;
            map = new Dictionary<char, Glyph>();
            var parsed = new List<KeyValuePair<char, string[]>>();
            var offsets = new Dictionary<char, int>();
            int total = 0;
            foreach (var kv in Specs)
            {
                int off = kv.Value[0] - '0';
                var rows = kv.Value.Substring(2).Split('|');
                parsed.Add(new KeyValuePair<char, string[]>(kv.Key, rows));
                offsets[kv.Key] = off;
                int w = 0;
                foreach (var r in rows) w = Mathf.Max(w, r.Length);
                total += w + 1;
            }

            tex = new Texture2D(total, Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[total * Height];
            int x0 = 0;
            foreach (var kv in parsed)
            {
                int w = 0;
                foreach (var r in kv.Value) w = Mathf.Max(w, r.Length);
                bool empty = true;
                for (int r = 0; r < kv.Value.Length; r++)
                {
                    int row = offsets[kv.Key] + r;
                    if (row >= Height) break;
                    for (int c = 0; c < kv.Value[r].Length; c++)
                        if (kv.Value[r][c] == '#')
                        {
                            px[(Height - 1 - row) * total + x0 + c] = new Color32(255, 255, 255, 255);
                            empty = false;
                        }
                }
                map[kv.Key] = new Glyph { W = w, Empty = empty, Uv = new Rect(x0 / (float)total, 0f, w / (float)total, 1f) };
                x0 += w + 1;
            }
            tex.SetPixels32(px);
            tex.Apply();
        }

        // Fold characters the font doesn't have onto ones it does (keeps the original text intact).
        public static char Fold(char c)
        {
            Init();
            if (map.ContainsKey(c)) return c;
            switch (c)
            {
                case 'ç': case 'ć': return 'c';
                case 'Ç': case 'Ć': return 'C';
                case 'ğ': return 'g';
                case 'Ğ': return 'G';
                case 'ı': case 'í': case 'ì': case 'î': case 'ï': return 'i';
                case 'İ': case 'Í': case 'Ì': case 'Î': case 'Ï': return 'I';
                case 'ö': case 'ó': case 'ò': case 'ô': case 'õ': case 'ø': return 'o';
                case 'Ö': case 'Ó': case 'Ò': case 'Ô': case 'Õ': case 'Ø': return 'O';
                case 'ş': case 'š': case 'ß': return 's';
                case 'Ş': case 'Š': return 'S';
                case 'ü': case 'ú': case 'ù': case 'û': return 'u';
                case 'Ü': case 'Ú': case 'Ù': case 'Û': return 'U';
                case 'ə': case 'é': case 'è': case 'ê': case 'ë': return 'e';
                case 'Ə': case 'É': case 'È': case 'Ê': case 'Ë': return 'E';
                case 'á': case 'à': case 'â': case 'ä': case 'ã': case 'å': return 'a';
                case 'Á': case 'À': case 'Â': case 'Ä': case 'Ã': case 'Å': return 'A';
                case 'ñ': return 'n';
                case 'Ñ': return 'N';
                case 'ž': return 'z';
                case 'Ž': return 'Z';
                case '‘': case '’': return '\'';
                case '“': case '”': return '"';
                case '–': case '—': return '-';
                case '…': return '.';
                case '\t': return ' ';
                default: return '?';
            }
        }

        public static Glyph Get(char c)
        {
            Init();
            return map[Fold(c)];
        }

        public static int Width(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int w = 0;
            foreach (char c in s) w += Get(c).W + 1;
            return w - 1;
        }

        // Greedy word wrap; honours '\n'. Very long words are split.
        public static List<string> Wrap(string text, int maxWidth)
        {
            var lines = new List<string>();
            if (text == null) return lines;
            foreach (var para in text.Split('\n'))
            {
                string line = "";
                foreach (var word in para.Split(' '))
                {
                    string w = word;
                    string candidate = line.Length == 0 ? w : line + " " + w;
                    if (Width(candidate) <= maxWidth) { line = candidate; continue; }
                    if (line.Length > 0) { lines.Add(line); line = ""; }
                    while (Width(w) > maxWidth && w.Length > 1)
                    {
                        int n = w.Length - 1;
                        while (n > 1 && Width(w.Substring(0, n)) > maxWidth) n--;
                        lines.Add(w.Substring(0, n));
                        w = w.Substring(n);
                    }
                    line = w;
                }
                lines.Add(line);
            }
            return lines;
        }
    }
}
