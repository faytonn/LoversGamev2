using System.Collections.Generic;
using UnityEngine;

namespace LoversGame
{
    // Cuts sprites out of the Sprout Lands sheets at runtime and draws the few
    // things the pack doesn't have (houses, icons, cat, UI panels) as pixel art.
    public static class Art
    {
        public const int PPU = 16;

        public static Sprite[,] Char;
        public static Sprite[] ChickenIdle, ChickenWalk;
        public static Sprite Grass;
        public static Sprite[] GrassDecor;
        public static Sprite[] Dirt;
        public static Sprite[] DirtEdge;   // 3x3 blob pieces, index = row * 3 + col, row 0 = top
        public static Sprite WaterTile;
        public static Sprite TreeBig, TreeSmall, TreeApple, Bush, BerryBush, Rock, RockSmall, Stump, Mushroom, Sunflower, Lily, Sprout;
        public static Sprite[] Flowers;
        public static Sprite Bed, Table, Chair, Clock, Plant, Rug, SmallRug, Picture, Dresser;
        public static Sprite FencePost, ChickenHouse;
        public static Sprite Heart, Coin, Chocolate, Ring, Letter, Cat, Bow, StrawHat, ChefHat, Sparkle;
        public static Sprite Floor, WallStrip, Bench, Counter, Arch, Home, Shadow, Pixel;
        public static Sprite ShopAwning;
        public static Sprite Curtain, CurtainRod, WindowLight, TeaCup;
        public static Sprite CrumpledPaper, DiscardedShirt, DirtyPlate;
        public static Sprite[] Arrows;     // 0 up, 1 down, 2 left, 3 right
        public static Texture2D White, Panel, PanelPink, PanelPaper, PanelDark;
        public static Texture2D TexChar, TexChicken, TexGrass, TexBiome, TexFurniture, TexFences, TexWater, TexDirt,
                                TexChickenHouse, TexHouse, TexRoof, TexHills, TexBridge, TexPlants, TexChest;

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        // A sprite cut from a pack sheet on its 16px grid (col, row from the top-left), cached.
        public static Sprite Cell(Texture2D t, int col, int row, int w = 1, int h = 1, float px = 0.5f, float py = 0.5f)
        {
            return Rect(t, col * 16, row * 16, w * 16, h * 16, px, py);
        }

        // A sprite cut from a pack sheet by pixel rect (x, yTop, w, h), cached.
        public static Sprite Rect(Texture2D t, int x, int yTop, int w, int h, float px = 0.5f, float py = 0.5f)
        {
            string key = (t != null ? t.GetInstanceID() : 0) + ":" + x + ":" + yTop + ":" + w + ":" + h + ":" + px + ":" + py;
            Sprite sp;
            if (cache.TryGetValue(key, out sp) && sp != null) return sp;
            sp = Cut(t, x, yTop, w, h, px, py);
            cache[key] = sp;
            return sp;
        }

        public static readonly Color Ink = Hex("#3e2a3f");
        public static readonly Color Cream = Hex("#fff1d6");
        public static readonly Color Pink = Hex("#ff7aa2");
        public static readonly Color PinkDark = Hex("#c94a77");
        public static readonly Color Gold = Hex("#ffcf4d");
        public static readonly Color Good = Hex("#5fcf6f");
        public static readonly Color Bad = Hex("#ff5d5d");

        static bool ready;

