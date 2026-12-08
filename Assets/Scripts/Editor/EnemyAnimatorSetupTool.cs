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
/// Tự động cắt spritesheet (Point Filter, Uncompressed, đúng PPU & Pivot ngang chân Golem),
/// sinh đủ 8 AnimationClip + AnimatorController (khớp đúng tham số BaseCharacter/Golem.controller)
/// cho các bộ quái vừa tải (Gorgon_1, Gorgon_2, Gorgon_3, BringerOfDeath) và gắn thẳng vào SO của Chapter 2 & 4.
/// Menu: Tools > Hero Adventure > Build Downloaded Enemy Animators
/// </summary>
public static class EnemyAnimatorSetupTool
{
    private const string GolemTemplateControllerPath = "Assets/Animations/Enemy/Golem/Golem.controller";
    private const string CharSoFolder = "Assets/Resources/SO/CharacterInfo";
    private const string EnemyAnimRoot = "Assets/Animations/Enemy";

    // Mặt sàn chuẩn trong hệ tọa độ local của Enemy/Player:
    // TargetIndicator ở y = -0.35, Slime ở y = -0.375, Hero (NewPlayer1) ở y = -0.388.
    private const float TargetFloorLocalY = -0.36f;

    private struct ClipSpec
    {
        public string FileName;
        public string StateName;
        public float Fps;
        public bool Loop;
        public int MaxFrames; // <= 0 nghĩa là dùng toàn bộ frame
    }

    private struct EnemyPackSpec
    {
        public string FolderName;
        public string TextureFolder;
        public int FrameW;
        public int FrameH;
        public float Ppu;
        public Vector2 Pivot;
        public bool AutoCenterFrame0PivotX;
        public ClipSpec[] Clips;
        public string TargetSoName;
        public string DisplayName;
        public float VisualScale;
        public bool NeedsShadow;
        public Vector2 ShadowOffset;
        public Vector2 ShadowScale;
    }

    [MenuItem("Tools/Hero Adventure/Build Downloaded Enemy Animators")]
    public static void BuildAllFromMenu()
    {
        BuildAllInternal(showDialog: true);
    }

    public static void BuildAllBatch()
    {
        BuildAllInternal(showDialog: false);
    }

