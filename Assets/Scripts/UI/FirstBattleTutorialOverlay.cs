using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Huong dan tuong tac 3 buoc gon nhe cho Ai 1 (khong khoa ban co, co nut SKIP, tu tat vinh vien sau khi xong):
/// Buoc 1: Hoan doi 2 vien ngoc ke nhau de tao hang 3+ (giai thich Sword / Heart / Shield).
/// Buoc 2: Chon muc tieu tan cong khi co nhieu quai & doc dau hieu luot danh ke tiep.
/// Buoc 3: Xa Mana Skill (ULT don muc tieu / AOE toan man / bat AUTO) khi thanh Mana day 100%.
/// </summary>
public class FirstBattleTutorialOverlay : MonoBehaviour
{
    private enum TutorialStep
    {
        Inactive = 0,
        Step1_MatchGems = 1,
        Step2_TargetEnemy = 2,
        Step3_WaitMana = 3,
        Step3_CastSkill = 4,
        Completed = 5
    }

    private static FirstBattleTutorialOverlay instance;

    private Canvas overlayCanvas;
    private RectTransform bannerRt;
    private TextMeshProUGUI stepTitleTxt;
    private TextMeshProUGUI stepBodyTxt;
    private UnityEngine.UI.Button skipBtn;
    private CanvasGroup bannerCg;

    private TutorialStep currentStep = TutorialStep.Inactive;
    private int turnsSinceStep2 = 0;
    private Coroutine autoHideRoutine;

    public static bool IsActive => instance != null && instance.currentStep != TutorialStep.Inactive && instance.currentStep != TutorialStep.Completed;

    private static FirstBattleTutorialOverlay EnsureInstance()
    {
        if (instance != null) return instance;
        GameObject go = new GameObject("FirstBattleTutorialCanvas");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<FirstBattleTutorialOverlay>();
        instance.BuildUI();
        return instance;
    }

    public static void TryBeginForLevel(int levelId)
    {
        SecureGameData data = DataManager.Instance?.GameData;
        if (levelId != 1 || data == null)
        {
            HideImmediate();
            return;
        }
        if (data.HasSeenStoryFlag(SecureGameData.STORY_FLAG_TUTORIAL_L01) || data.MaxUnlockedLevel > 1)
        {
            HideImmediate();
            return;
        }

        FirstBattleTutorialOverlay ov = EnsureInstance();
        ov.StartStep1();
    }

    public static void NotifyPlayerTurnStarted(Player player, int aliveEnemyCount)
    {
        if (!IsActive || instance == null) return;
        instance.HandlePlayerTurnStarted(player, aliveEnemyCount);
    }

    public static void NotifyFirstMatch()
    {
        if (!IsActive || instance == null) return;
        if (instance.currentStep == TutorialStep.Step1_MatchGems)
        {
            instance.EnterStep2();
        }
    }

    public static void NotifyTargetSelectionRequired()
    {
        if (!IsActive || instance == null) return;
        if (instance.currentStep == TutorialStep.Step1_MatchGems)
        {
            instance.EnterStep2();
        }
    }

    public static void NotifyTargetSelected()
    {
        if (!IsActive || instance == null) return;
        if (instance.currentStep == TutorialStep.Step2_TargetEnemy)
        {
            instance.EnterWaitMana();
        }
    }

    public static void NotifyManaFull()
    {
        if (!IsActive || instance == null) return;
        if (instance.currentStep == TutorialStep.Step1_MatchGems ||
            instance.currentStep == TutorialStep.Step2_TargetEnemy ||
            instance.currentStep == TutorialStep.Step3_WaitMana)
        {
            instance.EnterStep3CastSkill();
        }
    }

    public static void NotifySkillCast()
    {
        if (!IsActive || instance == null) return;
        if (instance.currentStep == TutorialStep.Step3_CastSkill)
        {
            instance.CompleteTutorial(showToast: true);
        }
    }

    public static void NotifyLevel1Victory()
    {
        if (!IsActive || instance == null) return;
        instance.CompleteTutorial(showToast: false);
    }