        public static void Init()
        {
            if (ready && White != null) return;
            ready = true;

            var a = Resources.Load<GameArt>("GameArt");
            Texture2D ch = a ? a.character : null;
            Texture2D ck = a ? a.chicken : null;
            Texture2D gr = a ? a.grass : null;
            Texture2D bi = a ? a.biome : null;
            Texture2D fu = a ? a.furniture : null;
            Texture2D fe = a ? a.fences : null;
            Texture2D wa = a ? a.water : null;
            Texture2D di = a ? a.dirt : null;
            Texture2D hh = a ? a.chickenHouse : null;
            if (a == null) Debug.LogWarning("LoversGame: Resources/GameArt.asset missing, using placeholder art.");
            TexChar = ch; TexChicken = ck; TexGrass = gr; TexBiome = bi; TexFurniture = fu; TexFences = fe;
            TexWater = wa; TexDirt = di; TexChickenHouse = hh;
            TexHouse = a ? a.house : null; TexRoof = a ? a.roof : null; TexHills = a ? a.hills : null;
            TexBridge = a ? a.bridge : null; TexPlants = a ? a.plants : null; TexChest = a ? a.chest : null;

            Char = new Sprite[4, 4];
            for (int d = 0; d < 4; d++)
                for (int f = 0; f < 4; f++)
                    Char[d, f] = Cut(ch, f * 48, d * 48, 48, 48, 0.5f, 16f / 48f);

            ChickenIdle = new[] { Cut(ck, 0, 0, 16, 16, 0.5f, 1f / 16f), Cut(ck, 16, 0, 16, 16, 0.5f, 1f / 16f) };
            ChickenWalk = new Sprite[4];
            for (int i = 0; i < 4; i++) ChickenWalk[i] = Cut(ck, i * 16, 16, 16, 16, 0.5f, 1f / 16f);

            Grass = Cut(gr, 16, 16, 16, 16, 0.5f, 0.5f);
            GrassDecor = new[]
            {
                Cut(gr, 16, 80, 16, 16, 0.5f, 0.5f), Cut(gr, 32, 80, 16, 16, 0.5f, 0.5f),
                Cut(gr, 16, 96, 16, 16, 0.5f, 0.5f), Cut(gr, 32, 96, 16, 16, 0.5f, 0.5f),
                Cut(gr, 80, 80, 16, 16, 0.5f, 0.5f), Cut(gr, 80, 96, 16, 16, 0.5f, 0.5f)
            };

            Dirt = new[]
            {
                Cut(di, 16, 16, 16, 16, 0.5f, 0.5f), Cut(di, 0, 80, 16, 16, 0.5f, 0.5f),
                Cut(di, 16, 80, 16, 16, 0.5f, 0.5f), Cut(di, 32, 96, 16, 16, 0.5f, 0.5f)
            };
            DirtEdge = new Sprite[9];
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                    DirtEdge[r * 3 + c] = Cut(di, c * 16, r * 16, 16, 16, 0.5f, 0.5f);

            WaterTile = Cut(wa, 0, 0, 16, 16, 0.5f, 0.5f);

            TreeSmall = Cut(bi, 0, 0, 16, 32, 0.5f, 3f / 32f);
            TreeBig = Cut(bi, 16, 0, 32, 32, 0.5f, 4f / 32f);
            TreeApple = Cut(bi, 48, 0, 32, 32, 0.5f, 4f / 32f);
            BerryBush = Cut(bi, 0, 48, 16, 16, 0.5f, 1f / 16f);
            Bush = Cut(bi, 16, 48, 16, 16, 0.5f, 1f / 16f);
            Rock = Cut(bi, 128, 16, 16, 16, 0.5f, 2f / 16f);
            RockSmall = Cut(bi, 112, 16, 16, 16, 0.5f, 3f / 16f);
            Stump = Cut(bi, 64, 32, 16, 16, 0.5f, 2f / 16f);
            Mushroom = Cut(bi, 80, 0, 16, 16, 0.5f, 1f / 16f);
            Sunflower = Cut(bi, 128, 32, 16, 32, 0.5f, 1f / 32f);
            Lily = Cut(bi, 128, 64, 16, 16, 0.5f, 0.5f);
            Sprout = Cut(bi, 96, 16, 16, 16, 0.5f, 0.5f);
            Flowers = new[]
            {
                Cut(bi, 112, 48, 16, 16, 0.5f, 3f / 16f), // pink
                Cut(bi, 96, 32, 16, 16, 0.5f, 3f / 16f),  // yellow small
                Cut(bi, 80, 48, 16, 16, 0.5f, 3f / 16f),  // blue
                Cut(bi, 112, 32, 16, 16, 0.5f, 3f / 16f), // yellow
                Cut(bi, 96, 48, 16, 16, 0.5f, 3f / 16f),  // pink small
            };

            Bed = Cut(fu, 32, 16, 16, 32, 0.5f, 0f);
            Table = Cut(fu, 48, 32, 16, 16, 0.5f, 0f);
            Chair = Cut(fu, 64, 32, 16, 16, 0.5f, 0f);
            Clock = Cut(fu, 80, 48, 16, 16, 0.5f, 0.5f);
            Dresser = Cut(fu, 48, 48, 16, 16, 0.5f, 0f);
            Plant = Cut(fu, 48, 0, 16, 16, 0.5f, 0f);
            Picture = Cut(fu, 16, 0, 16, 16, 0.5f, 0.5f);
            Rug = Cut(fu, 84, 80, 24, 16, 0.5f, 0.5f);
            SmallRug = Cut(fu, 16, 80, 16, 16, 0.5f, 0.5f);

            FencePost = Cut(fe, 0, 48, 16, 16, 0.5f, 2f / 16f);
            ChickenHouse = Cut(hh, 0, 0, 48, 48, 0.5f, 2f / 48f);

            BuildProcedural();
            if (ch != null) Cat = Cut(ch, 0, 0, 48, 48, 0.5f, 16f / 48f);  // the pack's little cat character
        }