    private static void BuildAllInternal(bool showDialog)
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        EnemyPackSpec[] packs = new EnemyPackSpec[]
        {
            // Chapter 2 – Desert Raider -> Gorgon_1 (xanh lục / vải đỏ, cao ~0.92u ngang cơ Hero 0.69u)
            CreateGorgonSpec(
                folderName: "Gorgon_1",
                targetSoName: "DesertRaider",
                displayName: "Desert Gorgon",
                ppu: 92f,
                shadowScale: new Vector2(0.76f, 0.28f)),

            // Chapter 2 – Boss Desert Overlord -> BringerOfDeath (224x96, PPU=38, cao Idle ~1.47u, chân đúng sàn -0.36)
            new EnemyPackSpec
            {
                FolderName = "BringerOfDeath",
                TextureFolder = "Assets/Texture2D/CharacterAsset/BringerOfDeath",
                FrameW = 224,
                FrameH = 96,
                Ppu = 38f,
                Pivot = new Vector2(0.5f, ComputeFloorPivotY(96, 38f)),
                AutoCenterFrame0PivotX = false,
                Clips = new ClipSpec[]
                {
                    new ClipSpec { FileName = "Idle.png",   StateName = "Idle",        Fps = 6.5f,  Loop = true },
                    new ClipSpec { FileName = "Walk.png",   StateName = "Walk",        Fps = 8.5f,  Loop = true },
                    new ClipSpec { FileName = "Attack.png", StateName = "BaseAttack",  Fps = 11.5f, Loop = false },
                    new ClipSpec { FileName = "Attack.png", StateName = "CritAttack",  Fps = 13f,   Loop = false },
                    new ClipSpec { FileName = "Cast.png",   StateName = "SkillAttack", Fps = 11f,   Loop = false },
                    new ClipSpec { FileName = "Idle.png",   StateName = "Block",       Fps = 8f,    Loop = false, MaxFrames = 3 },
                    new ClipSpec { FileName = "Hurt.png",   StateName = "Hurt",        Fps = 9f,    Loop = false },
                    new ClipSpec { FileName = "Death.png",  StateName = "Die",         Fps = 9.5f,  Loop = false }
                },
                TargetSoName = "DesertBoss",
                DisplayName = "Desert Overlord",
                VisualScale = 1.0f,
                NeedsShadow = true,
                ShadowOffset = new Vector2(0f, TargetFloorLocalY),
                ShadowScale = new Vector2(1.18f, 0.42f)
            },

            // Chapter 4 – Shadow Orc -> Gorgon_2 (tím đen hắc ám, quái thường ~0.92u)
            CreateGorgonSpec(
                folderName: "Gorgon_2",
                targetSoName: "ShadowOrc",
                displayName: "Shadow Gorgon",
                ppu: 92f,
                shadowScale: new Vector2(0.76f, 0.28f)),

            // Chapter 3 – Boss Rồng Đỏ -> CrimsonDragon (192x80, PPU=38, dài ~1.87u, cao Idle ~1.05u / cánh ~1.45u, tách sạch khỏi quái giữa)
            new EnemyPackSpec
            {
                FolderName = "CrimsonDragon",
                TextureFolder = "Assets/Texture2D/CharacterAsset/CrimsonDragon",
                FrameW = 192,
                FrameH = 80,
                Ppu = 38f,
                Pivot = new Vector2(0.5f, ComputeFloorPivotY(80, 38f)),
                AutoCenterFrame0PivotX = false,
                Clips = new ClipSpec[]
                {
                    new ClipSpec { FileName = "Idle.png",   StateName = "Idle",        Fps = 5.5f, Loop = true },
                    new ClipSpec { FileName = "Walk.png",   StateName = "Walk",        Fps = 7.5f, Loop = true },
                    new ClipSpec { FileName = "Attack.png", StateName = "BaseAttack",  Fps = 9.5f, Loop = false },
                    new ClipSpec { FileName = "Attack.png", StateName = "CritAttack",  Fps = 11f,  Loop = false },
                    new ClipSpec { FileName = "Breath.png", StateName = "SkillAttack", Fps = 8.5f, Loop = false },
                    new ClipSpec { FileName = "Idle.png",   StateName = "Block",       Fps = 7f,   Loop = false, MaxFrames = 3 },
                    new ClipSpec { FileName = "Hurt.png",   StateName = "Hurt",        Fps = 9f,   Loop = false },
                    new ClipSpec { FileName = "Death.png",  StateName = "Die",         Fps = 9f,   Loop = false }
                },
                TargetSoName = "CrimsonDragonBoss",
                DisplayName = "Crimson Dragon",
                VisualScale = 1.0f,
                NeedsShadow = true,
                ShadowOffset = new Vector2(0f, TargetFloorLocalY),
                ShadowScale = new Vector2(1.26f, 0.36f)
            },

            // Chapter 3 – Magma Fiend -> HellBeast (96x160, PPU=66, cao Idle ~0.98u, chân đúng sàn -0.36)
            new EnemyPackSpec
            {
                FolderName = "HellBeast",
                TextureFolder = "Assets/Texture2D/CharacterAsset/HellBeast",
                FrameW = 96,
                FrameH = 160,
                Ppu = 66f,
                Pivot = new Vector2(0.5f, ComputeFloorPivotY(160, 66f)),
                AutoCenterFrame0PivotX = false,
                Clips = new ClipSpec[]
                {
                    new ClipSpec { FileName = "Idle.png",   StateName = "Idle",        Fps = 6f,   Loop = true },
                    new ClipSpec { FileName = "Walk.png",   StateName = "Walk",        Fps = 8f,   Loop = true },
                    new ClipSpec { FileName = "Attack.png", StateName = "BaseAttack",  Fps = 7.5f, Loop = false },
                    new ClipSpec { FileName = "Burn.png",   StateName = "CritAttack",  Fps = 9.5f, Loop = false },
                    new ClipSpec { FileName = "Burn.png",   StateName = "SkillAttack", Fps = 9.5f, Loop = false },
                    new ClipSpec { FileName = "Idle.png",   StateName = "Block",       Fps = 7f,   Loop = false, MaxFrames = 3 },
                    new ClipSpec { FileName = "Hurt.png",   StateName = "Hurt",        Fps = 9f,   Loop = false },
                    new ClipSpec { FileName = "Death.png",  StateName = "Die",         Fps = 9f,   Loop = false }
                },
                TargetSoName = "LavaOrc",
                DisplayName = "Magma Fiend",
                VisualScale = 1.0f,
                NeedsShadow = true,
                ShadowOffset = new Vector2(0f, TargetFloorLocalY),
                ShadowScale = new Vector2(0.84f, 0.30f)
            },

            // Chapter 3 – Hell Hound -> HellHound (72x48, PPU=42, cao Idle ~0.57u, chân đúng sàn -0.36)
            new EnemyPackSpec
            {
                FolderName = "HellHound",
                TextureFolder = "Assets/Texture2D/CharacterAsset/HellHound",
                FrameW = 72,
                FrameH = 48,
                Ppu = 42f,
                Pivot = new Vector2(0.5f, ComputeFloorPivotY(48, 42f)),
                AutoCenterFrame0PivotX = false,
                Clips = new ClipSpec[]
                {
                    new ClipSpec { FileName = "Idle.png",   StateName = "Idle",        Fps = 6f,    Loop = true },
                    new ClipSpec { FileName = "Walk.png",   StateName = "Walk",        Fps = 8.5f,  Loop = true },
                    new ClipSpec { FileName = "Attack.png", StateName = "BaseAttack",  Fps = 9.5f,  Loop = false },
                    new ClipSpec { FileName = "Attack.png", StateName = "CritAttack",  Fps = 11.5f, Loop = false },
                    new ClipSpec { FileName = "Attack.png", StateName = "SkillAttack", Fps = 11.5f, Loop = false },
                    new ClipSpec { FileName = "Idle.png",   StateName = "Block",       Fps = 7f,    Loop = false, MaxFrames = 3 },
                    new ClipSpec { FileName = "Hurt.png",   StateName = "Hurt",        Fps = 9f,    Loop = false },
                    new ClipSpec { FileName = "Death.png",  StateName = "Die",         Fps = 9f,    Loop = false }
                },
                TargetSoName = "LavaSlime",
                DisplayName = "Hell Hound",
                VisualScale = 1.0f,
                NeedsShadow = true,
                ShadowOffset = new Vector2(0f, TargetFloorLocalY),
                ShadowScale = new Vector2(0.82f, 0.26f)
            },

            // Chapter 3 – Ember Skull -> FireSkull (104x120, PPU=112, bay lơ lửng phía trên bóng chân -0.36)
            new EnemyPackSpec
            {
                FolderName = "FireSkull",
                TextureFolder = "Assets/Texture2D/CharacterAsset/FireSkull",
                FrameW = 104,
                FrameH = 120,
                Ppu = 112f,
                Pivot = new Vector2(0.5f, ComputeFloorPivotY(120, 112f)),
                AutoCenterFrame0PivotX = false,
                Clips = new ClipSpec[]
                {
                    new ClipSpec { FileName = "Idle.png",   StateName = "Idle",        Fps = 7f,    Loop = true },
                    new ClipSpec { FileName = "Walk.png",   StateName = "Walk",        Fps = 9.5f,  Loop = true },
                    new ClipSpec { FileName = "Attack.png", StateName = "BaseAttack",  Fps = 10.5f, Loop = false },
                    new ClipSpec { FileName = "Attack.png", StateName = "CritAttack",  Fps = 12f,   Loop = false },
                    new ClipSpec { FileName = "Attack.png", StateName = "SkillAttack", Fps = 12f,   Loop = false },
                    new ClipSpec { FileName = "Idle.png",   StateName = "Block",       Fps = 8f,    Loop = false, MaxFrames = 3 },
                    new ClipSpec { FileName = "Hurt.png",   StateName = "Hurt",        Fps = 9f,    Loop = false },
                    new ClipSpec { FileName = "Death.png",  StateName = "Die",         Fps = 9f,    Loop = false }
                },
                TargetSoName = "EmberSkeleton",
                DisplayName = "Ember Skull",
                VisualScale = 1.0f,
                NeedsShadow = true,
                ShadowOffset = new Vector2(0f, TargetFloorLocalY),
                ShadowScale = new Vector2(0.68f, 0.24f)
            },

            // Chapter 4 – Boss Cuối Quỷ Vương -> DemonKing (288x192, PPU=80, cao ~1.55u, cánh nằm gọn trong màn hình, chân đúng sàn -0.36)
            new EnemyPackSpec
            {
                FolderName = "DemonKing",
                TextureFolder = "Assets/Texture2D/CharacterAsset/DemonKing",
                FrameW = 288,
                FrameH = 192,
                Ppu = 80f,
                Pivot = new Vector2(0.5f, ComputeFloorPivotY(192, 80f, 1f, 14)),
                AutoCenterFrame0PivotX = false,
                Clips = new ClipSpec[]
                {
                    new ClipSpec { FileName = "Idle.png",   StateName = "Idle",        Fps = 5.5f, Loop = true },
                    new ClipSpec { FileName = "Walk.png",   StateName = "Walk",        Fps = 7f,   Loop = true },
                    new ClipSpec { FileName = "Attack.png", StateName = "BaseAttack",  Fps = 9.5f, Loop = false },
                    new ClipSpec { FileName = "Attack.png", StateName = "CritAttack",  Fps = 11f,  Loop = false },
                    new ClipSpec { FileName = "Breath.png", StateName = "SkillAttack", Fps = 9.5f, Loop = false },
                    new ClipSpec { FileName = "Idle.png",   StateName = "Block",       Fps = 7f,   Loop = false, MaxFrames = 3 },
                    new ClipSpec { FileName = "Hurt.png",   StateName = "Hurt",        Fps = 9f,   Loop = false },
                    new ClipSpec { FileName = "Death.png",  StateName = "Die",         Fps = 9f,   Loop = false }
                },
                TargetSoName = "DemonKingBoss",
                DisplayName = "Demon King",
                VisualScale = 1.0f,
                NeedsShadow = true,
                ShadowOffset = new Vector2(0f, TargetFloorLocalY),
                ShadowScale = new Vector2(1.28f, 0.38f)
            },

            // Chapter 4 – Abyssal Nightmare -> Nightmare (144x96, PPU=84, chiến mã lửa hồn xanh, móng chạm sàn -0.36)
            new EnemyPackSpec
            {
                FolderName = "Nightmare",
                TextureFolder = "Assets/Texture2D/CharacterAsset/Nightmare",
                FrameW = 144,
                FrameH = 96,
                Ppu = 84f,
                Pivot = new Vector2(0.5f, ComputeFloorPivotY(96, 84f)),
                AutoCenterFrame0PivotX = false,
                Clips = new ClipSpec[]
                {
                    new ClipSpec { FileName = "Idle.png",   StateName = "Idle",        Fps = 5.5f, Loop = true },
                    new ClipSpec { FileName = "Walk.png",   StateName = "Walk",        Fps = 8f,   Loop = true },
                    new ClipSpec { FileName = "Attack.png", StateName = "BaseAttack",  Fps = 10f,  Loop = false },
                    new ClipSpec { FileName = "Attack.png", StateName = "CritAttack",  Fps = 12f,  Loop = false },
                    new ClipSpec { FileName = "Attack.png", StateName = "SkillAttack", Fps = 12f,  Loop = false },
                    new ClipSpec { FileName = "Idle.png",   StateName = "Block",       Fps = 7f,   Loop = false, MaxFrames = 3 },
                    new ClipSpec { FileName = "Hurt.png",   StateName = "Hurt",        Fps = 9f,   Loop = false },
                    new ClipSpec { FileName = "Death.png",  StateName = "Die",         Fps = 9f,   Loop = false }
                },
                TargetSoName = "CitadelGuard",
                DisplayName = "Abyssal Nightmare",
                VisualScale = 1.0f,
                NeedsShadow = true,
                ShadowOffset = new Vector2(0f, TargetFloorLocalY),
                ShadowScale = new Vector2(0.88f, 0.28f)
            },

            // Chapter 4 – Citadel Wraith -> Ghost (64x80, PPU=54, bóng ma bay lơ lửng phía trên bóng sàn -0.36)
            new EnemyPackSpec
            {
                FolderName = "Ghost",
                TextureFolder = "Assets/Texture2D/CharacterAsset/Ghost",
                FrameW = 64,
                FrameH = 80,
                Ppu = 54f,
                Pivot = new Vector2(0.5f, ComputeFloorPivotY(80, 54f)),
                AutoCenterFrame0PivotX = false,
                Clips = new ClipSpec[]
                {
                    new ClipSpec { FileName = "Idle.png",   StateName = "Idle",        Fps = 6.5f, Loop = true },
                    new ClipSpec { FileName = "Walk.png",   StateName = "Walk",        Fps = 8f,   Loop = true },
                    new ClipSpec { FileName = "Attack.png", StateName = "BaseAttack",  Fps = 9f,   Loop = false },
                    new ClipSpec { FileName = "Attack.png", StateName = "CritAttack",  Fps = 11f,  Loop = false },
                    new ClipSpec { FileName = "Attack.png", StateName = "SkillAttack", Fps = 11f,  Loop = false },
                    new ClipSpec { FileName = "Idle.png",   StateName = "Block",       Fps = 7f,   Loop = false, MaxFrames = 3 },
                    new ClipSpec { FileName = "Hurt.png",   StateName = "Hurt",        Fps = 9f,   Loop = false },
                    new ClipSpec { FileName = "Death.png",  StateName = "Die",         Fps = 9.5f, Loop = false }
                },
                TargetSoName = "DarkSkeleton",
                DisplayName = "Citadel Wraith",
                VisualScale = 1.0f,
                NeedsShadow = true,
                ShadowOffset = new Vector2(0f, TargetFloorLocalY),
                ShadowScale = new Vector2(0.68f, 0.24f)
            }
        };

