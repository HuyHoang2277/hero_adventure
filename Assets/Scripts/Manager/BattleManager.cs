using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DG.Tweening;

public enum HeroSkillStance
{
    AegisSingle = 0,
    WhirlwindAoe = 1
}

public class BattleManager : Singleton<BattleManager>
{
    [Header("State")]
    [SerializeField] private GameState currentState;
    public GameState CurrentState => currentState;
    private GameState previousState;

    [SerializeField] private int maxActionPoints = 1;
    [SerializeField] private int currentActionPoints;

    [Header("Level Progress")]
    [SerializeField] private BackgroundScroller bgScroller;
    private IGameModeStrategy currentStrategy;
    public IGameModeStrategy CurrentStrategy => currentStrategy;

    [Header("References")]
    [SerializeField] private GameplayUIManager gameplayUIManager;
    public GameplayUIManager GameplayUIManager => gameplayUIManager;
    [SerializeField] private GameGrid gameGrid;
    [SerializeField] private Player player;
    public Player Player => player;
    [SerializeField] private List<Enemy> activeEnemies = new List<Enemy>();
    [SerializeField] private float multiplierPerGem = 0.25f;
    [SerializeField] private EnemySelectionManager enemySelectionManager;

    [Header("Balance Tuning")]
    [SerializeField] private BalanceConfigSO balanceConfig;
    [SerializeField] private float extraBlastGemFactor = 0.35f;
    [SerializeField] private float comboBonusPerMatch = 0.10f;
    [SerializeField] private float maxComboMultiplier = 1.45f;
    [SerializeField] private float shieldTurnDecayRate = 0.30f;
    [SerializeField] private float waveBuffDecayRate = 0.50f;
    [SerializeField] private float gemMaxHpScaleWeight = 0.50f;
    [SerializeField] private float critOverflowToDamageBonus = 0.35f;
    [SerializeField] private float dodgeOverflowToShieldPercent = 0.05f;

    [Header("Tactical Combat & Pacing")]
    [SerializeField] private float overkillCleaveRatio = 0.50f;
    [SerializeField] private float supportStrikeDamageMultiplier = 0.50f;
    [SerializeField] private float enemyBasicAttackFallbackMultiplier = 0.65f;
    [SerializeField] private int baseSupportCooldown = 2;
    [SerializeField] private float shieldBreakBonusDamageRatio = 0.25f;
    [SerializeField] private float shieldBreakWeakenRatio = 0.25f;
    [SerializeField] private float exploreMinDuration = 1.5f;
    [SerializeField] private float exploreMaxDuration = 2.2f;
    [SerializeField, Range(0f, 1f)] private float exploreEventChance = 0.25f;
    [SerializeField] private float healingSpringPercent = 0.15f;
    [SerializeField] private float shrineShieldPercent = 0.20f;
    [SerializeField] private int baseChestGold = 12;

    [Header("Mana & Skill Stances (Aegis / Whirlwind)")]
    [SerializeField] private float critGemBonusCritDamage = 8f;
    [SerializeField] private float playerSkillDamageMultiplier = 2.20f;
    [SerializeField] private float playerSkillShieldPercent = 0.15f;
    [SerializeField] private float whirlwindDamageMultiplier = 1.25f;
    [SerializeField] private float whirlwindShieldPercent = 0.08f;
    [SerializeField] private float enemySkillDamageMultiplier = 1.55f;
    [SerializeField] private float bossSkillDamageMultiplier = 1.75f;
    [SerializeField] private float bossSkillShieldPercent = 0.15f;
    [SerializeField] private float bossMinionManaShareRatio = 0.40f;
    [SerializeField] private int bossLockTileCount = 2;
    [SerializeField] private int bossLockDurationTurns = 2;

    private HeroSkillStance currentSkillStance = HeroSkillStance.AegisSingle;
    public HeroSkillStance CurrentSkillStance => currentSkillStance;

    private bool autoCastSkill = false;
    public bool IsAutoCastSkill => autoCastSkill;

    private const string PREF_COMBAT_SPEED_2X = "HeroAdventure_CombatSpeed2x";
    private const string PREF_COMBAT_SPEED_MULT = "HeroAdventure_CombatSpeedMult";
    private float currentBattleSpeed = 1f;
    public float CurrentBattleSpeed => currentBattleSpeed;
    public bool IsFastSpeed => currentBattleSpeed > 1.5f;
    public bool DevGodMode { get; set; } = false;

    private Enemy currentActingEnemy;
    private int enemyRotationCursor = 0;
    private Vector3[] currentWaveSpawnPositions;
    private int currentWaveInitialEnemyCount = 0;

