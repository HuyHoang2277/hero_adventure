using UnityEngine;

public enum BossSkillArchetype
{
    StoneLock = 0,         // Ch.1 Golem: Shield + Lock 2 tiles + 1.75x DMG
    SandstormDrain = 1,    // Ch.2 Desert Boss: Drain 35 MP + Weaken 25% (2T) + Lock 2 tiles + 1.80x DMG
    DragonInferno = 2,     // Ch.3 Crimson Dragon: 20% Shield Pierce + Lock 3 tiles + 1.90x DMG
    DemonKingDominion = 3  // Ch.4 Demon King: Shield + Drain 30 MP + Lock 3 tiles + 25% Shield Pierce + 2.00x DMG
}

[CreateAssetMenu(fileName = "NewCharacterInfo", menuName = "ScriptableObjects/CharacterInfo")]
public class CharacterInfoSO : ScriptableObject
{
    [Header("Identity & Boss Archetype")]
    public string displayName;
    public BossSkillArchetype bossSkillType = BossSkillArchetype.StoneLock;

    [Header("Health & Defense")]
    public float maxHealth = 100f;
    public float baseShield = 10f;
    public float baseBlockRate = 5f;

    [Header("Offense")]
    public float baseDamage = 10f;
    public float baseCritRate = 5f;
    public float baseCritDamage = 50f;

    [Header("Other Attribute")]
    public RuntimeAnimatorController characterAnim;
    public Sprite defaultCharacterSprite;

    [Header("Visual Tuning (Optional)")]
    public Sprite portraitSprite;
    public Color spriteTint = Color.white;
    public float visualScaleMultiplier = 1f;
    public bool needsRuntimeShadow = false;
    public Vector2 shadowLocalOffset = new Vector2(0f, -0.37f);
    public Vector2 shadowLocalScale = new Vector2(0.76f, 0.24f);
}