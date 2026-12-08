using System;
using System.Collections.Generic;
using UnityEngine;

public enum SimGearPreset
{
    None,
    StarterIronSword,
    Ch1IronSetLv2,
    MidGameFrostRareSet,
    Ch3PaladinEpicLv4,
    FullPaladinEpicMaxed,
    FullDragonSTierMaxed
}

public struct SimConfig
{
    public int PlayerLevel;
    public int AttackTalentLevel;
    public int DefenseTalentLevel;
    public int GemTalentLevel;
    public SimGearPreset GearPreset;
    public int Runs;
    public float MultiplierPerGem;
    public float ExtraBlastGemFactor;
    public float ComboBonusPerMatch;
    public float MaxComboMultiplier;
    public float ShieldTurnDecayRate;
    public float WaveBuffDecayRate;
    public float GemMaxHpScaleWeight;
    public float OverkillCleaveRatio;
    public float SupportStrikeMultiplier;
    public float EnemyBasicFallbackMultiplier;
    public float ShieldBreakBonusDamageRatio;
    public float ShieldBreakWeakenRatio;
    public float CritGemBonusCritDamage;
    public float PlayerSkillDamageMultiplier;
    public float PlayerSkillShieldPercent;
    public float WhirlwindDamageMultiplier;
    public float WhirlwindShieldPercent;
    public float EnemySkillDamageMultiplier;
    public float BossSkillDamageMultiplier;
    public float BossSkillShieldPercent;
    public float BossMinionManaShareRatio;
    public float EndlessHpIncrementPerRound;
    public float EndlessDamageIncrementPerRound;
    public float EndlessShieldIncrementPerRound;
    public int EndlessSunderStartRound;
    public float EndlessSunderPerRound;
    public float EndlessSunderMaxRatio;

    public static SimConfig CreateDefault(BalanceConfigSO so = null)
    {
        return new SimConfig
        {
            PlayerLevel = 1,
            AttackTalentLevel = 0,
            DefenseTalentLevel = 0,
            GemTalentLevel = 0,
            GearPreset = SimGearPreset.None,
            Runs = 500,
            MultiplierPerGem = so != null ? so.multiplierPerGem : 0.25f,
            ExtraBlastGemFactor = so != null ? so.extraBlastGemFactor : 0.35f,
            ComboBonusPerMatch = so != null ? so.comboBonusPerMatch : 0.10f,
            MaxComboMultiplier = so != null ? so.maxComboMultiplier : 1.45f,
            ShieldTurnDecayRate = so != null ? so.shieldTurnDecayRate : 0.30f,
            WaveBuffDecayRate = so != null ? so.waveBuffDecayRate : 0.50f,
            GemMaxHpScaleWeight = so != null ? so.gemMaxHpScaleWeight : 0.50f,
            OverkillCleaveRatio = so != null ? so.overkillCleaveRatio : 0.50f,
            SupportStrikeMultiplier = so != null ? so.supportStrikeDamageMultiplier : 0.50f,
            EnemyBasicFallbackMultiplier = so != null ? so.enemyBasicAttackFallbackMultiplier : 0.65f,
            ShieldBreakBonusDamageRatio = so != null ? so.shieldBreakBonusDamageRatio : 0.25f,
            ShieldBreakWeakenRatio = so != null ? so.shieldBreakWeakenRatio : 0.25f,
            CritGemBonusCritDamage = so != null ? so.critGemBonusCritDamage : 8f,
            PlayerSkillDamageMultiplier = so != null ? so.playerSkillDamageMultiplier : 2.20f,
            PlayerSkillShieldPercent = so != null ? so.playerSkillShieldPercent : 0.15f,
            WhirlwindDamageMultiplier = so != null ? so.whirlwindDamageMultiplier : 1.25f,
            WhirlwindShieldPercent = so != null ? so.whirlwindShieldPercent : 0.08f,
            EnemySkillDamageMultiplier = so != null ? so.enemySkillDamageMultiplier : 1.55f,
            BossSkillDamageMultiplier = so != null ? so.bossSkillDamageMultiplier : 1.75f,
            BossSkillShieldPercent = so != null ? so.bossSkillShieldPercent : 0.15f,
            BossMinionManaShareRatio = so != null ? so.bossMinionManaShareRatio : 0.40f,
            EndlessHpIncrementPerRound = so != null ? so.endlessHpIncrementPerRound : 0.18f,
            EndlessDamageIncrementPerRound = so != null ? so.endlessDamageIncrementPerRound : 0.13f,
            EndlessShieldIncrementPerRound = so != null ? so.endlessShieldIncrementPerRound : 0.12f,
            EndlessSunderStartRound = so != null ? so.endlessSunderStartRound : 11,
            EndlessSunderPerRound = so != null ? so.endlessSunderPerRound : 0.025f,
            EndlessSunderMaxRatio = so != null ? so.endlessSunderMaxRatio : 0.40f
        };
    }
}

public struct LevelSimulationReport
{
    public int ChapterID;
    public int LevelID;
    public bool IsBossLevel;
    public int Runs;
    public float WinRatePercent;
    public float ThreeStarRatePercent;
    public float AvgTurns;
    public float AvgRemainingHpPercent;
    public string Diagnosis;
}

public struct EndlessSimulationReport
{
    public int Runs;
    public float AvgClearedRounds;
    public int MedianClearedRounds;
    public int MaxClearedRounds;
    public float Round5BossClearRatePercent;
    public string Diagnosis;
}

/// <summary>
/// Bộ mô phỏng Monte-Carlo thuần C# dùng đúng công thức chiến đấu của Hero's Adventure
/// để đánh giá Win Rate, TTK (số lượt), tỉ lệ 3 Sao và sức bền Endless trong tích tắc.
/// </summary>
public static class CombatSimulator
{
    private class SimTimedBuff
    {
        public int Type; // 0=CritRate, 1=CritDmg, 2=Dodge
        public float Amount;
        public int RemainingTurns;
    }

