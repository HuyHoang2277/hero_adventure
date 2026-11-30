#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Tự động cắt spritesheet bộ Knight (112x96, PPU=54, Pivot Y=0.34), sinh 8 AnimationClip (gồm SkillAttack từ ATTACK 2)
/// + Knight.controller (có trạng thái IsSkillAttacking), đồng bộ Menu/Intro, gắn vào Player1.asset
/// và cấu hình chuẩn 9-slice Point cho bộ thanh máu/mana DarkDungeonBars.
/// </summary>
[InitializeOnLoad]
public static class KnightHeroSetupTool
{
    private const string KnightTextureFolder = "Assets/Texture2D/CharacterAsset/Knight";
    private const string KnightAnimFolder = "Assets/Animations/Player/Knight";
    private const string KnightControllerPath = "Assets/Animations/Player/Knight/Knight.controller";

    private const string NewPlayer1TextureFolder = "Assets/Texture2D/CharacterAsset/NewPlayer1";
    private const string NewPlayer1AnimFolder = "Assets/Animations/Player/NewPlayer1";
    private const string NewPlayer1ControllerPath = "Assets/Animations/Player/NewPlayer1/NewPlayer1.controller";

    private const string DarkDungeonBarsFolder = "Assets/Resources/UI/DarkDungeonBars";
    private const string MetaSkinFolder = "Assets/Resources/UI/MetaSkin";
    private const string ShieldSilverGemSpritePath = "Assets/Texture2D/Gameplay/Shield_Silver_Gem.png";
    private const string ManaBlueGemSpritePath = "Assets/Texture2D/Gameplay/Mana_Blue_Gem.png";
    private const string ShieldGemAssetPath = "Assets/Resources/SO/GemInfo/ShieldGem.asset";
    private const string ManaGemAssetPath = "Assets/Resources/SO/GemInfo/CritDamageGem.asset";

    private const string Soldier1ControllerPath = "Assets/Animations/Player/Soldier1/Soldier1.controller";
    private const string Soldier1IdleSheetPath = "Assets/Texture2D/CharacterAsset/Human_Soldier_Sword_Shield/With_Shadows/Human_Soldier_Sword_Shield_Idle-Sheet.png";
    private const string UIAnimIdlePath = "Assets/Animations/Player/UIAnim/Idle.anim";
    private const string UIAnimWalkPath = "Assets/Animations/Player/UIAnim/Walk.anim";
    private const string UIAnimBackupFolder = "Assets/Animations/Player/Soldier1/UIAnimBackup";

    private const string PlayerAssetPath = "Assets/Resources/SO/CharacterInfo/Player1.asset";
    private const string BalanceConfigAssetPath = "Assets/Resources/SO/BalanceConfig.asset";
    private const string AutoRunSessionKey = "HeroAdventure_KnightSetup_V9_HeroShowcase";

    private const int FrameWidth = 112;
    private const int FrameHeight = 96;
    private const float KnightPpu = 54f;
    private const float KnightPivotY = 0.34f;
    private static readonly Vector2 KnightShadowOffset = new Vector2(0f, -0.37f);
    private static readonly Vector2 KnightShadowScale = new Vector2(0.62f, 0.20f);

    private const int NewPlayer1FrameWidth = 96;
    private const int NewPlayer1FrameHeight = 96;
    private const float NewPlayer1Ppu = 84f;
    private static readonly Vector2 NewPlayer1Pivot = new Vector2(0.50f, 0.35f);
    private static readonly Vector2 NewPlayer1ShadowOffset = new Vector2(0.04f, -0.38f);
    private static readonly Vector2 NewPlayer1ShadowScale = new Vector2(0.74f, 0.22f);

    private struct SheetSpec
    {
        public string FileName;
        public string StateName;
        public float Fps;
        public bool Loop;
    }

    private static readonly SheetSpec[] KnightSheets = new SheetSpec[]
    {
        new SheetSpec { FileName = "IDLE.png", StateName = "Idle", Fps = 12f, Loop = true },
        new SheetSpec { FileName = "RUN.png", StateName = "Walk", Fps = 12f, Loop = true },
        new SheetSpec { FileName = "ATTACK 1.png", StateName = "BaseAttack", Fps = 14f, Loop = false },
        new SheetSpec { FileName = "ATTACK 2.png", StateName = "SkillAttack", Fps = 14f, Loop = false },
        new SheetSpec { FileName = "ATTACK 3.png", StateName = "CritAttack", Fps = 14f, Loop = false },
        new SheetSpec { FileName = "BLOCK.png", StateName = "Block", Fps = 12f, Loop = false },
        new SheetSpec { FileName = "HURT.png", StateName = "Hurt", Fps = 15f, Loop = false },
        new SheetSpec { FileName = "DEATH.png", StateName = "Die", Fps = 13f, Loop = false }
    };