    [Header("Enemy Spawner Settings")]
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField] private List<CharacterInfoSO> listEnemySO;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private Transform characterParent;

    protected override void Awake()
    {
        base.Awake();
        if (maxActionPoints <= 0) maxActionPoints = 1;
        int savedMult = PlayerPrefs.GetInt(PREF_COMBAT_SPEED_MULT, -1);
        if (savedMult < 0) savedMult = PlayerPrefs.GetInt(PREF_COMBAT_SPEED_2X, 0) == 1 ? 2 : 1;
        currentBattleSpeed = savedMult >= 4 ? 4f : (savedMult >= 2 ? 2f : 1f);
        ApplyBalanceConfigIfAvailable();
        EnsureCharacterParent();
    }

    public void ApplyBalanceConfigIfAvailable()
    {
        if (balanceConfig == null)
        {
            balanceConfig = Resources.Load<BalanceConfigSO>("SO/BalanceConfig");
        }
        if (balanceConfig == null) return;

        multiplierPerGem = balanceConfig.multiplierPerGem;
        extraBlastGemFactor = balanceConfig.extraBlastGemFactor;
        comboBonusPerMatch = balanceConfig.comboBonusPerMatch;
        maxComboMultiplier = balanceConfig.maxComboMultiplier;
        shieldTurnDecayRate = balanceConfig.shieldTurnDecayRate;
        waveBuffDecayRate = balanceConfig.waveBuffDecayRate;
        gemMaxHpScaleWeight = balanceConfig.gemMaxHpScaleWeight;
        critOverflowToDamageBonus = balanceConfig.critOverflowToDamageBonus;
        dodgeOverflowToShieldPercent = balanceConfig.dodgeOverflowToShieldPercent;
        overkillCleaveRatio = balanceConfig.overkillCleaveRatio;
        supportStrikeDamageMultiplier = balanceConfig.supportStrikeDamageMultiplier;
        enemyBasicAttackFallbackMultiplier = balanceConfig.enemyBasicAttackFallbackMultiplier;
        baseSupportCooldown = balanceConfig.baseSupportCooldown;
        shieldBreakBonusDamageRatio = balanceConfig.shieldBreakBonusDamageRatio;
        shieldBreakWeakenRatio = balanceConfig.shieldBreakWeakenRatio;
        critGemBonusCritDamage = balanceConfig.critGemBonusCritDamage;
        playerSkillDamageMultiplier = balanceConfig.playerSkillDamageMultiplier;
        playerSkillShieldPercent = balanceConfig.playerSkillShieldPercent;
        whirlwindDamageMultiplier = balanceConfig.whirlwindDamageMultiplier;
        whirlwindShieldPercent = balanceConfig.whirlwindShieldPercent;
        enemySkillDamageMultiplier = balanceConfig.enemySkillDamageMultiplier;
        bossSkillDamageMultiplier = balanceConfig.bossSkillDamageMultiplier;
        bossSkillShieldPercent = balanceConfig.bossSkillShieldPercent;
        bossMinionManaShareRatio = balanceConfig.bossMinionManaShareRatio;
        bossLockTileCount = balanceConfig.bossLockTileCount;
        bossLockDurationTurns = balanceConfig.bossLockDurationTurns;
    }

    private void EnsureCharacterParent()
    {
        if (characterParent == null)
        {
            GameObject container = GameObject.Find("EnemiesContainer");
            if (container == null) container = new GameObject("EnemiesContainer");
            characterParent = container.transform;
        }
    }

    private void OnEnable()
    {
        ObserverManager<EventID>.AddRegisterEvent(EventID.OnGemsMatched, HandleGemsMatched);
        ObserverManager<EventID>.AddRegisterEvent(EventID.OnPause, HandlePause);
        ObserverManager<EventID>.AddRegisterEvent(EventID.OnResume, HandleResume);
    }

    private void OnDisable()
    {
        ObserverManager<EventID>.RemoveAddListener(EventID.OnGemsMatched, HandleGemsMatched);
        ObserverManager<EventID>.RemoveAddListener(EventID.OnPause, HandlePause);
        ObserverManager<EventID>.RemoveAddListener(EventID.OnResume, HandleResume);
        ResetTimeScaleToNormal();
    }

    public void InitBattle()
    {
        CleanupBattle();
        
        if (bgScroller != null)
        {
            bgScroller.Init();
        }

        if (gameplayUIManager != null)
        {
            gameplayUIManager.Init();
        }
        else
        {
            gameplayUIManager = FindObjectOfType<GameplayUIManager>();
            if (gameplayUIManager != null) gameplayUIManager.Init();
        }

        if (gameGrid != null)
        {
            gameGrid.Init();
        }
        else
        {
            gameGrid = FindObjectOfType<GameGrid>();
            if (gameGrid != null) gameGrid.Init();
        }

        if (player == null)
        {
            player = FindObjectOfType<Player>(true);
            if (player == null)
            {
                Debug.LogError("[BattleManager] Không tìm thấy Player trong scene!");
                return;
            }
        }

        if (!player.gameObject.activeSelf)
        {
            player.gameObject.SetActive(true);
        }

        player.InitStat();

        if (GameModeManager.Instance != null)
        {
            if (GameModeManager.Instance.CurrentMode == GameModeType.Level)
            {
                currentStrategy = new LevelModeStrategy();
                ApplyCurrentChapterBattleVisual();
            }
            else
            {
                currentStrategy = new EndlessModeStrategy();
                bgScroller?.ResetBiomeVisual();
            }
        }
        else
        {
            currentStrategy = new LevelModeStrategy();
            bgScroller?.ResetBiomeVisual();
        }

        currentState = GameState.Running;
        ApplyCurrentTimeScale();
        gameplayUIManager?.UpdateSpeedButtonUI(currentBattleSpeed);
        gameplayUIManager?.UpdateSkillStanceUI(currentSkillStance);
        gameplayUIManager?.UpdateAutoSkillUI(autoCastSkill);
        currentStrategy.Initialize(this);
        if (currentStrategy is LevelModeStrategy && GameModeManager.Instance?.CurrentLevelConfig != null)
        {
            FirstBattleTutorialOverlay.TryBeginForLevel(GameModeManager.Instance.CurrentLevelConfig.LevelID);
        }
        else
        {
            FirstBattleTutorialOverlay.HideImmediate();
        }
        StartCoroutine(currentStrategy.OnWaveCleared(this));
    }

    private void ApplyCurrentChapterBattleVisual()
    {
        if (bgScroller == null) return;

        ChapterConfigSO chapter = GameModeManager.Instance != null ? GameModeManager.Instance.CurrentChapterConfig : null;
        if (chapter == null && GameModeManager.Instance != null && GameModeManager.Instance.CurrentLevelConfig != null)
        {
            int targetCh = Mathf.Max(1, GameModeManager.Instance.CurrentLevelConfig.ChapterID);
            ChapterConfigSO[] allChapters = Resources.LoadAll<ChapterConfigSO>("SO/ChapterInfo");
            if (allChapters != null)
            {
                for (int i = 0; i < allChapters.Length; i++)
                {
                    if (allChapters[i] != null && allChapters[i].ChapterID == targetCh)
                    {
                        chapter = allChapters[i];
                        GameModeManager.Instance.SetChapterConfig(chapter);
                        break;
                    }
                }
            }
        }

        if (chapter != null)
        {
            Sprite bgSprite = chapter.LoadBattleBackgroundSprite();
            bgScroller.ApplyBiomeVisual(bgSprite, chapter.BattleBackgroundTint);
        }
        else
        {
            bgScroller.ResetBiomeVisual();
        }
    }

    public void ToggleSkillStance()
    {
        currentSkillStance = currentSkillStance == HeroSkillStance.AegisSingle
            ? HeroSkillStance.WhirlwindAoe
            : HeroSkillStance.AegisSingle;
        gameplayUIManager?.UpdateSkillStanceUI(currentSkillStance);
        string msg = currentSkillStance == HeroSkillStance.AegisSingle
            ? "AUTO STANCE: ULT (Single 2.2x + 15% SHD)"
            : "AUTO STANCE: AOE (All 1.25x + 8% SHD)";
        gameplayUIManager?.ShowNotificationBanner(msg, new Color(0.14f, 0.36f, 0.68f, 0.94f), 0.95f);
    }

    public void ToggleAutoCastSkill()
    {
        autoCastSkill = !autoCastSkill;
        gameplayUIManager?.UpdateAutoSkillUI(autoCastSkill);
        string msg = autoCastSkill
            ? $"AUTO SKILL: ON ({(currentSkillStance == HeroSkillStance.WhirlwindAoe ? "AOE" : "ULT")})"
            : "AUTO SKILL: OFF (Manual AOE / ULT)";
        gameplayUIManager?.ShowNotificationBanner(
            msg,
            autoCastSkill ? new Color(0.16f, 0.56f, 0.34f, 0.94f) : new Color(0.24f, 0.30f, 0.40f, 0.94f),
            0.95f);

        if (autoCastSkill &&
            currentState == GameState.PlayerTurn &&
            player != null &&
            !player.IsDead() &&
            player.IsManaFull &&
            activeEnemies.Exists(e => e != null && !e.IsDead()))
        {
            List<Enemy> living = activeEnemies.FindAll(e => e != null && !e.IsDead());
            HeroSkillStance chosen = ChooseAutoSkillStance(living);
            currentSkillStance = chosen;
            StartCoroutine(CastManualSkillRoutine(chosen));
        }
    }

    private HeroSkillStance ChooseAutoSkillStance(List<Enemy> livingNow)
    {
        if (livingNow == null || livingNow.Count <= 1)
        {
            return HeroSkillStance.AegisSingle;
        }

        if (livingNow.Count >= 3)
        {
            return HeroSkillStance.WhirlwindAoe;
        }

        // Với 2 quái: nếu 1 con sắp chết và con kia trâu/Boss -> dùng ULT kết liễu hoặc dồn sát thương;
        // nếu cả 2 còn nhiều máu -> dùng AOE
        float minHp = float.MaxValue;
        float maxHp = 0f;
        for (int i = 0; i < livingNow.Count; i++)
        {
            float hp = livingNow[i].CurrentHealth;
            if (hp < minHp) minHp = hp;
            if (hp > maxHp) maxHp = hp;
        }

        float baseDmg = player != null ? player.CurrentDamage : 15f;
        if (minHp <= baseDmg * 1.15f && maxHp >= baseDmg * 3.0f)
        {
            return HeroSkillStance.AegisSingle;
        }

        return HeroSkillStance.WhirlwindAoe;
    }

    private Vector3? GetAoeAnchorPosition()
    {
        if (currentWaveSpawnPositions == null || currentWaveSpawnPositions.Length == 0)
        {
            return null;
        }

        if (currentWaveInitialEnemyCount >= 3 && currentWaveSpawnPositions.Length >= 3)
        {
            return currentWaveSpawnPositions[1];
        }

        return currentWaveSpawnPositions[0];
    }

    public void CastManualSkill(HeroSkillStance stance)
    {
        if (currentState != GameState.PlayerTurn) return;
        if (player == null || player.IsDead() || !player.IsManaFull) return;
        if (!activeEnemies.Exists(e => e != null && !e.IsDead())) return;

        currentSkillStance = stance;
        gameplayUIManager?.UpdateSkillStanceUI(currentSkillStance);
        StartCoroutine(CastManualSkillRoutine(stance));
    }

    private IEnumerator CastManualSkillRoutine(HeroSkillStance stance)
    {
        List<Enemy> livingNow = activeEnemies.FindAll(e => e != null && !e.IsDead());
        if (livingNow.Count == 0) yield break;

        Enemy selectedTarget = null;
        if (stance == HeroSkillStance.AegisSingle)
        {
            if (livingNow.Count == 1)
            {
                selectedTarget = livingNow[0];
            }
            else if (enemySelectionManager != null)
            {
                currentState = GameState.SelectingTarget;
                yield return StartCoroutine(
                    enemySelectionManager.SelectTarget(activeEnemies, (t) => selectedTarget = t)
                );
            }
            else
            {
                selectedTarget = livingNow[0];
            }
        }

        currentState = GameState.Matching;
        yield return StartCoroutine(ExecutePlayerSkillRoutine(stance, selectedTarget));

        activeEnemies.RemoveAll(e => e == null || e.IsDead());
        if (activeEnemies.Count == 0)
        {
            currentActingEnemy = null;
            gameGrid?.ClearAllLocks();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayWaveClear();
            StartCoroutine(currentStrategy.OnWaveCleared(this));
            yield break;
        }

        yield return StartCoroutine(TryTriggerDemonKingPhase2Routine());

        RefreshActingEnemyIntent(false);
        if (!player.IsDead())
        {
            currentState = GameState.PlayerTurn;
        }
    }

    private IEnumerator ExecutePlayerSkillRoutine(HeroSkillStance stance, Enemy selectedTarget)
    {
        if (player == null || player.IsDead() || !player.IsManaFull) yield break;
        List<Enemy> livingNow = activeEnemies.FindAll(e => e != null && !e.IsDead());
        if (livingNow.Count == 0) yield break;

        float gemMasteryMult = player.GemPowerMultiplier;
        player.ConsumeAllMana();
        FirstBattleTutorialOverlay.NotifySkillCast();

        if (stance == HeroSkillStance.WhirlwindAoe)
        {
            float whirlShield = Mathf.Round(player.CurrentMaxHealth * whirlwindShieldPercent * 10f) / 10f;
            if (whirlShield > 0f) player.AddShield(whirlShield);

            gameplayUIManager?.ShowNotificationBanner(
                $"AOE SKILL!  +{Mathf.RoundToInt(whirlShield)} SHD",
                new Color(0.58f, 0.24f, 0.78f, 0.94f),
                0.95f);

            List<BaseCharacter> aoeTargets = new List<BaseCharacter>(livingNow.Count);
            for (int i = 0; i < livingNow.Count; i++) aoeTargets.Add(livingNow[i]);

            yield return StartCoroutine(player.PerformWhirlwindSkillSequence(
                aoeTargets,
                whirlwindDamageMultiplier * gemMasteryMult,
                "AOE SKILL!",
                new Color(0.72f, 0.36f, 1f, 1f),
                shieldBreakBonusDamageRatio,
                shieldBreakWeakenRatio,
                GetAoeAnchorPosition()));

            yield return new WaitForSeconds(0.25f);
        }
        else
        {
            Enemy skillTarget = (selectedTarget != null && !selectedTarget.IsDead())
                ? selectedTarget
                : livingNow[0];

            float skillShield = Mathf.Round(player.CurrentMaxHealth * playerSkillShieldPercent * 10f) / 10f;
            if (skillShield > 0f) player.AddShield(skillShield);

            gameplayUIManager?.ShowNotificationBanner(
                $"ULTIMATE!  +{Mathf.RoundToInt(skillShield)} SHD",
                new Color(0.18f, 0.44f, 0.88f, 0.94f),
                0.95f);

            yield return StartCoroutine(player.PerformSkillAttackSequence(
                skillTarget,
                playerSkillDamageMultiplier * gemMasteryMult,
                "ULTIMATE!",
                new Color(0.42f, 0.76f, 1f, 1f),
                0f,
                shieldBreakBonusDamageRatio,
                shieldBreakWeakenRatio));

            if (skillTarget.IsDead() && skillTarget.LastOverkillDamage >= 1f)
            {
                yield return StartCoroutine(RunOverkillCleave(skillTarget, 1.0f));
            }

            yield return new WaitForSeconds(0.25f);
            skillTarget.HideTargetIndicator();
            gameplayUIManager?.HideEnemyInfo();
        }
    }

    private float GetCurrentEnemyShieldPierceRatio()
    {
        EndlessModeStrategy endless = currentStrategy as EndlessModeStrategy;
        return endless != null ? endless.GetEnemyShieldPierceRatio() : 0f;
    }

    public void ToggleBattleSpeed()
    {
        if (currentBattleSpeed < 1.5f) currentBattleSpeed = 2f;
        else if (currentBattleSpeed < 3.5f) currentBattleSpeed = 4f;
        else currentBattleSpeed = 1f;

        int savedInt = Mathf.RoundToInt(currentBattleSpeed);
        PlayerPrefs.SetInt(PREF_COMBAT_SPEED_MULT, savedInt);
        PlayerPrefs.SetInt(PREF_COMBAT_SPEED_2X, savedInt >= 2 ? 1 : 0);
        PlayerPrefs.Save();
        ApplyCurrentTimeScale();
        gameplayUIManager?.UpdateSpeedButtonUI(currentBattleSpeed);
    }

    public void SetBattleSpeed(float speed)
    {
        currentBattleSpeed = speed >= 3.5f ? 4f : (speed >= 1.5f ? 2f : 1f);
        int savedInt = Mathf.RoundToInt(currentBattleSpeed);
        PlayerPrefs.SetInt(PREF_COMBAT_SPEED_MULT, savedInt);
        PlayerPrefs.SetInt(PREF_COMBAT_SPEED_2X, savedInt >= 2 ? 1 : 0);
        PlayerPrefs.Save();
        ApplyCurrentTimeScale();
        gameplayUIManager?.UpdateSpeedButtonUI(currentBattleSpeed);
    }

    public bool DevKillCurrentWave()
    {
        if (currentStrategy == null || player == null || player.IsDead()) return false;
        if (currentState == GameState.Finished) return false;

        StopAllCoroutines();
        if (enemySelectionManager != null) enemySelectionManager.StopAllCoroutines();
        if (bgScroller != null) bgScroller.StopScrolling();
        AudioManager.Instance?.PlayPlayerFootstep(false);

        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            Enemy e = activeEnemies[i];
            if (e != null && !e.IsDead())
            {
                e.HideTargetIndicator();
                e.TakeDamage(999999f, true, player, 1f);
            }
        }
        activeEnemies.RemoveAll(e => e == null || e.IsDead());
        gameplayUIManager?.HideEnemyInfo();

        currentState = GameState.Running;
        ApplyCurrentTimeScale();
        StartCoroutine(currentStrategy.OnWaveCleared(this));
        return true;
    }

    public bool DevInstantWinBattle()
    {
        if (currentStrategy == null || player == null) return false;
        if (currentState == GameState.Finished) return false;

        StopAllCoroutines();
        if (enemySelectionManager != null) enemySelectionManager.StopAllCoroutines();
        if (bgScroller != null) bgScroller.StopScrolling();
        AudioManager.Instance?.PlayPlayerFootstep(false);

        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            Enemy e = activeEnemies[i];
            if (e != null && !e.IsDead())
            {
                e.HideTargetIndicator();
                e.TakeDamage(999999f, true, player, 1f);
            }
        }
        activeEnemies.Clear();
        gameplayUIManager?.HideEnemyInfo();

        if (player.IsDead())
        {
            player.Heal(player.CurrentMaxHealth);
        }

        currentState = GameState.Finished;
        ResetTimeScaleToNormal();
        gameplayUIManager?.ShowVictory(player);
        return true;
    }

    public bool DevFillPlayerMana()
    {
        if (player == null || player.IsDead()) return false;
        player.AddMana(100f);
        FirstBattleTutorialOverlay.NotifyManaFull();
        return true;
    }

    public bool DevFullHealPlayer()
    {
        if (player == null || player.IsDead()) return false;
        player.Heal(player.CurrentMaxHealth);
        player.AddShield(Mathf.Round(player.CurrentMaxHealth * 0.50f));
        return true;
    }

    public void ApplyCurrentTimeScale()
    {
        Time.timeScale = (currentState == GameState.Paused) ? 0f : currentBattleSpeed;
    }

    public void ResetTimeScaleToNormal()
    {
        Time.timeScale = 1f;
    }

    public IEnumerator ExploreRoutine()
    {
        currentState = GameState.Running;

        if (hasCompletedFirstWave && player != null && !player.IsDead())
        {
            player.DecayWaveBuffs(waveBuffDecayRate);
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PlayMusicExplore();

        player.SetRunningAnimation(true);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPlayerFootstep(true);

        if (bgScroller != null) bgScroller.StartScrolling();

        float minWait = Mathf.Max(0.5f, exploreMinDuration);
        float maxWait = Mathf.Max(minWait, exploreMaxDuration);
        float waitTime = Random.Range(minWait, maxWait);

        if (hasCompletedFirstWave && player != null && !player.IsDead() && Random.value < exploreEventChance)
        {
            yield return new WaitForSeconds(waitTime * 0.45f);
            TriggerMidWaveExploreEvent();
            yield return new WaitForSeconds(waitTime * 0.55f);
        }
        else
        {
            yield return new WaitForSeconds(waitTime);
        }

        player.SetRunningAnimation(false);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPlayerFootstep(false);

        if (bgScroller != null) bgScroller.StopScrolling();

        hasCompletedFirstWave = true;
        isFirstTurnOfWave = true;
        isFirstEnemyTurnOfWave = true;

        SpawnEnemies();

        // Phat hoi thoai doi dau Boss (chi tu phat 1 lan cho moi Boss Ai 5/10/15/20, co nut SKIP)
        if (currentStrategy is LevelModeStrategy && currentStrategy.IsBossWave())
        {
            LevelConfig lvCfg = GameModeManager.Instance?.CurrentLevelConfig;
            SecureGameData saveData = DataManager.Instance?.GameData;
            if (lvCfg != null && saveData != null &&
                StoryDatabase.TryGetBossEventForLevel(lvCfg.LevelID, out StoryEventId bossStoryId) &&
                StoryDatabase.TryGetSequence(bossStoryId, out StorySequenceData bossSeq) &&
                !saveData.HasSeenStoryFlag(bossSeq.SeenFlagBit))
            {
                yield return StartCoroutine(StoryDialogueOverlay.PlaySequenceRoutine(bossStoryId, markSeen: true));
                ApplyCurrentTimeScale();
            }
        }

        StartPlayerTurn();
    }

    private void TriggerMidWaveExploreEvent()
    {
        if (player == null || player.IsDead()) return;

        float hpRatio = player.CurrentHealth / Mathf.Max(1f, player.CurrentMaxHealth);
        bool rollHealSpring = hpRatio < 0.99f && (hpRatio < 0.70f ? Random.value < 0.65f : Random.value < 0.45f);

        if (rollHealSpring)
        {
            float healAmount = Mathf.Round(player.CurrentMaxHealth * healingSpringPercent * 10f) / 10f;
            player.Heal(healAmount);
            AudioManager.Instance?.PlayTargetSelected();
            gameplayUIManager?.ShowNotificationBanner(
                $"Healing Spring  +{Mathf.RoundToInt(healAmount)} HP",
                new Color(0.15f, 0.64f, 0.36f, 0.94f));
            return;
        }

        if (Random.value < 0.5f)
        {
            float shieldAmount = Mathf.Round(player.CurrentMaxHealth * shrineShieldPercent * 10f) / 10f;
            player.AddShield(shieldAmount);
            AudioManager.Instance?.PlayTargetSelected();
            gameplayUIManager?.ShowNotificationBanner(
                $"Ancient Shrine  +{Mathf.RoundToInt(shieldAmount)} Shield",
                new Color(0.14f, 0.52f, 0.82f, 0.94f));
        }
        else
        {
            float scale = currentStrategy != null ? currentStrategy.GetDifficultyMultiplier() : 1f;
            int bonusGold = Mathf.Max(5, Mathf.RoundToInt(baseChestGold * scale));
            if (DataManager.Instance != null && DataManager.Instance.GameData != null)
            {
                DataManager.Instance.GameData.AddResources(bonusGold, 0, 0);
                DataManager.Instance.GameData.Save();
            }
            AudioManager.Instance?.PlayWaveClear();
            gameplayUIManager?.ShowNotificationBanner(
                $"Treasure Chest  +{bonusGold} Gold",
                new Color(0.84f, 0.58f, 0.10f, 0.94f));
        }
    }

    private void SpawnEnemies()
    {
        bool isBoss = currentStrategy != null && currentStrategy.IsBossWave();

        if (isBoss)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMusicBattleBoss();
        }
        else
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMusicBattleNormal();
        }

        List<CharacterInfoSO> enemiesToSpawn = currentStrategy.GetEnemiesToSpawn(listEnemySO);

        if (enemiesToSpawn == null || enemiesToSpawn.Count == 0)
        {
            Debug.LogWarning("No enemies to spawn from strategy.");
            return;
        }

        float hpMultiplier = currentStrategy.GetDifficultyMultiplier();
        float dmgMultiplier = currentStrategy.GetDamageDifficultyMultiplier();
        float shieldMultiplier = currentStrategy.GetShieldDifficultyMultiplier();

        EnsureCharacterParent();

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("[BattleManager] spawnPoints chưa được gán!");
            return;
        }

        int spawnCount = Mathf.Min(enemiesToSpawn.Count, spawnPoints.Length);
        BossSkillArchetype? bossArchetype = (isBoss && spawnCount > 0 && enemiesToSpawn[spawnCount - 1] != null)
            ? enemiesToSpawn[spawnCount - 1].bossSkillType
            : (BossSkillArchetype?)null;
        bool hasWideBoss = bossArchetype == BossSkillArchetype.DragonInferno
            || bossArchetype == BossSkillArchetype.DemonKingDominion;
        float wideBossRightX = bossArchetype == BossSkillArchetype.DemonKingDominion ? 2.38f : 2.44f;
        Vector3[] alignedPositions = BuildAlignedEnemyPositions(spawnCount, hasWideBoss, wideBossRightX);
        currentWaveSpawnPositions = alignedPositions;
        currentWaveInitialEnemyCount = spawnCount;

        for (int i = 0; i < spawnCount; i++)
        {
            Enemy newEnemy = PoolingManager.Spawn(enemyPrefab, alignedPositions[i], Quaternion.identity, characterParent);
            newEnemy.InitStat(enemiesToSpawn[i]);
            newEnemy.SetBossFlag(isBoss && i == spawnCount - 1);
            newEnemy.ApplyDifficultyMultiplier(hpMultiplier, dmgMultiplier, shieldMultiplier);
            activeEnemies.Add(newEnemy);
        }

        InitializeWaveEnemyIntents();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayRoundStart();
    }

    /// <summary>
    /// Chuẩn hóa đội hình 1-3 quái nằm trên cùng một đường ngang (bằng trục Y của Player) và cách đều nhau.
    /// </summary>
    private Vector3[] BuildAlignedEnemyPositions(int count, bool hasWideBoss = false, float wideBossRightX = 2.44f)
    {
        float groundY = (player != null) ? player.InitialSpawnY : 2.15f;
        float minX = float.MaxValue;
        float maxX = float.MinValue;

        if (spawnPoints != null)
        {
            foreach (Transform sp in spawnPoints)
            {
                if (sp == null) continue;
                if (sp.position.x < minX) minX = sp.position.x;
                if (sp.position.x > maxX) maxX = sp.position.x;
            }
        }

        if (minX == float.MaxValue || maxX == float.MinValue || Mathf.Approximately(minX, maxX))
        {
            minX = 0.75f;
            maxX = 2.65f;
        }

        float centerX = (minX + maxX) * 0.5f;
        float span = maxX - minX;
        Vector3[] positions = new Vector3[count];

        if (count == 1)
        {
            positions[0] = new Vector3(centerX, groundY, 0f);
        }
        else if (count == 2)
        {
            if (hasWideBoss)
            {
                // Nới rộng khoảng trống cho Boss thân ngang dài (Rồng Đỏ) không đè vào quái trước mặt
                positions[0] = new Vector3(0.65f, groundY, 0f);
                positions[1] = new Vector3(2.26f, groundY, 0f);
            }
            else
            {
                float halfGap = Mathf.Clamp(span * 0.28f, 0.48f, 0.60f);
                positions[0] = new Vector3(centerX - halfGap, groundY, 0f);
                positions[1] = new Vector3(centerX + halfGap, groundY, 0f);
            }
        }
        else
        {
            if (hasWideBoss && count == 3)
            {
                // Đẩy 2 lính sang trái (vẫn cách Hero -2.25 tới 2.30u) và chừa riêng khoảng rộng cho Boss sải cánh lớn (Rồng Đỏ / Quỷ Vương)
                positions[0] = new Vector3(0.05f, groundY, 0f);
                positions[1] = new Vector3(1.08f, groundY, 0f);
                positions[2] = new Vector3(wideBossRightX, groundY, 0f);
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / (count - 1);
                    positions[i] = new Vector3(Mathf.Lerp(minX, maxX, t), groundY, 0f);
                }
            }
        }

        return positions;
    }

    private void InitializeWaveEnemyIntents()
    {
        enemyRotationCursor = 0;
        currentActingEnemy = null;
        int safeBaseCooldown = Mathf.Max(2, baseSupportCooldown);

        for (int i = 0; i < activeEnemies.Count; i++)
        {
            Enemy enemy = activeEnemies[i];
            if (enemy == null) continue;

            bool isLeader = (i == 0);
            int initialCooldown = isLeader ? safeBaseCooldown : (safeBaseCooldown + (i - 1));
            enemy.InitializeIntent(initialCooldown, safeBaseCooldown, isLeader);
            if (isLeader) currentActingEnemy = enemy;
        }
    }

    private void RefreshActingEnemyIntent(bool advanceRotation)
    {
        activeEnemies.RemoveAll(e => e == null || e.IsDead());
        if (activeEnemies.Count == 0)
        {
            currentActingEnemy = null;
            return;
        }

        if (advanceRotation)
        {
            if (currentActingEnemy != null && activeEnemies.Contains(currentActingEnemy))
            {
                int currentIdx = activeEnemies.IndexOf(currentActingEnemy);
                enemyRotationCursor = (currentIdx + 1) % activeEnemies.Count;
            }
            else
            {
                enemyRotationCursor = enemyRotationCursor % activeEnemies.Count;
            }
            currentActingEnemy = activeEnemies[enemyRotationCursor];
        }
        else if (currentActingEnemy == null || currentActingEnemy.IsDead() || !activeEnemies.Contains(currentActingEnemy))
        {
            enemyRotationCursor = enemyRotationCursor % activeEnemies.Count;
            currentActingEnemy = activeEnemies[enemyRotationCursor];
        }

        foreach (Enemy enemy in activeEnemies)
        {
            enemy.SetActingNext(enemy == currentActingEnemy);
        }
    }

    private int currentTurnMatches = 0;
    private int turnDamageGroupCount = 0;
    private int maxDamageMatchCount = 0;
    private int maxAnyMatchCount = 0;
    private float turnDamage = 0f;
    private float turnHealFlat = 0f;
    private float turnHealPercent = 0f;
    private float turnShieldFlat = 0f;
    private float turnShieldPercent = 0f;
    private float turnMana = 0f;
    private float turnCritRate = 0f;
    private float turnCritDamage = 0f;
    private float turnDodge = 0f;
    private bool isFirstTurnOfWave = true;
    private bool isFirstEnemyTurnOfWave = true;
    private bool hasCompletedFirstWave = false;

    private void StartPlayerTurn()
    {
        if (!isFirstTurnOfWave && player != null && !player.IsDead())
        {
            float effectiveShieldDecay = Mathf.Clamp01(shieldTurnDecayRate - player.ShieldDecayReduction);
            player.DecayShield(effectiveShieldDecay);
            // Không trừ Weaken và Boss Lock ở đầu lượt Player để debuff/khóa Boss vừa đặt luôn đủ số lượt thực tế
            player.TickTurnBuffs(includeWeaken: false);
        }
        isFirstTurnOfWave = false;

        currentState = GameState.PlayerTurn;
        currentActionPoints = maxActionPoints;
        ResetTurnAccumulators();
        ObserverManager<EventID>.PostEvent(EventID.OnPlayerTurnStart);
        gameplayUIManager?.UpdateTurnCount(currentActionPoints);
        FirstBattleTutorialOverlay.NotifyPlayerTurnStarted(player, activeEnemies.FindAll(e => e != null && !e.IsDead()).Count);
    }

    private void ResetTurnAccumulators()
    {
        currentTurnMatches = 0;
        turnDamageGroupCount = 0;
        maxDamageMatchCount = 0;
        maxAnyMatchCount = 0;
        turnDamage = 0f;
        turnHealFlat = 0f;
        turnHealPercent = 0f;
        turnShieldFlat = 0f;
        turnShieldPercent = 0f;
        turnMana = 0f;
        turnCritRate = 0f;
        turnCritDamage = 0f;
        turnDodge = 0f;

        if (player != null)
        {
            gameplayUIManager?.ClearPlayerDamagePreview(player.CurrentDamage);
        }
    }

    private static float GetCascadeFalloff(int cascadeStep)
    {
        if (cascadeStep <= 1) return 1.00f;
        if (cascadeStep == 2) return 0.65f;
        if (cascadeStep == 3) return 0.45f;
        return 0.30f;
    }

    private void HandleGemsMatched(object param)
    {
        if (player == null || player.IsDead()) return;

        if (param is MatchEventData data)
        {
            float cascadeFalloff = GetCascadeFalloff(data.CascadeStep);
            float multiplier;
            if (data.IsExtraBlast)
            {
                float blastFactor = extraBlastGemFactor + (currentState != GameState.EnemyTurn && player != null ? player.ExtraBlastBonusFactor : 0f);
                multiplier = blastFactor * cascadeFalloff;
            }
            else
            {
                multiplier = (1f + Mathf.Max(0, data.MatchCount - 3) * multiplierPerGem) * cascadeFalloff;
                currentTurnMatches++;
                FirstBattleTutorialOverlay.NotifyFirstMatch();
                if (data.MatchCount > maxAnyMatchCount)
                {
                    maxAnyMatchCount = data.MatchCount;
                }
                if (data.GemType == GemType.Damage)
                {
                    turnDamageGroupCount++;
                    if (data.MatchCount > maxDamageMatchCount)
                    {
                        maxDamageMatchCount = data.MatchCount;
                    }
                }
            }

            float totalPower = data.PowerValue * multiplier;
            float totalPercent = data.MaxHealthPercent * multiplier;

            switch (data.GemType)
            {
                case GemType.Damage: turnDamage += totalPower; break;
                case GemType.Health:
                    turnHealFlat += totalPower;
                    turnHealPercent += totalPercent;
                    break;
                case GemType.Shield:
                    turnShieldFlat += totalPower;
                    turnShieldPercent += totalPercent;
                    break;
                case GemType.Mana:
                    turnMana += totalPower;
                    break;
                case GemType.CritRate:
                    turnCritRate += totalPower;
                    turnCritDamage += (totalPower / 5f) * critGemBonusCritDamage;
                    break;
                case GemType.Dodge: turnDodge += totalPower; break;
            }

            if (currentState != GameState.EnemyTurn && turnDamage > 0f)
            {
                float comboMult = Mathf.Min(maxComboMultiplier, 1f + Mathf.Max(0, currentTurnMatches - 1) * comboBonusPerMatch);
                float previewDmg = player.CurrentDamage * turnDamage * comboMult * player.GemPowerMultiplier;
                gameplayUIManager?.UpdatePlayerDamagePreview(previewDmg, player.CurrentDamage);
            }
        }
    }

    private void ApplyTurnSupportAndOverflow(BaseCharacter actor, float comboMultiplier, float gemMasteryMult = 1f)
    {
        // Phần % MaxHP chỉ hưởng 50% hệ số tăng thêm từ Gem Mastery để tránh lạm phát hồi/giáp ở Late-Game
        float maxHpPercentScale = 1f + Mathf.Max(0f, gemMasteryMult - 1f) * gemMaxHpScaleWeight;

        if (turnHealFlat > 0f || turnHealPercent > 0f)
        {
            float healAmount = (turnHealFlat * gemMasteryMult + actor.CurrentMaxHealth * turnHealPercent * maxHpPercentScale) * comboMultiplier;
            actor.Heal(healAmount);
        }

        if (turnShieldFlat > 0f || turnShieldPercent > 0f)
        {
            float shieldAmount = (turnShieldFlat * gemMasteryMult + actor.CurrentMaxHealth * turnShieldPercent * maxHpPercentScale) * comboMultiplier;
            actor.AddShield(shieldAmount);
        }

        // Chuyển hóa phần chỉ số vượt trần để không có ngọc vô dụng trên bàn cờ
        if (turnCritRate > 0f)
        {
            float overflow = actor.AddCritRate(turnCritRate);
            if (overflow > 0f)
            {
                turnDamage += (overflow / 5f) * critOverflowToDamageBonus;
            }
        }

        if (turnCritDamage > 0f)
        {
            float overflow = actor.AddCritDamage(turnCritDamage);
            if (overflow > 0f)
            {
                turnDamage += (overflow / 10f) * critOverflowToDamageBonus;
            }
        }

        if (turnDodge > 0f)
        {
            float overflow = actor.AddDodge(turnDodge);
            if (overflow > 0f)
            {
                float bonusShield = (overflow / 3f) * actor.CurrentMaxHealth * dodgeOverflowToShieldPercent;
                actor.AddShield(bonusShield);
            }
        }
    }

    public void OnGridTurnCompleted(bool isPlayer)
    {
        StartCoroutine(TurnCompletedRoutine(isPlayer));
    }

    private IEnumerator TurnCompletedRoutine(bool isPlayer)
    {
        // 1. Execute aggregated turn actions once!
        if (currentTurnMatches > 0)
        {
            float comboMultiplier = Mathf.Min(maxComboMultiplier, 1f + Mathf.Max(0, currentTurnMatches - 1) * comboBonusPerMatch);

            if (isPlayer)
            {
                float gemMasteryMult = player != null ? player.GemPowerMultiplier : 1f;
                ApplyTurnSupportAndOverflow(player, comboMultiplier, gemMasteryMult);

                if (turnMana > 0f && player != null && !player.IsDead())
                {
                    float manaGainMult = 1f + Mathf.Max(0f, player.ManaGainBonusPercent);
                    player.AddMana(turnMana * comboMultiplier * manaGainMult);
                }

                // Nội tại trang bị: Match-4+ hồi máu phụ (Royal/Phoenix Ring) & đẩy lùi hồi chiêu Support địch (Frost Vanguard 6pc)
                if (maxAnyMatchCount >= 4 && player != null)
                {
                    if (player.Match4BonusHeal > 0f)
                    {
                        player.Heal(player.Match4BonusHeal);
                    }
                    if (player.Match4DelaySupportTurns > 0)
                    {
                        for (int i = 0; i < activeEnemies.Count; i++)
                        {
                            Enemy e = activeEnemies[i];
                            if (e != null && !e.IsDead() && e != currentActingEnemy)
                            {
                                e.DelaySupportCooldown(player.Match4DelaySupportTurns);
                            }
                        }
                    }
                }

                bool willCastSkill = autoCastSkill && player != null && !player.IsDead() && player.IsManaFull;
                bool useWhirlwind = willCastSkill && currentSkillStance == HeroSkillStance.WhirlwindAoe;
                bool needsSingleTarget = turnDamage > 0f || (willCastSkill && !useWhirlwind);

                if ((needsSingleTarget || willCastSkill) && activeEnemies.Exists(e => e != null && !e.IsDead()))
                {
                    Enemy selectedTarget = null;
                    if (needsSingleTarget)
                    {
                        currentState = GameState.SelectingTarget;
                        if (enemySelectionManager != null)
                        {
                            yield return StartCoroutine(
                                enemySelectionManager.SelectTarget(activeEnemies, (t) => selectedTarget = t)
                            );
                        }
                        else
                        {
                            selectedTarget = activeEnemies.Find(e => e != null && !e.IsDead());
                        }
                    }

                    currentState = GameState.Matching;

                    if (turnDamage > 0f && selectedTarget != null && !selectedTarget.IsDead())
                    {
                        gameplayUIManager?.ShowEnemyInfo(selectedTarget);
                        yield return StartCoroutine(player.PerformAttackSequence(
                            selectedTarget,
                            turnDamage * comboMultiplier * gemMasteryMult,
                            0f,
                            shieldBreakBonusDamageRatio,
                            shieldBreakWeakenRatio));

                        bool allowOverkillCleave = turnDamageGroupCount >= 2 || maxDamageMatchCount >= 4;
                        if (allowOverkillCleave && selectedTarget.IsDead() && selectedTarget.LastOverkillDamage >= 1f)
                        {
                            float effectiveCleave = Mathf.Clamp(overkillCleaveRatio + (player != null ? player.OverkillCleaveBonusRatio : 0f), 0f, 1f);
                            yield return StartCoroutine(RunOverkillCleave(selectedTarget, effectiveCleave));
                        }

                        yield return new WaitForSeconds(0.22f);
                        selectedTarget.HideTargetIndicator();
                        gameplayUIManager?.HideEnemyInfo();
                    }

                    // Tự xả Skill khi AUTO bật & đầy 100 MP (tự chọn ULT hoặc AOE theo số lượng & máu quái)
                    if (willCastSkill && player != null && !player.IsDead() && player.IsManaFull)
                    {
                        List<Enemy> livingAuto = activeEnemies.FindAll(e => e != null && !e.IsDead());
                        HeroSkillStance autoStance = ChooseAutoSkillStance(livingAuto);
                        currentSkillStance = autoStance;
                        yield return StartCoroutine(ExecutePlayerSkillRoutine(autoStance, selectedTarget));
                    }
                }

                // Phản đòn Thanh Tẩy Ngọc Nguyền Hồn của Quỷ Vương (+8 MP/viên & Phá Khiên / Sát thương phản hồn)
                yield return StartCoroutine(ResolvePurifiedSoulGemsRoutine());

                // Kiểm tra chuyển Phase 2 của Quỷ Vương ngay sau đòn đánh/thanh tẩy của người chơi (<= 50% HP)
                yield return StartCoroutine(TryTriggerDemonKingPhase2Routine());
            }
            else
            {
                // Enemy turn actions (Quái chủ công theo vòng xoay + Mana/Boss Hazard + Endless Armor Sunder)
                Enemy actingEnemy = (currentActingEnemy != null && !currentActingEnemy.IsDead())
                    ? currentActingEnemy
                    : activeEnemies.Find(e => e != null && !e.IsDead());

                if (actingEnemy != null && player != null && !player.IsDead())
                {
                    ApplyTurnSupportAndOverflow(actingEnemy, comboMultiplier, 1f);
                    float enemySunder = GetCurrentEnemyShieldPierceRatio();

                    if (turnMana > 0f)
                    {
                        float gainedMana = turnMana * comboMultiplier;
                        actingEnemy.AddMana(gainedMana);

                        if (!actingEnemy.IsBoss && bossMinionManaShareRatio > 0f)
                        {
                            Enemy livingBoss = activeEnemies.Find(e => e != null && !e.IsDead() && e.IsBoss);
                            if (livingBoss != null)
                            {
                                livingBoss.AddMana(gainedMana * bossMinionManaShareRatio);
                            }
                        }
                    }

                    Enemy skillCaster = null;
                    if (actingEnemy.IsManaFull)
                    {
                        skillCaster = actingEnemy;
                    }
                    else
                    {
                        Enemy readyBoss = activeEnemies.Find(e => e != null && !e.IsDead() && e.IsBoss && e.IsManaFull);
                        if (readyBoss != null) skillCaster = readyBoss;
                    }

                    bool enemySkillFired = false;
                    if (skillCaster != null && !player.IsDead())
                    {
                        enemySkillFired = true;
                        skillCaster.ConsumeAllMana();

                        if (skillCaster.IsBoss)
                        {
                            BossSkillArchetype bossArchetype = skillCaster.BossSkillType;
                            float skillDmgMult = bossSkillDamageMultiplier;
                            float skillPierce = enemySunder;
                            string bannerText = "BOSS SKILL!";
                            string skillPopupLabel = "BOSS SKILL!";
                            Color bannerColor = new Color(0.76f, 0.16f, 0.14f, 0.94f);
                            Color popupColor = new Color(1f, 0.34f, 0.18f, 1f);
                            bool useRangedSpellCast = false;
                            bool useDragonBreathCast = false;
                            bool useDemonSoulBreathCast = false;
                            int postSkillLockCount = 0;
                            int postSkillBurnCount = 0;
                            int postSkillSoulCorruptCount = 0;
                            Color postSkillLockTint = new Color(0.76f, 0.34f, 1.00f, 1f);

                            switch (bossArchetype)
                            {
                                case BossSkillArchetype.SandstormDrain:
                                {
                                    // Ch.2 Boss Sa Mạc (BringerOfDeath): Đứng cast Spell 16 frame + Hút 35 MP + Vòng nguyền Weaken 25% (2T) + Khóa xích tím 2 ô sau khi Spell giáng xuống
                                    useRangedSpellCast = true;
                                    postSkillLockCount = bossLockTileCount;
                                    postSkillLockTint = new Color(0.76f, 0.34f, 1.00f, 1f);
                                    float drained = player.DrainMana(35f, true);
                                    player.ApplyWeaken(0.25f, 2, isCurseVisual: true);
                                    skillDmgMult = Mathf.Max(bossSkillDamageMultiplier, 1.80f);
                                    bannerText = drained >= 1f
                                        ? $"CURSED SPELL!  -{Mathf.RoundToInt(drained)} MP · CURSE 2T · {postSkillLockCount} LOCKED"
                                        : $"CURSED SPELL!  CURSE -25% ATK · {postSkillLockCount} LOCKED";
                                    skillPopupLabel = "CURSE SPELL!";
                                    bannerColor = new Color(0.42f, 0.14f, 0.62f, 0.96f);
                                    popupColor = new Color(0.84f, 0.38f, 1.00f, 1f);
                                    break;
                                }

                                case BossSkillArchetype.DragonInferno:
                                {
                                    // Ch.3 Boss Rồng Đỏ: Đứng phun lửa tầm xa (1.65x DMG, xuyên 15% Khiên) + đốt 3 Ngọc Cháy hẹn giờ 2 lượt
                                    useDragonBreathCast = true;
                                    postSkillBurnCount = 3;
                                    skillPierce = Mathf.Clamp(enemySunder + 0.15f, 0f, 0.75f);
                                    skillDmgMult = Mathf.Min(bossSkillDamageMultiplier, 1.65f);
                                    bannerText = $"DRAGON INFERNO!  PIERCE 15% · {postSkillBurnCount} BURNING GEMS (2T)";
                                    skillPopupLabel = "INFERNO!";
                                    bannerColor = new Color(0.82f, 0.20f, 0.08f, 0.96f);
                                    popupColor = new Color(1f, 0.42f, 0.12f, 1f);
                                    break;
                                }

                                case BossSkillArchetype.DemonKingDominion:
                                {
                                    // Ch.4 Boss Cuối Quỷ Vương: Đứng phun Lửa Hồn Xanh tầm xa (1.75x DMG, xuyên 20% Khiên) + Nguyền Hồn 4 viên ngọc (2T)
                                    useDemonSoulBreathCast = true;
                                    postSkillSoulCorruptCount = 4;
                                    skillPierce = Mathf.Clamp(enemySunder + 0.20f, 0f, 0.75f);
                                    skillDmgMult = Mathf.Max(bossSkillDamageMultiplier, 1.75f);
                                    bannerText = $"SOUL DOMINION!  PIERCE 20% · {postSkillSoulCorruptCount} CURSED GEMS (2T)";
                                    skillPopupLabel = "SOUL DOMINION!";
                                    bannerColor = new Color(0.16f, 0.24f, 0.58f, 0.96f);
                                    popupColor = new Color(0.32f, 0.94f, 1.00f, 1f);
                                    break;
                                }

                                default: // BossSkillArchetype.StoneLock (Ch.1 Stone Golem — Ném tảng đá vỡ 3x3 & hấp thụ 9 viên ngọc cân bằng)
                                {
                                    bannerColor = new Color(0.66f, 0.36f, 0.12f, 0.95f);
                                    popupColor = new Color(0.98f, 0.64f, 0.22f, 1f);
                                    skillPopupLabel = "BOULDER SMASH!";

                                    GameGrid.BossBoulderResult smashResult = default;
                                    if (gameGrid != null && gameGrid.TrySelectBestBossBoulderCenter(out Vector2Int centerCell, out Vector3 centerWorld))
                                    {
                                        gameplayUIManager?.ShowNotificationBanner("BOULDER SMASH!  3×3 BOARD IMPACT", bannerColor, 0.85f);
                                        if (AudioManager.Instance != null) AudioManager.Instance.PlayAttackCritSwing();

                                        if (CombatVFXManager.Instance != null)
                                        {
                                            yield return StartCoroutine(CombatVFXManager.Instance.PlayBoulderThrowRoutine(
                                                skillCaster.transform.position,
                                                centerWorld,
                                                0.44f));
                                        }

                                        if (AudioManager.Instance != null) AudioManager.Instance.PlayAttackHit();
                                        yield return StartCoroutine(gameGrid.ExecuteBossBoulderSmashRoutine(centerCell, r => smashResult = r));
                                    }

                                    // Hấp thụ có ngưỡng 9 viên ngọc vừa đập vỡ: Khiên, Hồi máu, Bonus DMG và hoàn nhẹ Mana
                                    float shieldRatio = 0.08f + Mathf.Min(0.18f, (smashResult.ShieldCount + smashResult.DodgeCount) * 0.03f);
                                    float bossShield = Mathf.Round(skillCaster.CurrentMaxHealth * shieldRatio * 10f) / 10f;
                                    if (bossShield > 0f) skillCaster.AddShield(bossShield);

                                    float healRatio = Mathf.Min(0.12f, smashResult.HealthCount * 0.03f);
                                    float bossHeal = Mathf.Round(skillCaster.CurrentMaxHealth * healRatio * 10f) / 10f;
                                    if (bossHeal > 0f) skillCaster.Heal(bossHeal);

                                    float manaRefund = Mathf.Min(24f, smashResult.ManaCount * 6f);
                                    if (manaRefund > 0f) skillCaster.AddMana(manaRefund, false);

                                    float dmgBonus = Mathf.Min(0.50f, (smashResult.DamageCount + smashResult.CritCount) * 0.11f);
                                    skillDmgMult = Mathf.Max(1.50f, bossSkillDamageMultiplier - 0.25f) + dmgBonus;

                                    List<string> absorbTags = new List<string>(4);
                                    absorbTags.Add($"+{Mathf.RoundToInt(shieldRatio * 100f)}% SHD");
                                    if (healRatio > 0.001f) absorbTags.Add($"+{Mathf.RoundToInt(healRatio * 100f)}% HP");
                                    if (manaRefund >= 1f) absorbTags.Add($"+{Mathf.RoundToInt(manaRefund)} MP");
                                    absorbTags.Add($"{skillDmgMult:0.00}× DMG");
                                    bannerText = $"BOULDER 3×3!  {string.Join(" · ", absorbTags)}";
                                    break;
                                }
                            }

                            gameplayUIManager?.ShowNotificationBanner(bannerText, bannerColor, 1.20f);

                            if (useRangedSpellCast)
                            {
                                yield return StartCoroutine(skillCaster.PerformRangedSpellSkillSequence(
                                    player,
                                    skillDmgMult,
                                    skillPopupLabel,
                                    popupColor,
                                    skillPierce,
                                    shieldBreakBonusDamageRatio,
                                    shieldBreakWeakenRatio));
                            }
                            else if (useDragonBreathCast)
                            {
                                yield return StartCoroutine(skillCaster.PerformDragonBreathSkillSequence(
                                    player,
                                    skillDmgMult,
                                    skillPopupLabel,
                                    popupColor,
                                    skillPierce,
                                    shieldBreakBonusDamageRatio,
                                    shieldBreakWeakenRatio));
                            }
                            else if (useDemonSoulBreathCast)
                            {
                                yield return StartCoroutine(skillCaster.PerformDemonSoulBreathSkillSequence(
                                    player,
                                    skillDmgMult,
                                    skillPopupLabel,
                                    popupColor,
                                    skillPierce,
                                    shieldBreakBonusDamageRatio,
                                    shieldBreakWeakenRatio));
                            }
                            else
                            {
                                yield return StartCoroutine(skillCaster.PerformSkillAttackSequence(
                                    player,
                                    skillDmgMult,
                                    skillPopupLabel,
                                    popupColor,
                                    skillPierce,
                                    shieldBreakBonusDamageRatio,
                                    shieldBreakWeakenRatio));
                            }

                            if (postSkillLockCount > 0 && gameGrid != null && !player.IsDead())
                            {
                                gameGrid.ApplyBossLockHazard(postSkillLockCount, bossLockDurationTurns, postSkillLockTint);
                            }

                            if (postSkillBurnCount > 0 && gameGrid != null && !player.IsDead())
                            {
                                List<Vector3> ignitedPos = new List<Vector3>(postSkillBurnCount);
                                gameGrid.ApplyBossBurnHazard(postSkillBurnCount, 2, ignitedPos);
                                if (CombatVFXManager.Instance != null)
                                {
                                    Color fireCol = new Color(1.00f, 0.44f, 0.10f, 1f);
                                    for (int bi = 0; bi < ignitedPos.Count; bi++)
                                    {
                                        CombatVFXManager.Instance.PlayEmberBoltEffect(
                                            skillCaster.transform.position + new Vector3(-0.6f, 0.2f, 0f),
                                            ignitedPos[bi],
                                            fireCol,
                                            0.26f);
                                    }
                                }
                            }

                            if (postSkillSoulCorruptCount > 0 && gameGrid != null && !player.IsDead())
                            {
                                List<Vector3> cursedPos = new List<Vector3>(postSkillSoulCorruptCount);
                                gameGrid.ApplyBossSoulCorruptHazard(postSkillSoulCorruptCount, 2, cursedPos);
                                if (CombatVFXManager.Instance != null)
                                {
                                    Color soulCol = new Color(0.28f, 0.92f, 1.00f, 1f);
                                    for (int ci = 0; ci < cursedPos.Count; ci++)
                                    {
                                        CombatVFXManager.Instance.PlaySoulBoltEffect(
                                            skillCaster.transform.position + new Vector3(-0.5f, 0.3f, 0f),
                                            cursedPos[ci],
                                            soulCol,
                                            0.28f);
                                    }
                                }
                            }
                        }
                        else
                        {
                            yield return StartCoroutine(skillCaster.PerformSkillAttackSequence(
                                player,
                                enemySkillDamageMultiplier,
                                "SKILL!",
                                new Color(1f, 0.66f, 0.18f, 1f),
                                enemySunder,
                                shieldBreakBonusDamageRatio,
                                shieldBreakWeakenRatio));
                        }
                        yield return new WaitForSeconds(0.25f);
                    }

                    if (!player.IsDead() && actingEnemy != skillCaster)
                    {
                        if (turnDamage > 0f)
                        {
                            yield return StartCoroutine(actingEnemy.PerformAttackSequence(
                                player,
                                turnDamage * comboMultiplier,
                                enemySunder,
                                shieldBreakBonusDamageRatio,
                                shieldBreakWeakenRatio));
                            yield return new WaitForSeconds(0.3f);
                        }
                        else if (!enemySkillFired && enemyBasicAttackFallbackMultiplier > 0f)
                        {
                            yield return StartCoroutine(actingEnemy.PerformAttackSequence(
                                player,
                                enemyBasicAttackFallbackMultiplier,
                                enemySunder,
                                shieldBreakBonusDamageRatio,
                                shieldBreakWeakenRatio));
                            yield return new WaitForSeconds(0.25f);
                        }
                    }

                    actingEnemy.ResetSupportCooldown();

                    List<Enemy> supporters = activeEnemies.FindAll(e => e != null && !e.IsDead() && e != actingEnemy && e != skillCaster);
                    foreach (Enemy supporter in supporters)
                    {
                        if (player == null || player.IsDead()) break;

                        if (supporter.TickSupportCooldown())
                        {
                            yield return StartCoroutine(supporter.PerformAttackSequence(
                                player,
                                supportStrikeDamageMultiplier,
                                enemySunder,
                                shieldBreakBonusDamageRatio,
                                shieldBreakWeakenRatio));
                            yield return new WaitForSeconds(0.2f);
                        }
                    }
                }
            }
        }

        ResetTurnAccumulators();

        activeEnemies.RemoveAll(e => e == null || e.IsDead());

        if (activeEnemies.Count == 0)
        {
            currentActingEnemy = null;
            gameGrid?.ClearAllLocks();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayWaveClear();
            StartCoroutine(currentStrategy.OnWaveCleared(this));
            yield break;
        }

        if (isPlayer)
        {
            RefreshActingEnemyIntent(false);
            currentActionPoints--;
            gameplayUIManager?.UpdateTurnCount(currentActionPoints);

            if (currentActionPoints <= 0 && !player.IsDead())
            {
                // Chỉ giảm số lượt khóa ngọc, Ngọc Cháy và Weaken sau khi người chơi thực sự hoàn tất lượt của mình
                gameGrid?.TickLockedGems();
                player.TickWeakenTurn();

                if (gameGrid != null && gameGrid.HasAnyBurningGems())
                {
                    yield return StartCoroutine(ResolveBurningGemDetonationsRoutine());
                }

                if (gameGrid != null && gameGrid.HasAnySoulCorruptedGems() && player != null && !player.IsDead())
                {
                    yield return StartCoroutine(ResolveSoulCorruptedGemsRoutine());
                }

                if (player == null || player.IsDead())
                {
                    currentState = GameState.Finished;
                    gameplayUIManager?.ShowGameOver(player);
                    yield break;
                }

                StartCoroutine(EnemyTurnRoutine());
            }
            else if (!player.IsDead())
            {
                currentState = GameState.PlayerTurn;
            }
        }
        else
        {
            // Enemy turn completed -> xoay vòng Quái chủ công sang mục tiêu kế tiếp
            if (!currentStrategy.IsGameOver(player))
            {
                RefreshActingEnemyIntent(true);
                StartPlayerTurn();
            }
            else
            {
                currentState = GameState.Finished;
                gameplayUIManager?.ShowGameOver(player);
            }
        }
    }

    private IEnumerator ResolveBurningGemDetonationsRoutine()
    {
        if (gameGrid == null || player == null || player.IsDead()) yield break;

        List<GameGrid.DetonatedBurnGem> detonated = null;
        yield return StartCoroutine(gameGrid.TickAndDetonateBurningGemsRoutine(list => detonated = list));

        if (detonated == null || detonated.Count == 0 || player.IsDead()) yield break;

        Enemy dragon = activeEnemies.Find(e => e != null && !e.IsDead() && e.IsBoss)
            ?? activeEnemies.Find(e => e != null && !e.IsDead());

        if (AudioManager.Instance != null) AudioManager.Instance.PlayAttackHit();

        Color fireCol = new Color(1.00f, 0.42f, 0.08f, 1f);
        float maxTotalBurnDmg = Mathf.Max(10f, Mathf.Round(player.CurrentMaxHealth * 0.12f * 10f) / 10f);
        float totalBurnDmg = 0f;
        int totalBlastedTiles = 0;
        int totalCritBuff = 0;
        int totalShdPct = 0;
        int totalHealPct = 0;
        int totalManaGain = 0;

        for (int i = 0; i < detonated.Count; i++)
        {
            if (player.IsDead()) break;
            GameGrid.DetonatedBurnGem bomb = detonated[i];
            totalBlastedTiles += 1 + bomb.ExtraCrossBlasted;

            CombatVFXManager.Instance?.PlayEmberBoltEffect(bomb.WorldPos, player.transform.position, fireCol, 0.24f);

            // Sát thương nổ cân bằng: 5% MaxHP mỗi bom (xuyên 15% Khiên), trần tổng 12% MaxHP mỗi lượt
            float remainingCap = Mathf.Max(0f, maxTotalBurnDmg - totalBurnDmg);
            float burnDmg = Mathf.Min(remainingCap, Mathf.Max(5f, Mathf.Round(player.CurrentMaxHealth * 0.05f * 10f) / 10f));
            if (burnDmg >= 0.5f)
            {
                totalBurnDmg += burnDmg;
                player.TakeDamage(burnDmg, false, dragon, 0.15f, 0f, 0f);
            }

            // Buff Rồng vừa phải và có trần, không cộng dồn mana vô hạn từ các ô nổ lan
            if (dragon != null && !dragon.IsDead())
            {
                CombatVFXManager.Instance?.PlayEmberBoltEffect(bomb.WorldPos, dragon.transform.position, new Color(1f, 0.78f, 0.22f, 1f), 0.28f);
                switch (bomb.GemType)
                {
                    case GemType.Damage:
                    case GemType.CritRate:
                        if (totalCritBuff < 12)
                        {
                            int add = Mathf.Min(6, 12 - totalCritBuff);
                            dragon.AddCritRate(add);
                            totalCritBuff += add;
                        }
                        break;
                    case GemType.Shield:
                    case GemType.Dodge:
                        if (totalShdPct < 10)
                        {
                            int add = Mathf.Min(5, 10 - totalShdPct);
                            dragon.AddShield(Mathf.Round(dragon.CurrentMaxHealth * (add * 0.01f) * 10f) / 10f);
                            totalShdPct += add;
                        }
                        break;
                    case GemType.Health:
                        if (totalHealPct < 6)
                        {
                            int add = Mathf.Min(3, 6 - totalHealPct);
                            dragon.Heal(Mathf.Round(dragon.CurrentMaxHealth * (add * 0.01f) * 10f) / 10f);
                            totalHealPct += add;
                        }
                        break;
                    case GemType.Mana:
                        if (totalManaGain < 15)
                        {
                            int add = Mathf.Min(10, 15 - totalManaGain);
                            dragon.AddMana(add, false);
                            totalManaGain += add;
                        }
                        break;
                }
            }
        }

        List<string> tags = new List<string>(6);
        tags.Add($"{totalBlastedTiles} TILES");
        tags.Add($"-{Mathf.RoundToInt(totalBurnDmg)} HP");
        if (totalShdPct > 0) tags.Add($"+{totalShdPct}% SHD");
        if (totalHealPct > 0) tags.Add($"+{totalHealPct}% HP");
        if (totalCritBuff > 0) tags.Add($"+{totalCritBuff}% CRIT");
        if (totalManaGain > 0) tags.Add($"+{totalManaGain} MP");

        gameplayUIManager?.ShowNotificationBanner(
            $"INFERNO CROSS ({detonated.Count})!  {string.Join(" · ", tags)}",
            new Color(0.86f, 0.24f, 0.06f, 0.96f),
            1.25f);

        yield return new WaitForSeconds(0.32f);
    }

    private IEnumerator ResolvePurifiedSoulGemsRoutine()
    {
        if (gameGrid == null || player == null || player.IsDead()) yield break;
        List<Vector3> purified = gameGrid.ConsumePurifiedSoulGemPositions();
        if (purified == null || purified.Count == 0) yield break;

        int count = purified.Count;
        float manaGain = Mathf.Min(24f, count * 8f);
        player.AddMana(manaGain, showPopup: true);

        Enemy boss = activeEnemies.Find(e => e != null && !e.IsDead() && e.IsBoss && e.BossSkillType == BossSkillArchetype.DemonKingDominion)
            ?? activeEnemies.Find(e => e != null && !e.IsDead() && e.IsBoss)
            ?? activeEnemies.Find(e => e != null && !e.IsDead());

        Color purifyCol = new Color(0.54f, 0.98f, 1.00f, 1f);
        Color shatterGold = new Color(1.00f, 0.88f, 0.36f, 1f);
        float totalShieldStripped = 0f;
        float totalShatterDmg = 0f;

        if (boss != null && !boss.IsDead())
        {
            float maxShatterDmg = Mathf.Round(boss.CurrentMaxHealth * 0.10f * 10f) / 10f;
            for (int i = 0; i < purified.Count; i++)
            {
                if (boss.IsDead()) break;
                CombatVFXManager.Instance?.PlaySoulBoltEffect(purified[i], player.transform.position, purifyCol, 0.22f);
                CombatVFXManager.Instance?.PlaySoulBoltEffect(purified[i], boss.transform.position, shatterGold, 0.26f);

                if (boss.CurrentShield > 0.5f)
                {
                    float stripAmt = Mathf.Round(boss.CurrentMaxHealth * 0.06f * 10f) / 10f;
                    totalShieldStripped += boss.StripShield(stripAmt, showPopup: true);
                }
                else
                {
                    float remainDmg = Mathf.Max(0f, maxShatterDmg - totalShatterDmg);
                    float shatterAmt = Mathf.Min(remainDmg, Mathf.Max(6f, Mathf.Round(boss.CurrentMaxHealth * 0.025f * 10f) / 10f));
                    if (shatterAmt >= 0.5f)
                    {
                        totalShatterDmg += shatterAmt;
                        boss.TakeDamage(shatterAmt, false, player, 1f, 0f, 0f);
                    }
                }
            }
        }
        else
        {
            for (int i = 0; i < purified.Count; i++)
            {
                CombatVFXManager.Instance?.PlaySoulBoltEffect(purified[i], player.transform.position, purifyCol, 0.22f);
            }
        }

        List<string> tags = new List<string>(3);
        tags.Add($"+{Mathf.RoundToInt(manaGain)} MP");
        if (totalShieldStripped >= 0.5f) tags.Add($"-{Mathf.RoundToInt(totalShieldStripped)} BOSS SHD");
        if (totalShatterDmg >= 0.5f) tags.Add($"-{Mathf.RoundToInt(totalShatterDmg)} SHATTER");

        gameplayUIManager?.ShowNotificationBanner(
            $"SOUL PURIFIED (×{count})!  {string.Join(" · ", tags)}",
            new Color(0.14f, 0.54f, 0.72f, 0.96f),
            1.05f);

        yield return new WaitForSeconds(0.24f);
    }

    private IEnumerator ResolveSoulCorruptedGemsRoutine()
    {
        if (gameGrid == null || player == null || player.IsDead()) yield break;

        List<Vector3> siphoned = null;
        yield return StartCoroutine(gameGrid.TickAndCollectSoulCorruptedGemsRoutine(list => siphoned = list));

        if (siphoned == null || siphoned.Count == 0 || player.IsDead()) yield break;

        Enemy demon = activeEnemies.Find(e => e != null && !e.IsDead() && e.IsBoss)
            ?? activeEnemies.Find(e => e != null && !e.IsDead());

        if (AudioManager.Instance != null) AudioManager.Instance.PlayAttackHit();

        Color soulCyan = new Color(0.26f, 0.92f, 1.00f, 1f);
        Color soulViolet = new Color(0.58f, 0.26f, 1.00f, 1f);

        float maxTotalSiphonDmg = Mathf.Max(10f, Mathf.Round(player.CurrentMaxHealth * 0.10f * 10f) / 10f);
        float totalSiphonDmg = 0f;
        int totalBossHealPct = 0;
        int totalBossShieldPct = 0;

        for (int i = 0; i < siphoned.Count; i++)
        {
            if (player.IsDead()) break;
            Vector3 gemPos = siphoned[i];

            CombatVFXManager.Instance?.PlaySoulBoltEffect(gemPos, player.transform.position, soulViolet, 0.24f);

            float remainCap = Mathf.Max(0f, maxTotalSiphonDmg - totalSiphonDmg);
            float drainDmg = Mathf.Min(remainCap, Mathf.Max(5f, Mathf.Round(player.CurrentMaxHealth * 0.03f * 10f) / 10f));
            if (drainDmg >= 0.5f)
            {
                totalSiphonDmg += drainDmg;
                player.TakeDamage(drainDmg, false, demon, 0.15f, 0f, 0f);
            }

            if (demon != null && !demon.IsDead())
            {
                CombatVFXManager.Instance?.PlaySoulBoltEffect(gemPos, demon.transform.position, soulCyan, 0.28f);
                if (totalBossHealPct < 7)
                {
                    int addHeal = Mathf.Min(2, 7 - totalBossHealPct);
                    demon.Heal(Mathf.Round(demon.CurrentMaxHealth * (addHeal * 0.01f) * 10f) / 10f);
                    totalBossHealPct += addHeal;
                }
                if (totalBossShieldPct < 8)
                {
                    int addShd = Mathf.Min(3, 8 - totalBossShieldPct);
                    demon.AddShield(Mathf.Round(demon.CurrentMaxHealth * (addShd * 0.01f) * 10f) / 10f);
                    totalBossShieldPct += addShd;
                }
            }
        }

        List<string> tags = new List<string>(4);
        tags.Add($"-{Mathf.RoundToInt(totalSiphonDmg)} HP");
        if (totalBossHealPct > 0) tags.Add($"BOSS +{totalBossHealPct}% HP");
        if (totalBossShieldPct > 0) tags.Add($"BOSS +{totalBossShieldPct}% SHD");

        gameplayUIManager?.ShowNotificationBanner(
            $"SOUL SIPHON (×{siphoned.Count})!  {string.Join(" · ", tags)}",
            new Color(0.24f, 0.16f, 0.58f, 0.96f),
            1.10f);

        yield return new WaitForSeconds(0.26f);
    }

    private IEnumerator TryTriggerDemonKingPhase2Routine()
    {
        if (player == null || player.IsDead()) yield break;

        Enemy demon = activeEnemies.Find(e =>
            e != null && !e.IsDead() && e.IsBoss &&
            e.BossSkillType == BossSkillArchetype.DemonKingDominion &&
            !e.IsPhase2Active &&
            e.CurrentHealth <= e.CurrentMaxHealth * 0.50f);

        if (demon == null) yield break;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayAttackCritSwing();

        demon.ActivatePhase2(0.15f);

        float phase2Shield = Mathf.Round(demon.CurrentMaxHealth * 0.15f * 10f) / 10f;
        if (phase2Shield > 0f) demon.AddShield(phase2Shield);

        int corrupted = 0;
        if (gameGrid != null)
        {
            List<Vector3> cursedPos = new List<Vector3>(3);
            corrupted = gameGrid.ApplyBossSoulCorruptHazard(3, 2, cursedPos);
            if (CombatVFXManager.Instance != null)
            {
                Color soulCol = new Color(0.32f, 0.94f, 1.00f, 1f);
                for (int i = 0; i < cursedPos.Count; i++)
                {
                    CombatVFXManager.Instance.PlaySoulBoltEffect(
                        demon.transform.position + new Vector3(-0.5f, 0.3f, 0f),
                        cursedPos[i],
                        soulCol,
                        0.28f);
                }
            }
        }

        gameplayUIManager?.ShowNotificationBanner(
            $"PHASE 2 · ABYSSAL SOVEREIGN!  +15% SHD · +15% ATK · {corrupted} CURSED",
            new Color(0.20f, 0.14f, 0.56f, 0.98f),
            1.40f);

        yield return new WaitForSeconds(0.45f);
    }

    private IEnumerator RunOverkillCleave(Enemy killedTarget, float cleaveRatio)
    {
        float cleaveDamage = Mathf.Round(killedTarget.LastOverkillDamage * cleaveRatio * 10f) / 10f;
        Enemy previousTarget = killedTarget;
        int cleaveHops = 0;

        while (cleaveDamage >= 1f && cleaveHops < 2)
        {
            Enemy cleaveTarget = activeEnemies.Find(e => e != null && e != previousTarget && !e.IsDead());
            if (cleaveTarget == null) break;

            cleaveHops++;
            yield return new WaitForSeconds(0.15f);
            AudioManager.Instance?.PlayAttackHit();
            cleaveTarget.TakeDamage(cleaveDamage, false);

            if (cleaveTarget.IsDead() && cleaveTarget.LastOverkillDamage >= 1f)
            {
                previousTarget = cleaveTarget;
                cleaveDamage = Mathf.Round(cleaveTarget.LastOverkillDamage * cleaveRatio * 10f) / 10f;
            }
            else
            {
                break;
            }
        }
    }

    private IEnumerator EnemyTurnRoutine()
    {
        currentState = GameState.EnemyTurn;
        yield return new WaitForSeconds(0.6f);

        ObserverManager<EventID>.PostEvent(EventID.OnEnemyTurnStart);

        activeEnemies.RemoveAll(e => e == null || e.IsDead());
        if (activeEnemies.Count == 0 || player == null || player.IsDead()) yield break;

        if (!isFirstEnemyTurnOfWave)
        {
            foreach (var enemy in activeEnemies)
            {
                if (enemy != null && !enemy.IsDead())
                {
                    enemy.DecayShield(shieldTurnDecayRate);
                    enemy.TickTurnBuffs();
                }
            }
        }
        isFirstEnemyTurnOfWave = false;

        RefreshActingEnemyIntent(false);
        Enemy actingEnemy = currentActingEnemy != null ? currentActingEnemy : activeEnemies[0];

        // 1. AI selects best move from board
        var possibleMoves = (gameGrid != null) ? gameGrid.FindAllPossibleMoves() : null;

        if (possibleMoves != null && possibleMoves.Count > 0)
        {
            GameGrid.ValidMove bestMove = SelectBestEnemyMove(actingEnemy, possibleMoves);

            // Execute the swap on the board (isPlayer = false)
            gameGrid.TrySwap(bestMove.from, bestMove.to, false);
            // GameGrid will call OnGridTurnCompleted(false) when done
        }
        else
        {
            // Fallback: If no moves on board, quái performs standard attack
            yield return StartCoroutine(actingEnemy.PerformAttackSequence(player, 1f));
            yield return new WaitForSeconds(0.5f);

            OnGridTurnCompleted(false);
        }
    }

    private GameGrid.ValidMove SelectBestEnemyMove(Enemy enemy, List<GameGrid.ValidMove> moves)
    {
        // 1. If enemy HP < 40%, prioritize Health or Shield
        float hpPercent = (enemy.CurrentHealth / enemy.CurrentMaxHealth) * 100f;
        if (hpPercent < 40f)
        {
            var healMove = moves.Find(m => m.gemType == GemType.Health);
            if (healMove.matchCount >= 3) return healMove;

            var shieldMove = moves.Find(m => m.gemType == GemType.Shield);
            if (shieldMove.matchCount >= 3) return shieldMove;
        }

        // 2. Mana Opportunism & Denial (tranh ngọc Mana đúng chất PokiWar)
        var manaMoves = moves.FindAll(m => m.gemType == GemType.Mana);
        if (manaMoves.Count > 0)
        {
            manaMoves.Sort((a, b) => b.matchCount.CompareTo(a.matchCount));
            Enemy livingBoss = activeEnemies.Find(e => e != null && !e.IsDead() && e.IsBoss);
            bool enemyReadySoon = enemy.CurrentMana >= 65f || (livingBoss != null && livingBoss.CurrentMana >= 65f);
            bool denyPlayerUlt = player != null && player.CurrentMana >= 65f && Random.value < 0.65f;

            if (enemyReadySoon || denyPlayerUlt)
            {
                return manaMoves[0];
            }
        }

        // 3. Prioritize Damage moves to strike Player
        var damageMoves = moves.FindAll(m => m.gemType == GemType.Damage);
        if (damageMoves.Count > 0)
        {
            damageMoves.Sort((a, b) => b.matchCount.CompareTo(a.matchCount));
            return damageMoves[0];
        }

        // 4. Prefer Mana over minor buffs when no Damage move is available
        if (manaMoves.Count > 0)
        {
            return manaMoves[0];
        }

        // 5. Otherwise pick the move with the highest match count
        moves.Sort((a, b) => b.matchCount.CompareTo(a.matchCount));
        return moves[0];
    }

    public void SetGameState(GameState state)
    {
        currentState = state;
    }

    private void HandlePause(object param)
    {
        if (currentState != GameState.Paused)
        {
            previousState = currentState;
            currentState = GameState.Paused;
        }
    }

    private void HandleResume(object param)
    {
        if (currentState == GameState.Paused)
        {
            currentState = previousState;
        }
    }

    public void CleanupBattle()
    {
        StopAllCoroutines();
        FirstBattleTutorialOverlay.HideImmediate();
        ResetTimeScaleToNormal();
        ResetTurnAccumulators();
        currentState = GameState.Running;
        previousState = GameState.Running;
        currentActingEnemy = null;
        enemyRotationCursor = 0;
        hasCompletedFirstWave = false;
        isFirstTurnOfWave = true;
        isFirstEnemyTurnOfWave = true;

        if (enemySelectionManager != null)
        {
            enemySelectionManager.StopAllCoroutines();
        }

        if (bgScroller != null)
        {
            bgScroller.StopScrolling();
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPlayerFootstep(false);
        }

        EnsureCharacterParent();

        // 1. Despawn active enemies list
        foreach (var enemy in activeEnemies)
        {
            if (enemy != null && enemy.gameObject != null)
            {
                enemy.transform.DOKill();
                enemy.StopAllCoroutines();
                enemy.HideTargetIndicator();
                if (enemy.gameObject.activeInHierarchy)
                {
                    PoolingManager.Despawn(enemy.gameObject);
                }
            }
        }
        activeEnemies.Clear();

        // 2. Despawn all children of characterParent
        if (characterParent != null)
        {
            List<GameObject> toDespawn = new List<GameObject>();
            foreach (Transform child in characterParent)
            {
                if (child != null && child.gameObject.activeInHierarchy)
                {
                    child.DOKill();
                    toDespawn.Add(child.gameObject);
                }
            }
            foreach (var go in toDespawn)
            {
                PoolingManager.Despawn(go);
            }
        }

        // 3. Fallback: Despawn any other Enemy instances found in scene
        Enemy[] lingeringEnemies = FindObjectsOfType<Enemy>(true);
        foreach (var enemy in lingeringEnemies)
        {
            if (enemy != null && enemy.gameObject.activeInHierarchy)
            {
                enemy.transform.DOKill();
                enemy.StopAllCoroutines();
                enemy.HideTargetIndicator();
                PoolingManager.Despawn(enemy.gameObject);
            }
        }

        if (gameGrid != null)
        {
            gameGrid.ClearGrid();
        }

        if (player != null)
        {
            player.StopAllCoroutines();
            player.transform.DOKill();
            player.InitStat();
        }

        if (gameplayUIManager != null)
        {
            gameplayUIManager.CleanupUI();
        }
    }
}