        // ---------- sheet cutting ----------

        static Sprite Cut(Texture2D t, int x, int yTop, int w, int h, float px, float py)
        {
            if (t == null) return Placeholder(w, h, px, py);
            var rect = new Rect(x, t.height - yTop - h, w, h);
            return Sprite.Create(t, rect, new Vector2(px, py), PPU, 0, SpriteMeshType.FullRect);
        }

        static Sprite Placeholder(int w, int h, float px, float py)
        {
            var c = new PixelCanvas(w, h);
            c.Fill(0, 0, w, h, new Color32(220, 120, 200, 255));
            c.Outline(0, 0, w, h, new Color32(60, 30, 60, 255));
            return c.ToSprite(px, py);
        }

        public static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.magenta;
        }

        static Color32 H(string hex) { return Hex(hex); }

        // ---------- procedural pixel art ----------

        static void BuildProcedural()
        {
            White = new Texture2D(2, 2) { filterMode = FilterMode.Point };
            White.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            White.Apply();

            var px = new PixelCanvas(4, 4);
            px.Fill(0, 0, 4, 4, new Color32(255, 255, 255, 255));
            Pixel = px.ToSprite(0.5f, 0.5f, 4);

            Panel = MakePanel(H("#3e2a3f"), H("#fffaf0"), H("#fff1d6"), H("#ecd5b0"));
            PanelPink = MakePanel(H("#8a2f55"), H("#ffe8ef"), H("#ffc9d8"), H("#f2a5bc"));
            PanelPaper = MakePanel(H("#b48a5a"), H("#ffffff"), H("#fffaf0"), H("#f1e4c8"));
            PanelDark = MakePanel(H("#1e1424"), H("#5a4060"), H("#3e2a3f"), H("#2e2030"));

            var ink = H("#3e2a3f");
            var pal = new Dictionary<char, Color32>
            {
                { 'K', ink },
                { 'p', H("#ff6f9a") }, { 'P', H("#c94a77") }, { 'w', H("#ffffff") }, { 'W', H("#fff6c9") },
                { 'y', H("#ffcf4d") }, { 'o', H("#e89a4a") }, { 'O', H("#c27236") },
                { 'c', H("#8a5434") }, { 'd', H("#6b3d25") }, { 'b', H("#9fe3f0") },
                { 'r', H("#d1495b") }, { 'g', H("#7bc96f") }, { 'n', H("#4a2f2f") }, { 'e', H("#ffd9e3") }
            };

            Heart = FromMap(pal, 0.5f, 0.5f,
                ".KK...KK.",
                "KppK.KppK",
                "KwppppppK",
                "KpppppppK",
                ".KpppppK.",
                "..KpppK..",
                "...KpK...",
                "....K....");

            Coin = FromMap(pal, 0.5f, 0.5f,
                "..KKKK..",
                ".KyyyyK.",
                "KyWyyyoK",
                "KyWyyyoK",
                "KyyyyyoK",
                "KyyyyooK",
                ".KooooK.",
                "..KKKK..");

            Chocolate = FromMap(pal, 0.5f, 0.5f,
                ".KKKKKKKK.",
                "KccKccKccK",
                "KcdKcdKcdK",
                "KKKKKKKKKK",
                "KccKccKccK",
                "KcdKcdKcdK",
                "KppppppppK",
                ".KKKKKKKK.");

            Ring = FromMap(pal, 0.5f, 0.5f,
                "...KbK...",
                "..KbwbK..",
                "...KbK...",
                "..KyyyK..",
                ".Ky...yK.",
                "Ky.....yK",
                "Ky.....yK",
                ".Ky...yK.",
                "..KyyyK..");

            Letter = FromMap(pal, 0.5f, 0.5f,
                "KKKKKKKKKKK",
                "KwKwwwwwKwK",
                "KwwKwwwKwwK",
                "KwwwKpKwwwK",
                "KwwwwKwwwwK",
                "KwwwwwwwwwK",
                "KwwwwwwwwwK",
                "KKKKKKKKKKK");

            var catPal = new Dictionary<char, Color32>(pal);
            catPal['K'] = H("#4a2f2f");
            Cat = FromMap(catPal, 0.5f, 0.05f,
                ".K......K...",
                "KoK....KoK..",
                "KooKKKKooK..",
                "KooooooooK..",
                "KoKooooKoK..",
                "KoooppoooK..",
                ".KooooooK...",
                ".KoowwwooKK.",
                "KowwwwwwoKoK",
                "KowwwwwwoKoK",
                "KooKooKooKK.",
                ".KKKKKKKKK..");

            Bow = FromMap(pal, 0.5f, 0f,
                "KK...KK",
                "KpKKKpK",
                "KppKppK",
                "KK...KK");

            StrawHat = FromMap(pal, 0.5f, 0f,
                "...KKKK...",
                "..KyyyyK..",
                ".KyrrrryK.",
                "KyyyyyyyyK");

            ChefHat = FromMap(pal, 0.5f, 0f,
                ".KKKK.",
                "KwwwwK",
                "KwwwwK",
                "KKKKKK");

            Sparkle = FromMap(pal, 0.5f, 0.5f,
                "..w..",
                ".wyw.",
                "wyyyw",
                ".wyw.",
                "..w..");

            string[] arrow =
            {
                ".....K.....",
                "....KwK....",
                "...KwwwK...",
                "..KwwwwwK..",
                ".KwwwwwwwK.",
                "KKKKwwwKKKK",
                "...KwwwK...",
                "...KwwwK...",
                "...KwwwK...",
                "...KwwwK...",
                "...KKKKK..."
            };
            string[] right = RotateCW(arrow);
            string[] down = RotateCW(right);
            string[] left = RotateCW(down);
            Arrows = new[]
            {
                FromMap(pal, 0.5f, 0.5f, arrow), FromMap(pal, 0.5f, 0.5f, down),
                FromMap(pal, 0.5f, 0.5f, left), FromMap(pal, 0.5f, 0.5f, right)
            };

            Shadow = MakeShadow();
            Floor = MakeFloor();
            WallStrip = MakeWallStrip();
            Bench = MakeBench();
            Counter = MakeCounter();
            ShopAwning = MakeShopAwning();
            Arch = MakeArch();
            Home = MakeHome();
            BuildBedroomArt();
        }