    private class SimUnit
    {
        public float MaxHp;
        public float Hp;
        public float Shield;
        public float Mana;
        public bool IsBoss;
        public BossSkillArchetype BossSkillType;
        public float BaseDamage;
        public float BaseCritRate;
        public float BaseCritDamage;
        public float BaseDodge;
        public float CurCritRate;
        public float CurCritDamage;
        public float CurDodge;
        public float GemMultiplier = 1f;
        public float Match4BonusHeal = 0f;
        public float ShieldDecayReduction = 0f;
        public int Match4DelaySupportTurns = 0;
        public float ManaGainBonusPercent = 0f;
        public float ExtraBlastBonusFactor = 0f;
        public float OverkillCleaveBonusRatio = 0f;
        public int SupportCooldown = 2;
        public int MaxSupportCooldown = 2;
        public float LastOverkill = 0f;
        public int WeakenTurns = 0;
        public float WeakenRatio = 0f;
        public bool Phase2Active = false;
        public readonly List<SimTimedBuff> Buffs = new List<SimTimedBuff>();

        public bool IsDead => Hp <= 0f;

        public void RecalculateBuffs()
        {
            float bCrit = 0f, bCdmg = 0f, bDge = 0f;
            for (int i = 0; i < Buffs.Count; i++)
            {
                if (Buffs[i].Type == 0) bCrit += Buffs[i].Amount;
                else if (Buffs[i].Type == 1) bCdmg += Buffs[i].Amount;
                else bDge += Buffs[i].Amount;
            }
            CurCritRate = Math.Min(60f, Math.Min(BaseCritRate + 15f, BaseCritRate + bCrit));
            CurCritDamage = Math.Min(140f, Math.Min(BaseCritDamage + 30f, BaseCritDamage + bCdmg));
            CurDodge = Math.Min(35f, Math.Min(BaseDodge + 12f, BaseDodge + bDge));
        }

        public void TickTurn(float shieldDecay)
        {
            if (WeakenTurns > 0)
            {
                WeakenTurns--;
                if (WeakenTurns <= 0) WeakenRatio = 0f;
            }
            if (Shield > 0f)
            {
                Shield *= (1f - shieldDecay);
                if (Shield < 0.5f) Shield = 0f;
            }
            for (int i = Buffs.Count - 1; i >= 0; i--)
            {
                Buffs[i].RemainingTurns--;
                if (Buffs[i].RemainingTurns <= 0) Buffs.RemoveAt(i);
            }
            RecalculateBuffs();
        }

        public void DecayWaveBuffs(float decayRate)
        {
            float retain = 1f - decayRate;
            for (int i = Buffs.Count - 1; i >= 0; i--)
            {
                Buffs[i].Amount *= retain;
                if (Buffs[i].Amount < 0.3f) Buffs.RemoveAt(i);
            }
            RecalculateBuffs();
        }

        public float AddBuff(int type, float amount, float maxBonus, float hardCap)
        {
            float baseVal = type == 0 ? BaseCritRate : (type == 1 ? BaseCritDamage : BaseDodge);
            float curVal = type == 0 ? CurCritRate : (type == 1 ? CurCritDamage : CurDodge);
            float cap = Math.Min(hardCap, baseVal + maxBonus);
            float room = Math.Max(0f, cap - curVal);
            float applied = Math.Min(amount, room);
            if (applied > 0.01f)
            {
                Buffs.Add(new SimTimedBuff { Type = type, Amount = applied, RemainingTurns = 4 });
                RecalculateBuffs();
            }
            return Math.Max(0f, amount - applied);
        }

        public void Heal(float amount)
        {
            Hp = Math.Min(MaxHp, Hp + amount);
        }

        public void AddShield(float amount)
        {
            Shield = Math.Min(MaxHp * 0.50f, Shield + amount);
        }

        public void AddMana(float amount)
        {
            Mana = Math.Min(100f, Mana + amount);
        }

        public float RollAttackDamage(float multiplier, System.Random rng)
        {
            float dmg = BaseDamage;
            if (Phase2Active) dmg *= 1.15f;
            if (WeakenTurns > 0 && WeakenRatio > 0f) dmg *= (1f - WeakenRatio);
            if ((float)(rng.NextDouble() * 100.0) <= CurCritRate)
            {
                dmg += dmg * (CurCritDamage / 100f);
                // Xả 50% buff CritRate & CritDamage khi nổ chí mạng
                for (int i = Buffs.Count - 1; i >= 0; i--)
                {
                    if (Buffs[i].Type == 0 || Buffs[i].Type == 1)
                    {
                        Buffs[i].Amount *= 0.5f;
                        if (Buffs[i].Amount < 0.3f) Buffs.RemoveAt(i);
                    }
                }
                RecalculateBuffs();
            }
            return dmg * multiplier;
        }

        public void TakeDamage(float rawDamage, System.Random rng, SimUnit attacker = null, float shieldPierce = 0f, float breakBonusRatio = 0.25f, float breakWeakenRatio = 0.25f)
        {
            LastOverkill = 0f;
            if ((float)(rng.NextDouble() * 100.0) <= CurDodge)
            {
                for (int i = Buffs.Count - 1; i >= 0; i--)
                {
                    if (Buffs[i].Type == 2)
                    {
                        Buffs[i].Amount *= 0.5f;
                        if (Buffs[i].Amount < 0.3f) Buffs.RemoveAt(i);
                    }
                }
                RecalculateBuffs();
                return;
            }

            float clampedPierce = Math.Min(0.75f, Math.Max(0f, shieldPierce));
            float pierced = rawDamage * clampedPierce;
            float normal = Math.Max(0f, rawDamage - pierced);

            bool hadShield = Shield >= 5f;
            float dmg = pierced;
            if (Shield > 0f && normal > 0f)
            {
                float absorbed = Math.Min(Shield, normal);
                Shield -= absorbed;
                dmg += (normal - absorbed);
            }
            else
            {
                dmg += normal;
            }

            if (hadShield && Shield <= 0.01f && rawDamage > 0f)
            {
                float refDmg = attacker != null ? attacker.BaseDamage : rawDamage * 0.5f;
                dmg += refDmg * breakBonusRatio;
                WeakenRatio = Math.Max(WeakenRatio, breakWeakenRatio);
                WeakenTurns = Math.Max(WeakenTurns, 1);
            }

            if (dmg > 0f)
            {
                if (dmg > Hp) LastOverkill = dmg - Hp;
                Hp = Math.Max(0f, Hp - dmg);
            }
        }
    }

