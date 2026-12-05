using System.Collections.Generic;

namespace LoversGame
{
    // Neighbour-signature lookup for the Sprout Lands blob tilesets (Grass.png, Tilled_Dirt.png)
    // and the 4-way fence set. Signatures were read from the tiles' own pixels:
    // bit order N E S W NE SE SW NW. Values are grid indices (col + row * 11) on the 16px grid.
    public static class Autotile
    {
        static readonly Dictionary<string, int> Grass = new Dictionary<string, int>
        {
            {"00000000",36}, {"00010000",35}, {"00100000",3}, {"00110000",7}, {"00110010",2}, {"01000000",33}, {"01010000",34},
            {"01100000",4}, {"01100100",0}, {"01110000",8}, {"01110010",5}, {"01110100",6}, {"01110110",1}, {"10000000",25},
            {"10010000",40}, {"10010001",24}, {"10100000",14}, {"10110000",51}, {"10110001",18}, {"10110010",29}, {"10110011",13},
            {"11000000",37}, {"11001000",22}, {"11010000",41}, {"11010001",38}, {"11011000",39}, {"11011001",23}, {"11100000",48},
            {"11100100",26}, {"11101000",15}, {"11101100",11}, {"11110001",43}, {"11110010",32}, {"11110011",49}, {"11110100",31},
            {"11110101",20}, {"11110110",30}, {"11110111",27}, {"11111000",42}, {"11111001",19}, {"11111010",9}, {"11111011",16},
            {"11111100",50}, {"11111101",17}, {"11111110",28}, {"11111111",12}
        };

        static readonly Dictionary<string, int> Dirt = new Dictionary<string, int>
        {
            {"00000000",36}, {"00010000",35}, {"00100000",3}, {"00110000",7}, {"01000000",33},
            {"01100100",0}, {"00110010",2}, {"11001000",22}, {"10010001",24},   // outer corners (small blob)
            {"01010000",34}, {"01100000",4},
            {"01110000",8}, {"01110010",5}, {"01110100",6}, {"01110110",1}, {"10000000",25}, {"10010000",40}, {"10100000",14},
            {"10110001",18}, {"10110010",29}, {"10110011",13}, {"11000000",37}, {"11010000",41}, {"11010001",38}, {"11011000",39},
            {"11011001",23}, {"11100000",48}, {"11100100",26}, {"11101000",15}, {"11101100",11}, {"11110001",43}, {"11110010",32},
            {"11110011",49}, {"11110100",31}, {"11110101",9}, {"11110110",30}, {"11110111",27}, {"11111000",42}, {"11111001",19},
            {"11111010",20}, {"11111011",16}, {"11111100",50}, {"11111101",17}, {"11111110",28}, {"11111111",12}
        };

        static readonly Dictionary<string, int> grassCache = new Dictionary<string, int>();
        static readonly Dictionary<string, int> dirtCache = new Dictionary<string, int>();

        public static int GrassTile(bool n, bool e, bool s, bool w, bool ne, bool se, bool sw, bool nw)
        {
            return Pick(Grass, grassCache, n, e, s, w, ne, se, sw, nw);
        }

        public static int DirtTile(bool n, bool e, bool s, bool w, bool ne, bool se, bool sw, bool nw)
        {
            return Pick(Dirt, dirtCache, n, e, s, w, ne, se, sw, nw);
        }

        static int Pick(Dictionary<string, int> map, Dictionary<string, int> cache,
                        bool n, bool e, bool s, bool w, bool ne, bool se, bool sw, bool nw)
        {
            ne &= n && e; se &= s && e; sw &= s && w; nw &= n && w;
            bool[] want = { n, e, s, w, ne, se, sw, nw };
            var chars = new char[8];
            for (int i = 0; i < 8; i++) chars[i] = want[i] ? '1' : '0';
            string key = new string(chars);
            int idx;
            if (map.TryGetValue(key, out idx)) return idx;
            if (cache.TryGetValue(key, out idx)) return idx;
            // closest available piece: edges matter more than inner corners
            int best = -1, bestScore = int.MaxValue;
            foreach (var kv in map)
            {
                int score = 0;
                for (int i = 0; i < 8; i++)
                    if ((kv.Key[i] == '1') != want[i]) score += i < 4 ? 10 : 1;
                if (score < bestScore) { bestScore = score; best = kv.Value; }
            }
            cache[key] = best;
            return best;
        }

        // Fences.png 4x4: index = col + row * 4
        public static int Fence(bool n, bool e, bool s, bool w)
        {
            int col = e && w ? 2 : e ? 1 : w ? 3 : 0;
            int row = n && s ? 1 : s ? 0 : n ? 2 : 3;
            return col + row * 4;
        }
    }
}
