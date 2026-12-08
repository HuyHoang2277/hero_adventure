using System.Collections.Generic;
using UnityEngine;

public enum EquipmentSlotType
{
    Weapon = 0,
    Armor = 1,
    Helmet = 2,
    Boots = 3,
    Ring = 4,
    Amulet = 5
}

public enum EquipmentSetType
{
    IronKnight = 0,
    FrostVanguard = 1,
    RoyalPaladin = 2,
    CrimsonDragon = 3
}

public enum ItemRarity
{
    Common = 0,
    Rare = 1,
    Epic = 2,
    Legendary = 3 // S-Tier độc quyền Rương Kim Cương
}

public enum ShopOfferSection
{
    Coin = 0,
    Diamond = 1,
    Other = 2
}

public enum BagCleanFilter
{
    CommonOnly = 0,
    CommonAndRare = 1,
    NonLegendaryLv1 = 2,
    WeakerAndDuplicates = 3
}

public enum ShopRewardType
{
    Gold,
    Exp,
    SpecificEquipment,
    GoldChestSingle,     // Rương Vàng x1 (pool đánh ải, 0% S-Tier)
    GoldChestTriple,     // Rương Vàng x3 (giữ tương thích ngược)
    GoldChestFive,       // Rương Vàng x5 (-10% giá, đồng bộ với Dragon Chest x5)
    DiamondChestSingle,  // Rương Kim Cương x1 (có S-Tier + Pity 10)
    DiamondChestFive     // Rương Kim Cương x5 (có S-Tier + Pity 10)
}

public struct TalentDefinition
{
    public int Index;
    public string Title;
    public string ShortDesc;
    public int MaxLevel;
    public int BaseGoldCost;
    public int GoldCostStep;
    public Color AccentColor;
}

public struct EquipmentDefinition
{
    public int Id;
    public string Name;
    public string ShortTag;
    public EquipmentSlotType Slot;
    public EquipmentSetType SetType;
    public ItemRarity Rarity;
    public bool IsDiamondGachaExclusive;
    public float MaxHealth;
    public float Shield;
    public float Damage;
    public float CritRate;
    public float CritDamage;
    public float Dodge;
    public float StartBattleShield;
    public float Match4BonusHeal;
    public float StartBattleMana;
    public float ShieldDecayReduction;
    public int Match4DelaySupportTurns;
    public float ManaGainBonusPercent;
    public float ExtraBlastBonusFactor;
    public float OverkillCleaveBonusRatio;
}

public struct RewardMilestoneDefinition
{
    public int Index;
    public string Title;
    public string ConditionText;
    public bool IsEndlessMilestone;
    public int TargetValue;
    public int GoldReward;
    public int DiamondReward;
    public int BonusEquipmentId; // -1 nếu không tặng trang bị (chỉ dùng đồ Farmable, không tặng S-Tier)
}

public struct ShopOfferDefinition
{
    public ShopOfferSection Section;
    public int SlotIndex;
    public string Label;
    public string AmountLabel;
    public int Price;
    public bool UsesDiamond;
    public ShopRewardType RewardType;
    public int RewardParam;
}

public struct BattleEquipmentDropResult
{
    public bool Dropped;
    public int ItemId;
    public int InstanceUid;
    public bool AutoSalvagedBagFull;
    public int SalvageGold;
}

public struct PlayerMetaBonuses
{
    public float MaxHealth;
    public float Shield;
    public float Damage;
    public float CritRate;
    public float CritDamage;
    public float Dodge;
    public float GemPowerBonusPercent;
    public float StartBattleShield;
    public float Match4BonusHeal;
    public float StartBattleMana;
    public float ShieldDecayReduction;
    public int Match4DelaySupportTurns;
    public float ManaGainBonusPercent;
    public float ExtraBlastBonusFactor;
    public float OverkillCleaveBonusRatio;
}

public struct PlayerTotalStatsPreview
{
    public int PlayerLevel;
    public float MaxHealth;
    public float Shield;
    public float Damage;
    public float CritRate;
    public float CritDamage;
    public float Dodge;
    public float GemPowerBonusPercent;
    public float Match4BonusHeal;
    public float StartBattleMana;
}

/// <summary>
/// Trung tâm dữ liệu & kinh tế Meta-Progression:
/// - 4 bộ trang bị (24 món): 3 bộ đánh ải/rương vàng (Iron -> Frost -> Paladin) + 1 bộ S-Tier ĐỘC QUYỀN Rương Kim Cương (Crimson Dragon).
/// - Túi đồ 24 ô rời (không cộng dồn bản sao), Ghép 3->1 có tỉ lệ xịt (70% / 55%), Bán lấy Gold giá thấp, Pity 10 cho Rương Kim Cương,
///   và rơi đồ ngẫu nhiên theo ải (không đảm bảo 100%, 0% S-Tier).
/// </summary>
public static class MetaProgressionSystem
{
    public const int MAX_TALENT_LEVEL = 10;
    public const int MAX_EQUIPMENT_LEVEL = 5;
    public const int DIAMOND_CHEST_PITY_MAX = 10;
    public const bool ENABLE_CHAPTER_UPGRADE_CAP = true;
    public const int TOTAL_CAMPAIGN_LEVELS = 20;
    public const int TOTAL_CAMPAIGN_STARS = 60;

    public const float FUSE_COMMON_TO_RARE_CHANCE = 0.70f;
    public const float FUSE_RARE_TO_EPIC_CHANCE = 0.55f;
    public const int FUSE_COMMON_TO_RARE_COST = 40;
    public const int FUSE_RARE_TO_EPIC_COST = 100;

    public static readonly TalentDefinition[] Talents = new TalentDefinition[]
    {
        new TalentDefinition
        {
            Index = 0,
            Title = "Attack Mastery",
            ShortDesc = "+1.5 DMG & +0.5% Crit / Lv",
            MaxLevel = MAX_TALENT_LEVEL,
            BaseGoldCost = 40,
            GoldCostStep = 35,
            AccentColor = new Color(0.86f, 0.29f, 0.22f, 1f)
        },
        new TalentDefinition
        {
            Index = 1,
            Title = "Vitality & Guard",
            ShortDesc = "+14 HP & +2 Shield / Lv",
            MaxLevel = MAX_TALENT_LEVEL,
            BaseGoldCost = 40,
            GoldCostStep = 35,
            AccentColor = new Color(0.16f, 0.64f, 0.36f, 1f)
        },
        new TalentDefinition
        {
            Index = 2,
            Title = "Gem Mastery",
            ShortDesc = "+5% Gem Power (DMG/HP/Shield) / Lv",
            MaxLevel = MAX_TALENT_LEVEL,
            BaseGoldCost = 50,
            GoldCostStep = 45,
            AccentColor = new Color(0.54f, 0.27f, 0.80f, 1f)
        }
    };

