using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

public class BaseCharacter : MonoBehaviour
{
    [Header("Base Data")]
    [SerializeField] protected CharacterInfoSO baseStatData;
    [SerializeField] protected Animator animator;
    [SerializeField] protected SpriteRenderer spriteRenderer;

    [Header("Current Runtime Stats")]
    protected float currentMaxHealth;
    protected float currentHealth;
    protected float currentShield;
    protected float currentMana;
    protected float maxMana = 100f;
    protected float currentDamage;
    protected float currentCritRate;
    protected float currentCritDamage;
    protected float currentBlockRate;

    // Chỉ số gốc hiệu dụng (gồm baseStatData + nâng cấp vĩnh viễn từ Level/Talent/Equipment)
    protected float effectiveBaseCritRate;
    protected float effectiveBaseCritDamage;
    protected float effectiveBaseBlockRate;

    protected const float MAX_SHIELD_RATIO = 0.50f;
    protected const float MAX_IN_BATTLE_CRIT_RATE_BONUS = 15f;
    protected const float MAX_IN_BATTLE_CRIT_DAMAGE_BONUS = 30f;
    protected const float MAX_IN_BATTLE_DODGE_BONUS = 12f;
    protected const float HARD_CAP_CRIT_RATE = 60f;
    protected const float HARD_CAP_CRIT_DAMAGE = 140f;
    protected const float HARD_CAP_DODGE = 35f;
    protected const float BUFF_DISCHARGE_ON_PROC_RATIO = 0.50f;
    protected const int DEFAULT_BUFF_DURATION_TURNS = 4;
    protected const float DEFAULT_SHIELD_DECAY_RATE = 0.30f;
    protected const float DEFAULT_WAVE_BUFF_DECAY_RATE = 0.50f;

    protected int weakenTurnsRemaining = 0;
    protected float weakenRatio = 0f;
    protected bool hasCurseFloorVisual = false;
    protected bool isPhase2Active = false;
    protected float phase2DamageBonusRatio = 0f;

    protected enum BuffStatType
    {
        CritRate,
        CritDamage,
        Dodge
    }

    protected class TimedStatBuff
    {
        public BuffStatType StatType;
        public float Amount;
        public int RemainingTurns;
    }

    protected readonly List<TimedStatBuff> activeTimedBuffs = new List<TimedStatBuff>();

    protected Vector3 originalPosition;
    protected Vector3 initialSpawnPosition;
    protected bool hasRecordedInitialPos = false;
    private Vector3 prefabBaseScale = Vector3.one;
    private bool hasRecordedPrefabScale = false;
    protected SpriteRenderer runtimeGroundShadow;
    private static Sprite cachedShadowOvalSprite;
    private Transform runtimeCurseFloorAnchor;
    private SpriteRenderer runtimeCurseFloorRing;
    private static Sprite cachedCurseSigilSprite;
    private Transform runtimePhase2AuraAnchor;
    private SpriteRenderer runtimePhase2AuraRing;

    public float InitialSpawnY => hasRecordedInitialPos ? initialSpawnPosition.y : transform.position.y;
    public CharacterInfoSO BaseStatData => baseStatData;
    public bool IsPhase2Active => isPhase2Active;

    public float CurrentHealth => currentHealth;
    public float CurrentMaxHealth => currentMaxHealth;
    public float CurrentShield => currentShield;
    public float CurrentMana => currentMana;
    public float MaxMana => maxMana;
    public bool IsManaFull => currentMana >= maxMana - 0.01f;
    public float ManaRatio => Mathf.Clamp01(currentMana / Mathf.Max(1f, maxMana));
    public float CurrentDamage => currentDamage;
    public float CurrentCritRate => currentCritRate;
    public float CurrentCritDamage => currentCritDamage;
    public float CurrentBlockRate => currentBlockRate;
    public float LastOverkillDamage { get; protected set; }
    public Sprite CharacterSprite => spriteRenderer.sprite;

    public virtual void BroadcastUIUpdate() { }

    public virtual void InitStat(CharacterInfoSO statData = null)
    {
        if (statData != null) baseStatData = statData;
        
        if (baseStatData == null)
        {
            Debug.LogError($"[BaseCharacter] Lỗi: baseStatData (CharacterInfoSO) chưa được gán cho {gameObject.name}!");
            return;
        }

        activeTimedBuffs.Clear();
        weakenTurnsRemaining = 0;
        weakenRatio = 0f;
        hasCurseFloorVisual = false;
        isPhase2Active = false;
        phase2DamageBonusRatio = 0f;
        currentMaxHealth = baseStatData.maxHealth;
        currentHealth = currentMaxHealth;
        currentShield = baseStatData.baseShield;
        currentMana = 0f;
        maxMana = 100f;
        currentDamage = baseStatData.baseDamage;
        effectiveBaseCritRate = baseStatData.baseCritRate;
        effectiveBaseCritDamage = baseStatData.baseCritDamage;
        effectiveBaseBlockRate = baseStatData.baseBlockRate;
        currentCritRate = effectiveBaseCritRate;
        currentCritDamage = effectiveBaseCritDamage;
        currentBlockRate = effectiveBaseBlockRate;
        
        if (animator != null) animator.runtimeAnimatorController = baseStatData.characterAnim;
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = baseStatData.defaultCharacterSprite;
            spriteRenderer.color = baseStatData.spriteTint.a > 0.01f ? baseStatData.spriteTint : Color.white;
        }

        if (!hasRecordedPrefabScale)
        {
            prefabBaseScale = transform.localScale;
            if (prefabBaseScale.sqrMagnitude < 0.0001f) prefabBaseScale = Vector3.one;
            hasRecordedPrefabScale = true;
        }
        float scaleMult = baseStatData.visualScaleMultiplier > 0.05f ? baseStatData.visualScaleMultiplier : 1f;
        transform.localScale = prefabBaseScale * scaleMult;

        UpdateRuntimeGroundShadow();
        UpdateWeakenFloorRing();
        UpdatePhase2AuraRing();
        SyncOriginalPosition();

        if (animator != null)
        {
            if (animator.isActiveAndEnabled)
            {
                animator.Rebind();
                animator.Update(0f);
            }
            animator.SetBool(GameConstants.AnimParams.IsDie, false);
            animator.SetBool(GameConstants.AnimParams.IsRunning, false);
            animator.SetBool(GameConstants.AnimParams.IsHurting, false);
            animator.SetBool(GameConstants.AnimParams.IsBlocking, false);
            animator.SetBool(GameConstants.AnimParams.IsBaseAttacking, false);
            animator.SetBool(GameConstants.AnimParams.IsCritAttacking, false);
            SetAnimBoolSafe(GameConstants.AnimParams.IsSkillAttacking, false);
        }