    public static LevelSimulationReport SimulateLevel(
        CharacterInfoSO playerBaseSO,
        LevelConfig levelConfig,
        List<CharacterInfoSO> fallbackEnemies,
        SimConfig cfg,
        int seed = 1337)
    {
        System.Random rng = new System.Random(seed + (levelConfig != null ? levelConfig.LevelID * 97 : 0));
        int runs = Math.Max(10, cfg.Runs);
        int wins = 0;
        int threeStars = 0;
        int totalTurns = 0;
        float totalWinHpPct = 0f;

        for (int r = 0; r < runs; r++)
        {
            SimUnit player = BuildPlayerUnit(playerBaseSO, cfg);
            int maxWaves = levelConfig != null ? Math.Max(1, levelConfig.MaxWaves) : 3;
            bool wonLevel = true;
            int battleTurns = 0;

            for (int wave = 1; wave <= maxWaves; wave++)
            {
                if (wave > 1) player.DecayWaveBuffs(cfg.WaveBuffDecayRate);

                float hpMult = levelConfig != null
                    ? levelConfig.levelDifficultyMultiplier + (wave - 1) * levelConfig.waveScalingIncrement
                    : 1f;
                float dmgMult = 1f + (hpMult - 1f) * 0.90f;
                float shdMult = 1f + (hpMult - 1f) * 0.85f;

                List<SimUnit> enemies = BuildLevelWaveEnemies(levelConfig, fallbackEnemies, wave, maxWaves, hpMult, dmgMult, shdMult, rng);
                bool waveWon = SimulateWave(player, enemies, cfg, rng, ref battleTurns);
                if (!waveWon)
                {
                    wonLevel = false;
                    break;
                }
            }

            totalTurns += battleTurns;
            if (wonLevel && !player.IsDead)
            {
                wins++;
                float hpPct = (player.Hp / Math.Max(1f, player.MaxHp)) * 100f;
                totalWinHpPct += hpPct;
                float thresh3 = levelConfig != null ? levelConfig.threeStarHPThreshold : 70f;
                if (hpPct + 0.01f >= thresh3) threeStars++;
            }
        }

        float winRate = (wins * 100f) / runs;
        float threeStarRate = (threeStars * 100f) / runs;
        float avgTurns = (float)totalTurns / runs;
        float avgWinHp = wins > 0 ? totalWinHpPct / wins : 0f;

        return new LevelSimulationReport
        {
            ChapterID = levelConfig != null ? Mathf.Max(1, levelConfig.ChapterID) : 1,
            LevelID = levelConfig != null ? levelConfig.LevelID : 0,
            IsBossLevel = levelConfig != null && levelConfig.IsBossLevel,
            Runs = runs,
            WinRatePercent = winRate,
            ThreeStarRatePercent = threeStarRate,
            AvgTurns = avgTurns,
            AvgRemainingHpPercent = avgWinHp,
            Diagnosis = DiagnoseLevel(winRate, threeStarRate, avgTurns)
        };
    }

    public static EndlessSimulationReport SimulateEndless(
        CharacterInfoSO playerBaseSO,
        List<CharacterInfoSO> enemyPool,
        CharacterInfoSO bossSO,
        SimConfig cfg,
        int seed = 4242)
    {
        System.Random rng = new System.Random(seed);
        int runs = Math.Max(10, cfg.Runs);
        List<int> clearedList = new List<int>(runs);
        int boss5Clears = 0;
        int maxCleared = 0;
        int sumCleared = 0;

        List<CharacterInfoSO> sortedPool = new List<CharacterInfoSO>();
        if (enemyPool != null)
        {
            foreach (var e in enemyPool)
            {
                if (e != null && e != bossSO) sortedPool.Add(e);
            }
        }
        sortedPool.Sort((a, b) => a.maxHealth.CompareTo(b.maxHealth));

        for (int r = 0; r < runs; r++)
        {
            SimUnit player = BuildPlayerUnit(playerBaseSO, cfg);
            int cleared = 0;
            int dummyTurns = 0;

            for (int round = 1; round <= 40; round++)
            {
                if (round > 1) player.DecayWaveBuffs(cfg.WaveBuffDecayRate);

                int completed = round - 1;
                float hpMult = 1f + completed * cfg.EndlessHpIncrementPerRound;
                float dmgMult = 1f + completed * cfg.EndlessDamageIncrementPerRound;
                float shdMult = 1f + completed * cfg.EndlessShieldIncrementPerRound;
                float sunder = round >= cfg.EndlessSunderStartRound
                    ? Math.Min(cfg.EndlessSunderMaxRatio, (round - cfg.EndlessSunderStartRound + 1) * cfg.EndlessSunderPerRound)
                    : 0f;

                List<SimUnit> enemies = BuildEndlessWaveEnemies(sortedPool, bossSO, round, hpMult, dmgMult, shdMult, rng);
                bool won = SimulateWave(player, enemies, cfg, rng, ref dummyTurns, sunder);
                if (!won) break;

                cleared = round;
            }

            clearedList.Add(cleared);
            sumCleared += cleared;
            if (cleared > maxCleared) maxCleared = cleared;
            if (cleared >= 5) boss5Clears++;
        }

        clearedList.Sort();
        int median = clearedList[clearedList.Count / 2];
        float avg = (float)sumCleared / runs;
        float boss5Pct = (boss5Clears * 100f) / runs;

        string diag = avg < 3.0f
            ? "Qua kho o dau Endless (nên giam scaling Round 1-4)"
            : (avg > 14.0f ? "Qua de / keo dai (co the tang nhe DMG scaling)" : "Can bang tot");

        return new EndlessSimulationReport
        {
            Runs = runs,
            AvgClearedRounds = avg,
            MedianClearedRounds = median,
            MaxClearedRounds = maxCleared,
            Round5BossClearRatePercent = boss5Pct,
            Diagnosis = diag
        };
    }