    // Bố cục chuẩn: Id = SetIndex * 6 + SlotIndex (0=WPN, 1=ARM, 2=HLM, 3=BTS, 4=RNG, 5=AML)
    public static readonly EquipmentDefinition[] Equipments = new EquipmentDefinition[]
    {
        // ---- SET 0: IRON KNIGHT (Common — Farmable & Gold Chest) ----
        new EquipmentDefinition { Id = 0,  Name = "Iron Sword",       ShortTag = "WPN", Slot = EquipmentSlotType.Weapon, SetType = EquipmentSetType.IronKnight, Rarity = ItemRarity.Common, Damage = 3.0f, CritRate = 2.0f },
        new EquipmentDefinition { Id = 1,  Name = "Iron Plate",       ShortTag = "ARM", Slot = EquipmentSlotType.Armor,  SetType = EquipmentSetType.IronKnight, Rarity = ItemRarity.Common, MaxHealth = 20f, Shield = 5f },
        new EquipmentDefinition { Id = 2,  Name = "Iron Helm",        ShortTag = "HLM", Slot = EquipmentSlotType.Helmet, SetType = EquipmentSetType.IronKnight, Rarity = ItemRarity.Common, MaxHealth = 15f, Dodge = 2.0f },
        new EquipmentDefinition { Id = 3,  Name = "Iron Greaves",     ShortTag = "BTS", Slot = EquipmentSlotType.Boots,  SetType = EquipmentSetType.IronKnight, Rarity = ItemRarity.Common, MaxHealth = 12f, Dodge = 3.0f },
        new EquipmentDefinition { Id = 4,  Name = "Silver Ring",      ShortTag = "RNG", Slot = EquipmentSlotType.Ring,   SetType = EquipmentSetType.IronKnight, Rarity = ItemRarity.Common, Damage = 2.0f, CritDamage = 6f },
        new EquipmentDefinition { Id = 5,  Name = "Iron Cross",       ShortTag = "AML", Slot = EquipmentSlotType.Amulet, SetType = EquipmentSetType.IronKnight, Rarity = ItemRarity.Common, Shield = 6f, StartBattleShield = 10f },

        // ---- SET 1: FROST VANGUARD (Rare — Farmable, Gold/Diamond Chest & Fuse from Iron) ----
        new EquipmentDefinition { Id = 6,  Name = "Frost Greatsword", ShortTag = "WPN", Slot = EquipmentSlotType.Weapon, SetType = EquipmentSetType.FrostVanguard, Rarity = ItemRarity.Rare, Damage = 5.0f, CritRate = 3.5f, CritDamage = 6f },
        new EquipmentDefinition { Id = 7,  Name = "Frost Mail",       ShortTag = "ARM", Slot = EquipmentSlotType.Armor,  SetType = EquipmentSetType.FrostVanguard, Rarity = ItemRarity.Rare, MaxHealth = 34f, Shield = 9f },
        new EquipmentDefinition { Id = 8,  Name = "Frost Visor",      ShortTag = "HLM", Slot = EquipmentSlotType.Helmet, SetType = EquipmentSetType.FrostVanguard, Rarity = ItemRarity.Rare, MaxHealth = 28f, Shield = 6f, Dodge = 3.5f },
        new EquipmentDefinition { Id = 9,  Name = "Frost Greaves",    ShortTag = "BTS", Slot = EquipmentSlotType.Boots,  SetType = EquipmentSetType.FrostVanguard, Rarity = ItemRarity.Rare, MaxHealth = 24f, CritRate = 2.5f, Dodge = 4.5f },
        new EquipmentDefinition { Id = 10, Name = "Sapphire Ring",    ShortTag = "RNG", Slot = EquipmentSlotType.Ring,   SetType = EquipmentSetType.FrostVanguard, Rarity = ItemRarity.Rare, Damage = 3.5f, CritDamage = 11f },
        new EquipmentDefinition { Id = 11, Name = "Frost Pendant",    ShortTag = "AML", Slot = EquipmentSlotType.Amulet, SetType = EquipmentSetType.FrostVanguard, Rarity = ItemRarity.Rare, Shield = 10f, StartBattleShield = 16f },

        // ---- SET 2: ROYAL PALADIN (Epic — Trần đồ đánh ải/Boss/Endless/Rương Vàng/Fuse từ Frost) ----
        new EquipmentDefinition { Id = 12, Name = "Paladin Blade",    ShortTag = "WPN", Slot = EquipmentSlotType.Weapon, SetType = EquipmentSetType.RoyalPaladin, Rarity = ItemRarity.Epic, Damage = 7.5f, CritRate = 5.0f, CritDamage = 12f },
        new EquipmentDefinition { Id = 13, Name = "Paladin Plate",    ShortTag = "ARM", Slot = EquipmentSlotType.Armor,  SetType = EquipmentSetType.RoyalPaladin, Rarity = ItemRarity.Epic, MaxHealth = 48f, Shield = 14f },
        new EquipmentDefinition { Id = 14, Name = "Paladin Crown",    ShortTag = "HLM", Slot = EquipmentSlotType.Helmet, SetType = EquipmentSetType.RoyalPaladin, Rarity = ItemRarity.Epic, MaxHealth = 40f, Shield = 10f, Dodge = 5.0f },
        new EquipmentDefinition { Id = 15, Name = "Paladin Greaves",  ShortTag = "BTS", Slot = EquipmentSlotType.Boots,  SetType = EquipmentSetType.RoyalPaladin, Rarity = ItemRarity.Epic, MaxHealth = 34f, CritRate = 4.0f, Dodge = 6.0f },
        new EquipmentDefinition { Id = 16, Name = "Royal Ring",       ShortTag = "RNG", Slot = EquipmentSlotType.Ring,   SetType = EquipmentSetType.RoyalPaladin, Rarity = ItemRarity.Epic, Damage = 5.5f, CritDamage = 16f, Match4BonusHeal = 5f },
        new EquipmentDefinition { Id = 17, Name = "Star Amulet",      ShortTag = "AML", Slot = EquipmentSlotType.Amulet, SetType = EquipmentSetType.RoyalPaladin, Rarity = ItemRarity.Epic, MaxHealth = 22f, Shield = 15f, StartBattleShield = 24f },

        // ---- SET 3: CRIMSON DRAGON (S-Tier Legendary — ĐỘC QUYỀN RƯƠNG KIM CƯƠNG, KHÔNG RƠI Ở ẢI, KHÔNG GHÉP LÊN ĐƯỢC) ----
        // Cân bằng lại chỉ số phẳng (~15%) để tránh 1-hit đè bẹp chiến thuật khi quay trúng sớm, bù bằng Set Bonus nổ bàn cờ 6 món.
        new EquipmentDefinition { Id = 18, Name = "Dragonflame Sword", ShortTag = "S-WPN", Slot = EquipmentSlotType.Weapon, SetType = EquipmentSetType.CrimsonDragon, Rarity = ItemRarity.Legendary, IsDiamondGachaExclusive = true, Damage = 9.5f, CritRate = 6.5f, CritDamage = 16f },
        new EquipmentDefinition { Id = 19, Name = "Dragonlord Armor",  ShortTag = "S-ARM", Slot = EquipmentSlotType.Armor,  SetType = EquipmentSetType.CrimsonDragon, Rarity = ItemRarity.Legendary, IsDiamondGachaExclusive = true, MaxHealth = 60f, Shield = 17f, StartBattleShield = 15f },
        new EquipmentDefinition { Id = 20, Name = "Dragon Warhelm",    ShortTag = "S-HLM", Slot = EquipmentSlotType.Helmet, SetType = EquipmentSetType.CrimsonDragon, Rarity = ItemRarity.Legendary, IsDiamondGachaExclusive = true, MaxHealth = 50f, Shield = 12f, Dodge = 6.0f, StartBattleMana = 15f },
        new EquipmentDefinition { Id = 21, Name = "Dragonflame Boots", ShortTag = "S-BTS", Slot = EquipmentSlotType.Boots,  SetType = EquipmentSetType.CrimsonDragon, Rarity = ItemRarity.Legendary, IsDiamondGachaExclusive = true, MaxHealth = 42f, CritRate = 5.5f, Dodge = 7.0f },
        new EquipmentDefinition { Id = 22, Name = "Phoenix Ring",      ShortTag = "S-RNG", Slot = EquipmentSlotType.Ring,   SetType = EquipmentSetType.CrimsonDragon, Rarity = ItemRarity.Legendary, IsDiamondGachaExclusive = true, Damage = 7.0f, CritDamage = 20f, Match4BonusHeal = 8f },
        new EquipmentDefinition { Id = 23, Name = "Dragon Heart",      ShortTag = "S-AML", Slot = EquipmentSlotType.Amulet, SetType = EquipmentSetType.CrimsonDragon, Rarity = ItemRarity.Legendary, IsDiamondGachaExclusive = true, MaxHealth = 30f, Shield = 19f, StartBattleShield = 30f, StartBattleMana = 10f }
    };