        BroadcastUIUpdate();
    }

    protected virtual void SyncOriginalPosition()
    {
        if (!hasRecordedInitialPos)
        {
            initialSpawnPosition = transform.position;
            hasRecordedInitialPos = true;
        }
        else
        {
            transform.position = initialSpawnPosition;
        }
        originalPosition = initialSpawnPosition;
    }

    protected void UpdateRuntimeGroundShadow()
    {
        bool shouldShow = baseStatData != null && baseStatData.needsRuntimeShadow;
        if (!shouldShow)
        {
            if (runtimeGroundShadow != null)
            {
                runtimeGroundShadow.gameObject.SetActive(false);
            }
            return;
        }

        if (runtimeGroundShadow == null)
        {
            Transform existing = transform.Find("RuntimeGroundShadow");
            GameObject shadowObj = existing != null ? existing.gameObject : new GameObject("RuntimeGroundShadow");
            if (existing == null)
            {
                shadowObj.transform.SetParent(transform, false);
            }
            runtimeGroundShadow = shadowObj.GetComponent<SpriteRenderer>();
            if (runtimeGroundShadow == null)
            {
                runtimeGroundShadow = shadowObj.AddComponent<SpriteRenderer>();
            }
            runtimeGroundShadow.sprite = GetOrCreateShadowOvalSprite();
            runtimeGroundShadow.color = new Color(0f, 0f, 0f, 0.36f);
        }

        if (spriteRenderer != null)
        {
            runtimeGroundShadow.sortingLayerID = spriteRenderer.sortingLayerID;
            runtimeGroundShadow.sortingOrder = spriteRenderer.sortingOrder - 1;
        }

        Vector2 offset = baseStatData.shadowLocalOffset;
        Vector2 scale = baseStatData.shadowLocalScale;
        if (scale.x <= 0.01f) scale.x = 0.76f;
        if (scale.y <= 0.01f) scale.y = 0.24f;

        runtimeGroundShadow.transform.localPosition = new Vector3(offset.x, offset.y, 0f);
        runtimeGroundShadow.transform.localRotation = Quaternion.identity;
        runtimeGroundShadow.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        runtimeGroundShadow.gameObject.SetActive(true);
    }

    private static Sprite GetOrCreateShadowOvalSprite()
    {
        if (cachedShadowOvalSprite != null) return cachedShadowOvalSprite;

        const int w = 32;
        const int h = 16;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float cx = (w - 1) * 0.5f;
        float cy = (h - 1) * 0.5f;
        float rx = w * 0.46f;
        float ry = h * 0.44f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = (x - cx) / rx;
                float dy = (y - cy) / ry;
                float distSq = dx * dx + dy * dy;
                float alpha = distSq >= 1f ? 0f : Mathf.SmoothStep(1f, 0f, Mathf.Sqrt(distSq));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();

        cachedShadowOvalSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        cachedShadowOvalSprite.name = "RuntimeShadowOval";
        return cachedShadowOvalSprite;
    }

    protected float RoundStat(float value)
    {

        return Mathf.Round(value * 10f) / 10f;

    }

    public IEnumerator PerformAttackSequence(
        BaseCharacter target,
        float damageMultiplier,
        float shieldPierceRatio = 0f,
        float shieldBreakBonusRatio = 0.25f,
        float shieldBreakWeakenRatio = 0.25f)
    {
        Vector3 direction = (transform.position - target.transform.position).normalized;
        Vector3 attackPosition = target.transform.position + direction * 1.25f;
        yield return StartCoroutine(MoveToPosition(attackPosition, 10f));

        bool isCrit;
        float rawDamage = CalculateDamage(out isCrit) * damageMultiplier;
        string animParam = isCrit ? GameConstants.AnimParams.IsCritAttacking : GameConstants.AnimParams.IsBaseAttacking;

        if (AudioManager.Instance != null)
        {
            if (isCrit) AudioManager.Instance.PlayAttackCritSwing();
            else AudioManager.Instance.PlayAttackSwing();
        }

        animator.SetBool(animParam, true);
        yield return null;

        AnimatorStateInfo stateInfo = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
        float animLength = stateInfo.length;

        float impactDelay = animLength * 0.6f;
        yield return new WaitForSeconds(impactDelay);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayAttackHit();
        }

        target.TakeDamage(rawDamage, isCrit, this, shieldPierceRatio, shieldBreakBonusRatio, shieldBreakWeakenRatio);

        yield return new WaitForSeconds(animLength - impactDelay);
        animator.SetBool(animParam, false);

        yield return StartCoroutine(MoveToPosition(originalPosition, 10f));
    }

    public IEnumerator PerformSkillAttackSequence(
        BaseCharacter target,
        float damageMultiplier,
        string skillTitle,
        Color burstColor,
        float shieldPierceRatio = 0f,
        float shieldBreakBonusRatio = 0.25f,
        float shieldBreakWeakenRatio = 0.25f)
    {
        Vector3 direction = (transform.position - target.transform.position).normalized;
        Vector3 attackPosition = target.transform.position + direction * 1.25f;
        yield return StartCoroutine(MoveToPosition(attackPosition, 11f));

        bool isCrit;
        float rawDamage = CalculateDamage(out isCrit) * damageMultiplier;
        string animParam = HasAnimatorParameter(GameConstants.AnimParams.IsSkillAttacking)
            ? GameConstants.AnimParams.IsSkillAttacking
            : GameConstants.AnimParams.IsCritAttacking;

        if (!string.IsNullOrEmpty(skillTitle))
        {
            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 1.08f,
                PopupType = FloatingPopupType.Skill,
                CustomText = skillTitle
            });
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayAttackCritSwing();
        }

        animator.SetBool(animParam, true);
        yield return null;

        AnimatorStateInfo stateInfo = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
        float animLength = Mathf.Max(0.35f, stateInfo.length);

        float impactDelay = animLength * 0.45f;
        yield return new WaitForSeconds(impactDelay);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayAttackHit();
        }

        CombatVFXManager.Instance?.PlaySkillBurst(target.transform.position, burstColor);
        if (this is Player)
        {
            CombatVFXManager.Instance?.PlaySingleProjectileAndHit(
                transform.position + Vector3.up * 0.12f,
                target.transform.position + Vector3.up * 0.12f,
                0.14f);
        }
        CombatVFXManager.Instance?.TriggerHitStop(0.068f);
        CombatVFXManager.Instance?.TriggerHaptic(55);

        target.TakeDamage(rawDamage, true, this, shieldPierceRatio, shieldBreakBonusRatio, shieldBreakWeakenRatio);

        yield return new WaitForSeconds(Mathf.Max(0.05f, animLength - impactDelay));
        animator.SetBool(animParam, false);

        yield return StartCoroutine(MoveToPosition(originalPosition, 11f));
    }

    /// <summary>
    /// Tung chiêu phép tầm xa tại chỗ (không chạy lại gần mục tiêu), đồng bộ animation Cast với VFX giáng xuống đầu mục tiêu.
    /// </summary>
    public IEnumerator PerformRangedSpellSkillSequence(
        BaseCharacter target,
        float damageMultiplier,
        string skillTitle,
        Color burstColor,
        float shieldPierceRatio = 0f,
        float shieldBreakBonusRatio = 0.25f,
        float shieldBreakWeakenRatio = 0.25f)
    {
        if (target == null || target.IsDead()) yield break;

        bool isCrit;
        float rawDamage = CalculateDamage(out isCrit) * damageMultiplier;
        string animParam = HasAnimatorParameter(GameConstants.AnimParams.IsSkillAttacking)
            ? GameConstants.AnimParams.IsSkillAttacking
            : GameConstants.AnimParams.IsCritAttacking;

        if (!string.IsNullOrEmpty(skillTitle))
        {
            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 1.12f,
                PopupType = FloatingPopupType.Skill,
                CustomText = skillTitle
            });
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayAttackCritSwing();
        }

        if (animator != null) animator.SetBool(animParam, true);
        yield return null;

        AnimatorStateInfo stateInfo = animator != null
            ? (animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0))
            : default;
        float animLength = Mathf.Max(0.55f, stateInfo.length);

        // Chờ Boss giơ tay đỉnh điểm rồi triệu hồi cột phép BringerOfDeath_Spell ngay trên vị trí Hero
        float summonDelay = Mathf.Min(0.24f, animLength * 0.36f);
        yield return new WaitForSeconds(summonDelay);

        Vector3 targetFloorPos = target.transform.position + new Vector3(0f, -0.36f, 0f);
        CombatVFXManager.Instance?.PlayBringerSpellEffect(targetFloorPos, 1.48f, 16f);

        // Khớp đúng frame 6-7 của Spell 16fps (bàn tay/cột phép giáng xuống mặt đất ~0.38s sau khi triệu hồi)
        float slamDelay = 0.38f;
        yield return new WaitForSeconds(slamDelay);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayAttackHit();
        }

        CombatVFXManager.Instance?.PlaySkillBurst(target.transform.position, burstColor);
        CombatVFXManager.Instance?.TriggerHitStop(0.068f);
        CombatVFXManager.Instance?.TriggerHaptic(55);

        target.TakeDamage(rawDamage, true, this, shieldPierceRatio, shieldBreakBonusRatio, shieldBreakWeakenRatio);

        float remainAnim = Mathf.Max(0.06f, animLength - summonDelay - slamDelay);
        yield return new WaitForSeconds(remainAnim);
        if (animator != null) animator.SetBool(animParam, false);
    }

    /// <summary>
    /// Rồng Đỏ đứng tại chỗ khè lửa tầm xa (animation Breath + luồng 3 cầu lửa DragonFireball lao sang mục tiêu).
    /// </summary>
    public IEnumerator PerformDragonBreathSkillSequence(
        BaseCharacter target,
        float damageMultiplier,
        string skillTitle,
        Color burstColor,
        float shieldPierceRatio = 0f,
        float shieldBreakBonusRatio = 0.25f,
        float shieldBreakWeakenRatio = 0.25f)
    {
        if (target == null || target.IsDead()) yield break;

        bool isCrit;
        float rawDamage = CalculateDamage(out isCrit) * damageMultiplier;
        string animParam = HasAnimatorParameter(GameConstants.AnimParams.IsSkillAttacking)
            ? GameConstants.AnimParams.IsSkillAttacking
            : GameConstants.AnimParams.IsCritAttacking;

        if (!string.IsNullOrEmpty(skillTitle))
        {
            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 1.12f,
                PopupType = FloatingPopupType.Skill,
                CustomText = skillTitle
            });
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayAttackCritSwing();
        }

        if (animator != null) animator.SetBool(animParam, true);
        yield return null;

        AnimatorStateInfo stateInfo = animator != null
            ? (animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0))
            : default;
        float animLength = Mathf.Max(0.60f, stateInfo.length);

        float windupDelay = Mathf.Min(0.22f, animLength * 0.32f);
        yield return new WaitForSeconds(windupDelay);

        if (CombatVFXManager.Instance != null)
        {
            yield return StartCoroutine(CombatVFXManager.Instance.PlayDragonFireballVolleyRoutine(
                transform.position,
                target.transform.position,
                0.30f));
        }
        else
        {
            yield return new WaitForSeconds(0.30f);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayAttackHit();
        }

        CombatVFXManager.Instance?.PlaySkillBurst(target.transform.position, burstColor);
        CombatVFXManager.Instance?.TriggerHitStop(0.068f);
        CombatVFXManager.Instance?.TriggerHaptic(60);

        target.TakeDamage(rawDamage, true, this, shieldPierceRatio, shieldBreakBonusRatio, shieldBreakWeakenRatio);

        float remainAnim = Mathf.Max(0.06f, animLength - windupDelay - 0.44f);
        yield return new WaitForSeconds(remainAnim);
        if (animator != null) animator.SetBool(animParam, false);
    }

    /// <summary>
    /// Quỷ Vương đứng tại chỗ dang cánh phun Lửa Hồn Xanh tầm xa (animation Breath 11 frame + VFX DemonSoulBreath 5 frame nổ trên Hero).
    /// </summary>
    public IEnumerator PerformDemonSoulBreathSkillSequence(
        BaseCharacter target,
        float damageMultiplier,
        string skillTitle,
        Color burstColor,
        float shieldPierceRatio = 0f,
        float shieldBreakBonusRatio = 0.25f,
        float shieldBreakWeakenRatio = 0.25f)
    {
        if (target == null || target.IsDead()) yield break;

        bool isCrit;
        float rawDamage = CalculateDamage(out isCrit) * damageMultiplier;
        string animParam = HasAnimatorParameter(GameConstants.AnimParams.IsSkillAttacking)
            ? GameConstants.AnimParams.IsSkillAttacking
            : GameConstants.AnimParams.IsCritAttacking;

        if (!string.IsNullOrEmpty(skillTitle))
        {
            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 1.24f,
                PopupType = FloatingPopupType.Skill,
                CustomText = skillTitle
            });
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayAttackCritSwing();
        }

        if (animator != null) animator.SetBool(animParam, true);
        yield return null;

        AnimatorStateInfo stateInfo = animator != null
            ? (animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0))
            : default;
        float animLength = Mathf.Max(0.85f, stateInfo.length);

        // Chờ tới nhịp frame 5-6 khi Quỷ Vương mở cánh và bắt đầu phun lửa xanh
        float windupDelay = Mathf.Min(0.36f, animLength * 0.40f);
        yield return new WaitForSeconds(windupDelay);

        if (CombatVFXManager.Instance != null)
        {
            yield return StartCoroutine(CombatVFXManager.Instance.PlayDemonSoulBreathSequenceRoutine(
                transform.position,
                target.transform.position));
        }
        else
        {
            yield return new WaitForSeconds(0.42f);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayAttackHit();
        }

        CombatVFXManager.Instance?.PlaySkillBurst(target.transform.position, burstColor);
        CombatVFXManager.Instance?.TriggerHitStop(0.072f);
        CombatVFXManager.Instance?.TriggerHaptic(65);

        target.TakeDamage(rawDamage, true, this, shieldPierceRatio, shieldBreakBonusRatio, shieldBreakWeakenRatio);

        float remainAnim = Mathf.Max(0.06f, animLength - windupDelay - 0.56f);
        yield return new WaitForSeconds(remainAnim);
        if (animator != null) animator.SetBool(animParam, false);
    }

    public IEnumerator PerformWhirlwindSkillSequence(
        List<BaseCharacter> targets,
        float damageMultiplier,
        string skillTitle,
        Color burstColor,
        float shieldBreakBonusRatio = 0.25f,
        float shieldBreakWeakenRatio = 0.25f,
        Vector3? aoeAnchorOverride = null)
    {
        if (targets == null || targets.Count == 0) yield break;

        List<BaseCharacter> living = new List<BaseCharacter>();
        Vector3 avgPos = Vector3.zero;
        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i] != null && !targets[i].IsDead())
            {
                living.Add(targets[i]);
                avgPos += targets[i].transform.position;
            }
        }
        if (living.Count == 0) yield break;
        avgPos /= living.Count;

        Vector3 jumpAnchor = aoeAnchorOverride.HasValue ? aoeAnchorOverride.Value : avgPos;
        Vector3 attackPosition = jumpAnchor + Vector3.left * 0.45f;
        yield return StartCoroutine(MoveToPosition(attackPosition, 11f));

        string animParam = HasAnimatorParameter(GameConstants.AnimParams.IsSkillAoeAttacking)
            ? GameConstants.AnimParams.IsSkillAoeAttacking
            : (HasAnimatorParameter(GameConstants.AnimParams.IsSkillAttacking)
                ? GameConstants.AnimParams.IsSkillAttacking
                : GameConstants.AnimParams.IsCritAttacking);

        if (!string.IsNullOrEmpty(skillTitle))
        {
            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 1.08f,
                PopupType = FloatingPopupType.Skill,
                CustomText = skillTitle
            });
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayAttackCritSwing();
        }

        animator.SetBool(animParam, true);
        yield return null;

        // Đợi Animator thực sự chuyển vào state SkillAoe để đọc đúng thời lượng và normalizedTime
        float waitStateTimeout = 0f;
        while (animator != null && !animator.GetCurrentAnimatorStateInfo(0).IsName("SkillAoe") && waitStateTimeout < 0.3f)
        {
            waitStateTimeout += Time.deltaTime;
            yield return null;
        }

        // Chờ tới frame giậm xuống (~52% clip) mới gây sát thương
        float impactTimeout = 0f;
        while (animator != null &&
               animator.GetCurrentAnimatorStateInfo(0).IsName("SkillAoe") &&
               animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 0.52f &&
               impactTimeout < 1.5f)
        {
            impactTimeout += Time.deltaTime;
            yield return null;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayAttackHit();
        }

        CombatVFXManager.Instance?.TriggerHitStop(0.068f);
        CombatVFXManager.Instance?.TriggerHaptic(55);

        for (int i = 0; i < living.Count; i++)
        {
            BaseCharacter t = living[i];
            if (t == null || t.IsDead()) continue;
            bool isCrit;
            float dmg = CalculateDamage(out isCrit) * damageMultiplier;
            t.TakeDamage(dmg, isCrit, this, 0f, shieldBreakBonusRatio, shieldBreakWeakenRatio);
        }

        // Chờ hết hẳn 100% clip SkillAoe (hết vòng nổ tím) rồi mới chuyển về Idle và lùi lại
        float finishTimeout = 0f;
        while (animator != null &&
               animator.GetCurrentAnimatorStateInfo(0).IsName("SkillAoe") &&
               animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 0.98f &&
               finishTimeout < 1.5f)
        {
            finishTimeout += Time.deltaTime;
            yield return null;
        }

        animator.SetBool(animParam, false);
        yield return null;

        yield return StartCoroutine(MoveToPosition(originalPosition, 11f));
    }

    public virtual void ApplyWeaken(float ratio, int turns, bool isCurseVisual = false)
    {
        if (ratio <= 0f || turns <= 0 || IsDead()) return;
        weakenRatio = Mathf.Clamp(Mathf.Max(weakenRatio, ratio), 0f, 0.50f);
        weakenTurnsRemaining = Mathf.Max(weakenTurnsRemaining, turns);
        if (isCurseVisual) hasCurseFloorVisual = true;
        UpdateWeakenFloorRing();
    }

    public virtual void ActivatePhase2(float damageBonusRatio = 0.15f)
    {
        if (isPhase2Active || IsDead()) return;
        isPhase2Active = true;
        phase2DamageBonusRatio = Mathf.Clamp(damageBonusRatio, 0f, 0.50f);
        UpdatePhase2AuraRing();

        ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
        {
            Position = transform.position + Vector3.up * 1.28f,
            PopupType = FloatingPopupType.Skill,
            CustomText = "PHASE 2!"
        });
        CombatVFXManager.Instance?.PlaySkillBurst(transform.position, new Color(0.32f, 0.94f, 1.00f, 1f));
        CombatVFXManager.Instance?.TriggerCameraShake(0.28f, 0.16f);
        BroadcastUIUpdate();
    }

    public virtual float StripShield(float amount, bool showPopup = true)
    {
        if (amount <= 0.01f || currentShield <= 0.01f || IsDead()) return 0f;

        float before = currentShield;
        currentShield = RoundStat(Mathf.Max(0f, currentShield - amount));
        float stripped = before - currentShield;

        if (stripped >= 0.5f)
        {
            if (showPopup)
            {
                ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
                {
                    Position = transform.position + Vector3.up * 1.02f,
                    PopupType = FloatingPopupType.Skill,
                    CustomText = $"-{Mathf.RoundToInt(stripped)} SHD"
                });
            }
            CombatVFXManager.Instance?.PlayGemBurst(transform.position, new Color(0.45f, 0.96f, 1.00f, 1f), 10);
            BroadcastUIUpdate();
        }
        return stripped;
    }

    protected virtual void Update()
    {
        if (runtimeCurseFloorRing != null && runtimeCurseFloorRing.gameObject.activeInHierarchy)
        {
            runtimeCurseFloorRing.transform.Rotate(0f, 0f, 52f * Time.deltaTime);
            float pulse = 0.68f + 0.24f * Mathf.Sin(Time.time * 4.5f);
            Color c = runtimeCurseFloorRing.color;
            c.a = pulse;
            runtimeCurseFloorRing.color = c;
        }

        if (runtimePhase2AuraRing != null && runtimePhase2AuraRing.gameObject.activeInHierarchy)
        {
            runtimePhase2AuraRing.transform.Rotate(0f, 0f, -64f * Time.deltaTime);
            float pulse = 0.72f + 0.22f * Mathf.Sin(Time.time * 5.2f);
            Color c = runtimePhase2AuraRing.color;
            c.a = pulse;
            runtimePhase2AuraRing.color = c;
        }
    }

    protected void UpdatePhase2AuraRing()
    {
        bool show = isPhase2Active && !IsDead();
        if (!show)
        {
            if (runtimePhase2AuraAnchor != null)
            {
                runtimePhase2AuraAnchor.gameObject.SetActive(false);
            }
            return;
        }

        if (runtimePhase2AuraAnchor == null)
        {
            GameObject anchorObj = new GameObject("Phase2AbyssalAuraAnchor");
            anchorObj.transform.SetParent(transform, false);
            anchorObj.transform.localPosition = new Vector3(0f, -0.36f, 0f);
            anchorObj.transform.localScale = new Vector3(1.68f, 0.56f, 1f);
            runtimePhase2AuraAnchor = anchorObj.transform;

            GameObject ringObj = new GameObject("Phase2AbyssalAuraSigil");
            ringObj.transform.SetParent(runtimePhase2AuraAnchor, false);
            ringObj.transform.localPosition = Vector3.zero;
            ringObj.transform.localScale = Vector3.one;
            runtimePhase2AuraRing = ringObj.AddComponent<SpriteRenderer>();
            runtimePhase2AuraRing.sprite = GetOrCreateCurseSigilSprite();
            runtimePhase2AuraRing.color = new Color(0.28f, 0.92f, 1.00f, 0.88f);
        }

        if (spriteRenderer != null && runtimePhase2AuraRing != null)
        {
            runtimePhase2AuraRing.sortingLayerID = spriteRenderer.sortingLayerID;
            runtimePhase2AuraRing.sortingOrder = spriteRenderer.sortingOrder - 1;
        }

        runtimePhase2AuraAnchor.gameObject.SetActive(true);
    }

    protected void UpdateWeakenFloorRing()
    {
        bool show = weakenTurnsRemaining > 0 && hasCurseFloorVisual && !IsDead();
        if (!show)
        {
            if (runtimeCurseFloorAnchor != null)
            {
                runtimeCurseFloorAnchor.gameObject.SetActive(false);
            }
            return;
        }

        if (runtimeCurseFloorAnchor == null)
        {
            GameObject anchorObj = new GameObject("CurseFloorAnchor");
            anchorObj.transform.SetParent(transform, false);
            anchorObj.transform.localPosition = new Vector3(0f, -0.36f, 0f);
            anchorObj.transform.localScale = new Vector3(1.18f, 0.44f, 1f);
            runtimeCurseFloorAnchor = anchorObj.transform;

            GameObject ringObj = new GameObject("CurseFloorSigil");
            ringObj.transform.SetParent(runtimeCurseFloorAnchor, false);
            ringObj.transform.localPosition = Vector3.zero;
            ringObj.transform.localScale = Vector3.one;
            runtimeCurseFloorRing = ringObj.AddComponent<SpriteRenderer>();
            runtimeCurseFloorRing.sprite = GetOrCreateCurseSigilSprite();
            runtimeCurseFloorRing.color = new Color(0.76f, 0.32f, 1.00f, 0.85f);
        }

        if (spriteRenderer != null && runtimeCurseFloorRing != null)
        {
            runtimeCurseFloorRing.sortingLayerID = spriteRenderer.sortingLayerID;
            runtimeCurseFloorRing.sortingOrder = spriteRenderer.sortingOrder - 1;
        }

        runtimeCurseFloorAnchor.gameObject.SetActive(true);
    }

    private static Sprite GetOrCreateCurseSigilSprite()
    {
        if (cachedCurseSigilSprite != null) return cachedCurseSigilSprite;

        const int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);

                float outerRing = Mathf.Exp(-Mathf.Pow((r - 0.86f) / 0.065f, 2f));
                float innerRing = Mathf.Exp(-Mathf.Pow((r - 0.56f) / 0.055f, 2f)) * 0.82f;
                float spokeWave = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 4f)), 10f);
                float runes = (r > 0.58f && r < 0.84f) ? spokeWave * 0.85f : 0f;
                float mist = (r < 0.84f) ? (1f - r / 0.84f) * 0.24f : 0f;

                float alpha = Mathf.Clamp01(Mathf.Max(Mathf.Max(outerRing, innerRing), runes) + mist);
                Color col = (outerRing > 0.45f || runes > 0.45f)
                    ? new Color(1.00f, 0.78f, 1.00f, alpha)
                    : new Color(0.66f, 0.24f, 0.96f, alpha);
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();

        cachedCurseSigilSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 54f);
        cachedCurseSigilSprite.name = "ProceduralCurseSigilRing";
        return cachedCurseSigilSprite;
    }

    public virtual void AddMana(float amount, bool showPopup = true)
    {
        if (amount <= 0.01f || IsDead()) return;

        float before = currentMana;
        currentMana = RoundStat(Mathf.Clamp(currentMana + amount, 0f, maxMana));
        float actualAdded = currentMana - before;

        if (actualAdded >= 0.5f)
        {
            if (showPopup)
            {
                ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
                {
                    Position = transform.position + Vector3.up * 0.88f,
                    Damage = Mathf.RoundToInt(actualAdded),
                    PopupType = FloatingPopupType.Mana,
                    CustomText = $"+{Mathf.RoundToInt(actualAdded)} MP"
                });
            }
            CombatVFXManager.Instance?.PlaySupportSparkle(transform.position, new Color(0.28f, 0.72f, 1f, 1f));
        }

        BroadcastUIUpdate();
    }

    public virtual void ConsumeAllMana()
    {
        if (currentMana <= 0f) return;
        currentMana = 0f;
        BroadcastUIUpdate();
    }

    public virtual float DrainMana(float amount, bool showPopup = true)
    {
        if (amount <= 0.01f || currentMana <= 0.01f || IsDead()) return 0f;

        float before = currentMana;
        currentMana = RoundStat(Mathf.Max(0f, currentMana - amount));
        float drained = before - currentMana;

        if (drained >= 0.5f)
        {
            if (showPopup)
            {
                ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
                {
                    Position = transform.position + Vector3.up * 0.92f,
                    Damage = Mathf.RoundToInt(drained),
                    PopupType = FloatingPopupType.Mana,
                    CustomText = $"-{Mathf.RoundToInt(drained)} MP"
                });
            }
            CombatVFXManager.Instance?.PlaySupportSparkle(transform.position, new Color(0.68f, 0.30f, 0.95f, 1f));
        }

        BroadcastUIUpdate();
        return drained;
    }

    protected bool HasAnimatorParameter(string paramName)
    {
        if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(paramName))
            return false;

        AnimatorControllerParameter[] parameters = animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].name == paramName) return true;
        }
        return false;
    }

    protected void SetAnimBoolSafe(string paramName, bool value)
    {
        if (HasAnimatorParameter(paramName))
        {
            animator.SetBool(paramName, value);
        }
    }

    private IEnumerator MoveToPosition(Vector3 targetPosition, float speed)
    {
        animator.SetBool(GameConstants.AnimParams.IsRunning, true);
        float distance = Vector3.Distance(transform.position, targetPosition);
        float duration = distance / speed;

        yield return transform.DOMove(targetPosition, duration).SetEase(Ease.Linear).WaitForCompletion();

        transform.position = targetPosition;
        animator.SetBool(GameConstants.AnimParams.IsRunning, false);
        yield return new WaitForSeconds(0.1f);
    }

    public virtual void TakeDamage(
        float rawDamage,
        bool isCrit,
        BaseCharacter attacker = null,
        float shieldPierceRatio = 0f,
        float shieldBreakBonusRatio = 0.25f,
        float shieldBreakWeakenRatio = 0.25f)
    {
        LastOverkillDamage = 0f;

        if (UnityEngine.Random.Range(0f, 100f) <= currentBlockRate)
        {
            if (AudioManager.Instance != null)
            {
                if (this is Player) AudioManager.Instance.PlayPlayerBlock();
                else AudioManager.Instance.PlayEnemyBlock();
            }
            StartCoroutine(PlayAnimationBool(GameConstants.AnimParams.IsBlocking));
            transform.DOShakePosition(0.2f, 0.1f, 15);
            DischargeDodgeBonusOnProc();

            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 0.9f,
                PopupType = FloatingPopupType.Dodge,
                CustomText = "DODGE!"
            });
            CombatVFXManager.Instance?.PlaySupportSparkle(transform.position, new Color(0.68f, 0.94f, 0.28f, 1f));
            return;
        }

        // Pure Barrier 1:1 + hỗ trợ Armor Sunder (xuyên một phần khiên ở Endless tầng cao)
        float clampedPierce = Mathf.Clamp(shieldPierceRatio, 0f, 0.75f);
        float piercedDamage = RoundStat(rawDamage * clampedPierce);
        float normalDamage = RoundStat(Mathf.Max(0f, rawDamage - piercedDamage));

        bool hadSubstantialShield = currentShield >= 5f;
        float damageToHealth = piercedDamage;
        if (currentShield > 0f && normalDamage > 0f)
        {
            float absorbed = Mathf.Min(currentShield, normalDamage);
            currentShield = RoundStat(Mathf.Max(0f, currentShield - absorbed));
            damageToHealth = RoundStat(damageToHealth + Mathf.Max(0f, normalDamage - absorbed));
        }
        else
        {
            damageToHealth = RoundStat(damageToHealth + normalDamage);
        }

        // Cơ chế Shield Break: đánh vỡ sạch thanh khiên >= 5 SHD -> nổ sát thương thưởng + làm suy yếu 1 lượt!
        bool triggeredShieldBreak = hadSubstantialShield && currentShield <= 0.01f && rawDamage > 0f;
        if (triggeredShieldBreak)
        {
            float baseRef = attacker != null ? attacker.CurrentDamage : rawDamage * 0.5f;
            float breakBonus = RoundStat(baseRef * Mathf.Max(0f, shieldBreakBonusRatio));
            damageToHealth = RoundStat(damageToHealth + breakBonus);
            ApplyWeaken(shieldBreakWeakenRatio, 1);

            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 1.18f,
                PopupType = FloatingPopupType.Skill,
                CustomText = "SHIELD BREAK!"
            });
            CombatVFXManager.Instance?.PlaySkillBurst(transform.position, new Color(0.98f, 0.68f, 0.20f, 1f));
            CombatVFXManager.Instance?.TriggerHitStop(0.05f);
        }

        if (damageToHealth > 0f)
        {
            float hpBefore = currentHealth;
            if (damageToHealth > hpBefore)
            {
                LastOverkillDamage = RoundStat(damageToHealth - hpBefore);
            }

            currentHealth -= damageToHealth;
            currentHealth = RoundStat(Mathf.Clamp(currentHealth, 0f, currentMaxHealth));

            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 0.95f,
                Damage = Mathf.RoundToInt(damageToHealth),
                IsCritical = isCrit,
                PopupType = isCrit ? FloatingPopupType.CriticalDamage : FloatingPopupType.NormalDamage
            });

            CombatVFXManager.Instance?.PlayHitImpact(transform.position, isCrit);
            if (isCrit)
            {
                CombatVFXManager.Instance?.TriggerHitStop(0.055f);
                CombatVFXManager.Instance?.TriggerHaptic(40);
            }

            if (currentHealth <= 0f)
            {
                if (AudioManager.Instance != null)
                {
                    if (this is Player) AudioManager.Instance.PlayPlayerDie();
                    else AudioManager.Instance.PlayEnemyDie();
                }
                animator.SetBool(GameConstants.AnimParams.IsDie, true);
                Die();
            }
            else
            {
                if (AudioManager.Instance != null)
                {
                    if (this is Player) AudioManager.Instance.PlayPlayerHurt();
                    else AudioManager.Instance.PlayEnemyHurt();
                }
                StartCoroutine(PlayAnimationBool(GameConstants.AnimParams.IsHurting));
                transform.DOShakePosition(0.3f, 0.3f, 20);
            }
        }
        else if (rawDamage > 0f)
        {
            // Khiên chặn hoàn toàn sát thương
            if (AudioManager.Instance != null)
            {
                if (this is Player) AudioManager.Instance.PlayPlayerBlock();
                else AudioManager.Instance.PlayEnemyBlock();
            }
            StartCoroutine(PlayAnimationBool(GameConstants.AnimParams.IsBlocking));
            transform.DOShakePosition(0.2f, 0.12f, 15);

            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 0.9f,
                Damage = 0,
                IsCritical = false,
                PopupType = FloatingPopupType.Blocked,
                CustomText = "BLOCKED"
            });
            CombatVFXManager.Instance?.PlaySupportSparkle(transform.position, new Color(0.32f, 0.78f, 0.99f, 1f));
        }

        BroadcastUIUpdate();
    }

    public virtual void Heal(float amount)
    {
        float before = currentHealth;
        currentHealth = RoundStat(Mathf.Min(currentMaxHealth, currentHealth + amount));
        float actualHealed = currentHealth - before;

        if (actualHealed >= 0.5f)
        {
            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 0.85f,
                Damage = Mathf.RoundToInt(actualHealed),
                PopupType = FloatingPopupType.Heal,
                CustomText = $"+{Mathf.RoundToInt(actualHealed)} HP"
            });
            CombatVFXManager.Instance?.PlaySupportSparkle(transform.position, new Color(0.28f, 0.88f, 0.48f, 1f));
        }
        BroadcastUIUpdate();
    }

    public virtual void AddDamage(float amount)
    {
        currentDamage = RoundStat(currentDamage + amount);
        BroadcastUIUpdate();
    }

    public virtual void AddShield(float amount)
    {
        float before = currentShield;
        float maxShieldCap = RoundStat(currentMaxHealth * MAX_SHIELD_RATIO);
        currentShield = RoundStat(Mathf.Min(maxShieldCap, currentShield + amount));
        float actualAdded = currentShield - before;

        if (actualAdded >= 0.5f)
        {
            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 0.85f,
                Damage = Mathf.RoundToInt(actualAdded),
                PopupType = FloatingPopupType.Shield,
                CustomText = $"+{Mathf.RoundToInt(actualAdded)} SHD"
            });
            CombatVFXManager.Instance?.PlaySupportSparkle(transform.position, new Color(0.32f, 0.78f, 0.99f, 1f));
        }
        BroadcastUIUpdate();
    }

    public virtual void DecayShield(float decayRate = DEFAULT_SHIELD_DECAY_RATE)
    {
        if (currentShield <= 0f) return;

        float retained = RoundStat(currentShield * (1f - Mathf.Clamp01(decayRate)));
        currentShield = retained < 0.5f ? 0f : retained;
        BroadcastUIUpdate();
    }

    public virtual void TickWeakenTurn()
    {
        if (weakenTurnsRemaining > 0)
        {
            weakenTurnsRemaining--;
            if (weakenTurnsRemaining <= 0)
            {
                weakenRatio = 0f;
                hasCurseFloorVisual = false;
            }
            UpdateWeakenFloorRing();
        }
    }

    public virtual void TickTurnBuffs(bool includeWeaken = true)
    {
        if (includeWeaken)
        {
            TickWeakenTurn();
        }

        if (activeTimedBuffs.Count == 0) return;

        bool changed = false;
        for (int i = activeTimedBuffs.Count - 1; i >= 0; i--)
        {
            activeTimedBuffs[i].RemainingTurns--;
            if (activeTimedBuffs[i].RemainingTurns <= 0)
            {
                activeTimedBuffs.RemoveAt(i);
                changed = true;
            }
        }

        if (changed)
        {
            RecalculateBuffedStats();
            BroadcastUIUpdate();
        }
    }

    public virtual void DecayWaveBuffs(float decayRate = DEFAULT_WAVE_BUFF_DECAY_RATE)
    {
        if (baseStatData == null || activeTimedBuffs.Count == 0) return;

        float retain = 1f - Mathf.Clamp01(decayRate);
        for (int i = activeTimedBuffs.Count - 1; i >= 0; i--)
        {
            activeTimedBuffs[i].Amount *= retain;
            if (activeTimedBuffs[i].Amount < 0.3f)
            {
                activeTimedBuffs.RemoveAt(i);
            }
        }

        RecalculateBuffedStats();
        BroadcastUIUpdate();
    }

    protected void RecalculateBuffedStats()
    {
        float baseCritRate = effectiveBaseCritRate;
        float baseCritDmg = effectiveBaseCritDamage;
        float baseDodge = effectiveBaseBlockRate;

        float bonusCritRate = 0f;
        float bonusCritDmg = 0f;
        float bonusDodge = 0f;

        for (int i = 0; i < activeTimedBuffs.Count; i++)
        {
            TimedStatBuff buff = activeTimedBuffs[i];
            switch (buff.StatType)
            {
                case BuffStatType.CritRate: bonusCritRate += buff.Amount; break;
                case BuffStatType.CritDamage: bonusCritDmg += buff.Amount; break;
                case BuffStatType.Dodge: bonusDodge += buff.Amount; break;
            }
        }

        float critRateCap = Mathf.Min(HARD_CAP_CRIT_RATE, baseCritRate + MAX_IN_BATTLE_CRIT_RATE_BONUS);
        float critDmgCap = Mathf.Min(HARD_CAP_CRIT_DAMAGE, baseCritDmg + MAX_IN_BATTLE_CRIT_DAMAGE_BONUS);
        float dodgeCap = Mathf.Min(HARD_CAP_DODGE, baseDodge + MAX_IN_BATTLE_DODGE_BONUS);

        currentCritRate = RoundStat(Mathf.Clamp(baseCritRate + bonusCritRate, 0f, critRateCap));
        currentCritDamage = RoundStat(Mathf.Clamp(baseCritDmg + bonusCritDmg, 50f, critDmgCap));
        currentBlockRate = RoundStat(Mathf.Clamp(baseDodge + bonusDodge, 0f, dodgeCap));
    }

    /// <summary>
    /// Cộng tỉ lệ chí mạng có thời hạn (4 lượt, tối đa +15% so với gốc). Trả về phần dư vượt trần để chuyển hóa.
    /// </summary>
    public virtual float AddCritRate(float amount)
    {
        float cap = Mathf.Min(HARD_CAP_CRIT_RATE, effectiveBaseCritRate + MAX_IN_BATTLE_CRIT_RATE_BONUS);
        float availableRoom = Mathf.Max(0f, cap - currentCritRate);
        float applied = Mathf.Min(amount, availableRoom);
        float overflow = Mathf.Max(0f, amount - applied);

        if (applied > 0.01f)
        {
            activeTimedBuffs.Add(new TimedStatBuff
            {
                StatType = BuffStatType.CritRate,
                Amount = applied,
                RemainingTurns = DEFAULT_BUFF_DURATION_TURNS
            });
            RecalculateBuffedStats();
            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 0.85f,
                PopupType = FloatingPopupType.Buff,
                CustomText = $"+{applied:0.#}% CRIT"
            });
            BroadcastUIUpdate();
        }
        return overflow;
    }

    /// <summary>
    /// Cộng sát thương chí mạng có thời hạn (4 lượt, tối đa +30% so với gốc -> trần đầu game 80%). Trả về phần dư vượt trần.
    /// </summary>
    public virtual float AddCritDamage(float amount)
    {
        float cap = Mathf.Min(HARD_CAP_CRIT_DAMAGE, effectiveBaseCritDamage + MAX_IN_BATTLE_CRIT_DAMAGE_BONUS);
        float availableRoom = Mathf.Max(0f, cap - currentCritDamage);
        float applied = Mathf.Min(amount, availableRoom);
        float overflow = Mathf.Max(0f, amount - applied);

        if (applied > 0.01f)
        {
            activeTimedBuffs.Add(new TimedStatBuff
            {
                StatType = BuffStatType.CritDamage,
                Amount = applied,
                RemainingTurns = DEFAULT_BUFF_DURATION_TURNS
            });
            RecalculateBuffedStats();
            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 0.85f,
                PopupType = FloatingPopupType.Buff,
                CustomText = $"+{applied:0.#}% CDMG"
            });
            BroadcastUIUpdate();
        }
        return overflow;
    }

    /// <summary>
    /// Cộng tỉ lệ né đòn có thời hạn (4 lượt, tối đa +12% so với gốc -> trần đầu game 17%). Trả về phần dư vượt trần.
    /// </summary>
    public virtual float AddDodge(float amount)
    {
        float cap = Mathf.Min(HARD_CAP_DODGE, effectiveBaseBlockRate + MAX_IN_BATTLE_DODGE_BONUS);
        float availableRoom = Mathf.Max(0f, cap - currentBlockRate);
        float applied = Mathf.Min(amount, availableRoom);
        float overflow = Mathf.Max(0f, amount - applied);

        if (applied > 0.01f)
        {
            activeTimedBuffs.Add(new TimedStatBuff
            {
                StatType = BuffStatType.Dodge,
                Amount = applied,
                RemainingTurns = DEFAULT_BUFF_DURATION_TURNS
            });
            RecalculateBuffedStats();
            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 0.85f,
                PopupType = FloatingPopupType.Buff,
                CustomText = $"+{applied:0.#}% DGE"
            });
            BroadcastUIUpdate();
        }
        return overflow;
    }

    protected virtual void DischargeCritBonusOnProc()
    {
        if (activeTimedBuffs.Count == 0) return;

        float retain = 1f - BUFF_DISCHARGE_ON_PROC_RATIO;
        bool changed = false;
        for (int i = activeTimedBuffs.Count - 1; i >= 0; i--)
        {
            if (activeTimedBuffs[i].StatType == BuffStatType.CritRate ||
                activeTimedBuffs[i].StatType == BuffStatType.CritDamage)
            {
                activeTimedBuffs[i].Amount *= retain;
                changed = true;
                if (activeTimedBuffs[i].Amount < 0.3f)
                {
                    activeTimedBuffs.RemoveAt(i);
                }
            }
        }

        if (changed)
        {
            RecalculateBuffedStats();
            BroadcastUIUpdate();
        }
    }

    protected virtual void DischargeDodgeBonusOnProc()
    {
        if (activeTimedBuffs.Count == 0) return;

        float retain = 1f - BUFF_DISCHARGE_ON_PROC_RATIO;
        bool changed = false;
        for (int i = activeTimedBuffs.Count - 1; i >= 0; i--)
        {
            if (activeTimedBuffs[i].StatType == BuffStatType.Dodge)
            {
                activeTimedBuffs[i].Amount *= retain;
                changed = true;
                if (activeTimedBuffs[i].Amount < 0.3f)
                {
                    activeTimedBuffs.RemoveAt(i);
                }
            }
        }

        if (changed)
        {
            RecalculateBuffedStats();
            BroadcastUIUpdate();
        }
    }

    public virtual float CalculateDamage(out bool isCrit)
    {
        float damageOut = currentDamage;
        if (isPhase2Active && phase2DamageBonusRatio > 0f)
        {
            damageOut *= (1f + phase2DamageBonusRatio);
        }
        if (weakenTurnsRemaining > 0 && weakenRatio > 0f)
        {
            damageOut *= (1f - weakenRatio);
        }
        isCrit = false;
        if (UnityEngine.Random.Range(0f, 100f) <= currentCritRate)
        {
            damageOut += (damageOut * (currentCritDamage / 100f));
            isCrit = true;
            DischargeCritBonusOnProc();
        }
        damageOut = Mathf.Round(damageOut * 10f) / 10f;
        return damageOut;
    }

    public bool IsDead() => currentHealth <= 0;

    protected virtual void Die()
    {
        hasCurseFloorVisual = false;
        isPhase2Active = false;
        phase2DamageBonusRatio = 0f;
        UpdateWeakenFloorRing();
        UpdatePhase2AuraRing();
        transform.DOKill();
        DestroyOrDespawn();
    }

    protected virtual void DestroyOrDespawn()
    {
        Destroy(gameObject, 1f);
    }

    public void SetRunningAnimation(bool isRunning)
    {
        if (animator != null) animator.SetBool(GameConstants.AnimParams.IsRunning, isRunning);
    }

    public IEnumerator PlayAnimationBool(string paramName)
    {
        if (animator != null)
        {
            animator.SetBool(paramName, true);
            yield return null;
            AnimatorStateInfo stateInfo = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            yield return new WaitForSeconds(stateInfo.length);
            animator.SetBool(paramName, false);
        }
    }
}