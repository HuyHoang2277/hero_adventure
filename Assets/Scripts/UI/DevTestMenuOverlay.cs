using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Menu QA / Dev Test noi gon (chi bat trong Unity Editor va Development Build, nut DEV goc tren trai hoac phim F1):
/// - Chien dau nhanh: INSTANT WIN, KILL WAVE, FULL MANA, FULL HP+SHD, GOD MODE, toc do 1x / 2x / 4x.
/// - Tai nguyen & Do: +5000 Gold, +500 Diamond, +1000 EXP, +S-Tier Set, Unlock All 20, Clear Bag.
/// - Nhay thang vao bat ky ai 1..20 (co 4 nut tat Boss L05/L10/L15/L20).
/// - Reset Story/Tutorial hoac Reset Full Save de test lai tu dau trong 1 cham.
/// </summary>
public class DevTestMenuOverlay : MonoBehaviour
{
    private static DevTestMenuOverlay instance;

    private Canvas overlayCanvas;
    private GameObject panelRoot;
    private RectTransform cardRt;
    private TextMeshProUGUI statusTxt;
    private TextMeshProUGUI godBtnLbl;
    private UnityEngine.UI.Image godBtnBg;
    private TextMeshProUGUI stageSelectLbl;
    private int selectedStageId = 1;
    private bool isPanelOpen = false;

    public static bool IsPanelOpen => instance != null && instance.isPanelOpen;

    public static DevTestMenuOverlay EnsureInstance()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (instance != null) return instance;
        GameObject go = new GameObject("DevTestMenuOverlayCanvas");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DevTestMenuOverlay>();
        instance.BuildUI();
        return instance;
#else
        return null;
#endif
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Update()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Input.GetKeyDown(KeyCode.F1))
        {
            TogglePanel();
        }
