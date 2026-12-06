using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LoversGame
{
    // Builds the town, the bedroom and the wedding island entirely from Sprout Lands tiles and objects.
    // Terrain is painted into masks (land, path, hill, field) and autotiled with the pack's blob tilesets.
    //
    //  Map (north is up), 50 x 36 cells, an island in the sea:
    //   - Home (NW)          - Town Square with Clara (centre)    - Cocoa Corner shop (NE, across the river)
    //   - Windy Hill with stairs behind the shop (lost cat)        - Flower Meadow (W)
    //   - Lily Pond Park (SW) - Sunny Farm: round pen + crop field (SE), by road or over the north bridge
    public partial class Game
    {
        public const int MapW = 50, MapH = 36;
        public static readonly Rect TownBounds = new Rect(0f, 0f, MapW, MapH);
        public static readonly Rect RoomBounds = new Rect(-26f, 1f, 9f, 8f);

        public static readonly Vector2 WakePos = new Vector2(-23.3f, 5.5f);
        public static readonly Vector2 MomStart = new Vector2(-20.6f, 3.7f);
        public static readonly Vector2 RoomDoorInside = new Vector2(-22.5f, 4.0f);
        public static readonly Vector2 HomeDoorOutside = new Vector2(7.5f, 21.2f);
        public static readonly Vector2 ClaraHome = new Vector2(22.5f, 24.875f);
        public static readonly Vector2 ParkWalkStart = new Vector2(12.5f, 10f);
        public static readonly Vector2 FarmCenter = new Vector2(41f, 8f);
        public const float FarmRadius = 3.9f;           // chickens stay inside this
        public static readonly Vector2 CatSpot = new Vector2(45.5f, 32.1f);
        public static readonly Vector2 WeddingCenter = new Vector2(96.5f, 7f);
        static readonly Vector2 WeddingIslandCenter = WeddingCenter + Vector2.down * 0.5f;
        static readonly Rect WeddingBounds = new Rect(WeddingIslandCenter - new Vector2(10.5f, 7.5f), new Vector2(21f, 15f));
        static readonly Vector2 ShopCounterPos = new Vector2(38.5f, 22.5f);

        // characters
        public CharacterAnim Mom, Friend, Clara, Ben, Cashier, Farmer;
        // interactables
        public Interactable BedroomDoorI, HomeDoorI, FlowerI, ClaraI, FriendI, BenI, ShopI, FarmerI, CatI, MomI;
        public GameObject CatObj, ClaraCat;
        public readonly List<Chicken> Chickens = new List<Chicken>();

        Tilemap waterMap, grassMap, pathMap, overlayMap, blockMap;
        readonly HashSet<Vector2Int> land = new HashSet<Vector2Int>();
        readonly HashSet<Vector2Int> path = new HashSet<Vector2Int>();
        readonly HashSet<Vector2Int> hill = new HashSet<Vector2Int>();
        readonly HashSet<Vector2Int> field = new HashSet<Vector2Int>();
        readonly HashSet<Vector2Int> blocked = new HashSet<Vector2Int>();
        readonly HashSet<Vector2Int> walkWater = new HashSet<Vector2Int>();  // bridges
        readonly HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();   // no decoration here
        readonly Dictionary<int, Tile> tiles = new Dictionary<int, Tile>();
        readonly List<Vector2> treePoints = new List<Vector2>();
        Tile[] waterFrames;
        Tile blockTile;
        int waterFrame;
        float waterTimer;
        RectInt weddingWater;
        System.Random rng;
        Transform worldRoot;

        void BuildWorld()
        {
            rng = new System.Random(2024);
            worldRoot = new GameObject("World").transform;
            worldRoot.SetParent(transform);

            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(worldRoot);
            gridGo.AddComponent<Grid>();
            waterMap = MakeTilemap(gridGo, "Water", Sort.Ground);
            grassMap = MakeTilemap(gridGo, "Grass", Sort.Ground + 1);
            pathMap = MakeTilemap(gridGo, "Paths", Sort.Ground + 2);
            overlayMap = MakeTilemap(gridGo, "Overlay", Sort.Ground + 3);
            var blockGo = new GameObject("Blocking");
            blockGo.transform.SetParent(gridGo.transform, false);
            blockMap = blockGo.AddComponent<Tilemap>();
            blockGo.AddComponent<TilemapCollider2D>();

            waterFrames = new Tile[4];
            for (int i = 0; i < 4; i++) waterFrames[i] = TileOf(Art.TexWater, i, 0);
            blockTile = ScriptableObject.CreateInstance<Tile>();
            blockTile.sprite = Art.Pixel;
            blockTile.colliderType = Tile.ColliderType.Grid;

            BuildTown();
            BuildRoom();
            BuildWedding();
            BuildCharacters();
            camBounds = TownBounds;
        }

        void AnimateWater()
        {
            if (waterMap == null) return;
            waterTimer += Time.deltaTime;
            if (waterTimer < 0.45f) return;
            waterTimer = 0f;
            int next = (waterFrame + 1) % waterFrames.Length;
            waterMap.SwapTile(waterFrames[waterFrame], waterFrames[next]);
            waterFrame = next;
        }

        // ======================= town =======================

        void BuildTown()
        {
            // ---- terrain masks ----
            FillRect(land, 2, 2, 47, 33);
            ClearRect(land, 2, 2, 4, 4);       // little coves so the coast isn't a box
            ClearRect(land, 45, 2, 47, 3);
            ClearRect(land, 2, 30, 3, 33);
            ClearRect(land, 16, 2, 19, 2);
            ClearRect(land, 27, 33, 29, 33);
            FillRect(land, 0, 13, 2, 16);      // west headland
            ClearRect(land, 31, 18, 33, 35);   // river from the north...
            ClearRect(land, 31, 15, 49, 17);   // ...turning east to the sea
            Ellipse(land, new Vector2(14.5f, 5.5f), 3.3f, 2.2f, false);   // lily pond

            for (int x = 31; x <= 33; x++) walkWater.Add(new Vector2Int(x, 20));   // road bridge
            for (int y = 15; y <= 17; y++) walkWater.Add(new Vector2Int(41, y));   // north farm bridge

            PathRect(4, 20, 46, 21);           // main road
            PathRect(19, 22, 25, 25);          // town square
            PathRect(22, 6, 23, 19);           // south road
            PathRect(11, 9, 21, 10);           // park lane
            PathRect(24, 7, 35, 8);            // farm road (west gate)
            PathRect(7, 13, 7, 19);            // meadow trail
            PathRect(8, 13, 8, 13);
            path.RemoveWhere(c => !land.Contains(c));

            FillRect(hill, 42, 30, 47, 33);
            FillRect(field, 25, 2, 31, 5);

            // ---- paint ----
            for (int x = -2; x < MapW + 2; x++)
                for (int y = -2; y < MapH + 2; y++)
                {
                    var c = new Vector2Int(x, y);
                    waterMap.SetTile(V3(c), waterFrames[0]);
                    if (land.Contains(c)) grassMap.SetTile(V3(c), GrassTileFor(c));
                    else if (!walkWater.Contains(c)) blocked.Add(c);
                }
            foreach (var c in path) pathMap.SetTile(V3(c), DirtTileFor(c, path));
            foreach (var c in field) pathMap.SetTile(V3(c), DirtTileFor(c, field));
            PaintHill();
            DecorateGrass(0, 0, MapW, MapH);

            Obj("Bridge", Art.Rect(Art.TexBridge, 33, 0, 45, 17), new Vector2(32.5f, 20.5f), Sort.Ground + 4);
            Obj("Bridge", Art.Rect(Art.TexBridge, 0, 1, 17, 45), new Vector2(41.5f, 16.5f), Sort.Ground + 4);

            // ---- buildings ----
            House("Home", 5, 22, 5, 2, new[] { 1, 3 }, true);
            HomeDoorI = AddInteract(new GameObject("HomeDoor"), new Vector2(7.5f, 22.2f), "Go inside", 0.9f, null, () => Run(GoInside()), 1.1f);
            BuildShop();

            // ---- town square ----
            Reserve(17, 21, 27, 29);
            Tree(new Vector2(19.0f, 27.4f), Art.TreeApple);
            Tree(new Vector2(26.0f, 27.4f), Art.TreeApple);
            Obj("Log", Art.Cell(Art.TexBiome, 5, 2, 1, 1, 0.5f, 0.15f), new Vector2(20.8f, 26.4f), null, new Vector2(0.9f, 0.4f), new Vector2(0f, 0.1f));
            Obj("Pot", Art.Cell(Art.TexFurniture, 3, 0, 1, 1, 0.5f, 0f), new Vector2(24.4f, 26.3f), null, new Vector2(0.6f, 0.3f), new Vector2(0f, 0.15f));
            Obj("ClaraBench", Art.Bench, ClaraHome + Vector2.down * (4f / Art.PPU), Sort.Order(ClaraHome.y) - 1,
                new Vector2(1.25f, 0.42f), new Vector2(0f, 0.25f));
            foreach (var p in new[] { new Vector2(18.4f, 25.2f), new Vector2(18.5f, 23.6f), new Vector2(26.6f, 25.3f), new Vector2(26.5f, 23.4f), new Vector2(21.6f, 28.5f), new Vector2(23.6f, 28.6f) })
                PlaceFlower(p, rng.Next(Art.Flowers.Length));

            // ---- home yard ----
            Reserve(2, 20, 12, 29);
            FenceLine(new Vector2Int(2, 22), new Vector2Int(4, 22));
            for (int i = 0; i < 4; i++)
                Obj("Crop", Art.Cell(Art.TexPlants, 1 + i % 3, 1, 1, 1, 0.5f, 0.1f), new Vector2(2.6f + (i % 2), 23.4f + i / 2), null);
            Obj("Mailbox", Art.Rect(Art.TexChest, 15, 17, 18, 16, 0.5f, 0f), new Vector2(10.6f, 22.1f), null, new Vector2(0.8f, 0.4f), new Vector2(0f, 0.2f));
            Tree(new Vector2(3.4f, 27.6f), Art.TreeBig);
            Tree(new Vector2(11.4f, 26.4f), Art.TreeSmall);

            // ---- flower meadow + the special bed ----
            Reserve(2, 11, 11, 19);
            for (int i = 0; i < 70; i++)
            {
                var p = new Vector2(Rand(2.3f, 11f), Rand(11.2f, 18.6f));
                if (NearPath(p, 0.7f) || Vector2.Distance(p, new Vector2(8f, 12.4f)) < 1.6f) continue;
                PlaceFlower(p, rng.Next(Art.Flowers.Length));
            }
            Obj("Sunflower", Art.Sunflower, new Vector2(3.0f, 17.2f), null);
            Obj("Sunflower", Art.Sunflower, new Vector2(10.4f, 15.6f), null);
            var bed = new GameObject("FlowerBed");
            Obj("Sunflower", Art.Sunflower, new Vector2(7.2f, 12.5f), null);
            Obj("Sunflower", Art.Sunflower, new Vector2(8.9f, 12.6f), null);
            PlaceFlower(new Vector2(8.1f, 12.1f), 0); PlaceFlower(new Vector2(7.7f, 11.7f), 3); PlaceFlower(new Vector2(8.6f, 11.8f), 2);
            PlaceFlower(new Vector2(7.0f, 11.9f), 4); PlaceFlower(new Vector2(9.3f, 12.0f), 0);
            FlowerI = AddInteract(bed, new Vector2(8.1f, 12.4f), "Pick flowers", 1.6f, null, UseFlowers, 1.7f);

            // ---- park ----
            Reserve(9, 2, 21, 12);
            Obj("Log", Art.Cell(Art.TexBiome, 5, 2, 1, 1, 0.5f, 0.15f), new Vector2(18.8f, 7.0f), null, new Vector2(0.9f, 0.4f), new Vector2(0f, 0.1f));
            Obj("Log", Art.Cell(Art.TexBiome, 5, 2, 1, 1, 0.5f, 0.15f), new Vector2(10.3f, 7.6f), null, new Vector2(0.9f, 0.4f), new Vector2(0f, 0.1f));
            Obj("Lily", Art.Cell(Art.TexBiome, 7, 4), new Vector2(13.6f, 5.9f), Sort.Ground + 5);
            Obj("Lily", Art.Cell(Art.TexBiome, 8, 4), new Vector2(15.6f, 4.9f), Sort.Ground + 5);
            Obj("Rock", Art.Cell(Art.TexBiome, 6, 4), new Vector2(16.6f, 6.1f), Sort.Ground + 5);
            foreach (var t in new[] { new Vector2(10.2f, 3.4f), new Vector2(19.6f, 3.6f), new Vector2(11.0f, 12.4f), new Vector2(20.0f, 12.2f) }) Tree(t, null);
            for (int i = 0; i < 22; i++)
            {
                var p = new Vector2(Rand(9.5f, 21f), Rand(2.6f, 8.2f));
                if (NearPath(p, 0.6f) || NearWater(p, 1.1f)) continue;
                PlaceFlower(p, rng.Next(Art.Flowers.Length));
            }

            // ---- farm ----
            Reserve(33, 1, 47, 14);
            Reserve(24, 1, 32, 6);
            // pen: a rounded (chamfered) fence around the chicken yard, gates west and north
            var ring = new HashSet<Vector2Int>();
            int px0 = 36, px1 = 45, py0 = 3, py1 = 12;
            for (int x = px0 + 1; x <= px1 - 1; x++) { ring.Add(new Vector2Int(x, py0)); ring.Add(new Vector2Int(x, py1)); }
            for (int y = py0 + 1; y <= py1 - 1; y++) { ring.Add(new Vector2Int(px0, y)); ring.Add(new Vector2Int(px1, y)); }
            ring.Add(new Vector2Int(px0 + 1, py1 - 1)); ring.Add(new Vector2Int(px1 - 1, py1 - 1));
            ring.Add(new Vector2Int(px0 + 1, py0 + 1)); ring.Add(new Vector2Int(px1 - 1, py0 + 1));
            ring.Remove(new Vector2Int(px0, 7)); ring.Remove(new Vector2Int(px0, 8));   // west gate
            ring.Remove(new Vector2Int(41, py1));                                       // north gate
            Fences(ring);
            Obj("ChickenHouse", Art.Rect(Art.TexChickenHouse, 0, 0, 48, 48, 0.5f, 2f / 48f), new Vector2(33.6f, 11.4f), null, new Vector2(2.4f, 1.0f), new Vector2(0f, 0.5f));
            foreach (var c in field)
            {
                bool edge = !field.Contains(c + Vector2Int.up) || !field.Contains(c + Vector2Int.down) ||
                            !field.Contains(c + Vector2Int.left) || !field.Contains(c + Vector2Int.right);
                if (edge) continue;
                bool corn = c.x < 28;
                Obj("Crop", Art.Cell(Art.TexPlants, 1 + rng.Next(4), corn ? 0 : 1, 1, 1, 0.5f, 0.1f), new Vector2(c.x + 0.5f, c.y + 0.25f), null);
            }
            for (int i = 0; i < Tuning.ChickenCount; i++)
            {
                var go = new GameObject("Chicken");
                go.transform.SetParent(worldRoot);
                go.transform.position = FarmCenter + UnityEngine.Random.insideUnitCircle * (FarmRadius * 0.6f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Art.ChickenIdle[0];
                var ch = go.AddComponent<Chicken>();
                ch.Init(FarmCenter, FarmRadius);
                Chickens.Add(ch);
            }

            // ---- Windy Hill: the lost cat hides up here ----
            Obj("Bush", Art.BerryBush, new Vector2(43.5f, 32.3f), null, new Vector2(0.8f, 0.4f), new Vector2(0f, 0.2f));
            Obj("Bush", Art.Bush, new Vector2(46.6f, 31.3f), null, new Vector2(0.8f, 0.4f), new Vector2(0f, 0.2f));
            Obj("Mushrooms", Art.Cell(Art.TexBiome, 5, 0, 1, 1, 0.5f, 0.1f), new Vector2(44.4f, 31.3f), Sort.GroundDecor + 5);
            CatObj = Obj("LostCat", Art.Cat, CatSpot, null);
            CatI = AddInteract(CatObj, Vector2.zero, "Pick up cat", 1.3f, () => Quest == Quest.FindCat, () => Run(CatSeq()), 1.2f);
            CatObj.SetActive(false);
            ClaraCat = Obj("ClaraCat", Art.Cat, ClaraHome + new Vector2(1.0f, -0.2f), null);
            ClaraCat.SetActive(false);

            Reserve(42, 26, 47, 29);   // keep the stairs reachable
            Reserve(11, 21, 14, 24);   // Theo
            Reserve(27, 21, 30, 24);   // Ben

            // ---- trees frame the island and separate the areas ----
            foreach (var t in new[]
            {
                new Vector2(14.6f, 27.2f), new Vector2(15.8f, 29.6f), new Vector2(28.6f, 27.4f), new Vector2(29.0f, 30.4f),
                new Vector2(14.2f, 16.4f), new Vector2(17.2f, 14.6f), new Vector2(26.4f, 13.6f), new Vector2(28.8f, 11.6f),
                new Vector2(18.4f, 17.6f), new Vector2(34.4f, 29.8f), new Vector2(36.4f, 31.4f), new Vector2(39.6f, 31.6f),
                new Vector2(16.4f, 25.4f), new Vector2(13.4f, 13.2f), new Vector2(19.8f, 15.6f), new Vector2(28.2f, 16.6f),
                new Vector2(33.4f, 4.6f), new Vector2(6.4f, 8.6f), new Vector2(4.4f, 9.4f), new Vector2(17.4f, 29.2f),
                new Vector2(25.2f, 29.4f), new Vector2(11.2f, 16.0f)
            }) Tree(t, null);
            Bush(new Vector2(16.8f, 22.6f)); Bush(new Vector2(29.6f, 22.7f)); Bush(new Vector2(13.6f, 18.9f));
            Bush(new Vector2(26.2f, 18.8f)); Bush(new Vector2(45.4f, 22.6f));
            ForestBand();

            // little details on open grass
            for (int i = 0; i < 70; i++)
            {
                var p = new Vector2(Rand(2.5f, 46.5f), Rand(2.5f, 32.5f));
                var c = Cell(p);
                if (!Interior(c) || occupied.Contains(c) || NearPath(p, 1.0f) || NearWater(p, 1.2f) || hill.Contains(c)) continue;
                double r = rng.NextDouble();
                if (r < 0.55) PlaceFlower(p, rng.Next(Art.Flowers.Length));
                else if (r < 0.75) Obj("Sprout", Art.Sprout, p, Sort.GroundDecor);
                else if (r < 0.88) Obj("Mushroom", Art.Mushroom, p, Sort.GroundDecor);
                else Obj("Rock", Art.RockSmall, p, Sort.GroundDecor);
            }
            FlushBlocked();
        }

        void BuildShop()
        {
            Reserve(34, 20, 44, 29);

            const int buildingWidth = 4;
            House("Shop Building", ShopCounterPos.x - buildingWidth / 2f, ShopCounterPos.y + 3f,
                buildingWidth, 2, new[] { 1 }, false, roofRows: 3);

            int order = Sort.Order(ShopCounterPos.y);
            Obj("Shop Awning", Art.ShopAwning, ShopCounterPos, order - 1);
            var counter = Obj("Shop Counter", Art.Counter, ShopCounterPos, order,
                new Vector2(3.5f, 0.5f), new Vector2(0f, 0.25f));
            Obj("Chocolate Display", Art.Chocolate, ShopCounterPos + new Vector2(-1f, 1.125f), order + 1);
            Obj("Ring Display", Art.Ring, ShopCounterPos + new Vector2(1f, 1.125f), order + 1);

            Obj("Supply Chest", Art.Rect(Art.TexChest, 15, 17, 18, 16, 0.5f, 0f), ShopCounterPos + new Vector2(-3f, 1f), null,
                new Vector2(0.8f, 0.4f), new Vector2(0f, 0.2f));
            Obj("Shop Planter", Art.Plant, ShopCounterPos + new Vector2(3f, 0.75f), null,
                new Vector2(0.6f, 0.35f), new Vector2(0f, 0.17f));

            ShopI = AddInteract(counter, Vector2.zero, "Shop", 1.3f, null, () => Run(ShopTalk()), 1.9f);
            ShopI.Offset = new Vector2(0f, -0.25f);
        }

        void PaintHill()
        {
            int x0 = 42, x1 = 47, y0 = 30, y1 = 33;
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    int col = x == x0 ? 0 : x == x1 ? 2 : 1;
                    int row = y == y1 ? 0 : y == y0 ? 2 : 1;
                    overlayMap.SetTile(new Vector3Int(x, y, 0), TileOf(Art.TexHills, col, row));
                    if (x == x0 || x == x1 || y == y0 || y == y1) blocked.Add(new Vector2Int(x, y));
                    occupied.Add(new Vector2Int(x, y));
                }
            // stairs (2x2): top half on the cliff row, bottom half on the ground below
            int sx = 44;
            overlayMap.SetTile(new Vector3Int(sx, y0, 0), TileOf(Art.TexHills, 9, 5));
            overlayMap.SetTile(new Vector3Int(sx + 1, y0, 0), TileOf(Art.TexHills, 10, 5));
            overlayMap.SetTile(new Vector3Int(sx, y0 - 1, 0), TileOf(Art.TexHills, 9, 6));
            overlayMap.SetTile(new Vector3Int(sx + 1, y0 - 1, 0), TileOf(Art.TexHills, 10, 6));
            blocked.Remove(new Vector2Int(sx, y0));
            blocked.Remove(new Vector2Int(sx + 1, y0));
            occupied.Add(new Vector2Int(sx, y0 - 1));
            occupied.Add(new Vector2Int(sx + 1, y0 - 1));
        }

        void ForestBand()
        {
            // trees along the coast, spaced out, never on roads, water edges or reserved areas
            for (int i = 0; i < 1200; i++)
            {
                var p = new Vector2(Rand(2.2f, 47.8f), Rand(2.0f, 33.6f));
                var c = Cell(p);
                if (!land.Contains(c) || occupied.Contains(c) || hill.Contains(c)) continue;
                if (NearPath(p, 1.6f) || NearWater(p, 1.0f)) continue;
                if (CoastDistance(c) > 3) continue;
                if (!SpaceFor(p, 1.5f)) continue;
                Tree(p, null);
            }
        }

        // ======================= bedroom =======================

        void BuildRoom()
        {
            int x0 = (int)RoomBounds.xMin, x1 = (int)RoomBounds.xMax - 1;
            int y0 = 2, y1 = 7;
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    int col = x == x0 ? 0 : x == x1 ? 2 : 1;
                    int row = y == y1 ? 1 : y == y0 ? 3 : 2;   // Wooden House box: top wall / floor / front wall
                    Sprite s = Art.Cell(Art.TexHouse, col, row);
                    if (y == y1 && (x == -24 || x == -20)) s = Art.Cell(Art.TexHouse, 1, 0);   // windows
                    pathMap.SetTile(new Vector3Int(x, y, 0), TileFromSprite(s));
                    if (x == -23 && y == y0) overlayMap.SetTile(new Vector3Int(x, y, 0), TileFromSprite(Art.Cell(Art.TexHouse, 3, 1)));
                    if (x == x0 || x == x1 || y == y0 || y == y1) blockMap.SetTile(new Vector3Int(x, y, 0), blockTile);
                }

            Obj("Bed", Art.Cell(Art.TexFurniture, 2, 1, 1, 2, 0.5f, 0f), new Vector2(-24.5f, 5.0f), null, new Vector2(0.85f, 1.8f), new Vector2(0f, 0.9f));
            Obj("Dresser", Art.Cell(Art.TexFurniture, 3, 2, 1, 1, 0.5f, 0f), new Vector2(-23.0f, 6.05f), null, new Vector2(0.9f, 0.5f), new Vector2(0f, 0.25f));
            var lamp = Obj("Lamp", Art.Cell(Art.TexFurniture, 5, 1, 1, 1, 0.5f, 0f), new Vector2(-23.0f, 6.7f), null);
            lamp.GetComponent<SpriteRenderer>().sortingOrder = Sort.Order(6.05f) + 1;
            Obj("Plant", Art.Cell(Art.TexFurniture, 3, 0, 1, 1, 0.5f, 0f), new Vector2(-20.0f, 6.1f), null, new Vector2(0.6f, 0.35f), new Vector2(0f, 0.17f));
            // Keep the walk from the doorway to the bed clear for Mom's intro.
            Obj("Table", Art.Cell(Art.TexFurniture, 3, 3, 1, 1, 0.5f, 0f), new Vector2(-18.75f, 5.2f), null, new Vector2(0.9f, 0.5f), new Vector2(0f, 0.25f));
            Obj("Chair", Art.Cell(Art.TexFurniture, 4, 2, 1, 1, 0.5f, 0f), new Vector2(-18.75f, 4.15f), null, new Vector2(0.6f, 0.35f), new Vector2(0f, 0.17f));
            Obj("Clock", Art.Cell(Art.TexFurniture, 6, 3), new Vector2(-22.0f, 7.5f), Sort.Ground + 10);
            Obj("Rug", Art.Rect(Art.TexFurniture, 84, 80, 24, 16), new Vector2(-22f, 4.45f), Sort.Ground + 10);

            BuildOpeningRoom();
            BedroomDoorI = AddInteract(new GameObject("BedroomDoor"), new Vector2(-22.5f, 3.15f), "Go outside", 0.8f,
                () => Quest != Quest.Intro, () => Run(GoOutside()), 1.0f);
        }

        // ======================= wedding island (ending) =======================

        void BuildWedding()
        {
            var isle = new HashSet<Vector2Int>();
            Ellipse(isle, WeddingIslandCenter, 9.5f, 6.5f, true);
            foreach (var c in isle) land.Add(c);
            foreach (var c in isle) grassMap.SetTile(V3(c), GrassTileFor(c));
            var aisle = new HashSet<Vector2Int>();
            int aisleX = Mathf.FloorToInt(WeddingCenter.x), altarY = Mathf.FloorToInt(WeddingCenter.y);
            FillRect(aisle, aisleX, altarY - 6, aisleX, altarY - 1);
            foreach (var c in aisle) pathMap.SetTile(V3(c), DirtTileFor(c, aisle));
            for (int y = altarY - 5; y < altarY; y++)
                Obj("Aisle", Art.Cell(Art.TexFurniture, 1, 5), new Vector2(WeddingCenter.x, y + 0.5f), Sort.Ground + 10);
            Obj("Tree", Art.TreeApple, WeddingCenter + new Vector2(-2.3f, 0.6f), null);
            Obj("Tree", Art.TreeApple, WeddingCenter + new Vector2(2.3f, 0.6f), null);
            Obj("Sunflower", Art.Sunflower, WeddingCenter + new Vector2(-1.3f, 0.4f), null);
            Obj("Sunflower", Art.Sunflower, WeddingCenter + new Vector2(1.3f, 0.4f), null);
            foreach (var c in isle)
            {
                if (!Interior(c) || (Mathf.Abs(c.x + 0.5f - WeddingCenter.x) < 1.6f && c.y < altarY + 2)) continue;
                if (rng.NextDouble() < 0.4) PlaceFlower(new Vector2(c.x + (float)rng.NextDouble(), c.y + (float)rng.NextDouble()), rng.Next(Art.Flowers.Length));
            }
            foreach (var offset in new[] { new Vector2(4f, 4.2f), new Vector2(6.5f, 2.5f), new Vector2(7.8f, -2.2f) })
            {
                Obj("Tree", Art.TreeBig, WeddingCenter + offset, null);
                Obj("Tree", Art.TreeBig, WeddingCenter + new Vector2(-offset.x, offset.y), null);
            }
        }

        void FillWeddingWater(float halfWidth, float halfHeight)
        {
            int left = Mathf.Max(MapW + 2, Mathf.FloorToInt(WeddingIslandCenter.x - halfWidth));
            int bottom = Mathf.FloorToInt(WeddingIslandCenter.y - halfHeight);
            int right = Mathf.CeilToInt(WeddingIslandCenter.x + halfWidth);
            int top = Mathf.CeilToInt(WeddingIslandCenter.y + halfHeight);
            var visible = new RectInt(left, bottom, right - left, top - bottom);
            if (visible == weddingWater) return;

            foreach (var cell in visible.allPositionsWithin)
                if (!weddingWater.Contains(cell)) waterMap.SetTile(V3(cell), waterFrames[waterFrame]);
            weddingWater = visible;
        }

        // ======================= characters =======================

        void BuildCharacters()
        {
            PlayerAnim = MakeChar("Player", WakePos, LookPlayer, false);
            PlayerAnim.SeatedSprite = People.BuildSeated(LookPlayer);
            var col = PlayerAnim.gameObject.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(0.55f, 0.3f);
            col.offset = new Vector2(0f, 0.15f);
            Player = PlayerAnim.gameObject.AddComponent<PlayerMovement>();
            Player.MoveSpeed = Tuning.MoveSpeed;
            Player.anim = PlayerAnim;

            Mom = MakeChar("Mom", MomStart, LookMom, true);
            MomI = AddInteract(Mom.gameObject, Vector2.zero, "Talk", 1.3f, null, () => Run(MomTalk()));

            Friend = MakeChar("Theo", new Vector2(12.5f, 22.5f), LookTheo, true);
            FriendI = AddInteract(Friend.gameObject, Vector2.zero, "Talk", 1.4f, null, () => Run(FriendTalk()));

            Clara = MakeChar("Clara", ClaraHome, LookClara, true);
            Clara.SeatedSprite = People.BuildSeated(LookClara);
            Clara.Seated = true;
            ClaraI = AddInteract(Clara.gameObject, Vector2.zero, "Talk", 1.4f, null, () => Run(ClaraTalk()), 1.4f);

            Ben = MakeChar("Ben", new Vector2(28.5f, 22.5f), LookBen, true);
            BenI = AddInteract(Ben.gameObject, Vector2.zero, "Talk", 1.4f, null, () => Run(BenTalk()));

            Cashier = MakeChar("Cashier", ShopCounterPos + Vector2.up * 0.6875f, LookCashier, false);

            Farmer = MakeChar("Farmer", new Vector2(35.2f, 9.9f), LookFarmer, true);
            FarmerI = AddInteract(Farmer.gameObject, Vector2.zero, "Talk", 1.4f, null, () => Run(FarmerTalk()));
        }

        public static readonly Look LookPlayer = new Look { Hair = Art.Hex("#5a3a28"), Shirt = Art.Hex("#5b8fd9"), Pants = Art.Hex("#3f4470") };
        public static readonly Look LookClara = new Look { Skin = Art.Hex("#f7d3bb"), Hair = Art.Hex("#d9703c"), Style = HairStyle.Long, Shirt = Art.Hex("#ff8fb1"), Dress = true, Bow = true, BowColor = Art.Hex("#ffffff"), Shoes = Art.Hex("#c94a77") };
        public static readonly Look LookMom = new Look { Hair = Art.Hex("#8a6a5a"), Style = HairStyle.Bun, Shirt = Art.Hex("#9b7fd1"), Dress = true, Apron = true, ApronColor = Art.Hex("#fff6ea") };
        public static readonly Look LookTheo = new Look { Skin = Art.Hex("#c98e66"), Hair = Art.Hex("#2e2a3a"), Style = HairStyle.Spiky, Shirt = Art.Hex("#5fbf73"), Pants = Art.Hex("#5a4a3a") };
        public static readonly Look LookBen = new Look { Hair = Art.Hex("#e0b04a"), Shirt = Art.Hex("#f2994a"), Pants = Art.Hex("#3f4470") };
        public static readonly Look LookCashier = new Look { Skin = Art.Hex("#e8b48e"), Hair = Art.Hex("#3a2a2a"), Style = HairStyle.Bun, Shirt = Art.Hex("#c94a77"), Dress = true, Apron = true, ApronColor = Art.Hex("#fff1f5") };
        public static readonly Look LookFarmer = new Look { Skin = Art.Hex("#e0a67c"), Hair = Art.Hex("#9a9090"), Shirt = Art.Hex("#d1495b"), Pants = Art.Hex("#4a6fa5"), StrawHat = true, Mustache = true };

        public CharacterAnim MakeChar(string name, Vector2 pos, Look look, bool solid)
        {
            var go = new GameObject(name);
            go.transform.SetParent(worldRoot);
            go.transform.position = pos;

            var vis = new GameObject("Visual");
            vis.transform.SetParent(go.transform, false);
            var body = vis.AddComponent<SpriteRenderer>();

            var sh = new GameObject("Shadow");
            sh.transform.SetParent(go.transform, false);
            var shr = sh.AddComponent<SpriteRenderer>();
            shr.sprite = Art.Shadow;

            var anim = go.AddComponent<CharacterAnim>();
            anim.Body = body;
            anim.Visual = vis.transform;
            anim.Shadow = shr;
            anim.Frames = People.Build(look);
            body.sprite = anim.Frames[0, 0];

            if (solid)
            {
                var bc = go.AddComponent<BoxCollider2D>();
                bc.size = new Vector2(0.6f, 0.35f);
                bc.offset = new Vector2(0f, 0.17f);
            }
            return anim;
        }

        // ======================= building blocks =======================

        // A Sprout Lands house with a front wall, door and windows.
        // (x0, yBase) is the bottom-left of the front wall. Width is in tiles.
        void House(string name, float x0, float yBase, int w, int door, int[] windows, bool chimney, int roofRows = 5)
        {
            var root = new GameObject(name);
            root.transform.SetParent(worldRoot);
            int order = Sort.Order(yBase);
            float eaves = yBase + 5f / 16f;   // the wall tucks 5px under the shingles
            for (int cx = 0; cx < w; cx++)
            {
                int col = cx == 0 ? 0 : cx == w - 1 ? 2 : 1;
                float x = x0 + cx + 0.5f;
                Piece(root, Art.Cell(Art.TexHouse, col, 3), new Vector2(x, yBase + 0.5f), order);
                if (cx == door) Piece(root, Art.Cell(Art.TexHouse, 3, 1), new Vector2(x, yBase + 0.5f), order + 1);
                else if (Array.IndexOf(windows, cx) >= 0) Piece(root, Art.Cell(Art.TexHouse, 1, 0), new Vector2(x, yBase + 0.5f), order + 1);
                for (int r = 0; r < roofRows; r++)
                {
                    int row = r == roofRows - 1 ? 0 : 4 - r;
                    Piece(root, Art.Cell(Art.TexRoof, col, row), new Vector2(x, eaves + r + 0.5f), order + 2);
                }
            }
            if (chimney) Piece(root, Art.Cell(Art.TexRoof, 6, 0), new Vector2(x0 + w - 1.5f, eaves + roofRows - 0.9f), order + 3);
            float depth = roofRows + 0.2f;
            var bc = root.AddComponent<BoxCollider2D>();
            bc.offset = new Vector2(x0 + w / 2f, yBase + depth / 2f);
            bc.size = new Vector2(w - 0.7f, depth);
            Reserve(Mathf.FloorToInt(x0) - 1, Mathf.FloorToInt(yBase) - 1,
                Mathf.FloorToInt(x0 + w), Mathf.FloorToInt(yBase + roofRows) + 1);
        }

        void Piece(GameObject parent, Sprite s, Vector2 pos, int order)
        {
            var go = new GameObject("Piece");
            go.transform.SetParent(parent.transform);
            go.transform.position = CharacterAnim.Snap(pos);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
        }

        void Fences(HashSet<Vector2Int> cells)
        {
            foreach (var c in cells)
            {
                int i = Autotile.Fence(cells.Contains(c + Vector2Int.up), cells.Contains(c + Vector2Int.right),
                                       cells.Contains(c + Vector2Int.down), cells.Contains(c + Vector2Int.left));
                Obj("Fence", Art.Cell(Art.TexFences, i % 4, i / 4), new Vector2(c.x + 0.5f, c.y + 0.5f), Sort.Order(c.y + 0.2f));
                blocked.Add(c);
                occupied.Add(c);
            }
        }

        void FenceLine(Vector2Int a, Vector2Int b)
        {
            var cells = new HashSet<Vector2Int>();
            for (int x = Mathf.Min(a.x, b.x); x <= Mathf.Max(a.x, b.x); x++)
                for (int y = Mathf.Min(a.y, b.y); y <= Mathf.Max(a.y, b.y); y++)
                    cells.Add(new Vector2Int(x, y));
            Fences(cells);
        }

        void Tree(Vector2 p, Sprite s)
        {
            if (s == null)
            {
                double r = rng.NextDouble();
                s = r < 0.5 ? Art.TreeBig : r < 0.82 ? Art.TreeSmall : Art.TreeApple;
            }
            bool small = s == Art.TreeSmall;
            Obj("Tree", s, p, null, new Vector2(small ? 0.5f : 0.9f, 0.45f), new Vector2(0f, 0.2f));
            var c = Cell(p);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = 0; dy <= 1; dy++) occupied.Add(new Vector2Int(c.x + dx, c.y + dy));
            treePoints.Add(p);
        }

        bool SpaceFor(Vector2 p, float minDist)
        {
            foreach (var t in treePoints) if ((t - p).sqrMagnitude < minDist * minDist) return false;
            return true;
        }

        void Bush(Vector2 p)
        {
            Obj("Bush", rng.Next(3) == 0 ? Art.BerryBush : Art.Bush, p, null, new Vector2(0.8f, 0.4f), new Vector2(0f, 0.2f));
            occupied.Add(Cell(p));
        }

        void PlaceFlower(Vector2 p, int kind)
        {
            Obj("Flower", Art.Flowers[kind % Art.Flowers.Length], p, Sort.GroundDecor - Mathf.RoundToInt(p.y));
        }

        GameObject Obj(string name, Sprite sprite, Vector2 pos, int? order, Vector2? colSize = null, Vector2? colOffset = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(worldRoot);
            go.transform.position = CharacterAnim.Snap(pos);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order ?? Sort.Order(pos.y);
            if (colSize.HasValue)
            {
                var bc = go.AddComponent<BoxCollider2D>();
                bc.size = colSize.Value;
                bc.offset = colOffset ?? Vector2.zero;
            }
            return go;
        }

        GameObject Prop(string name, Sprite sprite, Vector2 pos, int? order, Vector2? colSize, Vector2? colOffset)
        {
            return Obj(name, sprite, pos, order, colSize, colOffset);
        }

        Interactable AddInteract(GameObject go, Vector2 pos, string prompt, float radius, Func<bool> available, Action use, float markerHeight = 1.7f)
        {
            if (go.transform.parent == null)
            {
                go.transform.SetParent(worldRoot);
                go.transform.position = pos;
            }
            var i = go.AddComponent<Interactable>();
            i.Prompt = prompt;
            i.Radius = radius;
            i.IsAvailable = available;
            i.OnUse = use;
            i.MarkerHeight = markerHeight;
            return i;
        }

        // ======================= terrain helpers =======================

        Tilemap MakeTilemap(GameObject parent, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var tm = go.AddComponent<Tilemap>();
            var r = go.AddComponent<TilemapRenderer>();
            r.sortingOrder = order;
            return tm;
        }

        Tile TileOf(Texture2D t, int col, int row) { return TileFromSprite(Art.Cell(t, col, row)); }

        Tile TileFromSprite(Sprite s)
        {
            int key = s.GetInstanceID();
            Tile t;
            if (tiles.TryGetValue(key, out t)) return t;
            t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = s;
            tiles[key] = t;
            return t;
        }

        static Vector3Int V3(Vector2Int c) { return new Vector3Int(c.x, c.y, 0); }
        static Vector2Int Cell(Vector2 p) { return new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)); }

        Tile GrassTileFor(Vector2Int c)
        {
            Func<int, int, bool> L = (dx, dy) => land.Contains(new Vector2Int(c.x + dx, c.y + dy));
            int idx = Autotile.GrassTile(L(0, 1), L(1, 0), L(0, -1), L(-1, 0), L(1, 1), L(1, -1), L(-1, -1), L(-1, 1));
            if (idx == 12)
            {
                double r = rng.NextDouble();
                if (r < 0.06) return TileOf(Art.TexGrass, rng.Next(0, 3), 5 + rng.Next(2));     // tufts
                if (r < 0.09) return TileOf(Art.TexGrass, 3 + rng.Next(3), 5 + rng.Next(2));    // soft patches
            }
            return TileOf(Art.TexGrass, idx % 11, idx / 11);
        }

        Tile DirtTileFor(Vector2Int c, HashSet<Vector2Int> set)
        {
            Func<int, int, bool> P = (dx, dy) => set.Contains(new Vector2Int(c.x + dx, c.y + dy));
            int idx = Autotile.DirtTile(P(0, 1), P(1, 0), P(0, -1), P(-1, 0), P(1, 1), P(1, -1), P(-1, -1), P(-1, 1));
            if (idx == 12 && rng.NextDouble() < 0.25) return TileOf(Art.TexDirt, rng.Next(0, 3), 5 + rng.Next(2));
            return TileOf(Art.TexDirt, idx % 11, idx / 11);
        }

        void DecorateGrass(int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x < x1; x++)
                for (int y = y0; y < y1; y++)
                {
                    var c = new Vector2Int(x, y);
                    if (!Interior(c) || path.Contains(c) || field.Contains(c) || hill.Contains(c)) continue;
                    if (rng.NextDouble() < 0.05)
                        overlayMap.SetTile(V3(c), TileOf(Art.TexGrass, 6 + rng.Next(3), 5 + rng.Next(2)));
                }
        }

        bool Interior(Vector2Int c)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (!land.Contains(new Vector2Int(c.x + dx, c.y + dy))) return false;
            return true;
        }

        int CoastDistance(Vector2Int c)
        {
            for (int r = 1; r <= 4; r++)
                for (int dx = -r; dx <= r; dx++)
                    for (int dy = -r; dy <= r; dy++)
                    {
                        var n = new Vector2Int(c.x + dx, c.y + dy);
                        if (!land.Contains(n) && (n.x < 4 || n.x > 45 || n.y < 4 || n.y > 31)) return r;
                    }
            return 99;
        }

        void FlushBlocked()
        {
            foreach (var c in blocked) blockMap.SetTile(V3(c), blockTile);
        }

        void FillRect(HashSet<Vector2Int> set, int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    set.Add(new Vector2Int(x, y));
        }

        void ClearRect(HashSet<Vector2Int> set, int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    set.Remove(new Vector2Int(x, y));
        }

        void PathRect(int x0, int y0, int x1, int y1) { FillRect(path, x0, y0, x1, y1); }

        void Ellipse(HashSet<Vector2Int> set, Vector2 center, float rx, float ry, bool add)
        {
            for (int x = Mathf.FloorToInt(center.x - rx - 1); x <= Mathf.CeilToInt(center.x + rx + 1); x++)
                for (int y = Mathf.FloorToInt(center.y - ry - 1); y <= Mathf.CeilToInt(center.y + ry + 1); y++)
                {
                    float dx = (x + 0.5f - center.x) / rx, dy = (y + 0.5f - center.y) / ry;
                    if (dx * dx + dy * dy > 1f) continue;
                    var c = new Vector2Int(x, y);
                    if (add) set.Add(c); else set.Remove(c);
                }
        }

        void Reserve(int x0, int y0, int x1, int y1) { FillRect(occupied, x0, y0, x1, y1); }

        bool NearPath(Vector2 p, float r)
        {
            int x0 = Mathf.FloorToInt(p.x - r), x1 = Mathf.FloorToInt(p.x + r);
            int y0 = Mathf.FloorToInt(p.y - r), y1 = Mathf.FloorToInt(p.y + r);
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    var c = new Vector2Int(x, y);
                    if (path.Contains(c) || field.Contains(c) || walkWater.Contains(c)) return true;
                }
            return false;
        }

        bool NearWater(Vector2 p, float r)
        {
            int x0 = Mathf.FloorToInt(p.x - r), x1 = Mathf.FloorToInt(p.x + r);
            int y0 = Mathf.FloorToInt(p.y - r), y1 = Mathf.FloorToInt(p.y + r);
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    if (!land.Contains(new Vector2Int(x, y))) return true;
            return false;
        }

        float Rand(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    }
}