        static void BuildBedroomArt()
        {
            var curtain = new PixelCanvas(6, 10);
            curtain.Fill(0, 0, 6, 10, H("#a26e88"));
            curtain.Fill(1, 1, 4, 8, H("#bd89a0"));
            curtain.Fill(2, 1, 1, 8, H("#d9a5b6"));
            curtain.Fill(4, 0, 1, 8, H("#af7892"));
            Curtain = curtain.ToSprite(0.5f, 0.5f);

            var rod = new PixelCanvas(22, 2);
            rod.Fill(0, 0, 22, 1, H("#765347"));
            rod.Fill(1, 1, 20, 1, H("#b08762"));
            CurtainRod = rod.ToSprite(0.5f, 0f);

            var beam = new PixelCanvas(48, 52);
            for (int y = 0; y < 52; y++)
            {
                float height = y / 51f;
                float center = Mathf.Lerp(14f, 36f, height);
                float radius = Mathf.Lerp(13f, 5f, height);
                float fade = Mathf.Clamp01((y + 1) / 8f);
                for (int x = Mathf.CeilToInt(center - radius); x <= Mathf.FloorToInt(center + radius); x++)
                {
                    float distance = Mathf.Abs(x - center);
                    int opacity = distance < radius * 0.55f ? 65 : 35;
                    beam.Set(x, y, new Color32(255, 222, 157, (byte)(opacity * fade)));
                }
            }
            WindowLight = beam.ToSprite(0f, 0f);

            var cup = new PixelCanvas(8, 7);
            cup.Fill(1, 0, 5, 6, H("#8b7482"));
            cup.Outline(5, 2, 3, 3, H("#bd9aa0"));
            cup.Fill(1, 1, 4, 4, H("#e8c8bc"));
            cup.Fill(1, 5, 5, 2, H("#f9ded0"));
            cup.Fill(2, 5, 3, 1, H("#af7e61"));
            TeaCup = cup.ToSprite(0.5f, 0f);

            var paper = new PixelCanvas(7, 6);
            paper.Fill(1, 0, 5, 4, H("#ab8f83"));
            paper.Fill(0, 1, 6, 3, H("#d5b9a2"));
            paper.Fill(1, 2, 4, 3, H("#fff0cf"));
            paper.Fill(2, 4, 3, 1, H("#fff8e4"));
            paper.Fill(3, 2, 2, 1, H("#cbb195"));
            paper.Set(5, 3, H("#ebd1b3"));
            CrumpledPaper = paper.ToSprite(0.5f, 0.5f);

            var shirt = new PixelCanvas(14, 9);
            shirt.Fill(2, 1, 9, 7, H("#615d82"));
            shirt.Fill(0, 4, 5, 4, H("#726d99"));
            shirt.Fill(9, 3, 5, 4, H("#655f8b"));
            shirt.Fill(3, 1, 7, 5, H("#9088af"));
            shirt.Fill(4, 0, 7, 2, H("#776f99"));
            shirt.Fill(5, 5, 3, 2, H("#554f76"));
            shirt.Fill(1, 6, 3, 1, H("#aaa0c0"));
            shirt.Fill(7, 2, 1, 3, H("#776f99"));
            DiscardedShirt = shirt.ToSprite(0.5f, 0.5f);

            var plate = new PixelCanvas(11, 7);
            plate.Fill(2, 0, 7, 7, H("#a58c89"));
            plate.Fill(0, 2, 11, 3, H("#a58c89"));
            plate.Fill(1, 2, 9, 3, H("#f4ddd0"));
            plate.Fill(2, 1, 7, 5, H("#f4ddd0"));
            plate.Fill(3, 2, 5, 3, H("#d8b8a4"));
            plate.Set(4, 3, H("#9b7955"));
            plate.Set(7, 4, H("#aa8663"));
            DirtyPlate = plate.ToSprite(0.5f, 0.5f);
        }