#endif
    }

    private void BuildUI()
    {
        overlayCanvas = gameObject.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 250;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        // 1. Nut mo gon "DEV" goc tren trai ngay duoi thanh Top HUD (khong che Pause/Speed/Level)
        UnityEngine.UI.Button toggleBtn = MetaUIHelper.CreateButton(
            transform,
            "DevFloatingToggleBtn",
            "DEV",
            20f,
            new Color(0.14f, 0.16f, 0.26f, 0.90f),
            out TextMeshProUGUI devLbl,
            out _,
            "btn_navy");
        RectTransform tbRt = toggleBtn.GetComponent<RectTransform>();
        tbRt.anchorMin = new Vector2(0f, 1f);
        tbRt.anchorMax = new Vector2(0f, 1f);
        tbRt.pivot = new Vector2(0f, 1f);
        tbRt.sizeDelta = new Vector2(96f, 48f);
        tbRt.anchoredPosition = new Vector2(16f, -150f);
        if (devLbl != null) devLbl.color = MetaUIHelper.TextGold;
        toggleBtn.onClick.AddListener(TogglePanel);

        // 2. Bang QA / Dev Test Menu
        UnityEngine.UI.Image scrim = MetaUIHelper.CreatePanel(transform, "DevPanelRoot", new Color(0.02f, 0.03f, 0.06f, 0.78f), true);
        scrim.rectTransform.anchorMin = Vector2.zero;
        scrim.rectTransform.anchorMax = Vector2.one;
        scrim.rectTransform.offsetMin = Vector2.zero;
        scrim.rectTransform.offsetMax = Vector2.zero;
        panelRoot = scrim.gameObject;

        UnityEngine.UI.Button scrimClose = panelRoot.AddComponent<UnityEngine.UI.Button>();
        scrimClose.transition = Selectable.Transition.None;
        scrimClose.onClick.AddListener(ClosePanel);

        cardRt = MetaUIHelper.CreateFramedCard(
            panelRoot.transform,
            "DevCard",
            new Color(0.07f, 0.09f, 0.15f, 0.98f),
            MetaUIHelper.CardBorderGold,
            14f,
            "panel_equip_detail");
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(900f, 1080f);
        cardRt.anchoredPosition = Vector2.zero;

        UnityEngine.UI.Image cardImg = cardRt.GetComponent<UnityEngine.UI.Image>();
        if (cardImg != null) cardImg.raycastTarget = true;

        Transform fill = cardRt.Find("Fill");
        if (fill == null) fill = cardRt;
        UnityEngine.UI.Image fillImg = fill.GetComponent<UnityEngine.UI.Image>();
        if (fillImg != null) fillImg.raycastTarget = true;

        // Tieu de + nut X
        TextMeshProUGUI hdr = MetaUIHelper.CreateText(fill, "DevHeader", "DEV TEST MENU (F1)", 30f, MetaUIHelper.TextGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        hdr.rectTransform.anchorMin = new Vector2(0.04f, 0.92f);
        hdr.rectTransform.anchorMax = new Vector2(0.84f, 0.985f);
        hdr.rectTransform.offsetMin = Vector2.zero;
        hdr.rectTransform.offsetMax = Vector2.zero;

        UnityEngine.UI.Button closeBtn = MetaUIHelper.CreateButton(fill, "CloseDevBtn", "X", 24f, MetaUIHelper.BtnCrimsonAction, out _, out _, "btn_crimson");
        RectTransform cRt = closeBtn.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(1f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(1f, 1f);
        cRt.sizeDelta = new Vector2(56f, 56f);
        cRt.anchoredPosition = new Vector2(-14f, -14f);
        closeBtn.onClick.AddListener(ClosePanel);

        // Khung VerticalLayout chua cac nhom nut
        GameObject bodyObj = new GameObject("DevBody");
        bodyObj.transform.SetParent(fill, false);
        RectTransform bodyRt = bodyObj.AddComponent<RectTransform>();
        bodyRt.anchorMin = new Vector2(0.035f, 0.085f);
        bodyRt.anchorMax = new Vector2(0.965f, 0.91f);
        bodyRt.offsetMin = Vector2.zero;
        bodyRt.offsetMax = Vector2.zero;

        VerticalLayoutGroup vlg = bodyObj.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // --- SECTION 1: BATTLE CHEATS ---
        AddSectionLabel(bodyRt, "BATTLE FAST CONTROLS");
        Transform rowBattle1 = CreateRow(bodyRt, 70f, 12f);
        AddActionBtn(rowBattle1, "INSTANT WIN", "btn_green", MetaUIHelper.BtnConfirmGreen, OnInstantWinClicked);
        AddActionBtn(rowBattle1, "KILL WAVE", "btn_gold", MetaUIHelper.BtnGoldAction, OnKillWaveClicked);

        Transform rowBattle2 = CreateRow(bodyRt, 66f, 12f);
        AddActionBtn(rowBattle2, "FULL MANA", "btn_blue", MetaUIHelper.BtnBlueAction, OnFullManaClicked);
        AddActionBtn(rowBattle2, "FULL HP + SHD", "btn_green", MetaUIHelper.BtnConfirmGreen, OnFullHealClicked);
        UnityEngine.UI.Button godBtn = AddActionBtn(rowBattle2, "GOD: OFF", "btn_navy", new Color(0.24f, 0.22f, 0.36f, 1f), OnToggleGodMode, out godBtnLbl, out godBtnBg);
        if (godBtn != null) RefreshGodButtonVisual();

        Transform rowSpeed = CreateRow(bodyRt, 62f, 12f);
        AddActionBtn(rowSpeed, "SPEED 1x", "btn_navy", new Color(0.18f, 0.22f, 0.30f, 1f), () => SetSpeed(1f));
        AddActionBtn(rowSpeed, "SPEED 2x", "btn_gold", MetaUIHelper.BtnGoldAction, () => SetSpeed(2f));
        AddActionBtn(rowSpeed, "SPEED 4x", "btn_crimson", new Color(0.76f, 0.20f, 0.72f, 1f), () => SetSpeed(4f));

        // --- SECTION 2: RESOURCES & GEAR ---
        AddSectionLabel(bodyRt, "RESOURCES & GEAR");
        Transform rowRes = CreateRow(bodyRt, 68f, 12f);
        AddActionBtn(rowRes, "+5,000 GOLD", "btn_gold", MetaUIHelper.BtnGoldAction, () => AddResources(5000, 0, 0, "+5,000 Gold"));
        AddActionBtn(rowRes, "+500 DIAMOND", "btn_blue", MetaUIHelper.BtnBlueAction, () => AddResources(0, 500, 0, "+500 Diamond"));
        AddActionBtn(rowRes, "+1,000 EXP", "btn_green", MetaUIHelper.BtnConfirmGreen, () => AddResources(0, 0, 1000, "+1,000 EXP"));

        Transform rowGear = CreateRow(bodyRt, 66f, 12f);
        AddActionBtn(rowGear, "+S-TIER SET", "btn_gold", MetaUIHelper.BtnGoldAction, OnGrantDragonSet);
        AddActionBtn(rowGear, "UNLOCK ALL 20", "btn_blue", MetaUIHelper.BtnBlueAction, OnUnlockAllLevels);
        AddActionBtn(rowGear, "CLEAR BAG", "btn_navy", new Color(0.22f, 0.26f, 0.36f, 1f), OnClearUnequippedBag);

        // --- SECTION 3: JUMP TO ANY STAGE / BOSS ---
        AddSectionLabel(bodyRt, "JUMP STRAIGHT TO STAGE / BOSS");
        Transform rowJump = CreateRow(bodyRt, 68f, 10f);
        AddActionBtn(rowJump, "< -1", "btn_navy", MetaUIHelper.CardBgDark, () => StepSelectedStage(-1));
        UnityEngine.UI.Image stageDisp = MetaUIHelper.CreatePanel(rowJump, "StageDisp", new Color(0.11f, 0.14f, 0.22f, 0.96f), false);
        stageSelectLbl = MetaUIHelper.CreateText(stageDisp.transform, "StageLbl", "STAGE 1", 22f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        AddActionBtn(rowJump, "+1 >", "btn_navy", MetaUIHelper.CardBgDark, () => StepSelectedStage(1));
        AddActionBtn(rowJump, "PLAY STAGE", "btn_green", MetaUIHelper.BtnConfirmGreen, () => JumpToStage(selectedStageId));

        Transform rowBossShortcuts = CreateRow(bodyRt, 58f, 10f);
        AddActionBtn(rowBossShortcuts, "L01 TUT", "btn_navy", MetaUIHelper.CardBgDark, () => JumpToStage(1));
        AddActionBtn(rowBossShortcuts, "L05 BOSS1", "btn_navy", MetaUIHelper.CardBgDark, () => JumpToStage(5));
        AddActionBtn(rowBossShortcuts, "L10 BOSS2", "btn_navy", MetaUIHelper.CardBgDark, () => JumpToStage(10));
        AddActionBtn(rowBossShortcuts, "L15 BOSS3", "btn_navy", MetaUIHelper.CardBgDark, () => JumpToStage(15));
        AddActionBtn(rowBossShortcuts, "L20 BOSS4", "btn_crimson", MetaUIHelper.BtnCrimsonAction, () => JumpToStage(20));

        // --- SECTION 4: SAVE & STORY RESET ---
        AddSectionLabel(bodyRt, "STORY & SAVE RESET");
        Transform rowReset = CreateRow(bodyRt, 70f, 12f);
        AddActionBtn(rowReset, "RESET STORY + TUT", "btn_blue", MetaUIHelper.BtnBlueAction, OnResetStoryAndTutorial);
        AddActionBtn(rowReset, "RESET FULL SAVE", "btn_crimson", MetaUIHelper.BtnCrimsonAction, OnResetFullSave);

        // Status footer bar
        UnityEngine.UI.Image stBg = MetaUIHelper.CreatePanel(fill, "DevStatusBar", new Color(0.05f, 0.07f, 0.12f, 0.95f), false);
        stBg.rectTransform.anchorMin = new Vector2(0.035f, 0.018f);
        stBg.rectTransform.anchorMax = new Vector2(0.965f, 0.072f);
        stBg.rectTransform.offsetMin = Vector2.zero;
        stBg.rectTransform.offsetMax = Vector2.zero;
        statusTxt = MetaUIHelper.CreateText(stBg.transform, "StatusTxt", "Ready. Press F1 or DEV to toggle.", 19f, MetaUIHelper.TextCyan, TextAlignmentOptions.Center, FontStyles.Bold);
        statusTxt.enableAutoSizing = true;
        statusTxt.fontSizeMin = 13f;
        statusTxt.fontSizeMax = 19f;

        panelRoot.SetActive(false);
        isPanelOpen = false;
    }

    private static void AddSectionLabel(Transform parent, string title)
    {
        GameObject obj = new GameObject("Hdr_" + title);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, 28f);
        TextMeshProUGUI txt = MetaUIHelper.CreateText(rt, "Txt", title, 18f, MetaUIHelper.TextMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        txt.raycastTarget = false;
    }

    private static Transform CreateRow(Transform parent, float height, float spacing)
    {
        GameObject obj = new GameObject("Row");
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);

        HorizontalLayoutGroup hlg = obj.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = spacing;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        return obj.transform;
    }

    private static UnityEngine.UI.Button AddActionBtn(
        Transform parent,
        string label,
        string skin,
        Color fallbackColor,
        UnityEngine.Events.UnityAction onClick)
    {
        return AddActionBtn(parent, label, skin, fallbackColor, onClick, out _, out _);
    }

    private static UnityEngine.UI.Button AddActionBtn(
        Transform parent,
        string label,
        string skin,
        Color fallbackColor,
        UnityEngine.Events.UnityAction onClick,
        out TextMeshProUGUI lbl,
        out UnityEngine.UI.Image bg)
    {
        UnityEngine.UI.Button btn = MetaUIHelper.CreateButton(parent, "Btn_" + label, label, 19f, fallbackColor, out lbl, out bg, skin);
        if (lbl != null)
        {
            lbl.enableAutoSizing = true;
            lbl.fontSizeMin = 12f;
            lbl.fontSizeMax = 19f;
            lbl.enableWordWrapping = false;
        }
        btn.onClick.AddListener(() =>
        {
            AudioManager.Instance?.PlaySoundButtonClick();
            onClick?.Invoke();
        });
        return btn;
    }

    private void TogglePanel()
    {
        if (isPanelOpen) ClosePanel();
        else OpenPanel();
    }

    private void OpenPanel()
    {
        isPanelOpen = true;
        RefreshGodButtonVisual();
        if (GameModeManager.Instance?.CurrentLevelConfig != null)
        {
            selectedStageId = Mathf.Clamp(GameModeManager.Instance.CurrentLevelConfig.LevelID, 1, MetaProgressionSystem.TOTAL_CAMPAIGN_LEVELS);
            UpdateStageSelectLabel();
        }
        panelRoot.SetActive(true);
        cardRt.DOKill();
        cardRt.localScale = Vector3.one * 0.90f;
        cardRt.DOScale(Vector3.one, 0.16f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    private void ClosePanel()
    {
        isPanelOpen = false;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private void SetStatus(string msg)
    {
        if (statusTxt != null) statusTxt.text = msg;
    }

    private void OnInstantWinClicked()
    {
        if (BattleManager.Instance != null && BattleManager.Instance.DevInstantWinBattle())
        {
            SetStatus("Instant Win triggered!");
            ClosePanel();
        }
        else
        {
            SetStatus("Enter a battle first to use Instant Win.");
        }
    }

    private void OnKillWaveClicked()
    {
        if (BattleManager.Instance != null && BattleManager.Instance.DevKillCurrentWave())
        {
            SetStatus("Current wave cleared -> advancing!");
            ClosePanel();
        }
        else
        {
            SetStatus("Enter a battle first to kill current wave.");
        }
    }

    private void OnFullManaClicked()
    {
        if (BattleManager.Instance != null && BattleManager.Instance.DevFillPlayerMana())
        {
            SetStatus("Hero Mana filled to 100%!");
            ClosePanel();
        }
        else
        {
            SetStatus("No active Hero in battle.");
        }
    }

    private void OnFullHealClicked()
    {
        if (BattleManager.Instance != null && BattleManager.Instance.DevFullHealPlayer())
        {
            SetStatus("Hero HP restored + 50% Shield added!");
            ClosePanel();
        }
        else
        {
            SetStatus("No active Hero in battle.");
        }
    }

    private void OnToggleGodMode()
    {
        if (BattleManager.Instance == null)
        {
            SetStatus("BattleManager not ready.");
            return;
        }
        BattleManager.Instance.DevGodMode = !BattleManager.Instance.DevGodMode;
        RefreshGodButtonVisual();
        SetStatus(BattleManager.Instance.DevGodMode ? "GOD MODE: ON (0 damage taken)" : "GOD MODE: OFF");
    }

    private void RefreshGodButtonVisual()
    {
        bool on = BattleManager.Instance != null && BattleManager.Instance.DevGodMode;
        if (godBtnLbl != null) godBtnLbl.text = on ? "GOD: ON" : "GOD: OFF";
        if (godBtnBg != null)
        {
            MetaUIHelper.SetButtonSkin(
                godBtnBg,
                on ? "btn_gold" : "btn_navy",
                on ? MetaUIHelper.BtnGoldAction : new Color(0.24f, 0.22f, 0.36f, 1f));
        }
    }

    private void SetSpeed(float spd)
    {
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.SetBattleSpeed(spd);
            SetStatus($"Combat speed set to {Mathf.RoundToInt(spd)}x!");
        }
        else
        {
            int si = Mathf.RoundToInt(spd);
            PlayerPrefs.SetInt("HeroAdventure_CombatSpeedMult", si);
            PlayerPrefs.SetInt("HeroAdventure_CombatSpeed2x", si >= 2 ? 1 : 0);
            PlayerPrefs.Save();
            SetStatus($"Saved speed preference: {si}x");
        }
    }

    private void AddResources(int gold, int diamond, int exp, string label)
    {
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) return;
        data.AddResources(gold, diamond, exp);
        data.Save();
        ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
        GameSceneManager.Instance?.RefreshTopBar();
        SetStatus($"Added {label}! (Lv.{data.PlayerLevel} | {data.Gold}G | {data.Diamond}D)");
    }

    private void OnGrantDragonSet()
    {
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) return;

        int added = 0;
        for (int id = 18; id <= 23; id++)
        {
            if (data.IsBagFull) break;
            data.AddEquipmentInstance(id, 1, saveAndNotify: false);
            added++;
        }
        data.Save();
        ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
        SetStatus(added > 0 ? $"Added {added}/6 Crimson Dragon S-Tier items to bag!" : "Bag is full (24/24) - Clear Bag first!");
    }

    private void OnUnlockAllLevels()
    {
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) return;
        data.MaxUnlockedLevel = MetaProgressionSystem.TOTAL_CAMPAIGN_LEVELS;
        data.Save();
        ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
        SetStatus("Unlocked all 20 Campaign levels (Chapters 1-4)!");
    }

    private void OnClearUnequippedBag()
    {
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) return;
        List<int> toRemove = new List<int>();
        var bag = data.InventoryItems;
        for (int i = 0; i < bag.Count; i++)
        {
            if (!data.IsInstanceEquipped(bag[i].uid))
            {
                toRemove.Add(bag[i].uid);
            }
        }
        for (int i = 0; i < toRemove.Count; i++)
        {
            data.RemoveEquipmentInstance(toRemove[i], saveAndNotify: false);
        }
        data.Save();
        ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
        SetStatus($"Cleared {toRemove.Count} unequipped items from bag!");
    }

    private void StepSelectedStage(int delta)
    {
        selectedStageId += delta;
        if (selectedStageId < 1) selectedStageId = MetaProgressionSystem.TOTAL_CAMPAIGN_LEVELS;
        if (selectedStageId > MetaProgressionSystem.TOTAL_CAMPAIGN_LEVELS) selectedStageId = 1;
        UpdateStageSelectLabel();
    }

    private void UpdateStageSelectLabel()
    {
        if (stageSelectLbl != null)
        {
            stageSelectLbl.text = $"STAGE {selectedStageId}";
        }
    }

    private void JumpToStage(int levelId)
    {
        selectedStageId = Mathf.Clamp(levelId, 1, MetaProgressionSystem.TOTAL_CAMPAIGN_LEVELS);
        UpdateStageSelectLabel();

        if (GameSceneManager.Instance != null && GameSceneManager.Instance.TryStartLevel(selectedStageId))
        {
            SetStatus($"Launched Stage {selectedStageId}!");
            ClosePanel();
        }
        else
        {
            SetStatus($"Failed to launch Stage {selectedStageId}.");
        }
    }

    private void OnResetStoryAndTutorial()
    {
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) return;
        data.SeenStoryFlags = 0;
        data.Save();
        SetStatus("Cleared all Story & Level 1 Tutorial flags!");
    }

    private void OnResetFullSave()
    {
        if (DataManager.Instance == null) return;

        if (BattleManager.Instance != null) BattleManager.Instance.DevGodMode = false;
        FirstBattleTutorialOverlay.HideImmediate();
        DataManager.Instance.ResetAllProgress(preserveAudioSettings: true);
        ClosePanel();
        GameSceneManager.Instance?.ShowMainMenu();
        StoryDialogueOverlay.PlaySequence(StoryEventId.Prologue, markSeen: true);
    }
}
