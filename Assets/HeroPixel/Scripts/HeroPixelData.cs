using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dữ liệu 24 frame ring + hero từ bộ HeroPixel, nạp từ Resources/HeroPixelData.asset
/// để hiển thị nhân vật đứng trên bệ ở màn hình Home và Equipment.
/// </summary>
public class HeroPixelData : ScriptableObject
{
    public Sprite[] ringFrames;
    public Sprite[] heroFrames;

    private static readonly Vector2 DefaultPivot = new Vector2(0.5f, 0.184f);
    private static readonly Vector2 BaseSize = new Vector2(214f, 174f);

    public static GameObject CreateUIHeroDisplay(Transform parent, Vector2 anchoredPosition, float scaleMultiplier = 2.5f)
    {
        HeroPixelData data = Resources.Load<HeroPixelData>("HeroPixelData");
        if (data == null || data.heroFrames == null || data.heroFrames.Length == 0 || parent == null)
        {
            return null;
        }

        Transform existing = parent.Find("HeroPixelDisplay");
        if (existing != null) Object.Destroy(existing.gameObject);

        GameObject root = new GameObject("HeroPixelDisplay", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        RectTransform rootRt = (RectTransform)root.transform;
        rootRt.anchorMin = new Vector2(0.5f, 0.5f);
        rootRt.anchorMax = new Vector2(0.5f, 0.5f);
        rootRt.pivot = DefaultPivot;
        rootRt.anchoredPosition = anchoredPosition;
        rootRt.sizeDelta = BaseSize * scaleMultiplier;

        CreateLayer(root.transform, "ring", data.ringFrames, scaleMultiplier);
        CreateLayer(root.transform, "hero", data.heroFrames, scaleMultiplier);
        return root;
    }

    private static void CreateLayer(Transform parent, string layerName, Sprite[] frames, float scaleMultiplier)
    {
        if (frames == null || frames.Length == 0) return;

        GameObject go = new GameObject(layerName, typeof(RectTransform), typeof(Image), typeof(SpriteLoop));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = DefaultPivot;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = go.GetComponent<Image>();
        img.sprite = frames[0];
        img.preserveAspect = true;
        img.raycastTarget = false;

        SpriteLoop loop = go.GetComponent<SpriteLoop>();
        loop.frames = frames;
        loop.fps = 12f;
    }
}