        static Texture2D MakePanel(Color32 border, Color32 hi, Color32 fill, Color32 shade)
        {
            var c = new PixelCanvas(12, 12);
            c.Fill(0, 0, 12, 12, fill);
            c.Outline(0, 0, 12, 12, border);
            c.Outline(1, 1, 10, 10, border);
            c.Fill(2, 9, 8, 1, hi);   // top highlight
            c.Fill(2, 2, 8, 1, shade); // bottom shade
            // round the outer corners
            var clear = new Color32(0, 0, 0, 0);
            c.Set(0, 0, clear); c.Set(11, 0, clear); c.Set(0, 11, clear); c.Set(11, 11, clear);
            return c.ToTexture();
        }

        static Sprite MakeShadow()
        {
            var c = new PixelCanvas(12, 4);
            var s = new Color32(0, 0, 0, 60);
            c.Fill(2, 0, 8, 4, s);
            c.Fill(0, 1, 12, 2, s);
            return c.ToSprite(0.5f, 0.5f);
        }

        static Sprite MakeFloor()
        {
            var c = new PixelCanvas(16, 16);
            var baseC = H("#d4a46e");
            var line = H("#a8754a");
            var light = H("#e2b885");
            c.Fill(0, 0, 16, 16, baseC);
            for (int row = 0; row < 4; row++)
            {
                int y = row * 4;
                c.Fill(0, y, 16, 1, line);
                c.Fill(0, y + 3, 16, 1, light);
                int joint = row % 2 == 0 ? 5 : 12;
                c.Fill(joint, y, 1, 4, line);
            }
            return c.ToSprite(0.5f, 0.5f);
        }