    public static void HideImmediate()
    {
        if (instance == null) return;
        if (instance.autoHideRoutine != null)
        {
            instance.StopCoroutine(instance.autoHideRoutine);
            instance.autoHideRoutine = null;
        }
        instance.currentStep = TutorialStep.Inactive;
        if (instance.bannerRt != null)
        {
            instance.bannerRt.DOKill();
            instance.bannerRt.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void BuildUI()
    {
        overlayCanvas = gameObject.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 190;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        // Khung nhac gon nam ngay duoi Top HUD tran dau, raycastTarget=false de KHONG can thao tac keo gem/chon quai
        bannerRt = MetaUIHelper.CreateFramedCard(
            transform,
            "TutorialCoachBanner",
            new Color(0.06f, 0.09f, 0.16f, 0.94f),
            MetaUIHelper.CardBorderGold,
            10f,
            "panel_summary_dark");
        bannerRt.anchorMin = new Vector2(0.5f, 1f);
        bannerRt.anchorMax = new Vector2(0.5f, 1f);
        bannerRt.pivot = new Vector2(0.5f, 1f);
        bannerRt.sizeDelta = new Vector2(960f, 128f);
        bannerRt.anchoredPosition = new Vector2(0f, -158f);

        UnityEngine.UI.Image rootImg = bannerRt.GetComponent<UnityEngine.UI.Image>();
        if (rootImg != null) rootImg.raycastTarget = false;

        Transform fill = bannerRt.Find("Fill");
        if (fill == null) fill = bannerRt;
        UnityEngine.UI.Image fillImg = fill.GetComponent<UnityEngine.UI.Image>();
        if (fillImg != null) fillImg.raycastTarget = false;

        bannerCg = bannerRt.gameObject.AddComponent<CanvasGroup>();

        stepTitleTxt = MetaUIHelper.CreateText(fill, "StepTitle", "STEP 1/3 - MATCH RUNES", 22f, MetaUIHelper.TextGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        stepTitleTxt.rectTransform.anchorMin = new Vector2(0.03f, 0.56f);
        stepTitleTxt.rectTransform.anchorMax = new Vector2(0.82f, 0.94f);
        stepTitleTxt.rectTransform.offsetMin = Vector2.zero;
        stepTitleTxt.rectTransform.offsetMax = Vector2.zero;
        stepTitleTxt.raycastTarget = false;

        stepBodyTxt = MetaUIHelper.CreateText(fill, "StepBody", "", 20f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        stepBodyTxt.rectTransform.anchorMin = new Vector2(0.03f, 0.06f);
        stepBodyTxt.rectTransform.anchorMax = new Vector2(0.82f, 0.56f);
        stepBodyTxt.rectTransform.offsetMin = Vector2.zero;
        stepBodyTxt.rectTransform.offsetMax = Vector2.zero;
        stepBodyTxt.enableAutoSizing = true;
        stepBodyTxt.fontSizeMin = 14f;
        stepBodyTxt.fontSizeMax = 20f;
        stepBodyTxt.raycastTarget = false;

        skipBtn = MetaUIHelper.CreateButton(fill, "SkipTutorialBtn", "SKIP", 18f, new Color(0.18f, 0.22f, 0.34f, 0.96f), out _, out _, "btn_navy");
        RectTransform sRt = skipBtn.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0.84f, 0.20f);
        sRt.anchorMax = new Vector2(0.975f, 0.80f);
        sRt.offsetMin = Vector2.zero;
        sRt.offsetMax = Vector2.zero;
        skipBtn.onClick.AddListener(OnSkipClicked);

        bannerRt.gameObject.SetActive(false);
    }

    private void StartStep1()
    {
        if (autoHideRoutine != null) { StopCoroutine(autoHideRoutine); autoHideRoutine = null; }
        currentStep = TutorialStep.Step1_MatchGems;
        turnsSinceStep2 = 0;
        ShowBanner(
            "STEP 1/3 - MATCH 3+ RUNES",
            "Swap 2 adjacent gems to match 3+. Sword = DMG, Heart = Heal, Shield = Armor.",
            MetaUIHelper.TextGold);
    }

    private void EnterStep2()
    {
        currentStep = TutorialStep.Step2_TargetEnemy;
        turnsSinceStep2 = 0;
        ShowBanner(
            "STEP 2/3 - PICK TARGET",
            "Tap any enemy to strike when prompted. Watch the turn icon for who attacks next!",
            MetaUIHelper.TextCyan);
    }

    private void EnterWaitMana()
    {
        currentStep = TutorialStep.Step3_WaitMana;
        if (bannerRt != null) bannerRt.gameObject.SetActive(false);
    }

    private void EnterStep3CastSkill()
    {
        currentStep = TutorialStep.Step3_CastSkill;
        ShowBanner(
            "STEP 3/3 - MANA SKILL READY!",
            "Mana is FULL! Tap ULT (single) or AOE (all enemies) to cast your Hero Skill.",
            new Color(1.00f, 0.64f, 0.24f, 1f));
    }

    private void HandlePlayerTurnStarted(Player player, int aliveEnemyCount)
    {
        if (player != null && player.IsManaFull)
        {
            EnterStep3CastSkill();
            return;
        }

        if (currentStep == TutorialStep.Step2_TargetEnemy)
        {
            turnsSinceStep2++;
            if (turnsSinceStep2 >= 2)
            {
                EnterWaitMana();
            }
        }
    }

    private void ShowBanner(string title, string body, Color titleColor)
    {
        if (bannerRt == null) return;
        stepTitleTxt.text = title;
        stepTitleTxt.color = titleColor;
        stepBodyTxt.text = body;
        if (skipBtn != null) skipBtn.gameObject.SetActive(true);

        bannerRt.gameObject.SetActive(true);
        bannerRt.DOKill();
        bannerCg.DOKill();
        bannerCg.alpha = 1f;
        bannerRt.localScale = new Vector3(0.94f, 0.86f, 1f);
        bannerRt.DOScale(Vector3.one, 0.18f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    private void OnSkipClicked()
    {
        AudioManager.Instance?.PlaySoundButtonClick();
        CompleteTutorial(showToast: false);
    }

    private void CompleteTutorial(bool showToast)
    {
        currentStep = TutorialStep.Completed;
        if (DataManager.Instance?.GameData != null)
        {
            DataManager.Instance.GameData.MarkStoryFlagSeen(SecureGameData.STORY_FLAG_TUTORIAL_L01, save: true);
        }

        if (!showToast || bannerRt == null)
        {
            HideImmediate();
            return;
        }

        stepTitleTxt.text = "TUTORIAL COMPLETE!";
        stepTitleTxt.color = new Color(0.42f, 0.94f, 0.56f, 1f);
        stepBodyTxt.text = "You have mastered the rune board. Good luck, Hero!";
        if (skipBtn != null) skipBtn.gameObject.SetActive(false);

        if (autoHideRoutine != null) StopCoroutine(autoHideRoutine);
        autoHideRoutine = StartCoroutine(AutoHideRoutine(1.8f));
    }

    private IEnumerator AutoHideRoutine(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (bannerRt != null) bannerRt.gameObject.SetActive(false);
        autoHideRoutine = null;
    }
}