        int builtCount = 0;
        var summaryLines = new List<string>();

        foreach (EnemyPackSpec spec in packs)
        {
            if (BuildSingleEnemyPack(spec))
            {
                builtCount++;
                string targetDesc = string.IsNullOrEmpty(spec.TargetSoName)
                    ? "đã build sẵn Animator (chưa gắn SO)"
                    : $"{spec.TargetSoName}.asset ({spec.DisplayName})";
                summaryLines.Add($"• {spec.FolderName} → {targetDesc}");
            }
        }

        // Trả người xương Chapter 2 (Mummy.asset) về màu trắng gốc để nổi rõ trên nền sa mạc vàng
        CharacterInfoSO mummySo = AssetDatabase.LoadAssetAtPath<CharacterInfoSO>($"{CharSoFolder}/Mummy.asset");
        if (mummySo != null)
        {
            mummySo.spriteTint = Color.white;
            EditorUtility.SetDirty(mummySo);
            summaryLines.Add("• Mummy.asset → trả spriteTint về màu trắng gốc (Color.white)");
        }

        // Cắt luôn strip VFX 16 frame của chiêu Spell BringerOfDeath, 3 frame DragonFireball và 5 frame DemonSoulBreath
        const string spellVfxPath = "Assets/Resources/VFX/BringerOfDeath_Spell.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(spellVfxPath) != null)
        {
            if (ConfigureAndSliceSheet(spellVfxPath, 64, 64, 32f, new Vector2(0.5f, 0.0f)))
            {
                summaryLines.Add("• BringerOfDeath_Spell.png → cắt 16 frame VFX Spell (64×64, PPU=32, bottom-center)");
            }
        }

