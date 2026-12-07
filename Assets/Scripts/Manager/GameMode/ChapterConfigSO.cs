using UnityEngine;

public enum ChapterThemeType
{
    Forest = 0,
    Desert = 1,
    Volcano = 2,
    DarkCitadel = 3
}

[CreateAssetMenu(fileName = "ChapterConfig", menuName = "Game Data/Chapter Config")]
public class ChapterConfigSO : ScriptableObject
{
    [Header("Chapter Identity")]
    public int ChapterID = 1;
    public ChapterThemeType ThemeType = ChapterThemeType.Forest;
    public string ChapterName = "FRONTIER FOREST";
    [TextArea(2, 3)]
    public string StoryHook = "The King's decree calls heroes forth. Break the frontier siege and fell the Stone Golem.";

    [Header("Story Map Visuals (Resources Lazy Load)")]
    [Tooltip("Đường dẫn trong Resources (không có phần mở rộng), ví dụ: StoryMaps/Map_Ch1_Forest")]
    public string MapBackgroundResourcePath;
    [Tooltip("Sprite dự phòng nếu muốn gán trực tiếp trong Inspector thay vì nạp từ Resources.")]
    public Sprite MapBackgroundSprite;
    public Color MapBackgroundTint = Color.white;
    public Color CloudSeamColor = new Color(0.92f, 0.90f, 0.84f, 0.96f);
    public Sprite CloudSeamSpriteOverride;

    [Tooltip("Tọa độ chuẩn hóa (x: 0..1 từ trái sang phải, y: 0..1 từ đáy lên đỉnh) cho 5 node màn chơi trên bản đồ Chapter.")]
    public Vector2[] NodeNormalizedPositions = new Vector2[5]
    {
        new Vector2(0.46f, 0.14f),
        new Vector2(0.55f, 0.28f),
        new Vector2(0.45f, 0.43f),
        new Vector2(0.56f, 0.56f),
        new Vector2(0.50f, 0.68f)
    };

    [Header("Battle Arena Visuals & Audio")]
    [Tooltip("Đường dẫn trong Resources cho nền chiến đấu (tùy chọn), ví dụ: BattleBGs/BattleBG_Ch2_Desert")]
    public string BattleBackgroundResourcePath;
    public Sprite BattleBackgroundSprite;
    public Color BattleBackgroundTint = Color.white;
    public Color AccentColor = new Color(0.24f, 0.72f, 0.38f, 1f);
    public AudioClip BattleMusicOverride;
    public AudioClip BossMusicOverride;

    [Header("Stages (5 Levels per Chapter)")]
    public LevelConfig[] Levels;

    public int GetFirstLevelID()
    {
        if (Levels != null && Levels.Length > 0 && Levels[0] != null)
        {
            return Levels[0].LevelID;
        }
        return (Mathf.Max(1, ChapterID) - 1) * 5 + 1;
    }

    public int GetRequiredClearLevelToUnlock()
    {
        return Mathf.Max(0, GetFirstLevelID() - 1);
    }

    public Sprite LoadMapBackgroundSprite()
    {
        if (!string.IsNullOrEmpty(MapBackgroundResourcePath))
        {
            Sprite loaded = Resources.Load<Sprite>(MapBackgroundResourcePath);
            if (loaded != null) return loaded;
        }
        return MapBackgroundSprite;
    }

    [System.NonSerialized] private Sprite cachedRuntimeBattleSprite;

    public Sprite LoadBattleBackgroundSprite()
    {
        if (!string.IsNullOrEmpty(BattleBackgroundResourcePath))
        {
            Sprite loaded = Resources.Load<Sprite>(BattleBackgroundResourcePath);
            if (loaded != null) return loaded;

            if (cachedRuntimeBattleSprite != null) return cachedRuntimeBattleSprite;
            Texture2D tex = Resources.Load<Texture2D>(BattleBackgroundResourcePath);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                cachedRuntimeBattleSprite = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                return cachedRuntimeBattleSprite;
            }
        }
        return BattleBackgroundSprite;
    }
}
