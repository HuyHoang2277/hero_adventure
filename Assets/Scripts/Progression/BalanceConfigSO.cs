using UnityEngine;

/// <summary>
/// Asset tập trung toàn bộ hệ số cân bằng chiến đấu, cơ chế chiến thuật & Endless Mode.
/// Hỗ trợ xuất/nạp JSON để tích hợp trực tiếp với Unity Remote Config (UGS LiveOps).
/// </summary>
[CreateAssetMenu(fileName = "BalanceConfig", menuName = "Game Data/Balance Config")]
public class BalanceConfigSO : ScriptableObject
{
    [Header("Match & Cascade Multipliers")]
    public float multiplierPerGem = 0.25f;
    public float extraBlastGemFactor = 0.35f;
    public float comboBonusPerMatch = 0.10f;
    public float maxComboMultiplier = 1.45f;
    public float cascadeFalloffStep2 = 0.65f;
    public float cascadeFalloffStep3 = 0.45f;
    public float cascadeFalloffStep4Plus = 0.30f;

    [Header("Defense & Buff Rules")]
    public float shieldTurnDecayRate = 0.30f;
    public float waveBuffDecayRate = 0.50f;
    [Tooltip("Hệ số Gem Mastery áp dụng lên phần % MaxHP của ngọc Máu/Khiên (0.5 = chống lạm phát hồi/giáp late-game).")]
    public float gemMaxHpScaleWeight = 0.50f;
    public float critOverflowToDamageBonus = 0.35f;
    public float dodgeOverflowToShieldPercent = 0.05f;

    [Header("Tactical Combat & Shield Break")]
    public float overkillCleaveRatio = 0.50f;
    public float supportStrikeDamageMultiplier = 0.50f;
    public float enemyBasicAttackFallbackMultiplier = 0.65f;
    public int baseSupportCooldown = 2;
    public float shieldBreakBonusDamageRatio = 0.25f;
    public float shieldBreakWeakenRatio = 0.25f;

    [Header("Mana & Skill Stances (Aegis / Whirlwind)")]
    public float critGemBonusCritDamage = 8f;
    public float playerSkillDamageMultiplier = 2.20f;
    public float playerSkillShieldPercent = 0.15f;
    public float whirlwindDamageMultiplier = 1.25f;
    public float whirlwindShieldPercent = 0.08f;
    public float enemySkillDamageMultiplier = 1.55f;
    public float bossSkillDamageMultiplier = 1.75f;
    public float bossSkillShieldPercent = 0.15f;
    public float bossMinionManaShareRatio = 0.40f;

    [Header("Boss Board Hazards (Locked Tiles)")]
    public int bossLockTileCount = 2;
    public int bossLockDurationTurns = 2;

    [Header("Endless Scaling & Armor Sunder")]
    public float endlessHpIncrementPerRound = 0.18f;
    public float endlessDamageIncrementPerRound = 0.13f;
    public float endlessShieldIncrementPerRound = 0.12f;
    public int endlessSunderStartRound = 11;
    public float endlessSunderPerRound = 0.025f;
    public float endlessSunderMaxRatio = 0.40f;

    public string ToRemoteConfigJson()
    {
        return JsonUtility.ToJson(this, true);
    }

    public bool ApplyRemoteConfigJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            JsonUtility.FromJsonOverwrite(json, this);
            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[BalanceConfigSO] Không thể parse JSON Remote Config: {ex.Message}");
            return false;
        }
    }
}