        static Sprite MakeWallStrip()
        {
            var c = new PixelCanvas(16, 16);
            c.Fill(0, 0, 16, 16, H("#c48a5c"));
            c.Fill(0, 0, 16, 3, H("#7a4a33"));
            c.Fill(0, 3, 16, 1, H("#5e3826"));
            for (int x = 0; x < 16; x += 4) c.Fill(x, 4, 1, 12, H("#a8724a"));
            c.Fill(0, 15, 16, 1, H("#e0aa78"));
            return c.ToSprite(0.5f, 0.5f);
        }

        static Sprite MakeBench()
        {
            var c = new PixelCanvas(22, 14);
            var ink = H("#5a3a3a");
            var wood = H("#c08a5a");
            var dark = H("#94623c");
            c.Fill(2, 0, 2, 6, ink); c.Fill(18, 0, 2, 6, ink);
            c.Fill(0, 5, 22, 4, wood); c.Outline(0, 5, 22, 4, ink);
            c.Fill(1, 7, 20, 1, dark);
            c.Fill(1, 9, 20, 4, wood); c.Outline(1, 9, 20, 5, ink);
            c.Fill(2, 11, 18, 1, dark);
            return c.ToSprite(0.5f, 0f);
        }

        static Sprite MakeCounter()
        {
            const int width = 56;
            var c = new PixelCanvas(width, 18);
            var ink = H("#5a3a3a");
            c.Fill(2, 0, width - 4, 13, H("#b95b78"));
            c.Fill(4, 2, width - 8, 9, H("#e98ba3"));
            for (int x = 9; x < width - 4; x += 7) c.Fill(x, 2, 1, 9, H("#cc6b88"));
            c.Outline(2, 0, width - 4, 13, ink);
            c.Fill(0, 12, width, 6, H("#c08a5a"));
            c.Fill(1, 16, width - 2, 1, H("#e7b684"));
            c.Outline(0, 12, width, 6, ink);
            c.Fill(6, 14, 12, 2, H("#94623c"));
            c.Fill(width - 18, 14, 12, 2, H("#94623c"));
            return c.ToSprite(0.5f, 0f);
        }

