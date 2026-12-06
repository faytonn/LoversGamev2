using UnityEngine;

namespace LoversGame
{
    public enum HairStyle { Short, Long, Bun, Spiky }

    // What a pixel person looks like. People.Build turns it into a 4-direction sprite set.
    public class Look
    {
        public Color32 Skin = Art.Hex("#f2c4a0");
        public Color32 Hair = Art.Hex("#6b4226");
        public Color32 Shirt = Art.Hex("#5b8fd9");
        public Color32 Pants = Art.Hex("#4a4e7a");
        public Color32 Shoes = Art.Hex("#4a3030");
        public HairStyle Style = HairStyle.Short;
        public bool Dress;
        public bool Apron;
        public Color32 ApronColor = Art.Hex("#ffffff");
        public bool StrawHat;
        public bool Bow;
        public Color32 BowColor = Art.Hex("#ff6f9a");
        public bool Mustache;
    }

    // Draws small top-down pixel people: 16x22 frames, [direction, frame].
    // Directions: 0 down, 1 up, 2 left, 3 right. Frames: 0-1 idle (breathing), 2-3 walk.
    public static class People
    {
        const int W = 16, H = 22;
        static readonly Color32 Outline = new Color32(43, 29, 46, 255);
        static readonly Color32 Eye = new Color32(43, 29, 46, 255);
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        public static Sprite[,] Build(Look l)
        {
            var res = new Sprite[4, 4];
            for (int d = 0; d < 4; d++)
                for (int f = 0; f < 4; f++)
                    res[d, f] = Frame(l, d, f);
            return res;
        }

        public static Sprite BuildSeated(Look look) => Frame(look, 0, 0, seated: true);

        public static Sprite BuildResting(Look look, bool awake)
        {
            var pose = new PixelCanvas(16, 24);

            // Head on the pillow, with the blanket pulled up to the shoulders.
            pose.Fill(4, 15, 8, 8, Outline);
            pose.Fill(3, 17, 10, 4, Outline);
            pose.Fill(4, 16, 8, 6, look.Skin);
            pose.Fill(4, 20, 8, 2, look.Hair);
            pose.Fill(5, 22, 6, 1, look.Hair);
            pose.Fill(4, 19, 3, 1, look.Hair);
            pose.Set(11, 19, look.Hair);
            pose.Fill(5, 21, 3, 1, Light(look.Hair));
            pose.Set(4, 17, Blush(look.Skin));
            pose.Set(11, 17, Blush(look.Skin));
            pose.Fill(5, 18, awake ? 1 : 2, 1, Eye);
            pose.Fill(awake ? 10 : 9, 18, awake ? 1 : 2, 1, Eye);
            pose.Fill(7, 14, 2, 2, look.Skin);

            pose.Fill(3, 0, 10, 15, Art.Hex("#ab727d"));
            pose.Fill(2, 2, 12, 12, Art.Hex("#b77d87"));
            pose.Fill(3, 3, 10, 11, Art.Hex("#d59ba0"));
            pose.Fill(4, 13, 9, 2, Art.Hex("#e9b5b3"));
            pose.Fill(5, 1, 1, 9, Art.Hex("#c9878d"));
            pose.Fill(10, 5, 1, 7, Art.Hex("#c9878d"));

            return pose.ToSprite(0.5f, 0f);
        }