    private static readonly SheetSpec[] NewPlayer1Sheets = new SheetSpec[]
    {
        new SheetSpec { FileName = "IDLE.png", StateName = "Idle", Fps = 10f, Loop = true },
        new SheetSpec { FileName = "WALK.png", StateName = "Walk", Fps = 20f, Loop = true },
        new SheetSpec { FileName = "ATTACK_BASE.png", StateName = "BaseAttack", Fps = 16f, Loop = false },
        new SheetSpec { FileName = "SKILL.png", StateName = "SkillAttack", Fps = 16f, Loop = false },
        new SheetSpec { FileName = "ATTACK_CRIT.png", StateName = "CritAttack", Fps = 22f, Loop = false },
        new SheetSpec { FileName = "BLOCK.png", StateName = "Block", Fps = 16f, Loop = false },
        new SheetSpec { FileName = "HURT.png", StateName = "Hurt", Fps = 14f, Loop = false },
        new SheetSpec { FileName = "DEATH.png", StateName = "Die", Fps = 10f, Loop = false }
    };

    static KnightHeroSetupTool()
    {
        EditorApplication.delayCall += TryAutoApplyOnDomainReload;
    }

    private static void TryAutoApplyOnDomainReload()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SessionState.GetBool(AutoRunSessionKey, false)) return;

        bool barsNeedImport = CheckDarkDungeonBarsNeedConfigure();
        bool metaSkinNeedsImport = CheckMetaSkinNeedsConfigure();
        bool gemsNeedUpdate = CheckRecoloredGemsNeedApply();
        bool newPlayer1NeedsApply = CheckNewPlayer1NeedsApply();
        bool knightNeedsUpdate = !newPlayer1NeedsApply && CheckKnightNeedsApplyOrUpgrade();
        bool balanceNeedsCreate = !File.Exists(Path.GetFullPath(BalanceConfigAssetPath));

        if (!barsNeedImport && !metaSkinNeedsImport && !gemsNeedUpdate && !newPlayer1NeedsApply && !knightNeedsUpdate && !balanceNeedsCreate) return;

        SessionState.SetBool(AutoRunSessionKey, true);

        if (barsNeedImport)
        {
            ConfigureDarkDungeonBarSpritesInternal(showDialog: false);
        }
        if (metaSkinNeedsImport)
        {
            ConfigureMetaSkinSpritesInternal(showDialog: false);
        }
        if (gemsNeedUpdate)
        {
            ApplySilverShieldAndBlueManaGemsInternal(showDialog: false);
        }
        if (newPlayer1NeedsApply)
        {
            ApplyNewPlayer1HeroInternal(showDialog: false);
        }
        else if (knightNeedsUpdate)
        {
            ApplyKnightHeroInternal(showDialog: false);
        }
        if (balanceNeedsCreate)
        {
            EnsureBalanceConfigAssetInternal(showDialog: false);
        }
    }

    [MenuItem("Tools/Hero Adventure/Sync BalanceConfigSO")]
    public static void SyncBalanceConfigAsset()
    {
        EnsureBalanceConfigAssetInternal(showDialog: true);
    }

    private static void EnsureBalanceConfigAssetInternal(bool showDialog)
    {
        BalanceConfigSO so = AssetDatabase.LoadAssetAtPath<BalanceConfigSO>(BalanceConfigAssetPath);
        if (so == null)
        {
            so = ScriptableObject.CreateInstance<BalanceConfigSO>();
            AssetDatabase.CreateAsset(so, BalanceConfigAssetPath);
        }
        else
        {
            BalanceConfigSO defaults = ScriptableObject.CreateInstance<BalanceConfigSO>();
            EditorUtility.CopySerialized(defaults, so);
            UnityEngine.Object.DestroyImmediate(defaults);
            EditorUtility.SetDirty(so);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[KnightHeroSetupTool] Đã đồng bộ {BalanceConfigAssetPath}.");
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Hero Adventure", $"Đã tạo/đồng bộ {BalanceConfigAssetPath} theo hệ số Pha 1+2!", "OK");
        }
    }

    private static bool CheckMetaSkinNeedsConfigure()
    {
        string samplePath = $"{MetaSkinFolder}/panel_talent_card.png";
        if (File.Exists(Path.GetFullPath(samplePath)))
        {
            TextureImporter importer = AssetImporter.GetAtPath(samplePath) as TextureImporter;
            if (importer == null || importer.textureType != TextureImporterType.Sprite || importer.spriteBorder.x < 20f)
                return true;
        }

        string legSlotPath = $"{MetaSkinFolder}/slot_legendary.png";
        if (File.Exists(Path.GetFullPath(legSlotPath)))
        {
            TextureImporter legImp = AssetImporter.GetAtPath(legSlotPath) as TextureImporter;
            if (legImp == null || legImp.textureType != TextureImporterType.Sprite || legImp.spriteBorder.x < 10f)
                return true;
        }

        string lastEqPath = $"{MetaSkinFolder}/eq_23.png";
        if (File.Exists(Path.GetFullPath(lastEqPath)))
        {
            TextureImporter eqImp = AssetImporter.GetAtPath(lastEqPath) as TextureImporter;
            if (eqImp == null || eqImp.textureType != TextureImporterType.Sprite || eqImp.filterMode != FilterMode.Point)
                return true;
        }

        string heroIdlePath = $"{MetaSkinFolder}/hero_idle_6.png";
        if (File.Exists(Path.GetFullPath(heroIdlePath)))
        {
            TextureImporter hImp = AssetImporter.GetAtPath(heroIdlePath) as TextureImporter;
            if (hImp == null || hImp.textureType != TextureImporterType.Sprite || hImp.filterMode != FilterMode.Point)
                return true;
        }

        string pedestalPath = $"{MetaSkinFolder}/hero_pedestal.png";
        if (File.Exists(Path.GetFullPath(pedestalPath)))
        {
            TextureImporter pImp = AssetImporter.GetAtPath(pedestalPath) as TextureImporter;
            if (pImp == null || pImp.textureType != TextureImporterType.Sprite)
                return true;
        }

        return false;
    }

    private static bool CheckRecoloredGemsNeedApply()
    {
        if (!File.Exists(Path.GetFullPath(ShieldSilverGemSpritePath)) ||
            !File.Exists(Path.GetFullPath(ManaBlueGemSpritePath)))
        {
            return false;
        }

        TextureImporter shieldImp = AssetImporter.GetAtPath(ShieldSilverGemSpritePath) as TextureImporter;
        TextureImporter manaImp = AssetImporter.GetAtPath(ManaBlueGemSpritePath) as TextureImporter;
        if (shieldImp == null || manaImp == null) return true;
        if (Mathf.Abs(shieldImp.spritePixelsPerUnit - 472f) > 0.5f || Mathf.Abs(manaImp.spritePixelsPerUnit - 472f) > 0.5f)
        {
            return true;
        }

        GemData shieldSo = AssetDatabase.LoadAssetAtPath<GemData>(ShieldGemAssetPath);
        GemData manaSo = AssetDatabase.LoadAssetAtPath<GemData>(ManaGemAssetPath);
        Sprite shieldSp = AssetDatabase.LoadAssetAtPath<Sprite>(ShieldSilverGemSpritePath);
        Sprite manaSp = AssetDatabase.LoadAssetAtPath<Sprite>(ManaBlueGemSpritePath);

        if (shieldSo != null && shieldSp != null && shieldSo.gemSprite != shieldSp) return true;
        if (manaSo != null && manaSp != null && manaSo.gemSprite != manaSp) return true;
        return false;
    }

    private static bool CheckDarkDungeonBarsNeedConfigure()
    {
        string framePath = $"{DarkDungeonBarsFolder}/bar_frame_64x12.png";
        if (!File.Exists(Path.GetFullPath(framePath))) return false;

        TextureImporter importer = AssetImporter.GetAtPath(framePath) as TextureImporter;
        if (importer == null) return true;

        return importer.textureType != TextureImporterType.Sprite
            || importer.filterMode != FilterMode.Point
            || importer.spriteBorder.x < 2.5f;
    }

    private static bool CheckNewPlayer1NeedsApply()
    {
        string idleAssetPath = $"{NewPlayer1TextureFolder}/IDLE.png";
        if (!File.Exists(Path.GetFullPath(idleAssetPath))) return false;

        if (!File.Exists(Path.GetFullPath(NewPlayer1ControllerPath))) return true;

        CharacterInfoSO playerSo = AssetDatabase.LoadAssetAtPath<CharacterInfoSO>(PlayerAssetPath);
        AnimatorController newCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(NewPlayer1ControllerPath);
        if (playerSo == null || newCtrl == null || playerSo.characterAnim != newCtrl) return false;

        TextureImporter idleImporter = AssetImporter.GetAtPath(idleAssetPath) as TextureImporter;
        bool ppuMismatch = idleImporter != null && Mathf.Abs(idleImporter.spritePixelsPerUnit - NewPlayer1Ppu) > 0.1f;
        bool missingSkillParam = !newCtrl.parameters.Any(p => p.name == GameConstants.AnimParams.IsSkillAttacking);

        return ppuMismatch || missingSkillParam;
    }

    private static bool CheckKnightNeedsApplyOrUpgrade()
    {
        string idleAssetPath = $"{KnightTextureFolder}/IDLE.png";
        if (!File.Exists(Path.GetFullPath(idleAssetPath))) return false;

        if (!File.Exists(Path.GetFullPath(KnightControllerPath))) return true;

        CharacterInfoSO playerSo = AssetDatabase.LoadAssetAtPath<CharacterInfoSO>(PlayerAssetPath);
        AnimatorController knightCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(KnightControllerPath);
        if (playerSo == null || knightCtrl == null || playerSo.characterAnim != knightCtrl) return false;

        TextureImporter idleImporter = AssetImporter.GetAtPath(idleAssetPath) as TextureImporter;
        bool ppuMismatch = idleImporter != null && Mathf.Abs(idleImporter.spritePixelsPerUnit - KnightPpu) > 0.1f;
        bool missingSkillParam = !knightCtrl.parameters.Any(p => p.name == GameConstants.AnimParams.IsSkillAttacking);

        return ppuMismatch || missingSkillParam;
    }

    [MenuItem("Tools/Hero Adventure/Apply NewPlayer1 Hero")]
    public static void ApplyNewPlayer1Hero()
    {
        ConfigureDarkDungeonBarSpritesInternal(showDialog: false);
        ApplyNewPlayer1HeroInternal(showDialog: true);
    }

    [MenuItem("Tools/Hero Adventure/Apply Knight Hero")]
    public static void ApplyKnightHero()
    {
        ConfigureDarkDungeonBarSpritesInternal(showDialog: false);
        ApplyKnightHeroInternal(showDialog: true);
    }

    [MenuItem("Tools/Hero Adventure/Configure Dark Dungeon Bars")]
    public static void ConfigureDarkDungeonBarSprites()
    {
        ConfigureDarkDungeonBarSpritesInternal(showDialog: true);
    }

    [MenuItem("Tools/Hero Adventure/Configure Meta GUI Skin")]
    public static void ConfigureMetaSkinSprites()
    {
        ConfigureMetaSkinSpritesInternal(showDialog: true);
    }

    private static void ConfigureMetaSkinSpritesInternal(bool showDialog)
    {
        string fullFolder = Path.GetFullPath(MetaSkinFolder);
        if (!Directory.Exists(fullFolder)) return;

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        string[] pngFiles = Directory.GetFiles(fullFolder, "*.png");
        int configured = 0;

        foreach (string fullFile in pngFiles)
        {
            string fileName = Path.GetFileName(fullFile);
            string assetPath = $"{MetaSkinFolder}/{fileName}";
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            // Icon pixel nhỏ & frame nhân vật showcase dùng Point cho nét; khung 9-slice & pedestal độ phân giải cao dùng Bilinear mượt cạnh
            bool isSmallPixelIcon = fileName.StartsWith("eq_") || fileName.StartsWith("shop_") || fileName.StartsWith("hero_idle_") || fileName == "icon_check_green.png";
            importer.filterMode = isSmallPixelIcon ? FilterMode.Point : FilterMode.Bilinear;
            importer.spriteBorder = ResolveMetaSkinBorder(fileName);

            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            configured++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[KnightHeroSetupTool] Đã cấu hình 9-slice & Sprite cho {configured} tài nguyên MetaSkin GUI.");
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Hero Adventure", $"Đã cấu hình 9-slice & Sprite cho {configured} tài nguyên MetaSkin GUI!", "OK");
        }
    }

    private static Vector4 ResolveMetaSkinBorder(string fileName)
    {
        switch (fileName)
        {
            case "panel_talent_card.png":
            case "panel_talent_card_glow.png":
            case "panel_equip_detail.png":
                return new Vector4(28f, 28f, 28f, 28f);
            case "panel_summary_dark.png":
                return new Vector4(24f, 24f, 24f, 24f);
            case "panel_reward_card.png":
                return new Vector4(22f, 22f, 22f, 22f);
            case "panel_slot_frame.png":
                return new Vector4(18f, 18f, 18f, 18f);
            case "slot_common.png":
            case "slot_rare.png":
            case "slot_epic.png":
            case "slot_legendary.png":
            case "slot_selected.png":
            case "slot_empty.png":
                return new Vector4(14f, 14f, 14f, 14f);
            case "btn_blue.png":
            case "btn_navy.png":
            case "btn_disabled.png":
            case "btn_gold.png":
            case "btn_green.png":
            case "btn_crimson.png":
                return new Vector4(16f, 14f, 16f, 14f);
            case "prog_bg.png":
                return new Vector4(10f, 10f, 10f, 10f);
            default:
                return Vector4.zero;
        }
    }

    [MenuItem("Tools/Hero Adventure/Apply Silver Shield & Blue Mana Gems")]
    public static void ApplySilverShieldAndBlueManaGems()
    {
        ApplySilverShieldAndBlueManaGemsInternal(showDialog: true);
    }

    private static void ApplySilverShieldAndBlueManaGemsInternal(bool showDialog)
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite shieldSprite = ConfigureGemSprite(ShieldSilverGemSpritePath, 472f);
        Sprite manaSprite = ConfigureGemSprite(ManaBlueGemSpritePath, 472f);

        GemData shieldSo = AssetDatabase.LoadAssetAtPath<GemData>(ShieldGemAssetPath);
        if (shieldSo != null && shieldSprite != null)
        {
            shieldSo.gemSprite = shieldSprite;
            shieldSo.lineColor = new Color(0.76f, 0.80f, 0.84f, 1f);
            EditorUtility.SetDirty(shieldSo);
        }

        GemData manaSo = AssetDatabase.LoadAssetAtPath<GemData>(ManaGemAssetPath);
        if (manaSo != null && manaSprite != null)
        {
            manaSo.gemSprite = manaSprite;
            manaSo.lineColor = new Color(0.24f, 0.66f, 1.00f, 1f);
            EditorUtility.SetDirty(manaSo);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[KnightHeroSetupTool] Đã áp dụng Shield_Silver_Gem (Xám Bạc) và Mana_Blue_Gem (Xanh Dương, PPU=472).");
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Hero Adventure", "Đã đổi viên Khiên sang Xám Bạc và viên Mana sang Xanh Dương (PPU=472)!", "OK");
        }
    }

    private static Sprite ConfigureGemSprite(string assetPath, float ppu)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return null;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 2048;
        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    [MenuItem("Tools/Hero Adventure/Revert to Soldier1 Hero")]
    public static void RevertToSoldier1Hero()
    {
        CharacterInfoSO playerSo = AssetDatabase.LoadAssetAtPath<CharacterInfoSO>(PlayerAssetPath);
        RuntimeAnimatorController soldierCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Soldier1ControllerPath);
        Sprite[] soldierIdleSprites = LoadSortedSprites(Soldier1IdleSheetPath);

        if (playerSo == null || soldierCtrl == null)
        {
            Debug.LogError("[KnightHeroSetupTool] Không tìm thấy Player1.asset hoặc Soldier1.controller để khôi phục.");
            return;
        }

        playerSo.characterAnim = soldierCtrl;
        if (soldierIdleSprites.Length > 0)
        {
            playerSo.defaultCharacterSprite = soldierIdleSprites[0];
        }
        playerSo.portraitSprite = null;
        playerSo.needsRuntimeShadow = false;
        EditorUtility.SetDirty(playerSo);

        RestoreUIAnimBackupIfAvailable();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[KnightHeroSetupTool] Đã khôi phục Player1, Menu và Intro về Soldier1.");
        EditorUtility.DisplayDialog("Hero Adventure", "Đã khôi phục nhân vật chính về Soldier1.", "OK");
    }

    private static void ConfigureDarkDungeonBarSpritesInternal(bool showDialog)
    {
        string[] files = new[]
        {
            "bar_frame_64x12.png",
            "bar_fill_hp.png",
            "bar_fill_mp.png",
            "bar_fill_stamina.png",
            "bar_fill_xp.png"
        };

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        int configured = 0;
        foreach (string file in files)
        {
            string path = $"{DarkDungeonBarsFolder}/{file}";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            if (file == "bar_frame_64x12.png")
            {
                importer.spriteBorder = new Vector4(3f, 3f, 3f, 3f);
            }
            else
            {
                importer.spriteBorder = Vector4.zero;
            }

            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            configured++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[KnightHeroSetupTool] Đã cấu hình {configured}/5 sprite thanh DarkDungeonBars (Point, 9-slice 3px).");
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Hero Adventure", $"Đã cấu hình chuẩn pixel-art & 9-slice cho {configured}/5 thanh DarkDungeonBars!", "OK");
        }
    }

    private static void ApplyNewPlayer1HeroInternal(bool showDialog)
    {
        ApplyHeroSheetPackInternal(
            heroDisplayName: "NewPlayer1",
            textureFolder: NewPlayer1TextureFolder,
            animFolderName: "NewPlayer1",
            animFolderPath: NewPlayer1AnimFolder,
            controllerPath: NewPlayer1ControllerPath,
            sheets: NewPlayer1Sheets,
            frameW: NewPlayer1FrameWidth,
            frameH: NewPlayer1FrameHeight,
            ppu: NewPlayer1Ppu,
            pivot: NewPlayer1Pivot,
            shadowOffset: NewPlayer1ShadowOffset,
            shadowScale: NewPlayer1ShadowScale,
            uiIdleFps: 10f,
            uiWalkFps: 20f,
            showDialog: showDialog);
    }

    private static void ApplyKnightHeroInternal(bool showDialog)
    {
        ApplyHeroSheetPackInternal(
            heroDisplayName: "Knight",
            textureFolder: KnightTextureFolder,
            animFolderName: "Knight",
            animFolderPath: KnightAnimFolder,
            controllerPath: KnightControllerPath,
            sheets: KnightSheets,
            frameW: FrameWidth,
            frameH: FrameHeight,
            ppu: KnightPpu,
            pivot: new Vector2(0.5f, KnightPivotY),
            shadowOffset: KnightShadowOffset,
            shadowScale: KnightShadowScale,
            uiIdleFps: 12f,
            uiWalkFps: 12f,
            showDialog: showDialog);
    }

    private static void ApplyHeroSheetPackInternal(
        string heroDisplayName,
        string textureFolder,
        string animFolderName,
        string animFolderPath,
        string controllerPath,
        SheetSpec[] sheets,
        int frameW,
        int frameH,
        float ppu,
        Vector2 pivot,
        Vector2 shadowOffset,
        Vector2 shadowScale,
        float uiIdleFps,
        float uiWalkFps,
        bool showDialog)
    {
        string idlePath = $"{textureFolder}/{sheets[0].FileName}";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(idlePath) == null)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        if (AssetDatabase.LoadAssetAtPath<Texture2D>(idlePath) == null)
        {
            Debug.LogError($"[KnightHeroSetupTool] Không tìm thấy {idlePath}. Hãy kiểm tra thư mục {textureFolder}.");
            return;
        }

        EnsureFolderExists("Assets/Animations/Player", animFolderName);
        BackupOriginalUIAnimsOnce();

        // 1. Cắt lưới chuẩn cho toàn bộ 8 spritesheet gameplay (gồm SkillAttack)
        var stateToSprites = new Dictionary<string, Sprite[]>(StringComparer.Ordinal);
        foreach (SheetSpec spec in sheets)
        {
            string sheetPath = $"{textureFolder}/{spec.FileName}";
            if (!ConfigureAndSliceSheet(sheetPath, frameW, frameH, ppu, pivot))
            {
                Debug.LogError($"[KnightHeroSetupTool] Cắt spritesheet thất bại: {sheetPath}");
                return;
            }

            Sprite[] sprites = LoadSortedSprites(sheetPath);
            if (sprites.Length == 0)
            {
                Debug.LogError($"[KnightHeroSetupTool] Không đọc được Sprite sau khi cắt: {sheetPath}");
                return;
            }
            stateToSprites[spec.StateName] = sprites;
        }

        // 2. Cấu hình Portrait.png (crisp pixel art)
        string portraitPath = $"{textureFolder}/Portrait.png";
        Sprite portraitSprite = ConfigureSinglePortraitSprite(portraitPath);

        // 3. Sinh 8 AnimationClip gameplay trong Assets/Animations/Player/<Hero>/
        var stateToClip = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
        foreach (SheetSpec spec in sheets)
        {
            string clipPath = $"{animFolderPath}/{spec.StateName}.anim";
            AnimationClip clip = CreateOrUpdateSpriteClip(clipPath, stateToSprites[spec.StateName], spec.Fps, spec.Loop);
            stateToClip[spec.StateName] = clip;
        }

        // 4. Tạo/cập nhật AnimatorController (gồm cả state SkillAttack <-> Idle với IsSkillAttacking)
        AnimatorController heroController = BuildHeroAnimatorController(controllerPath, stateToClip);
        if (heroController == null)
        {
            Debug.LogError($"[KnightHeroSetupTool] Không tạo được {controllerPath}.");
            return;
        }

        // 5. Đồng bộ animation nhân vật ngoài Menu (Idle) và màn hình Intro (Walk/Run)
        CreateOrUpdateSpriteClip(UIAnimIdlePath, stateToSprites["Idle"], uiIdleFps, true);
        CreateOrUpdateSpriteClip(UIAnimWalkPath, stateToSprites["Walk"], uiWalkFps, true);

        // 6. Gắn vào Player1.asset
        CharacterInfoSO playerSo = AssetDatabase.LoadAssetAtPath<CharacterInfoSO>(PlayerAssetPath);
        if (playerSo == null)
        {
            Debug.LogError($"[KnightHeroSetupTool] Không tìm thấy {PlayerAssetPath}.");
            return;
        }

        playerSo.characterAnim = heroController;
        playerSo.defaultCharacterSprite = stateToSprites["Idle"][0];
        playerSo.portraitSprite = portraitSprite != null ? portraitSprite : stateToSprites["Idle"][0];
        playerSo.needsRuntimeShadow = true;
        playerSo.shadowLocalOffset = shadowOffset;
        playerSo.shadowLocalScale = shadowScale;
        EditorUtility.SetDirty(playerSo);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[KnightHeroSetupTool] Đã áp dụng {heroDisplayName} ({frameW}x{frameH}, PPU={ppu}, Pivot={pivot}) + SkillAttack + UIAnim.");
        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "Hero Adventure",
                $"Đã đổi nhân vật chính sang {heroDisplayName} ({frameW}x{frameH}, PPU={ppu}, PivotY={pivot.y:0.##}) cho cả Battle, Menu và Intro!",
                "OK");
        }
    }

    private static bool ConfigureAndSliceSheet(string assetPath, int frameW, int frameH, float ppu, Vector2 pivot)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return false;

        int texWidth = 0;
        int texHeight = 0;
        importer.GetSourceTextureWidthAndHeight(out texWidth, out texHeight);
        if (texWidth < frameW || texHeight < frameH)
        {
            Debug.LogError($"[KnightHeroSetupTool] Kích thước ảnh không hợp lệ ({texWidth}x{texHeight}) tại {assetPath}");
            return false;
        }

        int frameCount = texWidth / frameW;
        string baseName = Path.GetFileNameWithoutExtension(assetPath);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null)
        {
            Debug.LogError($"[KnightHeroSetupTool] Không lấy được ISpriteEditorDataProvider cho {assetPath}");
            return false;
        }

        dataProvider.InitSpriteEditorDataProvider();

        SpriteRect[] existingRects = dataProvider.GetSpriteRects();
        var existingIdByName = new Dictionary<string, GUID>(StringComparer.Ordinal);
        if (existingRects != null)
        {
            foreach (SpriteRect existing in existingRects)
            {
                if (!string.IsNullOrEmpty(existing.name))
                {
                    existingIdByName[existing.name] = existing.spriteID;
                }
            }
        }

        SpriteRect[] newRects = new SpriteRect[frameCount];
        var nameFileIdPairs = new List<SpriteNameFileIdPair>(frameCount);
        ISpriteNameFileIdDataProvider nameIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();

        for (int i = 0; i < frameCount; i++)
        {
            string spriteName = $"{baseName}_{i}";
            GUID spriteGuid = existingIdByName.TryGetValue(spriteName, out GUID prevGuid) && !prevGuid.Empty()
                ? prevGuid
                : GUID.Generate();

            newRects[i] = new SpriteRect
            {
                name = spriteName,
                rect = new Rect(i * frameW, 0f, frameW, frameH),
                alignment = SpriteAlignment.Custom,
                pivot = pivot,
                spriteID = spriteGuid
            };

            nameFileIdPairs.Add(new SpriteNameFileIdPair(spriteName, spriteGuid));
        }

        dataProvider.SetSpriteRects(newRects);
        if (nameIdProvider != null)
        {
            nameIdProvider.SetNameFileIdPairs(nameFileIdPairs);
        }
        dataProvider.Apply();

        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();
        return true;
    }

    private static Sprite ConfigureSinglePortraitSprite(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return null;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32f;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Sprite[] LoadSortedSprites(string assetPath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .OrderBy(s => s.rect.x)
            .ToArray();
    }

    private static AnimationClip CreateOrUpdateSpriteClip(string assetPath, Sprite[] sprites, float fps, bool loop)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
        bool isNew = clip == null;
        if (isNew)
        {
            clip = new AnimationClip();
        }

        float safeFps = Mathf.Max(1f, fps);
        clip.frameRate = safeFps;

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / safeFps,
                value = sprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (isNew)
        {
            AssetDatabase.CreateAsset(clip, assetPath);
        }
        else
        {
            EditorUtility.SetDirty(clip);
        }

        return clip;
    }

    private static AnimatorController BuildHeroAnimatorController(string controllerPath, Dictionary<string, AnimationClip> stateToClip)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) == null)
        {
            if (!AssetDatabase.CopyAsset(Soldier1ControllerPath, controllerPath))
            {
                Debug.LogError($"[KnightHeroSetupTool] Không thể sao chép {Soldier1ControllerPath} sang {controllerPath}.");
                return null;
            }
            AssetDatabase.ImportAsset(controllerPath, ImportAssetOptions.ForceSynchronousImport);
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null || controller.layers == null || controller.layers.Length == 0) return null;

        if (!controller.parameters.Any(p => p.name == GameConstants.AnimParams.IsSkillAttacking))
        {
            controller.AddParameter(GameConstants.AnimParams.IsSkillAttacking, AnimatorControllerParameterType.Bool);
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idleState = null;
        AnimatorState skillState = null;

        foreach (ChildAnimatorState child in sm.states)
        {
            if (child.state == null) continue;
            if (child.state.name == "Idle") idleState = child.state;
            if (child.state.name == "SkillAttack") skillState = child.state;

            if (stateToClip.TryGetValue(child.state.name, out AnimationClip clip))
            {
                child.state.motion = clip;
                EditorUtility.SetDirty(child.state);
            }
        }

        if (skillState == null && stateToClip.TryGetValue("SkillAttack", out AnimationClip skillClip))
        {
            skillState = sm.AddState("SkillAttack", new Vector3(440f, -120f, 0f));
            skillState.motion = skillClip;

            if (idleState != null)
            {
                AnimatorStateTransition toSkill = idleState.AddTransition(skillState);
                toSkill.hasExitTime = false;
                toSkill.duration = 0f;
                toSkill.AddCondition(AnimatorConditionMode.If, 0f, GameConstants.AnimParams.IsSkillAttacking);

                AnimatorStateTransition toIdle = skillState.AddTransition(idleState);
                toIdle.hasExitTime = false;
                toIdle.duration = 0f;
                toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, GameConstants.AnimParams.IsSkillAttacking);
            }
        }

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void BackupOriginalUIAnimsOnce()
    {
        EnsureFolderExists("Assets/Animations/Player/Soldier1", "UIAnimBackup");

        string idleBackup = $"{UIAnimBackupFolder}/Idle.anim";
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(idleBackup) == null &&
            AssetDatabase.LoadAssetAtPath<AnimationClip>(UIAnimIdlePath) != null)
        {
            AssetDatabase.CopyAsset(UIAnimIdlePath, idleBackup);
        }

        string walkBackup = $"{UIAnimBackupFolder}/Walk.anim";
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(walkBackup) == null &&
            AssetDatabase.LoadAssetAtPath<AnimationClip>(UIAnimWalkPath) != null)
        {
            AssetDatabase.CopyAsset(UIAnimWalkPath, walkBackup);
        }
    }

    private static void RestoreUIAnimBackupIfAvailable()
    {
        CopyClipKeyframes($"{UIAnimBackupFolder}/Idle.anim", UIAnimIdlePath);
        CopyClipKeyframes($"{UIAnimBackupFolder}/Walk.anim", UIAnimWalkPath);
    }

    private static void CopyClipKeyframes(string srcPath, string dstPath)
    {
        AnimationClip src = AssetDatabase.LoadAssetAtPath<AnimationClip>(srcPath);
        AnimationClip dst = AssetDatabase.LoadAssetAtPath<AnimationClip>(dstPath);
        if (src == null || dst == null) return;

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
        ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(src, binding);
        if (keys == null || keys.Length == 0) return;

        dst.frameRate = src.frameRate;
        AnimationUtility.SetObjectReferenceCurve(dst, binding, keys);
        AnimationClipSettings srcSettings = AnimationUtility.GetAnimationClipSettings(src);
        AnimationUtility.SetAnimationClipSettings(dst, srcSettings);
        EditorUtility.SetDirty(dst);
    }

    private static void EnsureFolderExists(string parentFolder, string newFolderName)
    {
        string target = $"{parentFolder}/{newFolderName}";
        if (!AssetDatabase.IsValidFolder(target))
        {
            AssetDatabase.CreateFolder(parentFolder, newFolderName);
        }
    }
}
#endif