        const string fireballVfxPath = "Assets/Resources/VFX/DragonFireball.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(fireballVfxPath) != null)
        {
            if (ConfigureAndSliceSheet(fireballVfxPath, 64, 48, 40f, new Vector2(0.5f, 0.5f)))
            {
                summaryLines.Add("• DragonFireball.png → cắt 3 frame VFX cầu lửa Rồng Đỏ (64×48, PPU=40)");
            }
        }

        const string demonBreathVfxPath = "Assets/Resources/VFX/DemonSoulBreath.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(demonBreathVfxPath) != null)
        {
            if (ConfigureAndSliceSheet(demonBreathVfxPath, 160, 96, 54f, new Vector2(0.5f, 0.14f)))
            {
                summaryLines.Add("• DemonSoulBreath.png → cắt 5 frame VFX Lửa Hồn Quỷ Vương (160×96, PPU=54)");
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string msg = $"Đã cắt slice, sinh AnimatorController và gắn thành công {builtCount}/{packs.Length} quái mới:\n" +
                     string.Join("\n", summaryLines);
        Debug.Log($"[EnemyAnimatorSetupTool] {msg}");

        if (showDialog)
        {
            EditorUtility.DisplayDialog("Enemy Animator Setup", msg, "OK");
        }
    }

    private static float ComputeFloorPivotY(int frameH, float ppu, float visualScale = 1f, int bottomGapPx = 0)
    {
        // Khi chân nhân vật cách đáy ảnh bottomGapPx pixel, mép chân nằm tại localY = -((pivotY * frameH - bottomGapPx) / ppu) * visualScale.
        float safeScale = Mathf.Max(0.05f, visualScale);
        return Mathf.Clamp01((bottomGapPx + (-TargetFloorLocalY) * ppu / safeScale) / frameH);
    }

    private static EnemyPackSpec CreateGorgonSpec(string folderName, string targetSoName, string displayName, float ppu, Vector2 shadowScale)
    {
        return new EnemyPackSpec
        {
            FolderName = folderName,
            TextureFolder = $"Assets/Texture2D/CharacterAsset/{folderName}",
            FrameW = 128,
            FrameH = 128,
            Ppu = ppu,
            Pivot = new Vector2(0.5f, ComputeFloorPivotY(128, ppu)),
            AutoCenterFrame0PivotX = true,
            Clips = new ClipSpec[]
            {
                new ClipSpec { FileName = "Idle.png",     StateName = "Idle",        Fps = 6.5f,  Loop = true },
                new ClipSpec { FileName = "Walk.png",     StateName = "Walk",        Fps = 11f,   Loop = true },
                new ClipSpec { FileName = "Attack_2.png", StateName = "BaseAttack",  Fps = 10.5f, Loop = false },
                new ClipSpec { FileName = "Attack_1.png", StateName = "CritAttack",  Fps = 14f,   Loop = false },
                new ClipSpec { FileName = "Special.png",  StateName = "SkillAttack", Fps = 8.5f,  Loop = false },
                new ClipSpec { FileName = "Idle.png",     StateName = "Block",       Fps = 8f,    Loop = false, MaxFrames = 3 },
                new ClipSpec { FileName = "Hurt.png",     StateName = "Hurt",        Fps = 9f,    Loop = false },
                new ClipSpec { FileName = "Dead.png",     StateName = "Die",         Fps = 7.5f,  Loop = false }
            },
            TargetSoName = targetSoName,
            DisplayName = displayName,
            VisualScale = 1.0f,
            NeedsShadow = true,
            ShadowOffset = new Vector2(0f, TargetFloorLocalY),
            ShadowScale = shadowScale
        };
    }

    private static bool BuildSingleEnemyPack(EnemyPackSpec spec)
    {
        string firstSheet = $"{spec.TextureFolder}/{spec.Clips[0].FileName}";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(firstSheet) == null)
        {
            Debug.LogWarning($"[EnemyAnimatorSetupTool] Bỏ qua {spec.FolderName} — không tìm thấy {firstSheet}");
            return false;
        }

        EnsureFolderExists(EnemyAnimRoot, spec.FolderName);
        string animFolder = $"{EnemyAnimRoot}/{spec.FolderName}";
        string controllerPath = $"{animFolder}/{spec.FolderName}.controller";

        // 1. Cắt spritesheet (tránh cắt lặp file dùng chung như Idle.png)
        var slicedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var stateToClip = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
        Sprite defaultIdleSprite = null;

        foreach (ClipSpec clipSpec in spec.Clips)
        {
            string sheetPath = $"{spec.TextureFolder}/{clipSpec.FileName}";
            if (!slicedFiles.Contains(sheetPath))
            {
                Vector2 sheetPivot = spec.Pivot;
                if (spec.AutoCenterFrame0PivotX)
                {
                    sheetPivot.x = DetectFrame0FootPivotX(sheetPath, spec.FrameW, spec.FrameH, sheetPivot.x);
                }
                if (!ConfigureAndSliceSheet(sheetPath, spec.FrameW, spec.FrameH, spec.Ppu, sheetPivot))
                {
                    Debug.LogError($"[EnemyAnimatorSetupTool] Lỗi cắt sheet: {sheetPath}");
                    return false;
                }
                slicedFiles.Add(sheetPath);
            }

            Sprite[] sprites = LoadSortedSprites(sheetPath);
            if (sprites.Length == 0)
            {
                Debug.LogError($"[EnemyAnimatorSetupTool] Không có sprite sau khi cắt: {sheetPath}");
                return false;
            }

            if (clipSpec.StateName == "Idle" && defaultIdleSprite == null)
            {
                defaultIdleSprite = sprites[0];
            }

            if (clipSpec.MaxFrames > 0 && sprites.Length > clipSpec.MaxFrames)
            {
                sprites = sprites.Take(clipSpec.MaxFrames).ToArray();
            }

            string clipPath = $"{animFolder}/{clipSpec.StateName}.anim";
            stateToClip[clipSpec.StateName] = CreateOrUpdateSpriteClip(clipPath, sprites, clipSpec.Fps, clipSpec.Loop);
        }

        // 2. Tạo AnimatorController từ mẫu Golem.controller + bổ sung trạng thái SkillAttack (IsSkillAttacking)
        AnimatorController ctrl = BuildEnemyAnimatorController(controllerPath, stateToClip);
        if (ctrl == null) return false;

        // 3. Gắn thẳng vào CharacterInfoSO mục tiêu (xóa tint màu cũ về Color.white để hiện đúng màu art gốc)
        if (!string.IsNullOrEmpty(spec.TargetSoName))
        {
            string soPath = $"{CharSoFolder}/{spec.TargetSoName}.asset";
            CharacterInfoSO so = AssetDatabase.LoadAssetAtPath<CharacterInfoSO>(soPath);
            if (so != null)
            {
                so.displayName = spec.DisplayName;
                so.characterAnim = ctrl;
                if (defaultIdleSprite != null)
                {
                    so.defaultCharacterSprite = defaultIdleSprite;
                    so.portraitSprite = defaultIdleSprite;
                }
                so.spriteTint = Color.white;
                so.visualScaleMultiplier = spec.VisualScale;
                so.needsRuntimeShadow = spec.NeedsShadow;
                so.shadowLocalOffset = spec.ShadowOffset;
                so.shadowLocalScale = spec.ShadowScale;
                EditorUtility.SetDirty(so);
            }
            else
            {
                Debug.LogWarning($"[EnemyAnimatorSetupTool] Chưa thấy {soPath} — hãy chạy Generate 4-Chapter Content trước!");
            }
        }

        return true;
    }