        static Color32 Shade(Color32 c, float k = 0.78f)
        {
            return new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), c.a);
        }

        static Color32 Light(Color32 c)
        {
            return new Color32((byte)Mathf.Min(255, c.r + 28), (byte)Mathf.Min(255, c.g + 24), (byte)Mathf.Min(255, c.b + 20), c.a);
        }

        static Color32 Blush(Color32 skin)
        {
            return new Color32((byte)Mathf.Min(255, skin.r + 10), (byte)(skin.g * 0.78f), (byte)(skin.b * 0.8f), 255);
        }

        static Sprite Frame(Look l, int dir, int frame, bool seated = false)
        {
            var g = new Color32[W * H];
            // Top-left coordinates, shifted down 1 row so the outline fits above hats/buns.
            System.Action<int, int, Color32> P = (x, y, c) =>
            {
                y += 1;
                if (x < 0 || x >= W || y < 0 || y >= H) return;
                g[(H - 1 - y) * W + x] = c;
            };
            System.Action<int, int, int, int, Color32> Rect = (x, y, w, h, c) =>
            {
                for (int j = y; j < y + h; j++)
                    for (int i = x; i < x + w; i++)
                        P(i, j, c);
            };

            bool side = dir >= 2, up = dir == 1;
            int bob = frame == 1 ? 1 : 0;
            int walk = frame == 2 ? 1 : frame == 3 ? -1 : 0;
            Color32 shirtD = Shade(l.Shirt), pantsD = Shade(l.Pants), hairD = Shade(l.Hair, 0.7f);
            Color32 legColor = l.Dress ? l.Skin : l.Pants;
            Color32 legShade = l.Dress ? Shade(l.Skin) : pantsD;

            // ---------- legs ----------
            if (seated)
            {
                Rect(4, 17, 3, 2, legColor); Rect(9, 17, 3, 2, legColor);
                Rect(4, 19, 3, 1, l.Shoes); Rect(9, 19, 3, 1, l.Shoes);
            }
            else if (!side)
            {
                int lShoe = walk == -1 ? 17 : 18;
                int rShoe = walk == 1 ? 17 : 18;
                Rect(5, 15, 3, lShoe - 15, legColor); Rect(7, 15, 1, lShoe - 15, legShade); Rect(5, lShoe, 3, 1, l.Shoes);
                Rect(8, 15, 3, rShoe - 15, legColor); Rect(10, 15, 1, rShoe - 15, legShade); Rect(8, rShoe, 3, 1, l.Shoes);
            }
            else if (walk == 1)
            {
                Rect(5, 15, 2, 3, legShade); Rect(4, 18, 3, 1, l.Shoes);
                Rect(9, 15, 2, 3, legColor); Rect(9, 18, 3, 1, l.Shoes);
            }
            else if (walk == -1)
            {
                Rect(7, 15, 2, 3, legColor); Rect(7, 18, 3, 1, l.Shoes);
                Rect(6, 15, 1, 2, legShade); Rect(5, 17, 2, 1, Shade(l.Shoes));
            }
            else
            {
                Rect(6, 15, 2, 3, legShade); Rect(6, 18, 3, 1, Shade(l.Shoes));
                Rect(8, 15, 2, 3, legColor); Rect(8, 18, 3, 1, l.Shoes);
            }

            // ---------- body ----------
            int b = seated ? 3 : bob;
            if (!side)
            {
                Rect(4, 10 + b, 8, 5, l.Shirt);
                Rect(4, 14 + b, 8, 1, shirtD);
                if (l.Dress)
                {
                    int hem = seated ? 16 : 15;
                    Rect(3, hem, 10, 2, l.Shirt); Rect(3, hem + 1, 10, 1, shirtD);
                }
                // arms swing opposite to legs
                int lHand = 14 + b - (walk == 1 ? 1 : 0);
                int rHand = 14 + b - (walk == -1 ? 1 : 0);
                Rect(3, 10 + b, 1, lHand - 10 - b, shirtD); P(3, lHand, l.Skin);
                Rect(12, 10 + b, 1, rHand - 10 - b, shirtD); P(12, rHand, l.Skin);
                if (l.Apron && !up)
                {
                    Rect(5, 11 + b, 6, 4, l.ApronColor);
                    if (l.Dress) Rect(4, 15, 8, 1, l.ApronColor);
                    P(5, 10 + b, l.ApronColor); P(10, 10 + b, l.ApronColor);
                }
                if (l.Apron && up) { P(7, 12 + b, l.ApronColor); P(8, 12 + b, l.ApronColor); }
            }
            else
            {
                Rect(5, 10 + b, 6, 5, l.Shirt);
                Rect(5, 14 + b, 6, 1, shirtD);
                if (l.Dress) { Rect(4, 15, 8, 2, l.Shirt); Rect(4, 16, 8, 1, shirtD); }
                if (l.Apron) { Rect(9, 11 + b, 2, 4, l.ApronColor); if (l.Dress) Rect(9, 15, 3, 1, l.ApronColor); }
                if (walk == 1) { Rect(9, 11 + b, 2, 2, shirtD); P(11, 13 + b, l.Skin); }
                else if (walk == -1) { Rect(5, 11 + b, 2, 2, shirtD); P(4, 13 + b, l.Skin); }
                else { Rect(7, 10 + b, 2, 4, shirtD); Rect(7, 14 + b, 2, 1, l.Skin); }
            }

            // ---------- head ----------
            if (!side)
            {
                Rect(4, 2 + b, 8, 8, l.Skin);
                P(4, 2 + b, Clear); P(11, 2 + b, Clear); P(4, 9 + b, Clear); P(11, 9 + b, Clear);
                if (!up)
                {
                    P(6, 6 + b, Eye); P(6, 7 + b, Eye); P(9, 6 + b, Eye); P(9, 7 + b, Eye);
                    P(5, 8 + b, Blush(l.Skin)); P(10, 8 + b, Blush(l.Skin));
                    if (l.Mustache) Rect(6, 8 + b, 4, 1, hairD);
                }
            }
            else
            {
                Rect(5, 2 + b, 7, 8, l.Skin);
                P(5, 2 + b, Clear); P(11, 2 + b, Clear); P(5, 9 + b, Clear); P(11, 9 + b, Clear);
                P(12, 6 + b, l.Skin);
                P(10, 6 + b, Eye); P(10, 7 + b, Eye);
                P(10, 8 + b, Blush(l.Skin));
                if (l.Mustache) Rect(10, 8 + b, 2, 1, hairD);
            }

            // ---------- hair ----------
            if (!side && !up)
            {
                Rect(5, 1 + b, 6, 1, l.Hair);
                Rect(4, 2 + b, 8, 2, l.Hair);
                P(4, 4 + b, l.Hair); P(5, 4 + b, l.Hair); P(7, 4 + b, l.Hair); P(8, 4 + b, l.Hair); P(10, 4 + b, l.Hair); P(11, 4 + b, l.Hair);
                Rect(4, 5 + b, 1, 2, l.Hair); Rect(11, 5 + b, 1, 2, l.Hair);
                Rect(5, 2 + b, 2, 1, Light(l.Hair));
                if (l.Style == HairStyle.Long) { Rect(3, 4 + b, 2, 8, l.Hair); Rect(11, 4 + b, 2, 8, l.Hair); Rect(3, 11 + b, 2, 1, hairD); Rect(11, 11 + b, 2, 1, hairD); }
            }
            else if (up)
            {
                Rect(5, 1 + b, 6, 1, l.Hair);
                Rect(4, 2 + b, 8, 8, l.Hair);
                P(4, 9 + b, Clear); P(11, 9 + b, Clear);
                Rect(4, 8 + b, 8, 1, hairD);
                if (l.Style == HairStyle.Long) { Rect(4, 9 + b, 8, 4, l.Hair); Rect(4, 12 + b, 8, 1, hairD); }
            }
            else
            {
                Rect(6, 1 + b, 5, 1, l.Hair);
                Rect(5, 2 + b, 7, 2, l.Hair);
                Rect(5, 4 + b, 3, 1, l.Hair); P(11, 4 + b, l.Hair);
                Rect(5, 5 + b, 2, 3, l.Hair);
                if (l.Style == HairStyle.Long) { Rect(4, 4 + b, 3, 8, l.Hair); Rect(4, 11 + b, 3, 1, hairD); }
            }
            if (l.Style == HairStyle.Bun)
            {
                if (side) { Rect(3, 2 + b, 3, 3, l.Hair); P(3, 4 + b, hairD); }
                else { Rect(6, 0 + b, 4, 2, l.Hair); Rect(6, 1 + b, 4, 1, hairD); }
            }
            if (l.Style == HairStyle.Spiky)
            {
                if (side) { P(6, 0 + b, l.Hair); P(8, 0 + b, l.Hair); P(10, 0 + b, l.Hair); }
                else { P(5, 0 + b, l.Hair); P(7, 0 + b, l.Hair); P(9, 0 + b, l.Hair); P(11, 1 + b, l.Hair); }
            }

            // ---------- accessories ----------
            if (l.StrawHat)
            {
                var straw = Art.Hex("#f2cf6b");
                var strawD = Art.Hex("#c9a24a");
                var band = Art.Hex("#d1495b");
                if (!side) { Rect(5, 0 + b, 6, 3, straw); Rect(5, 2 + b, 6, 1, band); Rect(2, 3 + b, 12, 1, strawD); Rect(3, 3 + b, 10, 1, straw); }
                else { Rect(5, 0 + b, 6, 3, straw); Rect(5, 2 + b, 6, 1, band); Rect(3, 3 + b, 11, 1, straw); }
            }
            if (l.Bow)
            {
                var bd = Shade(l.BowColor);
                if (!side) { P(10, 1 + b, l.BowColor); P(12, 1 + b, l.BowColor); P(10, 2 + b, l.BowColor); P(11, 2 + b, bd); P(12, 2 + b, l.BowColor); }
                else { P(4, 2 + b, l.BowColor); P(6, 2 + b, l.BowColor); P(4, 3 + b, l.BowColor); P(5, 3 + b, bd); P(6, 3 + b, l.BowColor); }
            }

            // left = mirrored right
            if (dir == 2)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W / 2; x++)
                    {
                        int a = y * W + x, c = y * W + (W - 1 - x);
                        var tmp = g[a]; g[a] = g[c]; g[c] = tmp;
                    }
            }

            // outline pass
            var o = (Color32[])g.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (g[y * W + x].a != 0) continue;
                    bool edge = (x > 0 && g[y * W + x - 1].a != 0) || (x < W - 1 && g[y * W + x + 1].a != 0) ||
                                (y > 0 && g[(y - 1) * W + x].a != 0) || (y < H - 1 && g[(y + 1) * W + x].a != 0);
                    if (edge) o[y * W + x] = Outline;
                }

            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(o);
            t.Apply();
            // feet sit 2 pixels above the bottom (outline + shoe row)
            return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 2f / H), Art.PPU, 0, SpriteMeshType.FullRect);
        }
    }
}