    private static bool SimulateWave(SimUnit player, List<SimUnit> enemies, SimConfig cfg, System.Random rng, ref int turnCounter, float enemySunder = 0f)
    {
        int rotationIdx = 0;
        for (int turn = 1; turn <= 80; turn++)
        {
            turnCounter++;

            // 1. Lượt Player
            if (turn > 1) player.TickTurn(Math.Max(0f, cfg.ShieldTurnDecayRate - player.ShieldDecayReduction));
            SimulateBoardMove(player, enemies, null, true, cfg, rng, 0f);

            enemies.RemoveAll(e => e.IsDead);
            if (enemies.Count == 0) return true;

            // 2. Lượt Enemy (luân phiên chủ công + Mana/Skill + hỗ trợ + Endless Sunder)
            if (turn > 1)
            {
                for (int i = 0; i < enemies.Count; i++) enemies[i].TickTurn(cfg.ShieldTurnDecayRate);
            }

            rotationIdx = rotationIdx % enemies.Count;
            SimUnit acting = enemies[rotationIdx];
            List<SimUnit> playerTargetList = new List<SimUnit> { player };
            SimUnit skillCaster = SimulateBoardMove(acting, playerTargetList, enemies, false, cfg, rng, enemySunder);
            acting.SupportCooldown = acting.MaxSupportCooldown;

            if (player.IsDead) return false;

            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] == acting || enemies[i] == skillCaster || enemies[i].IsDead) continue;
                enemies[i].SupportCooldown--;
                if (enemies[i].SupportCooldown <= 0)
                {
                    enemies[i].SupportCooldown = enemies[i].MaxSupportCooldown;
                    float supDmg = enemies[i].RollAttackDamage(cfg.SupportStrikeMultiplier, rng);
                    player.TakeDamage(supDmg, rng, enemies[i], enemySunder, cfg.ShieldBreakBonusDamageRatio, cfg.ShieldBreakWeakenRatio);
                    if (player.IsDead) return false;
                }
            }

            rotationIdx = (rotationIdx + 1) % enemies.Count;
        }
        return false;
    }

    private static SimUnit SimulateBoardMove(SimUnit actor, List<SimUnit> targets, List<SimUnit> allies, bool isPlayer, SimConfig cfg, System.Random rng, float enemySunder)
    {
        float hpPct = actor.Hp / Math.Max(1f, actor.MaxHp);
        GemType primaryGem;

        SimUnit livingBoss = allies != null ? allies.Find(a => !a.IsDead && a.IsBoss) : null;
        bool manaPriority = (actor.Mana >= 65f) || (livingBoss != null && livingBoss.Mana >= 65f);

        if (hpPct < 0.45f && rng.NextDouble() < 0.55)
            primaryGem = rng.NextDouble() < 0.6 ? GemType.Health : GemType.Shield;
        else if (manaPriority && rng.NextDouble() < 0.52)
            primaryGem = GemType.Mana;
        else if (rng.NextDouble() < (isPlayer ? 0.58 : 0.55))
            primaryGem = GemType.Damage;
        else if (rng.NextDouble() < 0.35)
            primaryGem = GemType.Mana;
        else
            primaryGem = RollWeightedGem(rng);

        double sizeRoll = rng.NextDouble();
        int primaryCount = sizeRoll < 0.78 ? 3 : (sizeRoll < 0.94 ? 4 : 5);

        int cascades = 1;
        double cascRoll = rng.NextDouble();
        if (cascRoll < 0.32) cascades = 2;
        else if (cascRoll < 0.44) cascades = 3;
        else if (cascRoll < 0.49) cascades = 4;

        float turnDamage = 0f;
        float turnHealFlat = 0f;
        float turnHealPct = 0f;
        float turnShieldFlat = 0f;
        float turnShieldPct = 0f;
        float turnMana = 0f;
        float turnCrit = 0f;
        float turnCdmg = 0f;
        float turnDodge = 0f;
        int matchGroups = 0;
        int damageGroups = 0;
        int maxDamageMatch = 0;
        int maxAnyMatch = primaryCount;

        for (int step = 1; step <= cascades; step++)
        {
            float falloff = step <= 1 ? 1.00f : (step == 2 ? 0.65f : (step == 3 ? 0.45f : 0.30f));
            GemType gType = step == 1 ? primaryGem : RollWeightedGem(rng);
            int gCount = step == 1 ? primaryCount : (rng.NextDouble() < 0.88 ? 3 : 4);
            if (gCount > maxAnyMatch) maxAnyMatch = gCount;

            float mult = (1f + Math.Max(0, gCount - 3) * cfg.MultiplierPerGem) * falloff;
            matchGroups++;
            if (gType == GemType.Damage)
            {
                damageGroups++;
                if (gCount > maxDamageMatch) maxDamageMatch = gCount;
            }

            AccumulateGem(gType, mult, cfg.CritGemBonusCritDamage, ref turnDamage, ref turnHealFlat, ref turnHealPct, ref turnShieldFlat, ref turnShieldPct, ref turnMana, ref turnCrit, ref turnCdmg, ref turnDodge);

            int extraGems = gCount == 4 ? 4 : (gCount >= 5 ? 9 : 0);
            float blastFactor = cfg.ExtraBlastGemFactor + (isPlayer ? actor.ExtraBlastBonusFactor : 0f);
            for (int e = 0; e < extraGems; e++)
            {
                GemType extraType = RollWeightedGem(rng);
                AccumulateGem(extraType, blastFactor * falloff, cfg.CritGemBonusCritDamage, ref turnDamage, ref turnHealFlat, ref turnHealPct, ref turnShieldFlat, ref turnShieldPct, ref turnMana, ref turnCrit, ref turnCdmg, ref turnDodge);
            }
        }

        float comboMult = Math.Min(cfg.MaxComboMultiplier, 1f + Math.Max(0, matchGroups - 1) * cfg.ComboBonusPerMatch);
        float gemMult = isPlayer ? actor.GemMultiplier : 1f;
        float maxHpPctScale = 1f + Math.Max(0f, gemMult - 1f) * cfg.GemMaxHpScaleWeight;

        if (turnHealFlat > 0f || turnHealPct > 0f)
            actor.Heal((turnHealFlat * gemMult + actor.MaxHp * turnHealPct * maxHpPctScale) * comboMult);
        if (turnShieldFlat > 0f || turnShieldPct > 0f)
            actor.AddShield((turnShieldFlat * gemMult + actor.MaxHp * turnShieldPct * maxHpPctScale) * comboMult);
        if (isPlayer && maxAnyMatch >= 4)
        {
            if (actor.Match4BonusHeal > 0f) actor.Heal(actor.Match4BonusHeal);
            if (actor.Match4DelaySupportTurns > 0 && targets != null)
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    if (!targets[i].IsDead) targets[i].SupportCooldown += actor.Match4DelaySupportTurns;
                }
            }
        }

        if (turnMana > 0f)
        {
            float manaMult = isPlayer ? (1f + actor.ManaGainBonusPercent) : 1f;
            float gained = turnMana * comboMult * manaMult;
            actor.AddMana(gained);
            if (!isPlayer && !actor.IsBoss && livingBoss != null)
            {
                livingBoss.AddMana(gained * cfg.BossMinionManaShareRatio);
            }
        }

        if (turnCrit > 0f)
        {
            float over = actor.AddBuff(0, turnCrit, 15f, 60f);
            if (over > 0f) turnDamage += (over / 5f) * 0.35f;
        }
        if (turnCdmg > 0f)
        {
            float over = actor.AddBuff(1, turnCdmg, 30f, 140f);
            if (over > 0f) turnDamage += (over / 10f) * 0.35f;
        }
        if (turnDodge > 0f)
        {
            float over = actor.AddBuff(2, turnDodge, 12f, 35f);
            if (over > 0f) actor.AddShield((over / 3f) * actor.MaxHp * 0.05f);
        }

        SimUnit target = FindLowestHpLivingTarget(targets);
        if (target == null) return null;

        if (isPlayer)
        {
            if (turnDamage > 0f)
            {
                float rawDmg = actor.RollAttackDamage(turnDamage * comboMult * gemMult, rng);
                target.TakeDamage(rawDmg, rng, actor, 0f, cfg.ShieldBreakBonusDamageRatio, cfg.ShieldBreakWeakenRatio);

                if ((damageGroups >= 2 || maxDamageMatch >= 4) && target.IsDead && target.LastOverkill >= 1f)
                {
                    float effCleave = Math.Min(1f, cfg.OverkillCleaveRatio + actor.OverkillCleaveBonusRatio);
                    ApplySimOverkillCleave(target, targets, effCleave, rng);
                }
            }

            if (actor.Mana >= 99.99f)
            {
                List<SimUnit> living = targets.FindAll(u => !u.IsDead);
                if (living.Count > 0)
                {
                    actor.Mana = 0f;
                    // Chọn thông minh trong sim: >= 2 quái sống dùng Whirlwind AOE, 1 quái dùng Aegis Single
                    if (living.Count >= 2)
                    {
                        actor.AddShield(actor.MaxHp * cfg.WhirlwindShieldPercent);
                        for (int i = 0; i < living.Count; i++)
                        {
                            float aoeDmg = actor.RollAttackDamage(cfg.WhirlwindDamageMultiplier * gemMult, rng);
                            living[i].TakeDamage(aoeDmg, rng, actor, 0f, cfg.ShieldBreakBonusDamageRatio, cfg.ShieldBreakWeakenRatio);
                        }
                    }
                    else
                    {
                        SimUnit skillTarget = living[0];
                        actor.AddShield(actor.MaxHp * cfg.PlayerSkillShieldPercent);
                        float skillDmg = actor.RollAttackDamage(cfg.PlayerSkillDamageMultiplier * gemMult, rng);
                        skillTarget.TakeDamage(skillDmg, rng, actor, 0f, cfg.ShieldBreakBonusDamageRatio, cfg.ShieldBreakWeakenRatio);
                        if (skillTarget.IsDead && skillTarget.LastOverkill >= 1f)
                        {
                            ApplySimOverkillCleave(skillTarget, targets, 1.0f, rng);
                        }
                    }
                }
            }

            // Kiểm tra chuyển Phase 2 Quỷ Vương (<= 50% HP, 1 lần/trận): +15% ATK, +15% Khiên, rải 3 Ngọc Nguyền Hồn
            for (int i = 0; i < targets.Count; i++)
            {
                SimUnit b = targets[i];
                if (!b.IsDead && b.IsBoss && b.BossSkillType == BossSkillArchetype.DemonKingDominion && !b.Phase2Active && b.Hp <= b.MaxHp * 0.50f)
                {
                    b.Phase2Active = true;
                    b.AddShield(b.MaxHp * 0.15f);
                    ResolveSimSoulCorruptWave(b, actor, 3, rng);
                }
            }
            return null;
        }
        else
        {
            SimUnit skillCaster = null;
            if (actor.Mana >= 99.99f) skillCaster = actor;
            else if (livingBoss != null && livingBoss.Mana >= 99.99f) skillCaster = livingBoss;

            bool skillFired = false;
            if (skillCaster != null && !target.IsDead)
            {
                skillFired = true;
                skillCaster.Mana = 0f;
                if (skillCaster.IsBoss)
                {
                    float skillDmgMult = cfg.BossSkillDamageMultiplier;
                    float skillPierce = enemySunder;
                    switch (skillCaster.BossSkillType)
                    {
                        case BossSkillArchetype.SandstormDrain:
                            target.Mana = Math.Max(0f, target.Mana - 35f);
                            target.WeakenRatio = Math.Max(target.WeakenRatio, 0.25f);
                            target.WeakenTurns = Math.Max(target.WeakenTurns, 2);
                            skillDmgMult = Math.Max(cfg.BossSkillDamageMultiplier, 1.80f);
                            break;
                        case BossSkillArchetype.DragonInferno:
                        {
                            // Ch.3 Boss Rồng Đỏ: Phun lửa 1.65x (xuyên 15% Khiên) + đốt 3 Ngọc Cháy 2T -> nổ chữ thập '+' (5% MaxHP/bom, trần 12% MaxHP, buff gọn có trần)
                            skillPierce = Math.Min(0.75f, enemySunder + 0.15f);
                            skillDmgMult = Math.Min(cfg.BossSkillDamageMultiplier, 1.65f);
                            float totalBurn = 0f;
                            float burnCap = Math.Max(10f, target.MaxHp * 0.12f);
                            int critAdded = 0, shdAdded = 0, hpAdded = 0, mpAdded = 0;
                            for (int b = 0; b < 3; b++)
                            {
                                if (rng.NextDouble() < 0.35)
                                {
                                    float bd = Math.Min(burnCap - totalBurn, Math.Max(5f, target.MaxHp * 0.05f));
                                    if (bd > 0f) { totalBurn += bd; target.TakeDamage(bd, rng, skillCaster, 0.15f, 0f, 0f); }
                                    int gRoll = rng.Next(6);
                                    if ((gRoll == 0 || gRoll == 4) && critAdded < 12) { int a = Math.Min(6, 12 - critAdded); skillCaster.AddBuff(0, a, 15f, 60f); critAdded += a; }
                                    else if ((gRoll == 2 || gRoll == 5) && shdAdded < 10) { int a = Math.Min(5, 10 - shdAdded); skillCaster.AddShield(skillCaster.MaxHp * (a * 0.01f)); shdAdded += a; }
                                    else if (gRoll == 1 && hpAdded < 6) { int a = Math.Min(3, 6 - hpAdded); skillCaster.Heal(skillCaster.MaxHp * (a * 0.01f)); hpAdded += a; }
                                    else if (gRoll == 3 && mpAdded < 15) { int a = Math.Min(10, 15 - mpAdded); skillCaster.Mana = Math.Min(100f, skillCaster.Mana + a); mpAdded += a; }
                                }
                            }
                            break;
                        }
                        case BossSkillArchetype.DemonKingDominion:
                            // Ch.4 Boss Cuối Quỷ Vương: Phun Lửa Hồn Xanh 1.75x (xuyên 20% Khiên) + Nguyền Hồn 4 ô (Hút Hồn cuối lượt vs Thanh Tẩy phản đòn)
                            skillPierce = Math.Min(0.75f, enemySunder + 0.20f);
                            skillDmgMult = Math.Max(cfg.BossSkillDamageMultiplier, 1.75f);
                            ResolveSimSoulCorruptWave(skillCaster, target, 4, rng);
                            break;
                        default:
                        {
                            // Boss 1 Stone Golem: Ném đá vỡ 3x3 (9 ngọc ngẫu nhiên) và hấp thụ theo đúng công thức runtime
                            int dmgCritCount = 0, shdDdgCount = 0, hpCount = 0, manaCount = 0;
                            for (int g = 0; g < 9; g++)
                            {
                                int roll = rng.Next(6);
                                if (roll == 0 || roll == 4) dmgCritCount++;
                                else if (roll == 2 || roll == 5) shdDdgCount++;
                                else if (roll == 1) hpCount++;
                                else if (roll == 3) manaCount++;
                            }
                            float shdRatio = 0.08f + Math.Min(0.18f, shdDdgCount * 0.03f);
                            skillCaster.AddShield(skillCaster.MaxHp * shdRatio);
                            float hpRatio = Math.Min(0.12f, hpCount * 0.03f);
                            if (hpRatio > 0f) skillCaster.Heal(skillCaster.MaxHp * hpRatio);
                            float manaRefund = Math.Min(24f, manaCount * 6f);
                            if (manaRefund > 0f) skillCaster.Mana = Math.Min(100f, skillCaster.Mana + manaRefund);
                            float dmgBonus = Math.Min(0.50f, dmgCritCount * 0.11f);
                            skillDmgMult = Math.Max(1.50f, cfg.BossSkillDamageMultiplier - 0.25f) + dmgBonus;
                            break;
                        }
                    }
                    float bossDmg = skillCaster.RollAttackDamage(skillDmgMult, rng);
                    target.TakeDamage(bossDmg, rng, skillCaster, skillPierce, cfg.ShieldBreakBonusDamageRatio, cfg.ShieldBreakWeakenRatio);
                }
                else
                {
                    float eSkillDmg = skillCaster.RollAttackDamage(cfg.EnemySkillDamageMultiplier, rng);
                    target.TakeDamage(eSkillDmg, rng, skillCaster, enemySunder, cfg.ShieldBreakBonusDamageRatio, cfg.ShieldBreakWeakenRatio);
                }
            }

            if (!target.IsDead && actor != skillCaster)
            {
                if (turnDamage > 0f)
                {
                    float rawDmg = actor.RollAttackDamage(turnDamage * comboMult, rng);
                    target.TakeDamage(rawDmg, rng, actor, enemySunder, cfg.ShieldBreakBonusDamageRatio, cfg.ShieldBreakWeakenRatio);
                }
                else if (!skillFired && cfg.EnemyBasicFallbackMultiplier > 0f)
                {
                    float fallbackDmg = actor.RollAttackDamage(cfg.EnemyBasicFallbackMultiplier, rng);
                    target.TakeDamage(fallbackDmg, rng, actor, enemySunder, cfg.ShieldBreakBonusDamageRatio, cfg.ShieldBreakWeakenRatio);
                }
            }

            return skillCaster;
        }
    }

    private static void ResolveSimSoulCorruptWave(SimUnit demon, SimUnit player, int count, System.Random rng)
    {
        if (demon == null || demon.IsDead || player == null || player.IsDead || count <= 0) return;

        // Mô phỏng 2 lượt Ngọc Nguyền Hồn: mỗi lượt người chơi phá ~45% số viên còn lại (Thanh Tẩy), các viên sống sót Hút Hồn cuối lượt
        int alive = count;
        for (int turn = 0; turn < 2 && alive > 0 && !demon.IsDead && !player.IsDead; turn++)
        {
            int purified = 0;
            for (int i = 0; i < alive; i++)
            {
                if (rng.NextDouble() < 0.45) purified++;
            }
            alive -= purified;

            if (purified > 0)
            {
                player.AddMana(Math.Min(24f, purified * 8f));
                float maxShatter = demon.MaxHp * 0.10f;
                float dealt = 0f;
                for (int p = 0; p < purified && !demon.IsDead; p++)
                {
                    if (demon.Shield > 0.5f)
                    {
                        demon.Shield = Math.Max(0f, demon.Shield - demon.MaxHp * 0.06f);
                    }
                    else
                    {
                        float amt = Math.Min(maxShatter - dealt, Math.Max(6f, demon.MaxHp * 0.025f));
                        if (amt > 0f) { dealt += amt; demon.TakeDamage(amt, rng, player, 1f, 0f, 0f); }
                    }
                }
            }

            if (alive > 0 && !demon.IsDead && !player.IsDead)
            {
                float maxDrain = Math.Max(10f, player.MaxHp * 0.10f);
                float drained = 0f;
                int healPct = 0, shdPct = 0;
                for (int s = 0; s < alive && !player.IsDead; s++)
                {
                    float d = Math.Min(maxDrain - drained, Math.Max(5f, player.MaxHp * 0.03f));
                    if (d > 0f) { drained += d; player.TakeDamage(d, rng, demon, 0.15f, 0f, 0f); }
                    if (healPct < 7) { int a = Math.Min(2, 7 - healPct); demon.Heal(demon.MaxHp * (a * 0.01f)); healPct += a; }
                    if (shdPct < 8) { int a = Math.Min(3, 8 - shdPct); demon.AddShield(demon.MaxHp * (a * 0.01f)); shdPct += a; }
                }
            }
        }
    }

    private static SimUnit FindLowestHpLivingTarget(List<SimUnit> targets)
    {
        SimUnit best = null;
        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i].IsDead) continue;
            if (best == null || targets[i].Hp < best.Hp) best = targets[i];
        }
        return best;
    }

    private static void ApplySimOverkillCleave(SimUnit killed, List<SimUnit> targets, float ratio, System.Random rng)
    {
        float cleave = killed.LastOverkill * ratio;
        SimUnit prev = killed;
        for (int hop = 0; hop < 2 && cleave >= 1f; hop++)
        {
            SimUnit next = null;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!targets[i].IsDead && targets[i] != prev)
                {
                    next = targets[i];
                    break;
                }
            }
            if (next == null) break;
            next.TakeDamage(cleave, rng);
            if (next.IsDead && next.LastOverkill >= 1f)
            {
                prev = next;
                cleave = next.LastOverkill * ratio;
            }
            else break;
        }
    }

    private static GemType RollWeightedGem(System.Random rng)
    {
        // Tổng trọng số 7: Damage=2, 5 loại còn lại=1
        int roll = rng.Next(0, 7);
        if (roll < 2) return GemType.Damage;
        if (roll == 2) return GemType.Health;
        if (roll == 3) return GemType.Shield;
        if (roll == 4) return GemType.CritRate;
        if (roll == 5) return GemType.Mana;
        return GemType.Dodge;
    }

    private static void AccumulateGem(
        GemType type,
        float mult,
        float critBonusCdmg,
        ref float dmg,
        ref float healFlat,
        ref float healPct,
        ref float shieldFlat,
        ref float shieldPct,
        ref float mana,
        ref float crit,
        ref float cdmg,
        ref float dodge)
    {
        switch (type)
        {
            case GemType.Damage: dmg += 1f * mult; break;
            case GemType.Health:
                healFlat += 5f * mult;
                healPct += 0.08f * mult;
                break;
            case GemType.Shield:
                shieldFlat += 6f * mult;
                shieldPct += 0.10f * mult;
                break;
            case GemType.Mana: mana += 35f * mult; break;
            case GemType.CritRate:
                crit += 5f * mult;
                cdmg += critBonusCdmg * mult;
                break;
            case GemType.Dodge: dodge += 3f * mult; break;
        }
    }

    private static SimUnit BuildPlayerUnit(CharacterInfoSO baseSO, SimConfig cfg)
    {
        float maxHp = baseSO != null ? baseSO.maxHealth : 150f;
        float shield = baseSO != null ? baseSO.baseShield : 10f;
        float dmg = baseSO != null ? baseSO.baseDamage : 15f;
        float crit = baseSO != null ? baseSO.baseCritRate : 5f;
        float cdmg = baseSO != null ? baseSO.baseCritDamage : 50f;
        float dodge = baseSO != null ? baseSO.baseBlockRate : 5f;

        int extraLv = Math.Max(0, cfg.PlayerLevel - 1);
        maxHp += extraLv * 8f + cfg.DefenseTalentLevel * 14f;
        dmg += extraLv * 1.2f + cfg.AttackTalentLevel * 1.5f;
        shield += extraLv * 2f + cfg.DefenseTalentLevel * 2f;
        crit += cfg.AttackTalentLevel * 0.5f;

        float gemMult = 1f + cfg.GemTalentLevel * 0.05f;
        float startShield = 0f;
        float startMana = 0f;
        float m4Heal = 0f;
        float shieldDecayRed = 0f;
        int m4DelaySup = 0;
        float manaGainBonus = 0f;
        float extraBlastBonus = 0f;
        float cleaveBonus = 0f;

        int[] presetIds = null;
        int presetLv = 1;
        if (cfg.GearPreset == SimGearPreset.StarterIronSword) { presetIds = new[] { 0 }; presetLv = 1; }
        else if (cfg.GearPreset == SimGearPreset.Ch1IronSetLv2) { presetIds = new[] { 0, 1, 2, 3, 4, 5 }; presetLv = 2; }
        else if (cfg.GearPreset == SimGearPreset.MidGameFrostRareSet) { presetIds = new[] { 6, 7, 8, 9, 10, 11 }; presetLv = 3; }
        else if (cfg.GearPreset == SimGearPreset.Ch3PaladinEpicLv4) { presetIds = new[] { 12, 13, 14, 15, 16, 17 }; presetLv = 4; }
        else if (cfg.GearPreset == SimGearPreset.FullPaladinEpicMaxed) { presetIds = new[] { 12, 13, 14, 15, 16, 17 }; presetLv = 5; }
        else if (cfg.GearPreset == SimGearPreset.FullDragonSTierMaxed) { presetIds = new[] { 18, 19, 20, 21, 22, 23 }; presetLv = 5; }

        if (presetIds != null)
        {
            float scale = MetaProgressionSystem.GetEquipmentLevelScale(presetLv);
            float startShieldScale = 1f + (presetLv - 1) * 0.10f;
            int[] setCounts = new int[4];
            for (int i = 0; i < presetIds.Length; i++)
            {
                EquipmentDefinition eq = MetaProgressionSystem.Equipments[presetIds[i]];
                maxHp += eq.MaxHealth * scale;
                shield += eq.Shield * scale;
                dmg += eq.Damage * scale;
                crit += eq.CritRate * scale;
                cdmg += eq.CritDamage * scale;
                dodge += eq.Dodge * scale;
                startShield += eq.StartBattleShield * startShieldScale;
                startMana += eq.StartBattleMana;
                m4Heal += eq.Match4BonusHeal * scale;
                setCounts[(int)eq.SetType]++;
            }

            PlayerMetaBonuses setBonus = new PlayerMetaBonuses();
            MetaProgressionSystem.ApplySetBonuses(setCounts, ref setBonus);
            maxHp += setBonus.MaxHealth;
            shield += setBonus.Shield;
            dmg += setBonus.Damage;
            crit += setBonus.CritRate;
            cdmg += setBonus.CritDamage;
            dodge += setBonus.Dodge;
            startShield += setBonus.StartBattleShield;
            startMana += setBonus.StartBattleMana;
            m4Heal += setBonus.Match4BonusHeal;
            gemMult += setBonus.GemPowerBonusPercent;
            shieldDecayRed += setBonus.ShieldDecayReduction;
            m4DelaySup += setBonus.Match4DelaySupportTurns;
            manaGainBonus += setBonus.ManaGainBonusPercent;
            extraBlastBonus += setBonus.ExtraBlastBonusFactor;
            cleaveBonus += setBonus.OverkillCleaveBonusRatio;
        }

        SimUnit u = new SimUnit
        {
            MaxHp = maxHp,
            Hp = maxHp,
            Shield = Math.Min(maxHp * 0.5f, shield + startShield),
            Mana = Math.Min(100f, startMana),
            BaseDamage = dmg,
            BaseCritRate = Math.Min(60f, crit),
            BaseCritDamage = Math.Min(140f, cdmg),
            BaseDodge = Math.Min(35f, dodge),
            GemMultiplier = gemMult,
            Match4BonusHeal = m4Heal,
            ShieldDecayReduction = shieldDecayRed,
            Match4DelaySupportTurns = m4DelaySup,
            ManaGainBonusPercent = manaGainBonus,
            ExtraBlastBonusFactor = extraBlastBonus,
            OverkillCleaveBonusRatio = cleaveBonus
        };
        u.RecalculateBuffs();
        return u;
    }

    private static List<SimUnit> BuildLevelWaveEnemies(
        LevelConfig cfg,
        List<CharacterInfoSO> fallback,
        int wave,
        int maxWaves,
        float hpMult,
        float dmgMult,
        float shdMult,
        System.Random rng)
    {
        List<CharacterInfoSO> pool = (cfg != null && cfg.PossibleEnemies != null && cfg.PossibleEnemies.Count > 0)
            ? cfg.PossibleEnemies
            : fallback;

        int count;
        if (maxWaves == 1) count = (cfg != null && cfg.IsBossLevel) ? 2 : 1;
        else if (maxWaves == 2) count = (wave == 1) ? 1 : ((cfg != null && cfg.IsBossLevel) ? 3 : 2);
        else count = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(1f, 3f, (float)(wave - 1) / (maxWaves - 1))), 1, 3);

        bool isBossWave = cfg != null && cfg.IsBossLevel && wave == maxWaves;
        List<SimUnit> list = new List<SimUnit>();

        if (isBossWave)
        {
            for (int i = 0; i < Math.Max(0, count - 1); i++)
            {
                list.Add(CreateEnemyUnit(pool[rng.Next(0, pool.Count)], hpMult, dmgMult, shdMult, i, false));
            }
            CharacterInfoSO boss = cfg.BossEnemy != null ? cfg.BossEnemy : pool[pool.Count - 1];
            list.Add(CreateEnemyUnit(boss, hpMult, dmgMult, shdMult, Math.Max(0, count - 1), true));
        }
        else
        {
            for (int i = 0; i < count; i++)
            {
                list.Add(CreateEnemyUnit(pool[rng.Next(0, pool.Count)], hpMult, dmgMult, shdMult, i, false));
            }
        }
        return list;
    }

    private static List<SimUnit> BuildEndlessWaveEnemies(
        List<CharacterInfoSO> sortedPool,
        CharacterInfoSO bossSO,
        int round,
        float hpMult,
        float dmgMult,
        float shdMult,
        System.Random rng)
    {
        List<SimUnit> list = new List<SimUnit>();
        if (sortedPool == null || sortedPool.Count == 0) return list;

        if (round % 5 == 0)
        {
            int minions = Math.Min(2, 1 + round / 10);
            for (int i = 0; i < minions; i++)
                list.Add(CreateEnemyUnit(sortedPool[rng.Next(0, sortedPool.Count)], hpMult, dmgMult, shdMult, i, false));
            list.Add(CreateEnemyUnit(bossSO != null ? bossSO : sortedPool[sortedPool.Count - 1], hpMult, dmgMult, shdMult, minions, true));
            return list;
        }

        int count = round <= 1 ? 1 : (round <= 4 ? 2 : Math.Min(3, 1 + round / 3));
        int minIdx = (round >= 8 && sortedPool.Count >= 3) ? 1 : 0;
        int maxExcl = (round <= 2) ? Math.Min(2, sortedPool.Count) : sortedPool.Count;

        for (int i = 0; i < count; i++)
            list.Add(CreateEnemyUnit(sortedPool[rng.Next(minIdx, maxExcl)], hpMult, dmgMult, shdMult, i, false));

        return list;
    }

    private static SimUnit CreateEnemyUnit(CharacterInfoSO so, float hpMult, float dmgMult, float shdMult, int idx, bool isBoss)
    {
        int cd = idx == 0 ? 2 : 2 + (idx - 1);
        SimUnit u = new SimUnit
        {
            MaxHp = so.maxHealth * hpMult,
            Hp = so.maxHealth * hpMult,
            Shield = so.baseShield * shdMult,
            Mana = 0f,
            IsBoss = isBoss,
            BossSkillType = so.bossSkillType,
            BaseDamage = so.baseDamage * dmgMult,
            BaseCritRate = so.baseCritRate,
            BaseCritDamage = so.baseCritDamage,
            BaseDodge = so.baseBlockRate,
            SupportCooldown = cd,
            MaxSupportCooldown = 2
        };
        u.RecalculateBuffs();
        return u;
    }

    private static string DiagnoseLevel(float winRate, float threeStarRate, float avgTurns)
    {
        if (winRate < 40f) return "Qua kho (can nang Meta hoac giam mult)";
        if (winRate > 97f && threeStarRate > 85f) return "Rat de (tot cho man tutorial)";
        if (winRate >= 55f && winRate <= 92f) return "Can bang tot";
        if (winRate < 55f) return "Hoi cang (khuyen khich nang Talent/Gear)";
        return "Thuan loi (Win Rate cao)";
    }
}