    private static AnimatorController BuildEnemyAnimatorController(string controllerPath, Dictionary<string, AnimationClip> stateToClip)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) == null)
        {
            if (!AssetDatabase.CopyAsset(GolemTemplateControllerPath, controllerPath))
            {
                Debug.LogError($"[EnemyAnimatorSetupTool] Không sao chép được {GolemTemplateControllerPath} → {controllerPath}");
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
            }
        }

        if (stateToClip.TryGetValue("SkillAttack", out AnimationClip skillClip))
        {
            if (skillState == null)
            {
                skillState = sm.AddState("SkillAttack", new Vector3(520f, 180f, 0f));
                skillState.motion = skillClip;

                if (idleState != null)
                {
                    AnimatorStateTransition toSkill = idleState.AddTransition(skillState);
                    toSkill.hasExitTime = false;
                    toSkill.duration = 0.05f;
                    toSkill.AddCondition(AnimatorConditionMode.If, 0f, GameConstants.AnimParams.IsSkillAttacking);

                    AnimatorStateTransition backToIdle = skillState.AddTransition(idleState);
                    backToIdle.hasExitTime = false;
                    backToIdle.duration = 0.05f;
                    backToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, GameConstants.AnimParams.IsSkillAttacking);
                }
            }
            else
            {
                skillState.motion = skillClip;
            }
        }

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static bool ConfigureAndSliceSheet(string assetPath, int frameW, int frameH, float ppu, Vector2 pivot)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return false;

        importer.GetSourceTextureWidthAndHeight(out int texWidth, out int texHeight);
        if (texWidth < frameW || texHeight < frameH) return false;

        int frameCount = texWidth / frameW;
        string baseName = Path.GetFileNameWithoutExtension(assetPath);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null) return false;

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

        // Đảm bảo PPU và thiết lập pixel art luôn được giữ sau dataProvider.Apply()
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();
        return true;
    }

    private static float DetectFrame0FootPivotX(string assetPath, int frameW, int frameH, float fallbackPivotX)
    {
        string projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
        if (string.IsNullOrEmpty(projectRoot)) return fallbackPivotX;

        string fullPath = Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath)) return fallbackPivotX;

        Texture2D tempTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            byte[] pngBytes = File.ReadAllBytes(fullPath);
            if (!ImageConversion.LoadImage(tempTex, pngBytes, false)) return fallbackPivotX;
            if (tempTex.width < frameW || tempTex.height < frameH) return fallbackPivotX;

            // Unity Texture2D y=0 là mép dưới; lấy dải 24px dưới cùng của frame 0 để căn chân giữa thanh máu.
            int footBandH = Mathf.Min(24, frameH);
            Color32[] pixels = tempTex.GetPixels32();
            int texW = tempTex.width;

            int minX = frameW;
            int maxX = -1;
            for (int y = 0; y < footBandH; y++)
            {
                int rowOffset = y * texW;
                for (int x = 0; x < frameW; x++)
                {
                    if (pixels[rowOffset + x].a > 16)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                    }
                }
            }

            if (maxX < minX)
            {
                for (int y = 0; y < frameH; y++)
                {
                    int rowOffset = y * texW;
                    for (int x = 0; x < frameW; x++)
                    {
                        if (pixels[rowOffset + x].a > 16)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                        }
                    }
                }
            }

            if (maxX >= minX)
            {
                float centerX = (minX + maxX + 1) * 0.5f;
                return Mathf.Clamp(centerX / frameW, 0.1f, 0.9f);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tempTex);
        }

        return fallbackPivotX;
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
        if (isNew) clip = new AnimationClip();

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

        if (isNew) AssetDatabase.CreateAsset(clip, assetPath);
        else EditorUtility.SetDirty(clip);

        return clip;
    }

    private static void EnsureFolderExists(string parentFolder, string childName)
    {
        string target = $"{parentFolder}/{childName}";
        if (!AssetDatabase.IsValidFolder(target))
        {
            AssetDatabase.CreateFolder(parentFolder, childName);
        }
    }
}
#endif