    public static readonly RewardMilestoneDefinition[] Milestones = new RewardMilestoneDefinition[]
    {
        new RewardMilestoneDefinition { Index = 0,  Title = "First Steps",         ConditionText = "Earn 3 Stars",           IsEndlessMilestone = false, TargetValue = 3,  GoldReward = 60,  DiamondReward = 2,  BonusEquipmentId = -1 },
        new RewardMilestoneDefinition { Index = 1,  Title = "Rising Hero",         ConditionText = "Earn 6 Stars",           IsEndlessMilestone = false, TargetValue = 6,  GoldReward = 110, DiamondReward = 4,  BonusEquipmentId = -1 },
        new RewardMilestoneDefinition { Index = 2,  Title = "Battle Veteran",      ConditionText = "Earn 9 Stars",           IsEndlessMilestone = false, TargetValue = 9,  GoldReward = 180, DiamondReward = 6,  BonusEquipmentId = 8 },  // Frost Visor (Rare)
        new RewardMilestoneDefinition { Index = 3,  Title = "Master Tactician",    ConditionText = "Earn 12 Stars",          IsEndlessMilestone = false, TargetValue = 12, GoldReward = 280, DiamondReward = 10, BonusEquipmentId = -1 },
        new RewardMilestoneDefinition { Index = 4,  Title = "Forest Conqueror",    ConditionText = "Earn 15 Stars",          IsEndlessMilestone = false, TargetValue = 15, GoldReward = 450, DiamondReward = 15, BonusEquipmentId = 12 }, // Paladin Blade (Epic)
        new RewardMilestoneDefinition { Index = 5,  Title = "Endless Survivor",    ConditionText = "Clear Endless Round 3",  IsEndlessMilestone = true,  TargetValue = 3,  GoldReward = 120, DiamondReward = 3,  BonusEquipmentId = -1 },
        new RewardMilestoneDefinition { Index = 6,  Title = "Golem Slayer",        ConditionText = "Clear Endless Round 5",  IsEndlessMilestone = true,  TargetValue = 5,  GoldReward = 250, DiamondReward = 8,  BonusEquipmentId = 11 }, // Frost Pendant (Rare)
        new RewardMilestoneDefinition { Index = 7,  Title = "Legend of the Board", ConditionText = "Clear Endless Round 10", IsEndlessMilestone = true,  TargetValue = 10, GoldReward = 500, DiamondReward = 15, BonusEquipmentId = 13 }, // Paladin Plate (Epic)
        new RewardMilestoneDefinition { Index = 8,  Title = "Abyssal Challenger",  ConditionText = "Clear Endless Round 15", IsEndlessMilestone = true,  TargetValue = 15, GoldReward = 350, DiamondReward = 8,  BonusEquipmentId = 15 }, // Paladin Greaves (Epic)
        new RewardMilestoneDefinition { Index = 9,  Title = "Eternal Champion",    ConditionText = "Clear Endless Round 22", IsEndlessMilestone = true,  TargetValue = 22, GoldReward = 600, DiamondReward = 12, BonusEquipmentId = -1 },
        // Mốc bổ sung cho Chapter 2..4 (giữ nguyên bit index 0..9 để tương thích save cũ)
        new RewardMilestoneDefinition { Index = 10, Title = "Desert Pathfinder",   ConditionText = "Earn 24 Stars",          IsEndlessMilestone = false, TargetValue = 24, GoldReward = 550, DiamondReward = 12, BonusEquipmentId = 14 }, // Paladin Crown (Epic)
        new RewardMilestoneDefinition { Index = 11, Title = "Volcano Challenger",  ConditionText = "Earn 36 Stars",          IsEndlessMilestone = false, TargetValue = 36, GoldReward = 750, DiamondReward = 18, BonusEquipmentId = 17 }, // Star Amulet (Epic)
        new RewardMilestoneDefinition { Index = 12, Title = "Citadel Breaker",     ConditionText = "Earn 48 Stars",          IsEndlessMilestone = false, TargetValue = 48, GoldReward = 950, DiamondReward = 22, BonusEquipmentId = -1 },
        new RewardMilestoneDefinition { Index = 13, Title = "Hero of the Realm",   ConditionText = "Earn 60 Stars",          IsEndlessMilestone = false, TargetValue = 60, GoldReward = 1400, DiamondReward = 35, BonusEquipmentId = -1 }
    };

    // Gói Shop tối giản hiện đại: 2 bệ Rương Gacha (x1 / x5 đồng bộ) + 3 gói Supplies tài nguyên (0% bán lẻ S-Tier)
    public static readonly ShopOfferDefinition[] ShopOffers = new ShopOfferDefinition[]
    {
        // Rương Vàng (Iron Chest — Gold Gacha, 0% S-Tier)
        new ShopOfferDefinition { Section = ShopOfferSection.Coin, SlotIndex = 0, Label = "Iron Chest",    AmountLabel = "x1 Roll", Price = 100, UsesDiamond = false, RewardType = ShopRewardType.GoldChestSingle,    RewardParam = 1 },
        new ShopOfferDefinition { Section = ShopOfferSection.Coin, SlotIndex = 1, Label = "Iron Chest x5", AmountLabel = "x5 (-10%)", Price = 450, UsesDiamond = false, RewardType = ShopRewardType.GoldChestFive,      RewardParam = 5 },

        // Rương Rồng (Dragon Chest — Diamond S-Tier Gacha + Pity 10)
        new ShopOfferDefinition { Section = ShopOfferSection.Diamond, SlotIndex = 0, Label = "Dragon Chest",    AmountLabel = "x1 Roll", Price = 10, UsesDiamond = true, RewardType = ShopRewardType.DiamondChestSingle, RewardParam = 1 },
        new ShopOfferDefinition { Section = ShopOfferSection.Diamond, SlotIndex = 1, Label = "Dragon Chest x5", AmountLabel = "x5 (-10%)", Price = 45, UsesDiamond = true, RewardType = ShopRewardType.DiamondChestFive,   RewardParam = 5 },

        // Supplies tài nguyên gọn nhẹ (3 gói đổi Kim Cương lấy Vàng / EXP khi cần nâng cấp)
        new ShopOfferDefinition { Section = ShopOfferSection.Other, SlotIndex = 0, Label = "Gold Pouch", AmountLabel = "+150 Gold", Price = 3, UsesDiamond = true, RewardType = ShopRewardType.Gold, RewardParam = 150 },
        new ShopOfferDefinition { Section = ShopOfferSection.Other, SlotIndex = 1, Label = "Gold Vault", AmountLabel = "+450 Gold", Price = 8, UsesDiamond = true, RewardType = ShopRewardType.Gold, RewardParam = 450 },
        new ShopOfferDefinition { Section = ShopOfferSection.Other, SlotIndex = 2, Label = "Hero Tome",  AmountLabel = "+150 EXP",  Price = 5, UsesDiamond = true, RewardType = ShopRewardType.Exp,  RewardParam = 150 }
    };

    public static int GetTalentUpgradeCost(int talentIndex, int currentLevel)
    {
        if (talentIndex < 0 || talentIndex >= Talents.Length) return 9999;
        TalentDefinition def = Talents[talentIndex];
        return def.BaseGoldCost + currentLevel * def.GoldCostStep;
    }

    public static int GetEquipmentUpgradeCost(ItemRarity rarity, int currentLevel)
    {
        int lvStep = Mathf.Max(0, currentLevel - 1);
        switch (rarity)
        {
            case ItemRarity.Rare: return 75 + lvStep * 55;
            case ItemRarity.Epic: return 120 + lvStep * 80;
            case ItemRarity.Legendary: return 180 + lvStep * 120;
            default: return 45 + lvStep * 40;
        }
    }

    public static int GetEquipmentSellValue(EquipmentDefinition eq, int currentLevel)
    {
        int lvStep = Mathf.Max(0, currentLevel - 1);
        switch (eq.Rarity)
        {
            case ItemRarity.Rare: return 50 + lvStep * 20;
            case ItemRarity.Epic: return 120 + lvStep * 40;
            case ItemRarity.Legendary: return 250 + lvStep * 80;
            default: return 20 + lvStep * 10;
        }
    }

    public static int GetMaxAllowedEquipmentLevel(SecureGameData data)
    {
        if (!ENABLE_CHAPTER_UPGRADE_CAP || data == null) return MAX_EQUIPMENT_LEVEL;
        int unlockedChapter = data.GetMaxUnlockedChapter(5, 4);
        // Ch.1 -> Lv.2, Ch.2 -> Lv.3, Ch.3 -> Lv.4, Ch.4 -> Lv.5
        return Mathf.Clamp(unlockedChapter + 1, 2, MAX_EQUIPMENT_LEVEL);
    }

    public static int GetRequiredChapterForEquipmentLevel(int targetLevel)
    {
        return Mathf.Clamp(targetLevel - 1, 1, 4);
    }

    public static float GetEquipmentLevelScale(int level)
    {
        if (level <= 0) return 0f;
        return 1f + (level - 1) * 0.20f;
    }

    public static bool CanRarityFuse(ItemRarity rarity)
    {
        return rarity == ItemRarity.Common || rarity == ItemRarity.Rare;
    }

    public static int GetFuseTargetItemId(int sourceItemId)
    {
        if (sourceItemId < 0 || sourceItemId >= Equipments.Length) return -1;
        EquipmentDefinition src = Equipments[sourceItemId];
        if (!CanRarityFuse(src.Rarity)) return -1;
        int targetId = sourceItemId + 6;
        if (targetId >= Equipments.Length || Equipments[targetId].IsDiamondGachaExclusive) return -1;
        return targetId;
    }

    public static int GetFuseGoldCost(ItemRarity sourceRarity)
    {
        if (sourceRarity == ItemRarity.Common) return FUSE_COMMON_TO_RARE_COST;
        if (sourceRarity == ItemRarity.Rare) return FUSE_RARE_TO_EPIC_COST;
        return 0;
    }

