using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class VictoryUI : MonoBehaviour
{
    [Header("Popup Root")]
    [SerializeField] private Transform victoryPopup;
    [SerializeField] private Image dime;

    [Header("Animated Elements")]
    [SerializeField] private CanvasGroup victoryImg;
    [Header("Stars (chỉ dùng trong Level Mode)")]
    [Tooltip("Prefab của StarUI để spawn.")]
    [SerializeField] private StarUI starPrefab;
    [Tooltip("Container chứa các StarUI.")]
    [SerializeField] private Transform starsContainer;
    
    private List<StarUI> spawnedStars = new List<StarUI>();
    [SerializeField] private Transform chestRewardImg;

    [Header("Rewards")]
    [SerializeField] private RewardItem rewardPrefab;
    [SerializeField] private Transform rewardContainer;

    [Header("Reward Sprites")]
    [SerializeField] private Sprite goldSprite;
    [SerializeField] private Sprite diamondSprite;
    [SerializeField] private Sprite expSprite;

    [Header("Buttons")]
    [SerializeField] private List<Button> buttons;

    [Header("Button Actions")]
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Timing (seconds)")]
    [SerializeField] private float popupScaleDuration = 0.45f;
    [SerializeField] private float victoryImgDuration = 0.5f;
    [SerializeField] private float chestImgDuration = 0.4f;
    [SerializeField] private float starStagger = 0.2f;
    [SerializeField] private float rewardStagger = 0.25f;
    [SerializeField] private float buttonStagger = 0.15f;
    [SerializeField] private float gapAfterTitle = 0.2f;
    [SerializeField] private float gapAfterChest = 0.3f;
    [SerializeField] private float gapAfterStars = 0.3f;
    [SerializeField] private float gapAfterRewards = 0.2f;

    [Header("Endless Base Rewards")]
    [SerializeField] private int baseGoldEndless = 50;
    [SerializeField] private int baseDiamondEndless = 1;
    [SerializeField] private int baseExpEndless = 30;

    private Coroutine _showCoroutine;
    private bool _isAnimating = false;
    private bool _skipRequested = false;
    private float _sequenceStartRealtime = 0f;

    private void Awake()
    {
        if (nextLevelButton != null) nextLevelButton.onClick.AddListener(OnNextLevelClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
    }

    private void Update()
    {
        if (_isAnimating && !_skipRequested && Time.realtimeSinceStartup - _sequenceStartRealtime > 0.25f)
        {
            if (InputHelper.GetPointerDown())
            {
                _skipRequested = true;
            }
        }
    }

    private IEnumerator WaitTweenOrSkip(Tween tween)
    {
        if (tween == null) yield break;
        if (_skipRequested)
        {
            tween.Complete(true);
            yield break;
        }
        while (tween.IsActive() && !tween.IsComplete())
        {
            if (_skipRequested)
            {
                tween.Complete(true);
                yield break;
            }
            yield return null;
        }
    }

    private IEnumerator WaitRealtimeOrSkip(float duration)
    {
        if (_skipRequested || duration <= 0f) yield break;
        float end = Time.realtimeSinceStartup + duration;
        while (Time.realtimeSinceStartup < end)
        {
            if (_skipRequested) yield break;
            yield return null;
        }
    }

    private void OnDestroy()
    {
        if (nextLevelButton != null) nextLevelButton.onClick.RemoveAllListeners();
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveAllListeners();
    }

    public void Show(Player player = null, List<int> rewardOverrides = null)
    {
        FirstBattleTutorialOverlay.NotifyLevel1Victory();
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySoundWin();
        _skipRequested = false;
        _isAnimating = true;
        _sequenceStartRealtime = Time.realtimeSinceStartup;
        dime.gameObject.SetActive(true);
        PrepareInitialState();

        if (_showCoroutine != null) StopCoroutine(_showCoroutine);
        _showCoroutine = StartCoroutine(ShowSequence(player, rewardOverrides));
    }

    public void Hide()
    {
        _isAnimating = false;
        _skipRequested = false;
        if (_showCoroutine != null) StopCoroutine(_showCoroutine);
        dime.gameObject.SetActive(false);
        if (victoryPopup != null) victoryPopup.gameObject.SetActive(false);
    }

    private void PrepareInitialState()
    {
        if (victoryPopup != null)
        {
            victoryPopup.gameObject.SetActive(true);
            victoryPopup.localScale = Vector3.zero;
        }

        if (victoryImg != null) { victoryImg.alpha = 0f; victoryImg.gameObject.SetActive(false); }

        if (chestRewardImg != null) { chestRewardImg.localScale = Vector3.zero; chestRewardImg.gameObject.SetActive(false); }

        if (starsContainer != null)
        {
            foreach (Transform child in starsContainer)
            {
                Destroy(child.gameObject);
            }
        }
        spawnedStars.Clear();

        if (rewardContainer != null)
        {
            foreach (Transform child in rewardContainer)
            {
                if (child.GetComponent<RewardItem>() != null)
                {
                    Destroy(child.gameObject);
                }
            }
        }

        if (buttons != null)
        {
            foreach (var btn in buttons)
            {
                if (btn == null) continue;
                CanvasGroup cg = GetOrAddCanvasGroup(btn.gameObject);
                cg.alpha = 0f;
                cg.interactable = false;
                cg.blocksRaycasts = false;
                btn.gameObject.SetActive(true);
            }
        }
    }

    private IEnumerator ShowSequence(Player player, List<int> rewardOverrides)
    {
        if (victoryPopup != null)
        {
            Tween t = victoryPopup
                .DOScale(1f, popupScaleDuration)
                .SetEase(Ease.OutBack)
                .SetUpdate(true);
            yield return WaitTweenOrSkip(t);
        }

        yield return WaitRealtimeOrSkip(gapAfterTitle * 0.5f);

        if (victoryImg != null)
        {
            victoryImg.gameObject.SetActive(true);
            victoryImg.transform.localScale = Vector3.one * 1.3f;

            Sequence seq = DOTween.Sequence()
                .Append(victoryImg.DOFade(1f, victoryImgDuration * 0.5f))
                .Join(victoryImg.transform.DOScale(1f, victoryImgDuration).SetEase(Ease.OutElastic))
                .SetUpdate(true);
            yield return WaitTweenOrSkip(seq);
        }

        yield return WaitRealtimeOrSkip(gapAfterTitle);

        if (chestRewardImg != null && !_skipRequested)
        {
            chestRewardImg.gameObject.SetActive(true);
            Tween t = chestRewardImg
                .DOScale(1f, chestImgDuration)
                .SetEase(Ease.OutBack)
                .SetUpdate(true);
            yield return WaitTweenOrSkip(t);
        }

        yield return WaitRealtimeOrSkip(gapAfterChest);

        bool isLevel = GameModeManager.Instance != null &&
                       GameModeManager.Instance.CurrentMode == GameModeType.Level;

        int previousStars = 0;
        int starsToShow = 1;

        if (isLevel && starPrefab != null && starsContainer != null)
        {
            LevelConfig cfg = GameModeManager.Instance?.CurrentLevelConfig;
            if (cfg != null && cfg.LevelID >= MetaProgressionSystem.TOTAL_CAMPAIGN_LEVELS)
            {
                BattleManager.Instance?.GameplayUIManager?.ShowNotificationBanner(
                    "CAMPAIGN CLEARED! DEMON KING DEFEATED!",
                    new Color(0.56f, 0.22f, 0.84f, 0.96f),
                    2.6f);
            }
            if (cfg != null && DataManager.Instance != null && DataManager.Instance.GameData != null)
            {
                previousStars = DataManager.Instance.GameData.GetLevelStar(cfg.LevelID - 1);
            }
            starsToShow = CalculateStars(player, cfg);

            int totalStars = 3;
            if (cfg != null && cfg.starConditionTexts != null)
            {
                totalStars = cfg.starConditionTexts.Length;
            }

            for (int i = 0; i < totalStars; i++)
            {
                string conditionText = "";
                if (cfg != null && cfg.starConditionTexts != null && i < cfg.starConditionTexts.Length)
                {
                    conditionText = cfg.starConditionTexts[i];
                }

                bool isAchieved = i < starsToShow;
                
                StarUI newStar = Instantiate(starPrefab, starsContainer);
                spawnedStars.Add(newStar);
                
                newStar.Setup(conditionText, isAchieved);
                newStar.gameObject.SetActive(true);
                newStar.transform.localScale = Vector3.zero;

                Tween t = newStar.transform
                    .DOScale(1f, 0.3f)
                    .SetEase(Ease.OutBack)
                    .SetUpdate(true);
                yield return WaitTweenOrSkip(t);

                yield return WaitRealtimeOrSkip(starStagger);
            }

            if (cfg != null && DataManager.Instance != null && DataManager.Instance.GameData != null)
            {
                DataManager.Instance.GameData.SaveLevelStar(cfg.LevelID, starsToShow);
            }

            yield return WaitRealtimeOrSkip(gapAfterStars);
        }

        if (chestRewardImg != null) chestRewardImg.gameObject.SetActive(false);

        List<int> amounts = rewardOverrides ?? BuildRewardAmounts(isLevel, previousStars, starsToShow);
        BattleEquipmentDropResult equipDrop = default;

        if (DataManager.Instance != null && amounts.Count >= 3)
        {
            bool isFirstClear = false;
            LevelConfig cfg = GameModeManager.Instance?.CurrentLevelConfig;
            if (isLevel && cfg != null)
            {
                isFirstClear = cfg.LevelID >= DataManager.Instance.GameData.MaxUnlockedLevel;
            }

            DataManager.Instance.GameData.AddResources(amounts[0], amounts[1], amounts[2]);

            if (isLevel)
            {
                if (cfg != null)
                {
                    equipDrop = MetaProgressionSystem.TryRollCampaignEquipmentDrop(
                        DataManager.Instance.GameData,
                        cfg.LevelID,
                        cfg.IsBossLevel,
                        isFirstClear,
                        persist: false);
                    DataManager.Instance.GameData.UnlockNextLevel(cfg.LevelID);
                }
            }
            else
            {
                int clearedRounds = Mathf.Max(0, GetEndlessCurrentRound() - 1);
                equipDrop = MetaProgressionSystem.TryRollEndlessEquipmentDrop(
                    DataManager.Instance.GameData,
                    clearedRounds,
                    persist: false);
            }

            DataManager.Instance.GameData.Save();
            if (equipDrop.Dropped)
            {
                ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
            }
        }

        if (rewardPrefab != null && rewardContainer != null && amounts != null)
        {
            Sprite[] sprites = { goldSprite, diamondSprite, expSprite };

            for (int i = 0; i < amounts.Count; i++)
            {
                int amount = amounts[i];
                if (amount <= 0) continue;

                RewardItem newReward = Instantiate(rewardPrefab, rewardContainer);
                Sprite icon = (i < sprites.Length) ? sprites[i] : null;
                newReward.Init(icon, amount);
                newReward.PlayShowAnimation(_skipRequested ? 0.05f : 0.35f);

                yield return WaitRealtimeOrSkip(rewardStagger);
            }

            if (equipDrop.Dropped && equipDrop.ItemId >= 0 && equipDrop.ItemId < MetaProgressionSystem.Equipments.Length)
            {
                EquipmentDefinition eq = MetaProgressionSystem.Equipments[equipDrop.ItemId];
                RewardItem dropItem = Instantiate(rewardPrefab, rewardContainer);
                Sprite eqIcon = MetaUIHelper.GetEquipmentIconSprite(equipDrop.ItemId);
                string dropLabel = equipDrop.AutoSalvagedBagFull
                    ? $"+{equipDrop.SalvageGold}G (FULL)"
                    : eq.Name;
                Color dropColor = equipDrop.AutoSalvagedBagFull
                    ? MetaUIHelper.TextGold
                    : MetaProgressionSystem.GetRarityColor(eq.Rarity);
                dropItem.InitCustomLabel(eqIcon, dropLabel, dropColor);
                dropItem.PlayShowAnimation(_skipRequested ? 0.05f : 0.35f);

                yield return WaitRealtimeOrSkip(rewardStagger);
            }
        }

        yield return WaitRealtimeOrSkip(gapAfterRewards);

        if (buttons != null)
        {
            foreach (var btn in buttons)
            {
                if (btn == null) continue;

                CanvasGroup cg = GetOrAddCanvasGroup(btn.gameObject);
                Tween t = cg.DOFade(1f, 0.25f)
                    .SetUpdate(true)
                    .OnComplete(() =>
                    {
                        cg.interactable = true;
                        cg.blocksRaycasts = true;
                    });
                yield return WaitTweenOrSkip(t);
                cg.alpha = 1f;
                cg.interactable = true;
                cg.blocksRaycasts = true;

                yield return WaitRealtimeOrSkip(buttonStagger);
            }
        }

        _isAnimating = false;
    }

    private int CalculateStars(Player player, LevelConfig cfg)
    {
        if (player == null) return 1;

        float hpPercent = (player.CurrentHealth / player.CurrentMaxHealth) * 100f;

        float twoStarThresh = cfg != null ? cfg.twoStarHPThreshold : 40f;
        float threeStarThresh = cfg != null ? cfg.threeStarHPThreshold : 70f;

        if (hpPercent + 0.01f >= threeStarThresh) return 3;
        if (hpPercent + 0.01f >= twoStarThresh) return 2;
        return 1;
    }

    private List<int> BuildRewardAmounts(bool isLevel, int previousStars = 0, int earnedStars = 1)
    {
        if (isLevel)
        {
            LevelConfig cfg = GameModeManager.Instance?.CurrentLevelConfig;
            bool alreadyCleared = false;
            if (cfg != null && DataManager.Instance != null && DataManager.Instance.GameData != null)
            {
                alreadyCleared = cfg.LevelID < DataManager.Instance.GameData.MaxUnlockedLevel;
            }

            if (alreadyCleared)
            {
                // Chơi lại màn cũ nhận 35% Gold & EXP; nếu nâng số Sao thì thưởng bù Kim Cương
                int starGain = Mathf.Max(0, earnedStars - previousStars);
                int bonusDiamond = starGain > 0
                    ? Mathf.Max(starGain, Mathf.RoundToInt((cfg?.DiamondReward ?? 0) * 0.35f * starGain))
                    : 0;

                return new List<int>
                {
                    Mathf.RoundToInt((cfg?.GoldReward ?? 0) * 0.35f),
                    bonusDiamond,
                    Mathf.RoundToInt((cfg?.ExpReward ?? 0) * 0.35f)
                };
            }
            else
            {
                return new List<int>
                {
                    cfg?.GoldReward    ?? 0,
                    cfg?.DiamondReward ?? 0,
                    cfg?.ExpReward     ?? 0
                };
            }
        }
        else
        {
            int clearedRounds = Mathf.Max(0, GetEndlessCurrentRound() - 1);
            if (clearedRounds <= 0) return new List<int> { 0, 0, 0 };

            return new List<int>
            {
                Mathf.RoundToInt(baseGoldEndless * clearedRounds * 0.5f),
                Mathf.Max(1, baseDiamondEndless) * (clearedRounds / 5),
                Mathf.RoundToInt(baseExpEndless * clearedRounds * 0.5f)
            };
        }
    }

    private int GetEndlessCurrentRound()
    {
        var strategy = BattleManager.Instance?.CurrentStrategy as EndlessModeStrategy;
        return strategy?.CurrentRound ?? 1;
    }

    private static CanvasGroup GetOrAddCanvasGroup(GameObject go)
    {
        var cg = go.GetComponent<CanvasGroup>();
        if (cg == null) cg = go.AddComponent<CanvasGroup>();
        return cg;
    }

    private void OnNextLevelClicked()
    {
        AudioManager.Instance?.PlaySoundButtonClick();
        if (BattleManager.Instance != null) BattleManager.Instance.ApplyCurrentTimeScale();
        else Time.timeScale = 1f;
        Hide();

        bool isLevel = GameModeManager.Instance != null && GameModeManager.Instance.CurrentMode == GameModeType.Level;
        if (isLevel && GameModeManager.Instance.CurrentLevelConfig != null)
        {
            int currentId = GameModeManager.Instance.CurrentLevelConfig.LevelID;
            if (currentId >= MetaProgressionSystem.TOTAL_CAMPAIGN_LEVELS)
            {
                ExitVictoryWithOptionalEpilogue(isLevel: true);
                return;
            }

            int nextLevelId = currentId + 1;

            bool success = GameSceneManager.Instance != null &&
                           GameSceneManager.Instance.TryStartLevel(nextLevelId);
            if (!success)
            {
                GameSceneManager.Instance?.ShowMainMenu();
            }
        }
        else
        {
            BattleManager.Instance?.InitBattle();
        }
    }

    private void OnMainMenuClicked()
    {
        AudioManager.Instance?.PlaySoundButtonClick();
        Time.timeScale = 1f;
        Hide();
        bool isLevel = GameModeManager.Instance != null && GameModeManager.Instance.CurrentMode == GameModeType.Level;
        ExitVictoryWithOptionalEpilogue(isLevel);
    }

    private static void ExitVictoryWithOptionalEpilogue(bool isLevel)
    {
        Time.timeScale = 1f;
        LevelConfig cfg = GameModeManager.Instance?.CurrentLevelConfig;
        SecureGameData data = DataManager.Instance?.GameData;
        if (isLevel && cfg != null && cfg.LevelID >= MetaProgressionSystem.TOTAL_CAMPAIGN_LEVELS &&
            data != null && !data.HasSeenStoryFlag(SecureGameData.STORY_FLAG_EPILOGUE))
        {
            StoryDialogueOverlay.PlaySequence(StoryEventId.Epilogue, () =>
            {
                GameSceneManager.Instance?.ShowMainMenu();
            }, markSeen: true);
            return;
        }

        GameSceneManager.Instance?.ShowMainMenu();
    }
}
