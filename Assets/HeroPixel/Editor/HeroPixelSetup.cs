using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class HeroPixelSetup
{
    const string Root = "Assets/HeroPixel";
    static readonly Vector2 Pivot = new Vector2(0.5f, 0.184f); // tam be
    static readonly Vector2 Size = new Vector2(214, 174);

    [MenuItem("Tools/Hero Pixel/Build HeroPixelData Asset")]
    public static void BuildHeroPixelDataAsset()
    {
        const string assetPath = "Assets/Resources/HeroPixelData.asset";
        HeroPixelData data = AssetDatabase.LoadAssetAtPath<HeroPixelData>(assetPath);
        bool isNew = data == null;
        if (isNew)
        {
            data = ScriptableObject.CreateInstance<HeroPixelData>();
        }

        data.ringFrames = Load("ring");
        data.heroFrames = Load("hero");

        if (isNew)
        {
            AssetDatabase.CreateAsset(data, assetPath);
        }
        else
        {
            EditorUtility.SetDirty(data);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[HeroPixelSetup] Đã tạo/cập nhật Assets/Resources/HeroPixelData.asset (24 ring + 24 hero frames).");
    }

    [MenuItem("Tools/Hero Pixel/Tao tren Canvas (UI)")]
    static void CreateUI()
    {
        var canvas = Selection.activeGameObject
            ? Selection.activeGameObject.GetComponentInParent<Canvas>() : null;
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Hero Pixel", "Hay chon mot Canvas (hoac object con cua no) trong Hierarchy.", "OK");
            return;
        }
        var root = new GameObject("HeroDisplay", typeof(RectTransform));
        root.transform.SetParent(Selection.activeGameObject.transform, false);
        foreach (var name in new[] { "ring", "hero" })
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(SpriteLoop));
            go.transform.SetParent(root.transform, false);
            var rt = (RectTransform)go.transform;
            rt.pivot = Pivot;
            rt.sizeDelta = Size * 3; // phong nguyen 3 lan, doi neu can
            var frames = Load(name);
            go.GetComponent<Image>().sprite = frames[0];
            go.GetComponent<Image>().raycastTarget = false;
            go.GetComponent<SpriteLoop>().frames = frames;
        }
        Undo.RegisterCreatedObjectUndo(root, "Create HeroDisplay");
        Selection.activeGameObject = root;
    }

    [MenuItem("Tools/Hero Pixel/Tao trong Scene (SpriteRenderer)")]
    static void CreateWorld()
    {
        var root = new GameObject("HeroDisplay");
        int order = 0;
        foreach (var name in new[] { "ring", "hero" })
        {
            var go = new GameObject(name, typeof(SpriteRenderer), typeof(SpriteLoop));
            go.transform.SetParent(root.transform, false);
            var frames = Load(name);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.sortingOrder = order++;
            go.GetComponent<SpriteLoop>().frames = frames;
        }
        Undo.RegisterCreatedObjectUndo(root, "Create HeroDisplay");
        Selection.activeGameObject = root;
    }

    // Cai dat import chuan pixel art roi tra ve 24 sprite
    static Sprite[] Load(string name)
    {
        return Enumerable.Range(0, 24).Select(i =>
        {
            string path = $"{Root}/Frames/{name}_{i:00}.png";
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 32;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = Pivot;
            s.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }).ToArray();
    }
}