    public static float GetFuseSuccessRate(ItemRarity sourceRarity)
    {
        if (sourceRarity == ItemRarity.Common) return FUSE_COMMON_TO_RARE_CHANCE;
        if (sourceRarity == ItemRarity.Rare) return FUSE_RARE_TO_EPIC_CHANCE;
        return 0f;
    }

    public static string GetRarityDisplayName(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Rare: return "Rare";
            case ItemRarity.Epic: return "Epic";
            case ItemRarity.Legendary: return "S-Tier";
            default: return "Common";
        }
    }

    public static string GetSetDisplayName(EquipmentSetType setType)
    {
        switch (setType)
        {
            case EquipmentSetType.FrostVanguard: return "Frost Set";
            case EquipmentSetType.RoyalPaladin: return "Paladin Set";
            case EquipmentSetType.CrimsonDragon: return "Dragon S-Set";
            default: return "Iron Set";
        }
    }

    public static Color GetRarityColor(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Rare: return new Color(0.24f, 0.62f, 0.98f, 1f);
            case ItemRarity.Epic: return new Color(0.72f, 0.34f, 0.94f, 1f);
            case ItemRarity.Legendary: return new Color(1.00f, 0.42f, 0.14f, 1f);
            default: return new Color(0.58f, 0.64f, 0.72f, 1f);
        }
    }

    public static string GetRarityHex(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Rare: return "#60A5FA";
            case ItemRarity.Epic: return "#C084FC";
            case ItemRarity.Legendary: return "#FB923C";
            default: return "#CBD5E1";
        }
    }

    public static string GetSlotShortName(EquipmentSlotType slot)
    {
        switch (slot)
        {
            case EquipmentSlotType.Weapon: return "WPN";
            case EquipmentSlotType.Armor: return "ARM";
            case EquipmentSlotType.Helmet: return "HLM";
            case EquipmentSlotType.Boots: return "BTS";
            case EquipmentSlotType.Ring: return "RNG";
            case EquipmentSlotType.Amulet: return "AML";
            default: return "EQP";
        }
    }

    public static string BuildEquipmentStatSummary(EquipmentDefinition eq, int level)
    {
        float scale = GetEquipmentLevelScale(Mathf.Max(1, level));
        float startShieldScale = 1f + (Mathf.Max(1, level) - 1) * 0.10f;
        List<string> parts = new List<string>();
        if (eq.MaxHealth > 0f) parts.Add($"+{Mathf.RoundToInt(eq.MaxHealth * scale)} HP");
        if (eq.Damage > 0f) parts.Add($"+{(eq.Damage * scale):0.#} DMG");
        if (eq.Shield > 0f) parts.Add($"+{Mathf.RoundToInt(eq.Shield * scale)} SHD");
        if (eq.CritRate > 0f) parts.Add($"+{(eq.CritRate * scale):0.#}% Crit");
        if (eq.CritDamage > 0f) parts.Add($"+{Mathf.RoundToInt(eq.CritDamage * scale)}% CDmg");
        if (eq.Dodge > 0f) parts.Add($"+{(eq.Dodge * scale):0.#}% Dodge");
        if (eq.StartBattleShield > 0f) parts.Add($"Start +{Mathf.RoundToInt(eq.StartBattleShield * startShieldScale)} SHD");
        if (eq.StartBattleMana > 0f) parts.Add($"Start +{Mathf.RoundToInt(eq.StartBattleMana)} MP");
        if (eq.Match4BonusHeal > 0f) parts.Add($"M4 Heal +{Mathf.RoundToInt(eq.Match4BonusHeal * scale)}");
        return string.Join(" | ", parts);
    }

    public static string BuildActiveSetBonusSummary(SecureGameData data)
    {
        if (data == null) return "";
        int[] setCounts = CountEquippedSetPieces(data);
        List<string> active = new List<string>();

        for (int s = 0; s < setCounts.Length; s++)
        {
            if (setCounts[s] < 2) continue;
            EquipmentSetType st = (EquipmentSetType)s;
            string hex = st == EquipmentSetType.CrimsonDragon ? "#FB923C"
                : (st == EquipmentSetType.RoyalPaladin ? "#C084FC"
                : (st == EquipmentSetType.FrostVanguard ? "#60A5FA" : "#CBD5E1"));
            int tier = setCounts[s] >= 6 ? 6 : (setCounts[s] >= 4 ? 4 : 2);
            active.Add($"<color={hex}>{GetSetDisplayName(st)} ({setCounts[s]}/6 · {tier}pc)</color>");
        }

        return active.Count > 0 ? string.Join("  +  ", active) : "No Set Bonus (Equip 2/4/6 matching pieces)";
    }

    public static int[] CountEquippedSetPieces(SecureGameData data)
    {
        int[] counts = new int[4];
        if (data == null) return counts;
        for (int slot = 0; slot < SecureGameData.EQUIPMENT_SLOT_COUNT; slot++)
        {
            int uid = data.GetEquippedInstanceUid(slot);
            if (uid <= 0 || !data.TryGetEquipmentInstance(uid, out EquipmentInstance inst)) continue;
            if (inst.itemId < 0 || inst.itemId >= Equipments.Length) continue;
            int setIdx = (int)Equipments[inst.itemId].SetType;
            if (setIdx >= 0 && setIdx < counts.Length) counts[setIdx]++;
        }
        return counts;
    }

    public static void ApplySetBonuses(int[] setCounts, ref PlayerMetaBonuses bonuses)
    {
        if (setCounts == null || setCounts.Length < 4) return;

        // Iron Knight (Common) — 6pc giảm hao hụt khiên mỗi lượt (-12%: 30% -> 18%)
        if (setCounts[0] >= 2) bonuses.MaxHealth += 15f;
        if (setCounts[0] >= 4) bonuses.Damage += 2.5f;
        if (setCounts[0] >= 6) { bonuses.StartBattleShield += 12f; bonuses.ShieldDecayReduction += 0.12f; }

        // Frost Vanguard (Rare) — 6pc đẩy lùi hồi chiêu Support của quái phụ +1 lượt khi Match-4+
        if (setCounts[1] >= 2) { bonuses.MaxHealth += 25f; bonuses.Shield += 5f; }
        if (setCounts[1] >= 4) { bonuses.Damage += 4.0f; bonuses.CritRate += 3.0f; }
        if (setCounts[1] >= 6) { bonuses.StartBattleMana += 10f; bonuses.GemPowerBonusPercent += 0.05f; bonuses.Match4DelaySupportTurns += 1; }

        // Royal Paladin (Epic) — 6pc tăng +15% Mana từ ngọc Mana để spam AOE/ULT
        if (setCounts[2] >= 2) { bonuses.MaxHealth += 40f; bonuses.Shield += 8f; }
        if (setCounts[2] >= 4) { bonuses.Damage += 6.0f; bonuses.CritRate += 5.0f; }
        if (setCounts[2] >= 6) { bonuses.StartBattleMana += 15f; bonuses.GemPowerBonusPercent += 0.08f; bonuses.ManaGainBonusPercent += 0.15f; }

        // Crimson Dragon (S-Tier Legendary) — 6pc tăng sức mạnh nổ lan Match-4/5+ & Overkill Cleave
        if (setCounts[3] >= 2) { bonuses.MaxHealth += 52f; bonuses.Damage += 5.5f; }
        if (setCounts[3] >= 4) { bonuses.CritRate += 7.0f; bonuses.GemPowerBonusPercent += 0.10f; }
        if (setCounts[3] >= 6) { bonuses.StartBattleMana += 25f; bonuses.Match4BonusHeal += 8f; bonuses.ExtraBlastBonusFactor += 0.12f; bonuses.OverkillCleaveBonusRatio += 0.15f; }
    }

    public static PlayerMetaBonuses CalculatePlayerBonuses(SecureGameData data)
    {
        PlayerMetaBonuses bonuses = new PlayerMetaBonuses();
        if (data == null) return bonuses;

        // 1. Chỉ số nền từ PlayerLevel
        int extraLevels = Mathf.Max(0, data.PlayerLevel - 1);
        bonuses.MaxHealth += extraLevels * 8f;
        bonuses.Damage += extraLevels * 1.2f;
        bonuses.Shield += extraLevels * 2f;

        // 2. Thưởng từ 3 nhánh Talent
        int atkLv = data.GetTalentLevel(0);
        int defLv = data.GetTalentLevel(1);
        int gemLv = data.GetTalentLevel(2);

        bonuses.Damage += atkLv * 1.5f;
        bonuses.CritRate += atkLv * 0.5f;
        bonuses.MaxHealth += defLv * 14f;
        bonuses.Shield += defLv * 2f;
        bonuses.GemPowerBonusPercent += gemLv * 0.05f;

        // 3. Thưởng từ 6 ô trang bị đang mặc (StartBattleMana giữ phẳng, StartBattleShield tăng 10%/Lv)
        int[] setCounts = new int[4];
        for (int slot = 0; slot < SecureGameData.EQUIPMENT_SLOT_COUNT; slot++)
        {
            int uid = data.GetEquippedInstanceUid(slot);
            if (uid <= 0 || !data.TryGetEquipmentInstance(uid, out EquipmentInstance inst)) continue;
            if (inst.itemId < 0 || inst.itemId >= Equipments.Length || inst.level <= 0) continue;

            EquipmentDefinition eq = Equipments[inst.itemId];
            float scale = GetEquipmentLevelScale(inst.level);
            float startShieldScale = 1f + (inst.level - 1) * 0.10f;

            bonuses.MaxHealth += eq.MaxHealth * scale;
            bonuses.Shield += eq.Shield * scale;
            bonuses.Damage += eq.Damage * scale;
            bonuses.CritRate += eq.CritRate * scale;
            bonuses.CritDamage += eq.CritDamage * scale;
            bonuses.Dodge += eq.Dodge * scale;
            bonuses.StartBattleShield += eq.StartBattleShield * startShieldScale;
            bonuses.Match4BonusHeal += eq.Match4BonusHeal * scale;
            bonuses.StartBattleMana += eq.StartBattleMana;

            int setIdx = (int)eq.SetType;
            if (setIdx >= 0 && setIdx < setCounts.Length) setCounts[setIdx]++;
        }

        // 4. Kích hoạt Set Bonus 2 / 4 / 6 món
        ApplySetBonuses(setCounts, ref bonuses);

        return bonuses;
    }

    public static PlayerTotalStatsPreview CalculateTotalPlayerStats(CharacterInfoSO baseStat, SecureGameData data)
    {
        float baseHp = baseStat != null ? baseStat.maxHealth : 150f;
        float baseShd = baseStat != null ? baseStat.baseShield : 10f;
        float baseDmg = baseStat != null ? baseStat.baseDamage : 15f;
        float baseCrit = baseStat != null ? baseStat.baseCritRate : 5f;
        float baseCritDmg = baseStat != null ? baseStat.baseCritDamage : 50f;
        float baseDodge = baseStat != null ? baseStat.baseBlockRate : 5f;

        PlayerMetaBonuses b = CalculatePlayerBonuses(data);
        float totalHp = Mathf.Round((baseHp + b.MaxHealth) * 10f) / 10f;

        return new PlayerTotalStatsPreview
        {
            PlayerLevel = data != null ? data.PlayerLevel : 1,
            MaxHealth = totalHp,
            Shield = Mathf.Round(Mathf.Min(totalHp * 0.5f, baseShd + b.Shield + b.StartBattleShield) * 10f) / 10f,
            Damage = Mathf.Round((baseDmg + b.Damage) * 10f) / 10f,
            CritRate = Mathf.Round(Mathf.Min(60f, baseCrit + b.CritRate) * 10f) / 10f,
            CritDamage = Mathf.Round(Mathf.Min(140f, baseCritDmg + b.CritDamage) * 10f) / 10f,
            Dodge = Mathf.Round(Mathf.Min(35f, baseDodge + b.Dodge) * 10f) / 10f,
            GemPowerBonusPercent = b.GemPowerBonusPercent,
            Match4BonusHeal = b.Match4BonusHeal,
            StartBattleMana = Mathf.Clamp(b.StartBattleMana, 0f, 100f)
        };
    }

    public static bool TryUpgradeTalent(int talentIndex, out string feedback)
    {
        feedback = "";
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null || talentIndex < 0 || talentIndex >= Talents.Length) return false;

        TalentDefinition def = Talents[talentIndex];
        int curLv = data.GetTalentLevel(talentIndex);
        if (curLv >= def.MaxLevel)
        {
            feedback = $"{def.Title} is already MAX!";
            return false;
        }

        int cost = GetTalentUpgradeCost(talentIndex, curLv);
        if (!data.TrySpendGold(cost))
        {
            feedback = $"Need {cost} Gold!";
            return false;
        }

        data.SetTalentLevel(talentIndex, curLv + 1);
        feedback = $"{def.Title} upgraded to Lv.{curLv + 1}!";
        return true;
    }

    public static bool TryToggleEquipInstance(int uid, out string feedback)
    {
        feedback = "";
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null || !data.TryGetEquipmentInstance(uid, out EquipmentInstance inst)) return false;

        EquipmentDefinition eq = Equipments[inst.itemId];
        int slot = (int)eq.Slot;
        int currentlyEquippedUid = data.GetEquippedInstanceUid(slot);

        if (currentlyEquippedUid == uid)
        {
            data.SetEquippedInstanceUid(slot, -1);
            feedback = $"Unequipped {eq.Name}";
        }
        else
        {
            data.SetEquippedInstanceUid(slot, uid);
            feedback = $"Equipped {eq.Name} (Lv.{inst.level})!";
        }
        return true;
    }

    public static bool TryUpgradeEquipmentInstance(int uid, out string feedback)
    {
        feedback = "";
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null || !data.TryGetEquipmentInstance(uid, out EquipmentInstance inst)) return false;

        EquipmentDefinition eq = Equipments[inst.itemId];
        if (inst.level >= MAX_EQUIPMENT_LEVEL)
        {
            feedback = $"{eq.Name} is MAX Lv.{MAX_EQUIPMENT_LEVEL}!";
            return false;
        }

        int chapterCap = GetMaxAllowedEquipmentLevel(data);
        if (inst.level >= chapterCap)
        {
            int nextCh = GetRequiredChapterForEquipmentLevel(inst.level + 1);
            feedback = $"Upgrade cap Lv.{chapterCap}! Unlock Chapter {nextCh} to raise cap.";
            return false;
        }

        int cost = GetEquipmentUpgradeCost(eq.Rarity, inst.level);
        if (!data.TrySpendGold(cost))
        {
            feedback = $"Need {cost} Gold to upgrade!";
            return false;
        }

        data.SetEquipmentInstanceLevel(uid, inst.level + 1);
        feedback = $"{eq.Name} -> Lv.{inst.level + 1}!";
        return true;
    }

    public static bool TrySellEquipmentInstance(int uid, out int goldEarned, out string feedback)
    {
        return TrySellEquipmentInstance(DataManager.Instance?.GameData, uid, out goldEarned, out feedback);
    }

    public static bool TrySellEquipmentInstance(SecureGameData data, int uid, out int goldEarned, out string feedback, bool persist = true)
    {
        goldEarned = 0;
        feedback = "";
        if (data == null || !data.TryGetEquipmentInstance(uid, out EquipmentInstance inst)) return false;

        if (data.IsInstanceEquipped(uid))
        {
            feedback = "Unequip item before selling!";
            return false;
        }

        EquipmentDefinition eq = Equipments[inst.itemId];
        goldEarned = GetEquipmentSellValue(eq, inst.level);

        if (!data.RemoveEquipmentInstance(uid, saveAndNotify: false)) return false;
        data.AddResources(goldEarned, 0, 0);
        if (persist)
        {
            data.Save();
            ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
        }

        feedback = $"Sold {eq.Name} for +{goldEarned} G!";
        return true;
    }

    /// <summary>
    /// Kiểm tra một món trong túi có đủ điều kiện dọn nhanh theo bộ lọc hay không.
    /// Tuyệt đối bảo vệ: món đang mặc và mọi món đã cường hóa (Lv.2+).
    /// </summary>
    public static bool MatchesQuickCleanFilter(SecureGameData data, EquipmentInstance inst, BagCleanFilter filter)
    {
        if (data == null || inst.uid <= 0 || inst.itemId < 0 || inst.itemId >= Equipments.Length) return false;
        if (data.IsInstanceEquipped(inst.uid)) return false;
        if (inst.level > 1) return false;

        EquipmentDefinition eq = Equipments[inst.itemId];
        switch (filter)
        {
            case BagCleanFilter.CommonOnly:
                return eq.Rarity == ItemRarity.Common;

            case BagCleanFilter.CommonAndRare:
                return eq.Rarity == ItemRarity.Common || eq.Rarity == ItemRarity.Rare;

            case BagCleanFilter.NonLegendaryLv1:
                return !eq.IsDiamondGachaExclusive && eq.Rarity != ItemRarity.Legendary;

            case BagCleanFilter.WeakerAndDuplicates:
            {
                int slot = (int)eq.Slot;
                int eqUid = data.GetEquippedInstanceUid(slot);
                if (eqUid <= 0 || !data.TryGetEquipmentInstance(eqUid, out EquipmentInstance worn)) return false;
                if (worn.itemId < 0 || worn.itemId >= Equipments.Length) return false;

                EquipmentDefinition wornDef = Equipments[worn.itemId];
                // Trùng đúng món đang đeo (cấp đang đeo >= cấp món này, gồm cả bản sao S-Tier Lv.1 thừa)
                if (worn.itemId == inst.itemId && worn.level >= inst.level) return true;
                // Bậc hiếm thấp hơn hẳn món đang đeo ở cùng ô (bảo vệ S-Tier nếu ô đang đeo chỉ là Epic/Rare)
                if ((int)eq.Rarity < (int)wornDef.Rarity) return true;
                return false;
            }

            default:
                return false;
        }
    }

    public static void PreviewQuickClean(SecureGameData data, BagCleanFilter filter, out int itemCount, out int totalGold)
    {
        itemCount = 0;
        totalGold = 0;
        if (data == null) return;

        IReadOnlyList<EquipmentInstance> bag = data.InventoryItems;
        for (int i = 0; i < bag.Count; i++)
        {
            EquipmentInstance inst = bag[i];
            if (!MatchesQuickCleanFilter(data, inst, filter)) continue;
            itemCount++;
            totalGold += GetEquipmentSellValue(Equipments[inst.itemId], inst.level);
        }
    }

    public static bool TryQuickCleanBag(BagCleanFilter filter, out int soldCount, out int totalGold, out string feedback)
    {
        return TryQuickCleanBag(DataManager.Instance?.GameData, filter, out soldCount, out totalGold, out feedback, persist: true);
    }

    public static bool TryQuickCleanBag(
        SecureGameData data,
        BagCleanFilter filter,
        out int soldCount,
        out int totalGold,
        out string feedback,
        bool persist = true)
    {
        soldCount = 0;
        totalGold = 0;
        feedback = "";
        if (data == null) return false;

        List<int> uidsToSell = new List<int>();
        IReadOnlyList<EquipmentInstance> bag = data.InventoryItems;
        for (int i = 0; i < bag.Count; i++)
        {
            EquipmentInstance inst = bag[i];
            if (!MatchesQuickCleanFilter(data, inst, filter)) continue;
            uidsToSell.Add(inst.uid);
            totalGold += GetEquipmentSellValue(Equipments[inst.itemId], inst.level);
        }

        if (uidsToSell.Count == 0)
        {
            feedback = "No matching Lv.1 items to clean!";
            return false;
        }

        for (int i = 0; i < uidsToSell.Count; i++)
        {
            if (data.RemoveEquipmentInstance(uidsToSell[i], saveAndNotify: false))
            {
                soldCount++;
            }
        }

        if (soldCount <= 0)
        {
            totalGold = 0;
            feedback = "Nothing cleaned.";
            return false;
        }

        data.AddResources(totalGold, 0, 0);
        if (persist)
        {
            data.Save();
            ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
        }

        feedback = $"Cleaned {soldCount} item(s) for +{totalGold} G!";
        return true;
    }

    /// <summary>
    /// Kiểm tra món trang bị đang chọn có đủ 2 món nguyên liệu phụ cùng loại (chưa mặc) để thực hiện Ghép 3->1 hay không.
    /// </summary>
    public static int CountAvailableFuseFodder(SecureGameData data, int primaryUid)
    {
        if (data == null || !data.TryGetEquipmentInstance(primaryUid, out EquipmentInstance primary)) return 0;
        int fodder = 0;
        IReadOnlyList<EquipmentInstance> bag = data.InventoryItems;
        for (int i = 0; i < bag.Count; i++)
        {
            if (bag[i].uid == primaryUid) continue;
            if (bag[i].itemId != primary.itemId) continue;
            if (data.IsInstanceEquipped(bag[i].uid)) continue;
            fodder++;
        }
        return fodder;
    }

    public static bool TryFuseEquipmentInstance(int primaryUid, out bool fuseSucceeded, out int resultUid, out string feedback)
    {
        return TryFuseEquipmentInstance(
            DataManager.Instance?.GameData,
            primaryUid,
            () => Random.value,
            out fuseSucceeded,
            out resultUid,
            out feedback,
            persist: true);
    }

    /// <summary>
    /// Ghép 3 món rời cùng loại lên 1 món bậc kế tiếp (Common->Rare: 70% / 40G; Rare->Epic: 55% / 100G).
    /// KHÔNG cho phép ghép từ Epic lên S-Tier Legendary (độc quyền Rương Kim Cương).
    /// Khi XỊT: mất phí Gold + vỡ 2 món nguyên liệu phụ, giữ lại 1 món gốc để tránh kẹt slot đang mặc.
    /// </summary>
    public static bool TryFuseEquipmentInstance(
        SecureGameData data,
        int primaryUid,
        System.Func<float> roll01,
        out bool fuseSucceeded,
        out int resultUid,
        out string feedback,
        bool persist = true)
    {
        fuseSucceeded = false;
        resultUid = primaryUid;
        feedback = "";

        if (data == null || !data.TryGetEquipmentInstance(primaryUid, out EquipmentInstance primary)) return false;
        EquipmentDefinition srcDef = Equipments[primary.itemId];

        if (srcDef.IsDiamondGachaExclusive || srcDef.Rarity == ItemRarity.Legendary)
        {
            feedback = "S-Tier Dragon gear cannot be fused!";
            return false;
        }

        int targetItemId = GetFuseTargetItemId(primary.itemId);
        if (targetItemId < 0)
        {
            feedback = "Epic is max fuse tier! Pull Dragon Chest for S-Tier.";
            return false;
        }

        // Tìm 2 bản sao phụ cùng itemId (ưu tiên cấp thấp nhất, không đụng món đang mặc)
        List<EquipmentInstance> fodderCandidates = new List<EquipmentInstance>();
        IReadOnlyList<EquipmentInstance> bag = data.InventoryItems;
        for (int i = 0; i < bag.Count; i++)
        {
            if (bag[i].uid == primaryUid) continue;
            if (bag[i].itemId != primary.itemId) continue;
            if (data.IsInstanceEquipped(bag[i].uid)) continue;
            fodderCandidates.Add(bag[i]);
        }

        if (fodderCandidates.Count < 2)
        {
            feedback = $"Need 3x {srcDef.Name} ({fodderCandidates.Count + 1}/3) to fuse!";
            return false;
        }

        int goldCost = GetFuseGoldCost(srcDef.Rarity);
        if (data.Gold < goldCost)
        {
            feedback = $"Need {goldCost} Gold to forge!";
            return false;
        }

        if (persist)
        {
            if (!data.TrySpendGold(goldCost))
            {
                feedback = $"Need {goldCost} Gold to forge!";
                return false;
            }
        }
        else
        {
            data.Gold -= goldCost;
        }

        fodderCandidates.Sort((a, b) => a.level.CompareTo(b.level));
        int fodderUid1 = fodderCandidates[0].uid;
        int fodderUid2 = fodderCandidates[1].uid;

        // Luôn tiêu hủy 2 món phụ trước (dù thành công hay xịt đều bay phôi!)
        data.RemoveEquipmentInstance(fodderUid1, saveAndNotify: false);
        data.RemoveEquipmentInstance(fodderUid2, saveAndNotify: false);

        float successRate = GetFuseSuccessRate(srcDef.Rarity);
        float rolled = roll01 != null ? roll01() : Random.value;

        if (rolled < successRate)
        {
            bool wasEquipped = data.IsInstanceEquipped(primaryUid);
            int slot = (int)srcDef.Slot;

            data.RemoveEquipmentInstance(primaryUid, saveAndNotify: false);
            int forgedUid = data.AddEquipmentInstance(targetItemId, 1, saveAndNotify: false);
            if (wasEquipped && forgedUid > 0)
            {
                data.SetEquippedInstanceUid(slot, forgedUid, saveAndNotify: false);
            }

            fuseSucceeded = true;
            resultUid = forgedUid;
            feedback = $"FORGE SUCCESS! Created {Equipments[targetItemId].Name}!";
        }
        else
        {
            fuseSucceeded = false;
            resultUid = primaryUid;
            feedback = $"FORGE FAILED! Lost {goldCost}G & 2x {srcDef.Name}!";
        }

        if (persist)
        {
            data.Save();
            ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
        }
        return true;
    }

    public static bool TryPurchaseShopOffer(ShopOfferDefinition offer, out string feedback)
    {
        return TryPurchaseShopOffer(offer, out feedback, out _);
    }

    public static bool TryPurchaseShopOffer(ShopOfferDefinition offer, out string feedback, out List<int> pulledItemIds)
    {
        return TryPurchaseShopOffer(
            DataManager.Instance?.GameData,
            offer,
            () => Random.value,
            (min, max) => Random.Range(min, max),
            out feedback,
            out pulledItemIds,
            persist: true);
    }

    public static bool TryPurchaseShopOffer(
        SecureGameData data,
        ShopOfferDefinition offer,
        System.Func<float> roll01,
        System.Func<int, int, int> rollRange,
        out string feedback,
        out List<int> pulledItemIds,
        bool persist = true)
    {
        feedback = "";
        pulledItemIds = null;
        if (data == null) return false;

        int requiredBagSlots = GetOfferRequiredBagSlots(offer.RewardType);
        if (requiredBagSlots > 0 && data.FreeBagSlots < requiredBagSlots)
        {
            feedback = $"Bag Full ({data.BagCount}/{SecureGameData.MAX_BAG_CAPACITY})! Need {requiredBagSlots} free slot(s).";
            return false;
        }

        if (offer.UsesDiamond)
        {
            if (data.Diamond < offer.Price)
            {
                feedback = $"Need {offer.Price} Diamonds!";
                return false;
            }
            if (persist) data.TrySpendDiamond(offer.Price);
            else data.Diamond -= offer.Price;
        }
        else
        {
            if (data.Gold < offer.Price)
            {
                feedback = $"Need {offer.Price} Gold!";
                return false;
            }
            if (persist) data.TrySpendGold(offer.Price);
            else data.Gold -= offer.Price;
        }

        switch (offer.RewardType)
        {
            case ShopRewardType.Gold:
                data.AddResources(offer.RewardParam, 0, 0);
                if (persist) data.Save();
                feedback = $"Received +{offer.RewardParam} Gold!";
                break;

            case ShopRewardType.Exp:
                data.AddResources(0, 0, offer.RewardParam);
                if (persist) data.Save();
                feedback = $"Received +{offer.RewardParam} EXP!";
                break;

            case ShopRewardType.SpecificEquipment:
            {
                int itemId = Mathf.Clamp(offer.RewardParam, 0, Equipments.Length - 1);
                data.AddEquipmentInstance(itemId, 1, saveAndNotify: false);
                pulledItemIds = new List<int> { itemId };
                if (persist)
                {
                    data.Save();
                    ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
                }
                feedback = $"Bought {Equipments[itemId].Name}!";
                break;
            }

            case ShopRewardType.GoldChestSingle:
            case ShopRewardType.GoldChestTriple:
            case ShopRewardType.GoldChestFive:
            {
                int rolls = offer.RewardType == ShopRewardType.GoldChestFive ? 5
                    : (offer.RewardType == ShopRewardType.GoldChestTriple ? 3 : 1);
                pulledItemIds = new List<int>(rolls);
                for (int i = 0; i < rolls; i++)
                {
                    int rolledId = RollGoldChestItem(roll01, rollRange);
                    data.AddEquipmentInstance(rolledId, 1, saveAndNotify: false);
                    pulledItemIds.Add(rolledId);
                }
                if (persist)
                {
                    data.Save();
                    ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
                }
                feedback = rolls == 1
                    ? $"Iron Chest: {Equipments[pulledItemIds[0]].Name}!"
                    : $"Iron Chest x{rolls}: Got {rolls} items!";
                break;
            }

            case ShopRewardType.DiamondChestSingle:
            case ShopRewardType.DiamondChestFive:
            {
                int rolls = offer.RewardType == ShopRewardType.DiamondChestFive ? 5 : 1;
                pulledItemIds = new List<int>(rolls);
                int sTierHits = 0;
                for (int i = 0; i < rolls; i++)
                {
                    int rolledId = RollDiamondChestItem(data, roll01, rollRange);
                    if (Equipments[rolledId].Rarity == ItemRarity.Legendary) sTierHits++;
                    data.AddEquipmentInstance(rolledId, 1, saveAndNotify: false);
                    pulledItemIds.Add(rolledId);
                }
                if (persist)
                {
                    data.Save();
                    ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
                }
                feedback = sTierHits > 0
                    ? $"JACKPOT! Pulled {sTierHits}x S-Tier Dragon Gear!"
                    : (rolls == 1
                        ? $"Dragon Chest: {Equipments[pulledItemIds[0]].Name} (Pity {data.DiamondChestPity}/{DIAMOND_CHEST_PITY_MAX})"
                        : $"Dragon Chest x5! (Pity {data.DiamondChestPity}/{DIAMOND_CHEST_PITY_MAX})");
                break;
            }
        }

        return true;
    }

    public static int GetOfferRequiredBagSlots(ShopRewardType type)
    {
        switch (type)
        {
            case ShopRewardType.SpecificEquipment: return 1;
            case ShopRewardType.GoldChestSingle: return 1;
            case ShopRewardType.GoldChestTriple: return 3;
            case ShopRewardType.GoldChestFive: return 5;
            case ShopRewardType.DiamondChestSingle: return 1;
            case ShopRewardType.DiamondChestFive: return 5;
            default: return 0;
        }
    }

    /// <summary>
    /// Rương Vàng: Common 78% / Rare 20% / Epic 2% — TUYỆT ĐỐI 0% S-Tier.
    /// </summary>
    public static int RollGoldChestItem(System.Func<float> roll01, System.Func<int, int, int> rollRange)
    {
        float r = roll01 != null ? roll01() : Random.value;
        ItemRarity targetRarity = r < 0.78f ? ItemRarity.Common : (r < 0.98f ? ItemRarity.Rare : ItemRarity.Epic);
        return PickRandomItemByRarity(targetRarity, allowGachaExclusive: false, rollRange);
    }

    /// <summary>
    /// Rương Kim Cương: Rare 55% / Epic 33% / S-Tier Legendary 12% + Pity 10 lượt chắc chắn nổ S-Tier.
    /// </summary>
    public static int RollDiamondChestItem(SecureGameData data, System.Func<float> roll01, System.Func<int, int, int> rollRange)
    {
        int nextPity = (data != null ? data.DiamondChestPity : 0) + 1;
        bool pityTriggered = nextPity >= DIAMOND_CHEST_PITY_MAX;
        float r = roll01 != null ? roll01() : Random.value;

        ItemRarity targetRarity;
        if (pityTriggered || r < 0.12f)
        {
            targetRarity = ItemRarity.Legendary;
            if (data != null) data.DiamondChestPity = 0;
        }
        else if (r < 0.45f) // 0.12..0.45 = 33% Epic
        {
            targetRarity = ItemRarity.Epic;
            if (data != null) data.DiamondChestPity = nextPity;
        }
        else // 55% Rare
        {
            targetRarity = ItemRarity.Rare;
            if (data != null) data.DiamondChestPity = nextPity;
        }

        return PickRandomItemByRarity(targetRarity, allowGachaExclusive: true, rollRange);
    }

    /// <summary>
    /// Rơi trang bị ngẫu nhiên khi thắng Campaign (KHÔNG đảm bảo rơi 100%, 0% S-Tier).
    /// </summary>
    public static BattleEquipmentDropResult TryRollCampaignEquipmentDrop(
        SecureGameData data,
        int levelId,
        bool isBossLevel,
        bool isFirstClear,
        System.Func<float> roll01 = null,
        System.Func<int, int, int> rollRange = null,
        bool persist = true)
    {
        BattleEquipmentDropResult result = default;
        if (data == null) return result;

        int chapter = Mathf.Clamp(((Mathf.Max(1, levelId) - 1) / 5) + 1, 1, 4);
        float dropChance;
        if (isBossLevel) dropChance = isFirstClear ? 0.65f : 0.50f;
        else if (chapter >= 3) dropChance = isFirstClear ? 0.48f : 0.36f;
        else if (chapter == 2 || levelId >= 3) dropChance = isFirstClear ? 0.42f : 0.32f;
        else dropChance = isFirstClear ? 0.35f : 0.28f;

        float rDrop = roll01 != null ? roll01() : Random.value;
        if (rDrop >= dropChance) return result;

        float rTier = roll01 != null ? roll01() : Random.value;
        ItemRarity rarity;
        if (chapter >= 4)
        {
            rarity = isBossLevel
                ? (rTier < 0.70f ? ItemRarity.Epic : ItemRarity.Rare)
                : (rTier < 0.45f ? ItemRarity.Epic : ItemRarity.Rare);
        }
        else if (chapter == 3)
        {
            rarity = isBossLevel
                ? (rTier < 0.55f ? ItemRarity.Epic : ItemRarity.Rare)
                : (rTier < 0.30f ? ItemRarity.Epic : ItemRarity.Rare);
        }
        else if (chapter == 2)
        {
            rarity = isBossLevel
                ? (rTier < 0.38f ? ItemRarity.Epic : ItemRarity.Rare)
                : (rTier < 0.12f ? ItemRarity.Epic : (rTier < 0.78f ? ItemRarity.Rare : ItemRarity.Common));
        }
        else if (isBossLevel)
        {
            rarity = rTier < 0.28f ? ItemRarity.Epic : ItemRarity.Rare;
        }
        else if (levelId >= 3)
        {
            rarity = rTier < 0.45f ? ItemRarity.Rare : ItemRarity.Common;
        }
        else
        {
            rarity = rTier < 0.15f ? ItemRarity.Rare : ItemRarity.Common;
        }

        int itemId = PickRandomItemByRarity(rarity, allowGachaExclusive: false, rollRange);
        return GrantBattleDropIntoBag(data, itemId, persist);
    }

    /// <summary>
    /// Rơi trang bị ngẫu nhiên cho Endless Mode (từ Round >= 2, tối đa 65%, 0% S-Tier).
    /// </summary>
    public static BattleEquipmentDropResult TryRollEndlessEquipmentDrop(
        SecureGameData data,
        int clearedRounds,
        System.Func<float> roll01 = null,
        System.Func<int, int, int> rollRange = null,
        bool persist = true)
    {
        BattleEquipmentDropResult result = default;
        if (data == null || clearedRounds < 2) return result;

        float dropChance = Mathf.Clamp(0.18f + clearedRounds * 0.045f, 0.22f, 0.65f);
        float rDrop = roll01 != null ? roll01() : Random.value;
        if (rDrop >= dropChance) return result;

        float rTier = roll01 != null ? roll01() : Random.value;
        ItemRarity rarity;
        if (clearedRounds >= 10)
        {
            rarity = rTier < 0.55f ? ItemRarity.Epic : ItemRarity.Rare;
        }
        else if (clearedRounds >= 5)
        {
            rarity = rTier < 0.20f ? ItemRarity.Epic : (rTier < 0.75f ? ItemRarity.Rare : ItemRarity.Common);
        }
        else
        {
            rarity = rTier < 0.30f ? ItemRarity.Rare : ItemRarity.Common;
        }

        int itemId = PickRandomItemByRarity(rarity, allowGachaExclusive: false, rollRange);
        return GrantBattleDropIntoBag(data, itemId, persist);
    }

    private static BattleEquipmentDropResult GrantBattleDropIntoBag(SecureGameData data, int itemId, bool persist)
    {
        BattleEquipmentDropResult result = new BattleEquipmentDropResult
        {
            Dropped = true,
            ItemId = itemId
        };

        if (!data.IsBagFull)
        {
            result.InstanceUid = data.AddEquipmentInstance(itemId, 1, saveAndNotify: false);
            result.AutoSalvagedBagFull = false;
        }
        else
        {
            // Túi đầy 24/24: tự thanh lý sang Gold giá thấp để không mất trắng nhưng vẫn tạo áp lực dọn túi
            int salvageGold = GetEquipmentSellValue(Equipments[itemId], 1);
            data.AddResources(salvageGold, 0, 0);
            result.AutoSalvagedBagFull = true;
            result.SalvageGold = salvageGold;
        }

        if (persist)
        {
            data.Save();
            ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
        }
        return result;
    }

    private static int PickRandomItemByRarity(ItemRarity rarity, bool allowGachaExclusive, System.Func<int, int, int> rollRange)
    {
        List<int> pool = new List<int>(6);
        for (int i = 0; i < Equipments.Length; i++)
        {
            if (Equipments[i].Rarity != rarity) continue;
            if (!allowGachaExclusive && Equipments[i].IsDiamondGachaExclusive) continue;
            pool.Add(i);
        }
        if (pool.Count == 0) return 0;
        int idx = rollRange != null ? rollRange(0, pool.Count) : Random.Range(0, pool.Count);
        return pool[Mathf.Clamp(idx, 0, pool.Count - 1)];
    }

    public static int GetMilestoneCurrentProgress(RewardMilestoneDefinition milestone, SecureGameData data)
    {
        if (data == null) return 0;
        return milestone.IsEndlessMilestone ? data.BestEndlessRound : data.GetTotalStars();
    }

    public static bool TryClaimMilestone(int milestoneIndex, out string feedback)
    {
        feedback = "";
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null || milestoneIndex < 0 || milestoneIndex >= Milestones.Length) return false;

        RewardMilestoneDefinition m = Milestones[milestoneIndex];
        if (data.IsRewardClaimed(milestoneIndex))
        {
            feedback = "Already claimed!";
            return false;
        }

        int current = GetMilestoneCurrentProgress(m, data);
        if (current < m.TargetValue)
        {
            feedback = $"Progress: {current}/{m.TargetValue}";
            return false;
        }

        bool grantsEquip = m.BonusEquipmentId >= 0 && m.BonusEquipmentId < Equipments.Length;
        if (grantsEquip && data.IsBagFull)
        {
            feedback = $"Bag Full ({data.BagCount}/{SecureGameData.MAX_BAG_CAPACITY})! Free 1 slot to claim gear.";
            return false;
        }

        data.AddResources(m.GoldReward, m.DiamondReward, 0);
        if (grantsEquip)
        {
            data.AddEquipmentInstance(m.BonusEquipmentId, 1, saveAndNotify: false);
        }
        data.MarkRewardClaimed(milestoneIndex);
        ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);

        feedback = grantsEquip
            ? $"Claimed +{m.GoldReward}G, +{m.DiamondReward}D & {Equipments[m.BonusEquipmentId].Name}!"
            : $"Claimed +{m.GoldReward}G & +{m.DiamondReward}D!";
        return true;
    }

    public static bool HasClaimableMilestone(SecureGameData data)
    {
        if (data == null) return false;
        for (int i = 0; i < Milestones.Length; i++)
        {
            if (data.IsRewardClaimed(i)) continue;
            if (GetMilestoneCurrentProgress(Milestones[i], data) >= Milestones[i].TargetValue)
            {
                return true;
            }
        }
        return false;
    }

    public static bool HasAffordableTalentUpgrade(SecureGameData data)
    {
        if (data == null) return false;
        for (int i = 0; i < Talents.Length; i++)
        {
            int lv = data.GetTalentLevel(i);
            if (lv < Talents[i].MaxLevel && data.Gold >= GetTalentUpgradeCost(i, lv))
            {
                return true;
            }
        }
        return false;
    }

    public static bool HasActionableEquipment(SecureGameData data)
    {
        if (data == null) return false;
        IReadOnlyList<EquipmentInstance> bag = data.InventoryItems;

        // 1. Có ô đang trống mà túi có món cùng loại
        for (int slot = 0; slot < SecureGameData.EQUIPMENT_SLOT_COUNT; slot++)
        {
            if (data.GetEquippedInstanceUid(slot) > 0) continue;
            for (int i = 0; i < bag.Count; i++)
            {
                if ((int)Equipments[bag[i].itemId].Slot == slot) return true;
            }
        }

        // 2. Có món trong túi đủ 3 bản sao giống nhau để ghép + đủ phí Gold
        for (int i = 0; i < bag.Count; i++)
        {
            EquipmentDefinition eq = Equipments[bag[i].itemId];
            if (!CanRarityFuse(eq.Rarity)) continue;
            if (data.Gold >= GetFuseGoldCost(eq.Rarity) && CountAvailableFuseFodder(data, bag[i].uid) >= 2)
            {
                return true;
            }
        }

        // 3. Có món đang mặc nâng được bằng Gold (và chưa chạm trần cường hóa của Chapter hiện tại)
        int chapterCap = GetMaxAllowedEquipmentLevel(data);
        for (int slot = 0; slot < SecureGameData.EQUIPMENT_SLOT_COUNT; slot++)
        {
            int uid = data.GetEquippedInstanceUid(slot);
            if (uid <= 0 || !data.TryGetEquipmentInstance(uid, out EquipmentInstance inst)) continue;
            EquipmentDefinition eq = Equipments[inst.itemId];
            if (inst.level < chapterCap && data.Gold >= GetEquipmentUpgradeCost(eq.Rarity, inst.level))
            {
                return true;
            }
        }

        return false;
    }
}
