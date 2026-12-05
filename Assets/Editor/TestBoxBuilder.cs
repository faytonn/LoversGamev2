using UnityEditor;
using UnityEngine;

// Menu: Tools > Build Test Box
// Builds a small walled box with a movable player square in the open scene.
public static class TestBoxBuilder
{
    const string Folder = "Assets/TestBox";
    const string SpritePath = Folder + "/Square.png";

    [MenuItem("Tools/Build Test Box")]
    static void Build()
    {
        Sprite square = GetOrCreateSquareSprite();

        var root = new GameObject("TestBox");
        Undo.RegisterCreatedObjectUndo(root, "Build Test Box");

        const float size = 8f;       // inner box size in world units
        const float wall = 0.5f;     // wall thickness
        float h = size / 2f + wall / 2f;
        Color wallColor = new Color(0.35f, 0.25f, 0.2f);

        MakeBlock("Floor", root.transform, square, Vector2.zero, new Vector2(size, size),
                  new Color(0.55f, 0.75f, 0.45f), false, -1);

        MakeBlock("Wall_Top",    root.transform, square, new Vector2(0,  h), new Vector2(size + wall * 2, wall), wallColor, true, 0);
        MakeBlock("Wall_Bottom", root.transform, square, new Vector2(0, -h), new Vector2(size + wall * 2, wall), wallColor, true, 0);
        MakeBlock("Wall_Left",   root.transform, square, new Vector2(-h, 0), new Vector2(wall, size),            wallColor, true, 0);
        MakeBlock("Wall_Right",  root.transform, square, new Vector2( h, 0), new Vector2(wall, size),            wallColor, true, 0);

        GameObject player = MakeBlock("Player", root.transform, square, Vector2.zero, new Vector2(0.8f, 0.8f),
                                      new Color(0.9f, 0.4f, 0.5f), true, 1);
        player.AddComponent<PlayerMovement>(); // also adds Rigidbody2D
        var rb = player.GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        if (Camera.main != null)
        {
            Camera.main.orthographic = true;
            Camera.main.orthographicSize = size / 2f + 1f;
            Camera.main.transform.position = new Vector3(0, 0, -10);
        }

        Selection.activeGameObject = player;
    }

    static GameObject MakeBlock(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 scale,
                                Color color, bool solid, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(scale.x, scale.y, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;

        if (solid) go.AddComponent<BoxCollider2D>();
        return go;
    }

    static Sprite GetOrCreateSquareSprite()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        if (existing != null) return existing;

        System.IO.Directory.CreateDirectory(Folder);
        var tex = new Texture2D(4, 4);
        var pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        System.IO.File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(SpritePath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 4; // 4px = 1 world unit
        importer.filterMode = FilterMode.Point;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
    }
}
