using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Menu Tools > Hero Battle > Apply HeroBattle To Player1
public static class HeroBattleSetup
{
    private const string Root = "Assets/HeroBattle";
    private const string HeroAnimFolder = "Assets/Animations/Player/HeroBattle";
    private const string HeroControllerPath = "Assets/Animations/Player/HeroBattle/HeroBattle.controller";
    private const string Soldier1ControllerPath = "Assets/Animations/Player/Soldier1/Soldier1.controller";
    private const string UIAnimIdlePath = "Assets/Animations/Player/UIAnim/Idle.anim";
    private const string UIAnimWalkPath = "Assets/Animations/Player/UIAnim/Walk.anim";
    private const string PlayerAssetPath = "Assets/Resources/SO/CharacterInfo/Player1.asset";

    private const float CharacterPpu = 84f;
    private static readonly Vector2 CharacterPivot = new Vector2(0.50f, 0.30f);
    private static readonly Vector2 CharacterShadowOffset = new Vector2(0f, -0.38f);
    private static readonly Vector2 CharacterShadowScale = new Vector2(0.74f, 0.22f);

    // ten thu muc frame, ten state trong Animator, fps, lap
    private static readonly (string folder, string stateName, int fps, bool loop)[] Clips =
    {
        ("idle", "Idle", 8, true),
        ("walk", "Walk", 8, true),
        ("attack", "BaseAttack", 12, false),
        ("critattack", "CritAttack", 14, false),
        ("block", "Block", 12, false),
        ("hurt", "Hurt", 12, false),
        ("death", "Die", 8, false),
        ("skill_single", "SkillAttack", 12, false),
        ("skill_aoe", "SkillAoe", 12, false),
        ("fx_single_projectile", null, 14, true),
        ("fx_single_hit", null, 14, false),
        ("fx_aoe", null, 12, false),
        ("fx_hurt", null, 14, false),
    };

    [MenuItem("Tools/Hero Battle/Tao Animation Clips")]
    public static void BuildClipsOnly()
    {
        BuildInternal(applyToPlayer: false);
    }

    [MenuItem("Tools/Hero Battle/Apply HeroBattle To Player1")]
    public static void BuildAndApplyToPlayer()
    {
        BuildInternal(applyToPlayer: true);
    }

