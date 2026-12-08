using UnityEngine;

public class Player : BaseCharacter
{
    private CharacterWorldHUD worldHUD;

    public float GemPowerMultiplier { get; private set; } = 1f;
    public float Match4BonusHeal { get; private set; } = 0f;
    public float ShieldDecayReduction { get; private set; } = 0f;
    public int Match4DelaySupportTurns { get; private set; } = 0;
    public float ManaGainBonusPercent { get; private set; } = 0f;
    public float ExtraBlastBonusFactor { get; private set; } = 0f;
    public float OverkillCleaveBonusRatio { get; private set; } = 0f;

    public override void InitStat(CharacterInfoSO statData = null)
    {
        EnsureWorldHUD();
        base.InitStat(statData);
        ApplyMetaProgressionBonuses();
    }

    private void ApplyMetaProgressionBonuses()
    {
        SecureGameData data = DataManager.Instance != null ? DataManager.Instance.GameData : null;
        PlayerMetaBonuses bonuses = MetaProgressionSystem.CalculatePlayerBonuses(data);

        currentMaxHealth = RoundStat(currentMaxHealth + bonuses.MaxHealth);
        currentHealth = currentMaxHealth;

        float maxShieldCap = RoundStat(currentMaxHealth * MAX_SHIELD_RATIO);
        currentShield = RoundStat(Mathf.Min(maxShieldCap, currentShield + bonuses.Shield + bonuses.StartBattleShield));
        currentDamage = RoundStat(currentDamage + bonuses.Damage);

        effectiveBaseCritRate = RoundStat(Mathf.Min(HARD_CAP_CRIT_RATE, effectiveBaseCritRate + bonuses.CritRate));
        effectiveBaseCritDamage = RoundStat(Mathf.Min(HARD_CAP_CRIT_DAMAGE, effectiveBaseCritDamage + bonuses.CritDamage));
        effectiveBaseBlockRate = RoundStat(Mathf.Min(HARD_CAP_DODGE, effectiveBaseBlockRate + bonuses.Dodge));

        RecalculateBuffedStats();

        GemPowerMultiplier = 1f + bonuses.GemPowerBonusPercent;
        Match4BonusHeal = bonuses.Match4BonusHeal;
        ShieldDecayReduction = bonuses.ShieldDecayReduction;
        Match4DelaySupportTurns = bonuses.Match4DelaySupportTurns;
        ManaGainBonusPercent = bonuses.ManaGainBonusPercent;
        ExtraBlastBonusFactor = bonuses.ExtraBlastBonusFactor;
        OverkillCleaveBonusRatio = bonuses.OverkillCleaveBonusRatio;
        currentMana = Mathf.Clamp(currentMana + bonuses.StartBattleMana, 0f, maxMana);

        BroadcastUIUpdate();
    }

    private void EnsureWorldHUD()
    {
        if (worldHUD == null)
        {
            worldHUD = GetComponent<CharacterWorldHUD>();
            if (worldHUD == null) worldHUD = gameObject.AddComponent<CharacterWorldHUD>();
        }
        worldHUD.Initialize(false);
    }

    public override void BroadcastUIUpdate()
    {
        if (worldHUD != null)
        {
            worldHUD.RefreshStats(currentHealth, currentMaxHealth, currentShield);
            worldHUD.RefreshMana(currentMana, maxMana);
        }
        ObserverManager<EventID>.PostEvent(EventID.OnUpdatePlayerStats, this);
    }

    public override void TakeDamage(
        float rawDamage,
        bool isCrit,
        BaseCharacter attacker = null,
        float shieldPierceRatio = 0f,
        float shieldBreakBonusRatio = 0.25f,
        float shieldBreakWeakenRatio = 0.25f)
    {
        if (BattleManager.Instance != null && BattleManager.Instance.DevGodMode)
        {
            ObserverManager<EventID>.PostEvent(EventID.OnShowDamagePopup, new DamagePopupData
            {
                Position = transform.position + Vector3.up * 0.9f,
                PopupType = FloatingPopupType.Dodge,
                CustomText = "GOD!"
            });
            return;
        }

        base.TakeDamage(rawDamage, isCrit, attacker, shieldPierceRatio, shieldBreakBonusRatio, shieldBreakWeakenRatio);
    }

    protected override void Die()
    {
        if (worldHUD != null) worldHUD.SetVisible(false);
        base.Die();
    }

    protected override void DestroyOrDespawn()
    {
        // Tuyệt đối không Destroy(gameObject) của Player để có thể hồi sinh khi bấm Retry hoặc chơi lại màn mới.
    }
}