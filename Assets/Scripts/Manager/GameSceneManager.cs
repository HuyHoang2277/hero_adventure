using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameSceneManager : Singleton<GameSceneManager>
{
    [Header("Top Bar UI")]
    [SerializeField] private TextMeshProUGUI topBarLevelText;
    [SerializeField] private Image topBarExpFill;
    [SerializeField] private TextMeshProUGUI topBarExpText;
    [SerializeField] private TextMeshProUGUI topBarGoldText;
    [SerializeField] private TextMeshProUGUI topBarDiamondText;

    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject selectLevelPanel;
    [SerializeField] private GameObject gameplayPanel;

    [Header("Main Menu Buttons")]
    [SerializeField] private Button adventureButton;
    [SerializeField] private Button endlessButton;

    [Header("Select Level Buttons")]
    [SerializeField] private Button backButton;
    [SerializeField] private LevelUI[] levelNodeUIs;
    [SerializeField] private LevelConfig[] levelConfigs;
    [SerializeField] private ChapterConfigSO[] chapterConfigs;

    private StoryMapScrollController storyMapController;
    private LevelConfig[] runtimeAllLevelConfigs; 
    
    [Header("Managers")]
    [SerializeField] private NavigationManager navigationManager;
    
    [Header("Level Node Assets")]
    [SerializeField] private Sprite lockedLevelSprite;
    [SerializeField] private Sprite unlockedLevelSprite;
    [SerializeField] private Sprite lockedBossLevelSprite;
    [SerializeField] private Sprite unlockedBossLevelSprite;
    
    public TMP_FontAsset MenuDefaultFont => topBarGoldText != null ? topBarGoldText.font : TMP_Settings.defaultFontAsset;

    private void OnEnable()
    {
        ObserverManager<EventID>.AddRegisterEvent(EventID.OnResourcesChanged, HandleDataUpdated);
        ObserverManager<EventID>.AddRegisterEvent(EventID.OnMetaProgressionChanged, HandleDataUpdated);
    }

    private void OnDisable()
    {
        ObserverManager<EventID>.RemoveAddListener(EventID.OnResourcesChanged, HandleDataUpdated);
        ObserverManager<EventID>.RemoveAddListener(EventID.OnMetaProgressionChanged, HandleDataUpdated);
    }

    private void HandleDataUpdated(object param)
    {
        UpdateTopBar();
    }

    public void RefreshTopBar()
    {
        UpdateTopBar();
    }

    public void Start()
    {
        EnsureCampaignDataLoaded();
        PolishTopBarLayout();
        ShowMainMenu();
        AudioManager.Instance?.PlayMusicInMenu();

        if (adventureButton != null)
            adventureButton.onClick.AddListener(OnAdventureClicked);
            
        if (endlessButton != null)
            endlessButton.onClick.AddListener(OnEndlessClicked);

        if (backButton != null)
            backButton.onClick.AddListener(OnBackClicked);

        if (navigationManager != null)
        {
            navigationManager.InitializeNavigation();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DevTestMenuOverlay.EnsureInstance();
#endif

        StartCoroutine(TryShowFirstLaunchPrologueRoutine());
    }

    private IEnumerator TryShowFirstLaunchPrologueRoutine()
    {
        yield return new WaitForSecondsRealtime(0.35f);
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) yield break;
        if (data.MaxUnlockedLevel > 1) yield break;
        if (data.HasSeenStoryFlag(SecureGameData.STORY_FLAG_PROLOGUE)) yield break;
        if (StoryDialogueOverlay.IsPlaying) yield break;

        StoryDialogueOverlay.PlaySequence(StoryEventId.Prologue, markSeen: true);
    }

    private void OnDestroy()
    {
        if (adventureButton != null) adventureButton.onClick.RemoveAllListeners();
        if (endlessButton != null) endlessButton.onClick.RemoveAllListeners();
        if (backButton != null) backButton.onClick.RemoveAllListeners();
    }

    public void ShowMainMenu()
    {
        Time.timeScale = 1f;
        BattleManager.Instance?.CleanupBattle();
        storyMapController?.ReleaseMapTextures();
        AudioManager.Instance?.PlayMusicInMenu();
        UpdateTopBar();
        if (mainMenuPanel) mainMenuPanel.SetActive(true);
        if (selectLevelPanel) selectLevelPanel.SetActive(false);
        if (gameplayPanel) gameplayPanel.SetActive(false);
    }

    private void EnsureCampaignDataLoaded()
    {
        if (chapterConfigs == null || chapterConfigs.Length == 0)
        {
            ChapterConfigSO[] loaded = Resources.LoadAll<ChapterConfigSO>("SO/ChapterInfo");
            if (loaded != null && loaded.Length > 0)
            {
                System.Array.Sort(loaded, (a, b) => a.ChapterID.CompareTo(b.ChapterID));
                chapterConfigs = loaded;
            }
        }

        List<LevelConfig> merged = new List<LevelConfig>();
        if (chapterConfigs != null && chapterConfigs.Length > 0)
        {
            for (int c = 0; c < chapterConfigs.Length; c++)
            {
                ChapterConfigSO ch = chapterConfigs[c];
                if (ch == null || ch.Levels == null) continue;
                for (int j = 0; j < ch.Levels.Length; j++)
                {
                    if (ch.Levels[j] != null) merged.Add(ch.Levels[j]);
                }
            }
        }

        if (merged.Count == 0)
        {
            LevelConfig[] loadedLevels = Resources.LoadAll<LevelConfig>("SO/LevelInfo");
            if (loadedLevels != null && loadedLevels.Length > 0)
            {
                merged.AddRange(loadedLevels);
            }
            else if (levelConfigs != null && levelConfigs.Length > 0)
            {
                merged.AddRange(levelConfigs);
            }
        }

        merged.Sort((a, b) => a.LevelID.CompareTo(b.LevelID));
        runtimeAllLevelConfigs = merged.ToArray();
    }

    private LevelConfig[] GetEffectiveLevelConfigs()
    {
        if (runtimeAllLevelConfigs == null || runtimeAllLevelConfigs.Length == 0)
        {
            EnsureCampaignDataLoaded();
        }
        return (runtimeAllLevelConfigs != null && runtimeAllLevelConfigs.Length > 0) ? runtimeAllLevelConfigs : levelConfigs;
    }

    private ChapterConfigSO FindChapterForLevel(LevelConfig lv)
    {
        if (lv == null || chapterConfigs == null) return null;
        for (int i = 0; i < chapterConfigs.Length; i++)
        {
            if (chapterConfigs[i] != null && chapterConfigs[i].ChapterID == lv.ChapterID)
            {
                return chapterConfigs[i];
            }
        }
        return chapterConfigs.Length > 0 ? chapterConfigs[0] : null;
    }

    private void UpdateTopBar()
    {
        if (DataManager.Instance == null) return;

        var data = DataManager.Instance.GameData;
        
        if (topBarLevelText != null) topBarLevelText.text = $"{data.PlayerLevel}";
        
        int maxExp = data.PlayerLevel * 100;
        if (topBarExpText != null) topBarExpText.text = $"{data.CurrentExp}/{maxExp} XP";
        if (topBarExpFill != null) topBarExpFill.fillAmount = (float)data.CurrentExp / maxExp;

        if (topBarGoldText != null) topBarGoldText.text = data.Gold.ToString();
        if (topBarDiamondText != null) topBarDiamondText.text = data.Diamond.ToString();
    }

    /// <summary>
    /// Chuẩn hóa thanh TopBar cho gọn gàng: ẩn nút '+' thừa ở Tiền/KC, thu gọn 2 hộp tài nguyên
    /// và làm mảnh lại cụm Level + thanh XP bằng bộ sprite 9-slice MetaSkin.
    /// </summary>
    private void PolishTopBarLayout()
    {
        // 0. Đồng bộ chiều cao gọn gàng (132px) cho thanh nền TopUI để khớp với bộ khung Pixel-Art mới
        Transform topUiRoot = topBarGoldText != null ? topBarGoldText.transform.parent?.parent?.parent : null;
        if (topUiRoot != null)
        {
            RectTransform topRt = topUiRoot.GetComponent<RectTransform>();
            if (topRt != null) topRt.sizeDelta = new Vector2(0f, 132f);
        }

        // 1. Gọn hóa cụm Tiền (Gold) và Kim Cương (Diamond) bên phải
        PolishCurrencyPill(topBarGoldText, -252f, 192f, "shop_gold", Color.white);
        PolishCurrencyPill(topBarDiamondText, -50f, 186f, "shop_diamond", new Color(0.76f, 0.94f, 1f, 1f));

        // 2. Gọn hóa cụm Level Badge + thanh XP bên trái
        Transform levelBarTf = topBarExpFill != null ? topBarExpFill.transform.parent : null;
        Transform levelFrameTf = topBarLevelText != null ? topBarLevelText.transform.parent : null;
        Transform levelRoot = levelBarTf != null ? levelBarTf.parent : (levelFrameTf != null ? levelFrameTf.parent : null);

        if (levelRoot != null)
        {
            RectTransform rootRt = levelRoot.GetComponent<RectTransform>();
            if (rootRt != null)
            {
                rootRt.anchorMin = new Vector2(0f, 0.5f);
                rootRt.anchorMax = new Vector2(0f, 0.5f);
                rootRt.pivot = new Vector2(0f, 0.5f);
                rootRt.sizeDelta = new Vector2(390f, 76f);
                rootRt.anchoredPosition = new Vector2(54f, 0f);
            }
        }

        if (levelFrameTf != null)
        {
            RectTransform frameRt = levelFrameTf.GetComponent<RectTransform>();
            if (frameRt != null)
            {
                frameRt.anchorMin = new Vector2(0f, 0.5f);
                frameRt.anchorMax = new Vector2(0f, 0.5f);
                frameRt.pivot = new Vector2(0f, 0.5f);
                frameRt.sizeDelta = new Vector2(74f, 74f);
                frameRt.anchoredPosition = Vector2.zero;
            }

            Transform oldRedBorder = levelFrameTf.Find("FrameBorder");
            if (oldRedBorder != null) oldRedBorder.gameObject.SetActive(false);

            UnityEngine.UI.Image frameImg = levelFrameTf.GetComponent<UnityEngine.UI.Image>();
            if (frameImg == null) frameImg = levelFrameTf.gameObject.AddComponent<UnityEngine.UI.Image>();
            MetaUIHelper.ApplySlicedSprite(frameImg, "slot_selected", MetaUIHelper.CardBgDark);

            Transform lblTf = levelFrameTf.Find("LevelTxt");
            if (lblTf != null)
            {
                TextMeshProUGUI lblTxt = lblTf.GetComponent<TextMeshProUGUI>();
                RectTransform lblRt = lblTf.GetComponent<RectTransform>();
                if (lblRt != null)
                {
                    lblRt.anchorMin = new Vector2(0.08f, 0.56f);
                    lblRt.anchorMax = new Vector2(0.92f, 0.90f);
                    lblRt.offsetMin = Vector2.zero;
                    lblRt.offsetMax = Vector2.zero;
                }
                if (lblTxt != null)
                {
                    lblTxt.text = "LV";
                    lblTxt.alignment = TextAlignmentOptions.Center;
                    lblTxt.color = MetaUIHelper.TextGold;
                    lblTxt.enableAutoSizing = true;
                    lblTxt.fontSizeMin = 12f;
                    lblTxt.fontSizeMax = 16f;
                }
            }

            if (topBarLevelText != null)
            {
                RectTransform numRt = topBarLevelText.rectTransform;
                numRt.anchorMin = new Vector2(0.08f, 0.08f);
                numRt.anchorMax = new Vector2(0.92f, 0.60f);
                numRt.offsetMin = Vector2.zero;
                numRt.offsetMax = Vector2.zero;
                topBarLevelText.alignment = TextAlignmentOptions.Center;
                topBarLevelText.color = Color.white;
                topBarLevelText.enableAutoSizing = true;
                topBarLevelText.fontSizeMin = 20f;
                topBarLevelText.fontSizeMax = 30f;
            }
        }

        if (levelBarTf != null)
        {
            RectTransform barRt = levelBarTf.GetComponent<RectTransform>();
            if (barRt != null)
            {
                barRt.anchorMin = new Vector2(0f, 0.5f);
                barRt.anchorMax = new Vector2(0f, 0.5f);
                barRt.pivot = new Vector2(0f, 0.5f);
                barRt.sizeDelta = new Vector2(280f, 38f);
                barRt.anchoredPosition = new Vector2(86f, 0f);
            }

            Transform oldBorder = levelBarTf.Find("LevelBarBorder");
            if (oldBorder != null) oldBorder.gameObject.SetActive(false);

            UnityEngine.UI.Image barBg = levelBarTf.GetComponent<UnityEngine.UI.Image>();
            if (barBg == null) barBg = levelBarTf.gameObject.AddComponent<UnityEngine.UI.Image>();
            MetaUIHelper.ApplySlicedSprite(barBg, "prog_bg", MetaUIHelper.IconSlotBg);

            if (topBarExpFill != null)
            {
                RectTransform fillRt = topBarExpFill.rectTransform;
                fillRt.anchorMin = Vector2.zero;
                fillRt.anchorMax = Vector2.one;
                fillRt.offsetMin = new Vector2(7f, 6f);
                fillRt.offsetMax = new Vector2(-7f, -6f);

                Sprite greenSp = MetaUIHelper.GetSkinSprite("prog_fill_green");
                if (greenSp != null)
                {
                    topBarExpFill.sprite = greenSp;
                    topBarExpFill.color = Color.white;
                }
                topBarExpFill.type = UnityEngine.UI.Image.Type.Filled;
                topBarExpFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                topBarExpFill.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            }

            if (topBarExpText != null)
            {
                RectTransform txtRt = topBarExpText.rectTransform;
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = new Vector2(8f, 2f);
                txtRt.offsetMax = new Vector2(-8f, -2f);
                topBarExpText.alignment = TextAlignmentOptions.Center;
                topBarExpText.color = Color.white;
                topBarExpText.fontStyle = FontStyles.Bold;
                topBarExpText.enableAutoSizing = true;
                topBarExpText.fontSizeMin = 14f;
                topBarExpText.fontSizeMax = 19f;
                topBarExpText.transform.SetAsLastSibling();
            }
        }
    }

    private static void PolishCurrencyPill(TextMeshProUGUI valueText, float rightOffsetX, float width, string iconSpriteName, Color textColor)
    {
        if (valueText == null || valueText.transform.parent == null) return;

        Transform pillTf = valueText.transform.parent;
        RectTransform pillRt = pillTf.GetComponent<RectTransform>();
        if (pillRt != null)
        {
            pillRt.anchorMin = new Vector2(1f, 0.5f);
            pillRt.anchorMax = new Vector2(1f, 0.5f);
            pillRt.pivot = new Vector2(1f, 0.5f);
            pillRt.sizeDelta = new Vector2(width, 64f);
            pillRt.anchoredPosition = new Vector2(rightOffsetX, 0f);
        }

        Transform addBtn = pillTf.Find("AddIcon");
        if (addBtn != null) addBtn.gameObject.SetActive(false);

        Transform bgTf = pillTf.Find("BG");
        if (bgTf != null)
        {
            RectTransform bgRt = bgTf.GetComponent<RectTransform>();
            if (bgRt != null)
            {
                bgRt.anchorMin = Vector2.zero;
                bgRt.anchorMax = Vector2.one;
                bgRt.offsetMin = Vector2.zero;
                bgRt.offsetMax = Vector2.zero;
            }
            UnityEngine.UI.Image bgImg = bgTf.GetComponent<UnityEngine.UI.Image>();
            MetaUIHelper.ApplySlicedSprite(bgImg, "btn_navy", MetaUIHelper.CardBgDark);
        }

        Transform iconTf = pillTf.Find("Icon");
        if (iconTf != null)
        {
            RectTransform icRt = iconTf.GetComponent<RectTransform>();
            if (icRt != null)
            {
                icRt.anchorMin = new Vector2(0f, 0.5f);
                icRt.anchorMax = new Vector2(0f, 0.5f);
                icRt.pivot = new Vector2(0f, 0.5f);
                icRt.sizeDelta = new Vector2(40f, 40f);
                icRt.anchoredPosition = new Vector2(14f, 0f);
            }
            UnityEngine.UI.Image icImg = iconTf.GetComponent<UnityEngine.UI.Image>();
            if (icImg != null)
            {
                Sprite sp = MetaUIHelper.GetSkinSprite(iconSpriteName);
                if (sp != null) icImg.sprite = sp;
                icImg.preserveAspect = true;
                icImg.color = Color.white;
            }
        }

        RectTransform valRt = valueText.rectTransform;
        valRt.anchorMin = Vector2.zero;
        valRt.anchorMax = Vector2.one;
        valRt.offsetMin = new Vector2(60f, 4f);
        valRt.offsetMax = new Vector2(-16f, -4f);
        valueText.alignment = TextAlignmentOptions.Right;
        valueText.color = textColor;
        valueText.fontStyle = FontStyles.Bold;
        valueText.enableAutoSizing = true;
        valueText.fontSizeMin = 18f;
        valueText.fontSizeMax = 28f;
    }

    private void OnAdventureClicked()
    {
        EnsureCampaignDataLoaded();
        if (mainMenuPanel) mainMenuPanel.SetActive(false);
        if (selectLevelPanel) selectLevelPanel.SetActive(true);
        if (gameplayPanel) gameplayPanel.SetActive(false);

        if (chapterConfigs != null && chapterConfigs.Length > 0 && selectLevelPanel != null)
        {
            if (storyMapController == null)
            {
                storyMapController = selectLevelPanel.GetComponent<StoryMapScrollController>();
                if (storyMapController == null) storyMapController = selectLevelPanel.AddComponent<StoryMapScrollController>();
            }
            storyMapController.Initialize(
                selectLevelPanel.transform,
                chapterConfigs,
                GetEffectiveLevelConfigs(),
                levelNodeUIs,
                lockedLevelSprite,
                unlockedLevelSprite,
                lockedBossLevelSprite,
                unlockedBossLevelSprite);
        }
        else
        {
            UpdateLevelNodes();
        }
    }

    private void UpdateLevelNodes()
    {
        if (DataManager.Instance == null) return;

        int maxUnlocked = DataManager.Instance.GameData.MaxUnlockedLevel;

        for (int i = 0; i < levelNodeUIs.Length; i++)
        {
            if (levelNodeUIs[i] != null)
            {
                bool isUnlocked = (i + 1 <= maxUnlocked);
                bool isBossLevel = false;

                if (levelConfigs != null && i < levelConfigs.Length && levelConfigs[i] != null)
                {
                    isBossLevel = levelConfigs[i].IsBossLevel;
                }

                Sprite lockedSprite = isBossLevel && lockedBossLevelSprite != null ? lockedBossLevelSprite : lockedLevelSprite;
                Sprite unlockedSprite = isBossLevel && unlockedBossLevelSprite != null ? unlockedBossLevelSprite : unlockedLevelSprite;

                levelNodeUIs[i].Setup(i, isUnlocked, lockedSprite, unlockedSprite);
            }
        }
    }

    private void OnEndlessClicked()
    {
        if (GameModeManager.Instance != null)
        {
            GameModeManager.Instance.SetGameMode(GameModeType.Endless);
        }
        
        if (mainMenuPanel) mainMenuPanel.SetActive(false);
        if (selectLevelPanel) selectLevelPanel.SetActive(false);
        if (gameplayPanel) gameplayPanel.SetActive(true);

        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.InitBattle();
        }
    }

    private void OnBackClicked()
    {
        ShowMainMenu();
    }

    public void OnLevelNodeClicked(int levelIndex)
    {
        LevelConfig[] activeLevels = GetEffectiveLevelConfigs();
        if (GameModeManager.Instance != null)
        {
            GameModeManager.Instance.SetGameMode(GameModeType.Level);
            
            if (activeLevels != null && levelIndex >= 0 && levelIndex < activeLevels.Length)
            {
                LevelConfig chosen = activeLevels[levelIndex];
                GameModeManager.Instance.SetLevelConfig(chosen);
                GameModeManager.Instance.SetChapterConfig(FindChapterForLevel(chosen));
            }
            else
            {
                Debug.LogWarning($"Không tìm thấy LevelConfig cho level index: {levelIndex}");
            }
        }

        storyMapController?.ReleaseMapTextures();
        if (mainMenuPanel) mainMenuPanel.SetActive(false);
        if (selectLevelPanel) selectLevelPanel.SetActive(false);
        if (gameplayPanel) gameplayPanel.SetActive(true);

        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.InitBattle();
        }
    }

    public bool TryStartLevel(int levelId)
    {
        LevelConfig[] activeLevels = GetEffectiveLevelConfigs();
        if (activeLevels == null) return false;

        for (int i = 0; i < activeLevels.Length; i++)
        {
            if (activeLevels[i] != null && activeLevels[i].LevelID == levelId)
            {
                OnLevelNodeClicked(i);
                return true;
            }
        }

        return false;
    }
}

