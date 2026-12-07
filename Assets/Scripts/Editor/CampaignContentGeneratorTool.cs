#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Công cụ Editor tự động tạo/cập nhật trọn bộ dữ liệu 4 Chapter (20 màn) & 12 Enemy/Boss SO
/// tại Resources/SO/ mà không ghi đè sprite/animator tùy chỉnh người dùng đã gán.
/// Menu: Tools > Hero Adventure > Generate 4-Chapter Content
/// </summary>
public static class CampaignContentGeneratorTool
{
    private const string CHAR_SO_DIR = "Assets/Resources/SO/CharacterInfo";
    private const string LEVEL_SO_DIR = "Assets/Resources/SO/LevelInfo";
    private const string CHAPTER_SO_DIR = "Assets/Resources/SO/ChapterInfo";

    [MenuItem("Tools/Hero Adventure/Generate 4-Chapter Content")]
    public static void GenerateAllFromMenu()
    {
        GenerateAllCore(showDialog: true);
    }

    public static void GenerateAllBatch()
    {
        GenerateAllCore(showDialog: false);
    }

    private static void GenerateAllCore(bool showDialog)
    {
        EnsureFolder(CHAR_SO_DIR);
        EnsureFolder(LEVEL_SO_DIR);
        EnsureFolder(CHAPTER_SO_DIR);

        // 1. Nạp 4 Enemy/Boss gốc của Chapter 1 làm fallback visual cho các SO mới chưa gắn sprite riêng
        CharacterInfoSO slimeBase = AssetDatabase.LoadAssetAtPath<CharacterInfoSO>($"{CHAR_SO_DIR}/Slime.asset");
        CharacterInfoSO skeletonBase = AssetDatabase.LoadAssetAtPath<CharacterInfoSO>($"{CHAR_SO_DIR}/Skeleton.asset");
        CharacterInfoSO orcBase = AssetDatabase.LoadAssetAtPath<CharacterInfoSO>($"{CHAR_SO_DIR}/Orc.asset");
        CharacterInfoSO golemBase = AssetDatabase.LoadAssetAtPath<CharacterInfoSO>($"{CHAR_SO_DIR}/Golem.asset");

        if (golemBase != null)
        {
            if (string.IsNullOrEmpty(golemBase.displayName)) golemBase.displayName = "Stone Golem";
            golemBase.bossSkillType = BossSkillArchetype.StoneLock;
            EditorUtility.SetDirty(golemBase);
        }

        // 2. Tạo/cập nhật 12 Enemy/Boss SO cho Chapter 2, 3, 4 (chỉ gán anim/sprite fallback nếu còn null)
        // Chapter 2: Ancient Desert
        CharacterInfoSO desertSlime = CreateOrUpdateEnemySO("DesertSlime", "Sand Slime", 82f, 4f, 6f, 12f, 7f, 50f,
            BossSkillArchetype.StoneLock, new Color(1.00f, 0.86f, 0.48f, 1f), 1.00f, slimeBase);
        CharacterInfoSO mummy = CreateOrUpdateEnemySO("Mummy", "Cursed Mummy", 108f, 10f, 7f, 15f, 14f, 55f,
            BossSkillArchetype.StoneLock, Color.white, 1.00f, skeletonBase);
        CharacterInfoSO desertRaider = CreateOrUpdateEnemySO("DesertRaider", "Desert Raider", 152f, 14f, 9f, 19f, 12f, 55f,
            BossSkillArchetype.StoneLock, new Color(0.98f, 0.72f, 0.42f, 1f), 1.00f, orcBase);
        CharacterInfoSO desertBoss = CreateOrUpdateEnemySO("DesertBoss", "Desert Overlord", 310f, 36f, 10f, 23f, 12f, 60f,
            BossSkillArchetype.SandstormDrain, new Color(1.00f, 0.78f, 0.36f, 1f), 1.08f, golemBase);

        // Chapter 3: Volcanic Peak
        CharacterInfoSO lavaSlime = CreateOrUpdateEnemySO("LavaSlime", "Magma Slime", 96f, 6f, 7f, 14f, 10f, 55f,
            BossSkillArchetype.StoneLock, new Color(1.00f, 0.48f, 0.24f, 1f), 1.00f, slimeBase);
        CharacterInfoSO emberSkeleton = CreateOrUpdateEnemySO("EmberSkeleton", "Ember Skeleton", 126f, 12f, 8f, 17f, 16f, 60f,
            BossSkillArchetype.StoneLock, new Color(1.00f, 0.50f, 0.34f, 1f), 1.00f, skeletonBase);
        CharacterInfoSO lavaOrc = CreateOrUpdateEnemySO("LavaOrc", "Volcanic Brute", 172f, 18f, 10f, 21f, 13f, 60f,
            BossSkillArchetype.StoneLock, new Color(1.00f, 0.42f, 0.26f, 1f), 1.02f, orcBase);
        CharacterInfoSO crimsonDragon = CreateOrUpdateEnemySO("CrimsonDragonBoss", "Crimson Dragon", 350f, 42f, 11f, 25f, 14f, 65f,
            BossSkillArchetype.DragonInferno, new Color(1.00f, 0.30f, 0.18f, 1f), 1.18f, golemBase);

        // Chapter 4: Dark Citadel
        CharacterInfoSO darkSkeleton = CreateOrUpdateEnemySO("DarkSkeleton", "Dread Knight", 118f, 12f, 9f, 16f, 18f, 60f,
            BossSkillArchetype.StoneLock, new Color(0.76f, 0.56f, 1.00f, 1f), 1.00f, skeletonBase);
        CharacterInfoSO shadowOrc = CreateOrUpdateEnemySO("ShadowOrc", "Shadow Executioner", 185f, 22f, 11f, 22f, 14f, 65f,
            BossSkillArchetype.StoneLock, new Color(0.66f, 0.48f, 0.96f, 1f), 1.04f, orcBase);
        CharacterInfoSO citadelGuard = CreateOrUpdateEnemySO("CitadelGuard", "Citadel Warden", 220f, 30f, 12f, 23f, 12f, 65f,
            BossSkillArchetype.StoneLock, new Color(0.72f, 0.62f, 0.94f, 1f), 0.94f, golemBase);
        CharacterInfoSO demonKing = CreateOrUpdateEnemySO("DemonKingBoss", "Demon King", 395f, 50f, 12f, 27f, 16f, 70f,
            BossSkillArchetype.DemonKingDominion, new Color(0.84f, 0.28f, 0.98f, 1f), 1.24f, golemBase);

        // 3. Cập nhật ChapterID cho Level 1..5 gốc (KHÔNG thay đổi cân bằng cũ của Ch.1)
        LevelConfig[] ch1Levels = new LevelConfig[5];
        for (int i = 1; i <= 5; i++)
        {
            LevelConfig lv = AssetDatabase.LoadAssetAtPath<LevelConfig>($"{LEVEL_SO_DIR}/Level{i}.asset");
            if (lv != null)
            {
                lv.ChapterID = 1;
                EditorUtility.SetDirty(lv);
                ch1Levels[i - 1] = lv;
            }
        }

        // 4. Tạo/cập nhật Level 6..10 (Chapter 2 – Ancient Desert)
        LevelConfig[] ch2Levels = new LevelConfig[5];
        ch2Levels[0] = CreateOrUpdateLevelSO(6,  2, false, 3, 1.38f, 0.06f, 130, 8,  210, new List<CharacterInfoSO> { desertSlime, mummy }, null);
        ch2Levels[1] = CreateOrUpdateLevelSO(7,  2, false, 3, 1.46f, 0.06f, 155, 9,  230, new List<CharacterInfoSO> { desertSlime, mummy, desertRaider }, null);
        ch2Levels[2] = CreateOrUpdateLevelSO(8,  2, false, 3, 1.54f, 0.07f, 180, 10, 260, new List<CharacterInfoSO> { mummy, desertRaider }, null);
        ch2Levels[3] = CreateOrUpdateLevelSO(9,  2, false, 3, 1.62f, 0.07f, 210, 12, 290, new List<CharacterInfoSO> { mummy, desertRaider }, null);
        ch2Levels[4] = CreateOrUpdateLevelSO(10, 2, true,  3, 1.68f, 0.08f, 320, 16, 400, new List<CharacterInfoSO> { mummy, desertRaider }, desertBoss);

        // 5. Tạo/cập nhật Level 11..15 (Chapter 3 – Volcanic Peak)
        LevelConfig[] ch3Levels = new LevelConfig[5];
        ch3Levels[0] = CreateOrUpdateLevelSO(11, 3, false, 3, 1.88f, 0.07f, 230, 11, 320, new List<CharacterInfoSO> { lavaSlime, emberSkeleton }, null);
        ch3Levels[1] = CreateOrUpdateLevelSO(12, 3, false, 3, 2.00f, 0.07f, 260, 12, 350, new List<CharacterInfoSO> { lavaSlime, emberSkeleton, lavaOrc }, null);
        ch3Levels[2] = CreateOrUpdateLevelSO(13, 3, false, 3, 2.12f, 0.08f, 290, 14, 380, new List<CharacterInfoSO> { emberSkeleton, lavaOrc }, null);
        ch3Levels[3] = CreateOrUpdateLevelSO(14, 3, false, 3, 2.24f, 0.08f, 330, 15, 420, new List<CharacterInfoSO> { emberSkeleton, lavaOrc }, null);
        ch3Levels[4] = CreateOrUpdateLevelSO(15, 3, true,  3, 2.36f, 0.09f, 460, 22, 560, new List<CharacterInfoSO> { emberSkeleton, lavaOrc }, crimsonDragon);

        // 6. Tạo/cập nhật Level 16..20 (Chapter 4 – Dark Citadel)
        LevelConfig[] ch4Levels = new LevelConfig[5];
        ch4Levels[0] = CreateOrUpdateLevelSO(16, 4, false, 3, 2.24f, 0.08f, 360, 14, 460, new List<CharacterInfoSO> { darkSkeleton, shadowOrc }, null);
        ch4Levels[1] = CreateOrUpdateLevelSO(17, 4, false, 3, 2.36f, 0.08f, 400, 16, 500, new List<CharacterInfoSO> { darkSkeleton, shadowOrc, citadelGuard }, null);
        ch4Levels[2] = CreateOrUpdateLevelSO(18, 4, false, 3, 2.48f, 0.09f, 440, 18, 550, new List<CharacterInfoSO> { shadowOrc, citadelGuard }, null);
        ch4Levels[3] = CreateOrUpdateLevelSO(19, 4, false, 3, 2.58f, 0.09f, 490, 20, 600, new List<CharacterInfoSO> { shadowOrc, citadelGuard }, null);
        ch4Levels[4] = CreateOrUpdateLevelSO(20, 4, true,  3, 2.66f, 0.10f, 700, 35, 850, new List<CharacterInfoSO> { shadowOrc, citadelGuard }, demonKing);

        // 7. Tạo/cập nhật Chapter1..4.asset với tọa độ đường mòn chữ S khớp chính xác ảnh bản đồ
        CreateOrUpdateChapterSO(
            chapterId: 1,
            theme: ChapterThemeType.Forest,
            name: "FRONTIER FOREST",
            storyHook: "The King's decree calls heroes forth. Break the frontier siege and fell the Stone Golem.",
            mapResPath: "StoryMaps/Map_Ch1_Forest",
            battleBgResPath: "BattleBGs/BattleBG_Ch1_Forest",
            mapTint: Color.white,
            battleTint: Color.white,
            cloudColor: new Color(0.92f, 0.88f, 0.78f, 0.96f),
            accentColor: new Color(0.32f, 0.84f, 0.46f, 1f),
            nodePositions: new Vector2[]
            {
                new Vector2(0.46f, 0.12f),
                new Vector2(0.56f, 0.25f),
                new Vector2(0.43f, 0.36f),
                new Vector2(0.57f, 0.49f),
                new Vector2(0.50f, 0.67f)
            },
            levels: ch1Levels);

        CreateOrUpdateChapterSO(
            chapterId: 2,
            theme: ChapterThemeType.Desert,
            name: "ANCIENT DESERT",
            storyHook: "Cross the scorched ruins, endure the sandstorm, and overthrow the Desert Overlord.",
            mapResPath: "StoryMaps/Map_Ch2_Desert",
            battleBgResPath: "BattleBGs/BattleBG_Ch2_Desert",
            mapTint: Color.white,
            battleTint: Color.white,
            cloudColor: new Color(0.86f, 0.70f, 0.52f, 0.96f),
            accentColor: new Color(0.98f, 0.78f, 0.30f, 1f),
            nodePositions: new Vector2[]
            {
                new Vector2(0.45f, 0.12f),
                new Vector2(0.54f, 0.24f),
                new Vector2(0.46f, 0.39f),
                new Vector2(0.53f, 0.50f),
                new Vector2(0.50f, 0.66f)
            },
            levels: ch2Levels);

        CreateOrUpdateChapterSO(
            chapterId: 3,
            theme: ChapterThemeType.Volcano,
            name: "VOLCANIC PEAK",
            storyHook: "March across the molten caldera and slay the Crimson Dragon guarding the dark pass.",
            mapResPath: "StoryMaps/Map_Ch3_Volcano",
            battleBgResPath: "BattleBGs/BattleBG_Ch3_Volcano",
            mapTint: Color.white,
            battleTint: Color.white,
            cloudColor: new Color(0.52f, 0.38f, 0.66f, 0.96f),
            accentColor: new Color(1.00f, 0.44f, 0.24f, 1f),
            nodePositions: new Vector2[]
            {
                new Vector2(0.45f, 0.12f),
                new Vector2(0.50f, 0.29f),
                new Vector2(0.56f, 0.44f),
                new Vector2(0.48f, 0.54f),
                new Vector2(0.50f, 0.68f)
            },
            levels: ch3Levels);

        CreateOrUpdateChapterSO(
            chapterId: 4,
            theme: ChapterThemeType.DarkCitadel,
            name: "DARK CITADEL",
            storyHook: "Storm the Demon King's fortress and claim the royal bounty to save the realm!",
            mapResPath: "StoryMaps/Map_Ch4_Citadel",
            battleBgResPath: "BattleBGs/BattleBG_Ch4_Citadel",
            mapTint: Color.white,
            battleTint: Color.white,
            cloudColor: new Color(0.36f, 0.24f, 0.56f, 0.96f),
            accentColor: new Color(0.80f, 0.52f, 1.00f, 1f),
            nodePositions: new Vector2[]
            {
                new Vector2(0.34f, 0.21f),
                new Vector2(0.62f, 0.42f),
                new Vector2(0.37f, 0.51f),
                new Vector2(0.48f, 0.59f),
                new Vector2(0.50f, 0.68f)
            },
            levels: ch4Levels);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ConfigureStoryArtImportSettings();
        Debug.Log("[CampaignContentGeneratorTool] Generated/Updated 4 Chapters, 20 Levels, and 12 Chapter 2-4 Enemy/Boss SOs successfully.");

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "4-Chapter Generator",
                "Generated/Updated Chapter 1-4 configs, Level 6-20 configs, and 12 Enemy/Boss CharacterInfoSOs cleanly!",
                "OK");
        }
    }

    public static void GenerateAndRunBalanceReportBatch()
    {
        GenerateAllCore(showDialog: false);
        ConfigureStoryArtImportSettings();
        Run20LevelBalanceReportBatch();
    }

    public static void ConfigureStoryArtImportSettings()
    {
        string[] dirs = new string[] { "Assets/Resources/StoryMaps", "Assets/Resources/BattleBGs" };
        for (int d = 0; d < dirs.Length; d++)
        {
            if (!Directory.Exists(Path.GetFullPath(dirs[d]))) continue;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new string[] { dirs[d] });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                bool dirty = false;
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
                if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
                if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }
        }
    }

    public static void Run20LevelBalanceReportBatch()
    {
        CharacterInfoSO playerSO = Resources.Load<CharacterInfoSO>("SO/CharacterInfo/Player1");
        BalanceConfigSO balanceSO = Resources.Load<BalanceConfigSO>("SO/BalanceConfig");
        LevelConfig[] levels = Resources.LoadAll<LevelConfig>("SO/LevelInfo");
        if (levels == null || levels.Length == 0)
        {
            Debug.LogError("[BalanceBatch] No LevelConfig assets found!");
            return;
        }
        System.Array.Sort(levels, (a, b) => a.LevelID.CompareTo(b.LevelID));

        List<CharacterInfoSO> fallback = new List<CharacterInfoSO>();
        string[] defNames = { "Slime", "Skeleton", "Orc" };
        foreach (string n in defNames)
        {
            CharacterInfoSO s = Resources.Load<CharacterInfoSO>($"SO/CharacterInfo/{n}");
            if (s != null) fallback.Add(s);
        }

        var profiles = new (string label, int lv, int tAtk, int tDef, int tGem, SimGearPreset gear)[]
        {
            ("Ch1_IronLv2",     4,  2, 2, 2, SimGearPreset.Ch1IronSetLv2),
            ("Ch2_FrostLv3",    8,  4, 4, 4, SimGearPreset.MidGameFrostRareSet),
            ("Ch3_PaladinLv4", 12,  7, 7, 7, SimGearPreset.Ch3PaladinEpicLv4),
            ("Ch4_PaladinLv5", 16,  9, 9, 9, SimGearPreset.FullPaladinEpicMaxed),
            ("End_DragonLv5",  18, 10,10,10, SimGearPreset.FullDragonSTierMaxed)
        };

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("=== 20-LEVEL 4-CHAPTER MONTE-CARLO BALANCE MATRIX (300 runs/stage) ===");
        foreach (var p in profiles)
        {
            SimConfig cfg = SimConfig.CreateDefault(balanceSO);
            cfg.PlayerLevel = p.lv;
            cfg.AttackTalentLevel = p.tAtk;
            cfg.DefenseTalentLevel = p.tDef;
            cfg.GemTalentLevel = p.tGem;
            cfg.GearPreset = p.gear;
            cfg.Runs = 300;

            sb.Append($"[{p.label}] ");
            foreach (LevelConfig lv in levels)
            {
                LevelSimulationReport rep = CombatSimulator.SimulateLevel(playerSO, lv, fallback, cfg);
                sb.Append($"L{lv.LevelID}{(lv.IsBossLevel ? "B" : "")}:{rep.WinRatePercent:0}% ");
            }
            sb.AppendLine();
        }

        string reportPath = Path.GetFullPath("Temp/BalanceReport20Levels.txt");
        File.WriteAllText(reportPath, sb.ToString());
        Debug.Log(sb.ToString());
    }

    private static CharacterInfoSO CreateOrUpdateEnemySO(
        string assetName,
        string displayName,
        float maxHp,
        float shield,
        float blockRate,
        float damage,
        float critRate,
        float critDmg,
        BossSkillArchetype bossSkill,
        Color tint,
        float scaleMult,
        CharacterInfoSO visualFallback)
    {
        string path = $"{CHAR_SO_DIR}/{assetName}.asset";
        CharacterInfoSO so = AssetDatabase.LoadAssetAtPath<CharacterInfoSO>(path);
        bool isNew = so == null;
        if (isNew)
        {
            so = ScriptableObject.CreateInstance<CharacterInfoSO>();
            AssetDatabase.CreateAsset(so, path);
        }

        so.displayName = displayName;
        so.bossSkillType = bossSkill;
        so.maxHealth = maxHp;
        so.baseShield = shield;
        so.baseBlockRate = blockRate;
        so.baseDamage = damage;
        so.baseCritRate = critRate;
        so.baseCritDamage = critDmg;

        // Chỉ gán visual fallback khi mới tạo hoặc chưa có anim/sprite tùy chỉnh
        if (visualFallback != null)
        {
            if (so.characterAnim == null) so.characterAnim = visualFallback.characterAnim;
            if (so.defaultCharacterSprite == null) so.defaultCharacterSprite = visualFallback.defaultCharacterSprite;
            if (so.portraitSprite == null) so.portraitSprite = visualFallback.portraitSprite;
            if (isNew)
            {
                so.spriteTint = tint;
                so.visualScaleMultiplier = scaleMult;
                so.needsRuntimeShadow = visualFallback.needsRuntimeShadow;
                so.shadowLocalOffset = visualFallback.shadowLocalOffset;
                so.shadowLocalScale = visualFallback.shadowLocalScale;
            }
        }

        EditorUtility.SetDirty(so);
        return so;
    }

    private static LevelConfig CreateOrUpdateLevelSO(
        int levelId,
        int chapterId,
        bool isBoss,
        int maxWaves,
        float diffMult,
        float waveInc,
        int gold,
        int diamond,
        int exp,
        List<CharacterInfoSO> enemies,
        CharacterInfoSO boss)
    {
        string path = $"{LEVEL_SO_DIR}/Level{levelId}.asset";
        LevelConfig cfg = AssetDatabase.LoadAssetAtPath<LevelConfig>(path);
        if (cfg == null)
        {
            cfg = ScriptableObject.CreateInstance<LevelConfig>();
            AssetDatabase.CreateAsset(cfg, path);
        }

        cfg.ChapterID = chapterId;
        cfg.LevelID = levelId;
        cfg.IsBossLevel = isBoss;
        cfg.MaxWaves = maxWaves;
        cfg.twoStarHPThreshold = 40f;
        cfg.threeStarHPThreshold = 70f;
        cfg.starConditionTexts = new string[] { "Win level", "HP > 40%", "HP > 70%" };
        cfg.levelDifficultyMultiplier = diffMult;
        cfg.waveScalingIncrement = waveInc;
        cfg.PossibleEnemies = enemies;
        cfg.BossEnemy = boss;
        cfg.GoldReward = gold;
        cfg.DiamondReward = diamond;
        cfg.ExpReward = exp;

        EditorUtility.SetDirty(cfg);
        return cfg;
    }

    private static void CreateOrUpdateChapterSO(
        int chapterId,
        ChapterThemeType theme,
        string name,
        string storyHook,
        string mapResPath,
        string battleBgResPath,
        Color mapTint,
        Color battleTint,
        Color cloudColor,
        Color accentColor,
        Vector2[] nodePositions,
        LevelConfig[] levels)
    {
        string path = $"{CHAPTER_SO_DIR}/Chapter{chapterId}.asset";
        ChapterConfigSO ch = AssetDatabase.LoadAssetAtPath<ChapterConfigSO>(path);
        if (ch == null)
        {
            ch = ScriptableObject.CreateInstance<ChapterConfigSO>();
            AssetDatabase.CreateAsset(ch, path);
        }

        ch.ChapterID = chapterId;
        ch.ThemeType = theme;
        ch.ChapterName = name;
        ch.StoryHook = storyHook;
        ch.MapBackgroundResourcePath = mapResPath;
        ch.BattleBackgroundResourcePath = battleBgResPath;
        ch.MapBackgroundTint = mapTint;
        ch.BattleBackgroundTint = battleTint;
        ch.CloudSeamColor = cloudColor;
        ch.AccentColor = accentColor;
        ch.NodeNormalizedPositions = nodePositions;
        ch.Levels = levels;

        EditorUtility.SetDirty(ch);
    }

    private static void EnsureFolder(string assetPath)
    {
        string full = Path.GetFullPath(assetPath);
        if (!Directory.Exists(full))
        {
            Directory.CreateDirectory(full);
            AssetDatabase.Refresh();
        }
    }
}
#endif