        static Sprite MakeShopAwning()
        {
            var c = new PixelCanvas(60, 43);
            var ink = H("#5a3a3a");
            foreach (int x in new[] { 4, 53 })
            {
                c.Fill(x, 0, 3, 35, ink);
                c.Fill(x + 1, 1, 1, 33, H("#c08a5a"));
            }
            for (int x = 1; x < 59; x++)
            {
                bool pink = (x - 1) / 5 % 2 == 0;
                Color32 stripe = pink ? H("#f29bb2") : H("#fff1d6");
                Color32 hem = pink ? H("#c96e8c") : H("#dcc4a1");
                int top = x < 3 || x > 56 ? 38 : 41;
                c.Fill(x, 34, 1, top - 33, stripe);
                c.Set(x, 33, hem);
                if ((x - 1) % 5 < 4) c.Set(x, 32, hem);
            }
            c.Fill(3, 42, 54, 1, ink);
            c.Fill(0, 34, 1, 5, ink);
            c.Fill(59, 34, 1, 5, ink);
            return c.ToSprite(0.5f, 0f);
        }

        static Sprite MakeArch()
        {
            int w = 48, h = 48;
            var c = new PixelCanvas(w, h);
            var ink = H("#5a3a3a");
            var wood = H("#c08a5a");
            c.Fill(4, 0, 5, 30, wood); c.Outline(4, 0, 5, 30, ink);
            c.Fill(39, 0, 5, 30, wood); c.Outline(39, 0, 5, 30, ink);
            var leaf = H("#7bc96f");
            var leafDark = H("#4f9a55");
            var pink = H("#ff8fb1");
            var white = H("#ffffff");
            for (int y = 18; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x - 23.5f, dy = y - 22f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= 17f && d <= 24.5f)
                    {
                        Color32 col = (x * 7 + y * 3) % 5 == 0 ? leafDark : leaf;
                        if ((x * 13 + y * 7) % 11 == 0) col = pink;
                        else if ((x * 5 + y * 11) % 17 == 0) col = white;
                        if (d > 24f || d < 17.5f) col = leafDark;
                        c.Set(x, y, col);
                    }
                }
            return c.ToSprite(0.5f, 0f);
        }

        static Sprite MakeHome()
        {
            var c = new PixelCanvas(80, 80);
            Color32 ink = H("#5a3a3a");
            Color32 wall = H("#e2b27a");
            Color32 wallLine = H("#c08f5c");
            Color32 roof = H("#b9714b");
            Color32 roofDark = H("#8a4f34");
            Color32 roofLight = H("#d38e61");

            // walls
            c.Fill(6, 2, 68, 34, wall);
            for (int y = 7; y < 34; y += 5) c.Fill(7, y, 66, 1, wallLine);
            c.Outline(6, 2, 68, 34, ink);
            // stone foundation
            c.Fill(5, 0, 70, 3, H("#a3a0a8"));
            c.Fill(5, 0, 70, 1, H("#6e6b78"));
            for (int x = 9; x < 74; x += 8) c.Set(x, 1, H("#6e6b78"));

            // roof
            int rx = 1, rw = 78, ry = 33, rh = 44;
            c.Fill(rx, ry, rw, rh, roof);
            for (int row = 0; row * 6 < rh; row++)
            {
                int yy = ry + row * 6;
                c.Fill(rx, yy, rw, 1, roofDark);
                c.Fill(rx, yy + 4, rw, 1, roofLight);
                int off = row % 2 == 0 ? 0 : 5;
                for (int x = rx + off; x < rx + rw; x += 10) c.Fill(x, yy, 1, 5, roofDark);
            }
            c.Fill(rx, ry + rh - 4, rw, 4, roofDark);
            c.Fill(rx, ry + rh - 2, rw, 1, roofLight);
            c.Outline(rx, ry, rw, rh, ink);
            c.Fill(7, 31, 66, 2, wallLine); // shadow under the eaves

            // door
            c.Fill(33, 3, 14, 23, H("#8a5a3c"));
            c.Fill(35, 5, 4, 18, H("#9e6b47"));
            c.Fill(41, 5, 4, 18, H("#9e6b47"));
            c.Outline(33, 3, 14, 23, ink);
            c.Fill(43, 13, 2, 2, H("#ffcf4d"));

            // windows
            DrawWindow(c, 12, 13, ink);
            DrawWindow(c, 54, 13, ink);

            // chimney
            c.Fill(58, 68, 9, 12, H("#a35d4b"));
            c.Outline(58, 68, 9, 12, ink);
            c.Fill(59, 73, 7, 1, H("#7d4436"));
            // flower boxes
            c.Fill(11, 11, 17, 2, H("#7a4a2e"));
            c.Fill(53, 11, 17, 2, H("#7a4a2e"));
            for (int x = 12; x < 27; x += 3) { c.Set(x, 13, H("#ff6f9a")); c.Set(x + 42, 13, H("#ffcf4d")); }
            return c.ToSprite(0.5f, 0f);
        }

        static void DrawWindow(PixelCanvas c, int x, int y, Color32 ink)
        {
            c.Fill(x, y, 15, 12, H("#a9dbe8"));
            c.Fill(x + 2, y + 8, 3, 1, H("#e8f8ff"));
            c.Fill(x + 2, y + 7, 1, 2, H("#e8f8ff"));
            c.Fill(x + 7, y, 1, 12, ink);
            c.Fill(x, y + 6, 15, 1, ink);
            c.Outline(x, y, 15, 12, ink);
        }

        // ---------- helpers ----------

        static string[] RotateCW(string[] m)
        {
            int h = m.Length, w = m[0].Length;
            var res = new string[w];
            for (int y = 0; y < w; y++)
            {
                var chars = new char[h];
                for (int x = 0; x < h; x++) chars[x] = m[h - 1 - x][y];
                res[y] = new string(chars);
            }
            return res;
        }

        static Sprite FromMap(Dictionary<char, Color32> pal, float px, float py, params string[] rows)
        {
            int h = rows.Length, w = rows[0].Length;
            var c = new PixelCanvas(w, h);
            for (int r = 0; r < h; r++)
                for (int x = 0; x < w && x < rows[r].Length; x++)
                {
                    Color32 col;
                    if (pal.TryGetValue(rows[r][x], out col)) c.Set(x, h - 1 - r, col);
                }
            return c.ToSprite(px, py);
        }
    }

    // Tiny pixel drawing surface. (0,0) is the bottom-left pixel.
    public class PixelCanvas
    {
        readonly int w, h;
        readonly Color32[] px;

        public PixelCanvas(int width, int height)
        {
            w = width;
            h = height;
            px = new Color32[w * h];
        }

        public void Set(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            px[y * w + x] = c;
        }

        public void Fill(int x, int y, int rw, int rh, Color32 c)
        {
            for (int j = y; j < y + rh; j++)
                for (int i = x; i < x + rw; i++)
                    Set(i, j, c);
        }

        public void Outline(int x, int y, int rw, int rh, Color32 c)
        {
            Fill(x, y, rw, 1, c);
            Fill(x, y + rh - 1, rw, 1, c);
            Fill(x, y, 1, rh, c);
            Fill(x + rw - 1, y, 1, rh, c);
        }

        public Texture2D ToTexture()
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        public Sprite ToSprite(float pivotX, float pivotY, int ppu = Art.PPU)
        {
            var t = ToTexture();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(pivotX, pivotY), ppu, 0, SpriteMeshType.FullRect);
        }
    }
}