    private static void BuildInternal(bool applyToPlayer)
    {
        Directory.CreateDirectory(Root + "/Clips");
        EnsureFolderExists("Assets/Animations/Player", "HeroBattle");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        var stateToSprites = new Dictionary<string, Sprite[]>(StringComparer.Ordinal);
        var stateToClip = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
        var fxToSprites = new Dictionary<string, Sprite[]>(StringComparer.Ordinal);

        foreach (var c in Clips)
        {
            string frameDir = $"{Root}/Frames/{c.folder}";
            if (!Directory.Exists(frameDir)) continue;

            var sprites = Directory.GetFiles(frameDir, "*.png")
                .OrderBy(p => p, StringComparer.Ordinal)
                .Select(p => Import(p.Replace('\\', '/'), isFx: c.stateName == null))
                .Where(s => s != null)
                .ToArray();

            if (sprites.Length == 0) continue;

            string rawClipPath = $"{Root}/Clips/{c.folder}.anim";
            CreateOrUpdateClip(rawClipPath, sprites, c.fps, c.loop);

            if (!string.IsNullOrEmpty(c.stateName))
            {
                stateToSprites[c.stateName] = sprites;
                string heroClipPath = $"{HeroAnimFolder}/{c.stateName}.anim";
                stateToClip[c.stateName] = CreateOrUpdateClip(heroClipPath, sprites, c.fps, c.loop);
            }
            else
            {
                fxToSprites[c.folder] = sprites;
            }
        }

        SaveVfxDataAsset(fxToSprites);

        if (applyToPlayer)
        {
            AnimatorController heroController = BuildHeroAnimatorController(HeroControllerPath, stateToClip);
            if (heroController == null)
            {
                Debug.LogError($"[HeroBattleSetup] Không tạo được {HeroControllerPath}.");
                return;
            }

            if (stateToSprites.TryGetValue("Idle", out Sprite[] idleSprites))
            {
                CreateOrUpdateClip(UIAnimIdlePath, idleSprites, 8, true);
            }
            if (stateToSprites.TryGetValue("Walk", out Sprite[] walkSprites))
            {
                CreateOrUpdateClip(UIAnimWalkPath, walkSprites, 8, true);
            }

            CharacterInfoSO playerSo = AssetDatabase.LoadAssetAtPath<CharacterInfoSO>(PlayerAssetPath);
            if (playerSo != null && stateToSprites.TryGetValue("Idle", out Sprite[] idles) && idles.Length > 0)
            {
                playerSo.characterAnim = heroController;
                playerSo.defaultCharacterSprite = idles[0];
                playerSo.portraitSprite = idles[0];
                playerSo.needsRuntimeShadow = true;
                playerSo.shadowLocalOffset = CharacterShadowOffset;
                playerSo.shadowLocalScale = CharacterShadowScale;
                EditorUtility.SetDirty(playerSo);
            }
            else
            {
                Debug.LogError($"[HeroBattleSetup] Không tìm thấy {PlayerAssetPath} hoặc Idle sprites.");
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[HeroBattleSetup] Đã tạo clips và áp dụng HeroBattle thành công (applyToPlayer={applyToPlayer}).");
    }

    private static AnimationClip CreateOrUpdateClip(string path, Sprite[] sprites, int fps, bool loop)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool isNew = clip == null;
        if (isNew)
        {
            clip = new AnimationClip();
        }

        clip.frameRate = fps;
        // them 1 key cuoi de frame cuoi hien du thoi gian
        var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
        for (int i = 0; i <= sprites.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i / (float)fps,
                value = sprites[Mathf.Min(i, sprites.Length - 1)]
            };
        }

        var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (isNew)
        {
            AssetDatabase.CreateAsset(clip, path);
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
                Debug.LogError($"[HeroBattleSetup] Không thể sao chép {Soldier1ControllerPath} sang {controllerPath}.");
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
        if (!controller.parameters.Any(p => p.name == GameConstants.AnimParams.IsSkillAoeAttacking))
        {
            controller.AddParameter(GameConstants.AnimParams.IsSkillAoeAttacking, AnimatorControllerParameterType.Bool);
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idleState = null;
        AnimatorState skillState = null;
        AnimatorState skillAoeState = null;

        foreach (ChildAnimatorState child in sm.states)
        {
            if (child.state == null) continue;
            if (child.state.name == "Idle") idleState = child.state;
            if (child.state.name == "SkillAttack") skillState = child.state;
            if (child.state.name == "SkillAoe") skillAoeState = child.state;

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

        if (skillAoeState == null && stateToClip.TryGetValue("SkillAoe", out AnimationClip skillAoeClip))
        {
            skillAoeState = sm.AddState("SkillAoe", new Vector3(440f, -200f, 0f));
            skillAoeState.motion = skillAoeClip;

            if (idleState != null)
            {
                AnimatorStateTransition toAoe = idleState.AddTransition(skillAoeState);
                toAoe.hasExitTime = false;
                toAoe.duration = 0f;
                toAoe.AddCondition(AnimatorConditionMode.If, 0f, GameConstants.AnimParams.IsSkillAoeAttacking);

                AnimatorStateTransition toIdleFromAoe = skillAoeState.AddTransition(idleState);
                toIdleFromAoe.hasExitTime = false;
                toIdleFromAoe.duration = 0f;
                toIdleFromAoe.AddCondition(AnimatorConditionMode.IfNot, 0f, GameConstants.AnimParams.IsSkillAoeAttacking);
            }
        }

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static Sprite Import(string path, bool isFx)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        if (ti == null) return null;

        ti.npotScale = TextureImporterNPOTScale.None;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = CharacterPpu;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;

        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.Custom;

        if (isFx)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            int h = tex != null ? tex.height : 96;
            bool centered = path.Contains("fx_single_") || path.Contains("fx_hurt");
            float bottom = h == 128 ? 8f : 4f;
            s.spritePivot = centered ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, bottom / h);
        }
        else
        {
            s.spritePivot = CharacterPivot;
        }

        ti.SetTextureSettings(s);
        EditorUtility.SetDirty(ti);
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void SaveVfxDataAsset(Dictionary<string, Sprite[]> fxToSprites)
    {
        const string vfxAssetPath = "Assets/Resources/HeroBattleVFX.asset";
        HeroBattleVFXData vfx = AssetDatabase.LoadAssetAtPath<HeroBattleVFXData>(vfxAssetPath);
        bool isNew = vfx == null;
        if (isNew)
        {
            vfx = ScriptableObject.CreateInstance<HeroBattleVFXData>();
        }

        fxToSprites.TryGetValue("fx_aoe", out vfx.fxAoeFrames);
        fxToSprites.TryGetValue("fx_single_projectile", out vfx.fxSingleProjectileFrames);
        fxToSprites.TryGetValue("fx_single_hit", out vfx.fxSingleHitFrames);
        fxToSprites.TryGetValue("fx_hurt", out vfx.fxHurtFrames);

        if (isNew)
        {
            AssetDatabase.CreateAsset(vfx, vfxAssetPath);
        }
        else
        {
            EditorUtility.SetDirty(vfx);
        }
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
