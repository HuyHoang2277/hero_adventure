using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Bản đồ Story cuộn dọc liền mạch 4 Chapter (kiểu Candy Crush) tích hợp:
/// - 2 lớp mây tách khỏi BG: SeamMistLayer (mây giáp ranh mỏng trôi nhẹ) & ChapterLockCloudGate (mây khóa tự dạt sang 2 bên + mờ dần khi mở chương mới).
/// - Viewport Culling: chỉ bật tối đa 2 Chapter nằm trong/lân cận khung nhìn để tối ưu draw call & animation.
/// - Lazy Load / Release: nạp sprite map từ Resources/StoryMaps khi mở và giải phóng khi đóng bản đồ.
/// </summary>
public class StoryMapScrollController : MonoBehaviour
{
    private const float SECTION_HEIGHT = 1620f;
    private const float SEAM_OVERLAP = 60f;
    private const float SECTION_STEP = SECTION_HEIGHT - SEAM_OVERLAP; // 1560px
    private const float CULL_PADDING = 360f;
    private const string PREF_LAST_ANIMATED_CHAPTER = "HeroAdv_LastAnimatedUnlockedChapter";

    private class ChapterSectionView
    {
        public int ChapterIndex;
        public ChapterConfigSO Config;
        public RectTransform SectionRect;
        public float BottomY;
        public float TopY;
        public UnityEngine.UI.Image MapImage;
        public GameObject LockedFogObj;
        public readonly List<LevelUI> Nodes = new List<LevelUI>();
        public readonly List<int> GlobalLevelIndices = new List<int>();
        public bool SpriteLoaded;
    }

    private class CloudSeamView
    {
        public int TargetChapterID; // Chương ở phía trên đường nối (2, 3, 4)
        public int RequiredClearLevel;
        public RectTransform SeamRoot;
        public float CenterY;

        // Lớp 1: Mây giáp ranh mỏng luôn tồn tại
        public RectTransform MistLeft;
        public RectTransform MistRight;
        public float MistLeftBaseX;
        public float MistRightBaseX;
        public float DriftPhase;

        // Lớp 2: Cụm mây khóa chương (dạt sang 2 bên + fade-out khi mở khóa)
        public GameObject LockGateRoot;
        public RectTransform LockCloudLeft;
        public RectTransform LockCloudRight;
        public CanvasGroup LockGateCanvasGroup;
        public TextMeshProUGUI LockLabelText;
        public GameObject UnlockedRibbonObj;
        public bool IsPlayingUnlockAnim;
    }

    private ChapterConfigSO[] chapters;
    private LevelConfig[] allLevels;
    private Sprite fallbackMapSprite;
    private LevelUI normalNodeTemplate;
    private LevelUI bossNodeTemplate;
    private Sprite lockedSprite;
    private Sprite unlockedSprite;
    private Sprite lockedBossSprite;
    private Sprite unlockedBossSprite;

    private ScrollRect scrollRect;
    private RectTransform viewportRect;
    private RectTransform contentRect;
    private float totalContentHeight;

    // Sticky Header + Quick Jump Pills
    private TextMeshProUGUI headerChapterTitle;
    private TextMeshProUGUI headerStarCount;
    private TextMeshProUGUI headerStoryHook;
    private UnityEngine.UI.Image headerAccentBar;
    private readonly List<UnityEngine.UI.Button> quickJumpButtons = new List<UnityEngine.UI.Button>();
    private readonly List<UnityEngine.UI.Image> quickJumpBgs = new List<UnityEngine.UI.Image>();
    private readonly List<TextMeshProUGUI> quickJumpLabels = new List<TextMeshProUGUI>();

    private readonly List<ChapterSectionView> sections = new List<ChapterSectionView>();
    private readonly List<CloudSeamView> seams = new List<CloudSeamView>();

    private int activeHeaderChapterIdx = -1;
    private bool isBuilt = false;
    private Tween autoScrollTween;

    private static Sprite cachedSoftCloudSprite;
    private static Sprite cachedVerticalFadeSprite;

    public bool IsBuilt => isBuilt;

    public void Initialize(
        Transform selectLevelRoot,
        ChapterConfigSO[] chapterConfigs,
        LevelConfig[] flattenedLevels,
        LevelUI[] legacySceneNodes,
        Sprite normalLocked,
        Sprite normalUnlocked,
        Sprite bossLocked,
        Sprite bossUnlocked)
    {
        chapters = chapterConfigs;
        allLevels = flattenedLevels;
        lockedSprite = normalLocked;
        unlockedSprite = normalUnlocked;
        lockedBossSprite = bossLocked;
        unlockedBossSprite = bossUnlocked;

        if (isBuilt)
        {
            RefreshAll(scrollToFrontier: true);
            return;
        }

        if (chapters == null || chapters.Length == 0)
        {
            Debug.LogWarning("[StoryMapScrollController] Không có ChapterConfigSO để dựng bản đồ cuộn!");
            return;
        }

        // Lấy sprite nền mặc định & 2 node mẫu (thường + boss) từ scene gốc (không Destroy để bảo toàn reference!)
        Transform legacyBgRoot = selectLevelRoot.Find("BackgroundUI");
        if (legacyBgRoot != null)
        {
            UnityEngine.UI.Image bgImg = legacyBgRoot.GetComponentInChildren<UnityEngine.UI.Image>(true);
            if (bgImg != null) fallbackMapSprite = bgImg.sprite;
            legacyBgRoot.gameObject.SetActive(false);
        }

        Transform legacyLevelRoot = selectLevelRoot.Find("Level");
        if (legacySceneNodes != null && legacySceneNodes.Length > 0)
        {
            normalNodeTemplate = legacySceneNodes[0];
            bossNodeTemplate = legacySceneNodes[legacySceneNodes.Length - 1];
        }
        if (legacyLevelRoot != null)
        {
            legacyLevelRoot.gameObject.SetActive(false);
        }

        // Ẩn cụm nút trái/phải cũ vì đã chuyển sang bản đồ cuộn dọc liền mạch
        Transform selectLevelUI = selectLevelRoot.Find("SelectLevelUI");
        if (selectLevelUI != null)
        {
            Transform dirBtn = selectLevelUI.Find("DirectionBtn");
            if (dirBtn != null) dirBtn.gameObject.SetActive(false);
        }

        BuildScrollMapHierarchy(selectLevelRoot, selectLevelUI);
        isBuilt = true;
        RefreshAll(scrollToFrontier: true);
    }

    private void BuildScrollMapHierarchy(Transform selectLevelRoot, Transform selectLevelUI)
    {
        // PHẢI gắn StoryMapScrollView vào trong Canvas thực (SelectLevelUI), vì -----SELECTLEVEL----- chỉ là Transform rỗng không có Canvas!
        Transform canvasHost = selectLevelUI != null ? selectLevelUI : selectLevelRoot;
        if (canvasHost.GetComponentInParent<Canvas>() == null)
        {
            Canvas foundCanvas = selectLevelRoot.GetComponentInChildren<Canvas>(true);
            if (foundCanvas != null) canvasHost = foundCanvas.transform;
        }

        Transform oldOnRoot = selectLevelRoot.Find("StoryMapScrollView");
        if (oldOnRoot != null) Destroy(oldOnRoot.gameObject);
        Transform existingScroll = canvasHost.Find("StoryMapScrollView");
        if (existingScroll != null) Destroy(existingScroll.gameObject);

        // 1. ScrollView gốc đặt ở sibling 0 bên trong SelectLevelUI Canvas (nằm dưới TopUI & ChapterHeader)
        GameObject scrollObj = new GameObject("StoryMapScrollView");
        scrollObj.transform.SetParent(canvasHost, false);
        scrollObj.transform.SetAsFirstSibling();

        RectTransform scrollRt = scrollObj.AddComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero;
        scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = Vector2.zero;
        scrollRt.offsetMax = Vector2.zero;

        scrollRect = scrollObj.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.elasticity = 0.08f;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;
        scrollRect.scrollSensitivity = 48f;

        // 2. Viewport (tuân thủ chuẩn uGUI ScrollView: RectMask2D + Image)
        GameObject vpObj = new GameObject("Viewport");
        vpObj.transform.SetParent(scrollObj.transform, false);
        viewportRect = vpObj.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;
        vpObj.AddComponent<RectMask2D>();

        UnityEngine.UI.Image vpImg = vpObj.AddComponent<UnityEngine.UI.Image>();
        vpImg.sprite = MetaUIHelper.GetWhiteSprite();
        vpImg.color = new Color(0.04f, 0.05f, 0.08f, 1f);
        vpImg.raycastTarget = true;

        // 3. Content chứa 4 Chapter xếp liền từ dưới lên trên + 3 dải mây giáp ranh
        int count = chapters.Length;
        totalContentHeight = SECTION_HEIGHT + Mathf.Max(0, count - 1) * SECTION_STEP;

        GameObject contentObj = new GameObject("Content");
        contentObj.transform.SetParent(vpObj.transform, false);
        contentRect = contentObj.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 0f);
        contentRect.anchorMax = new Vector2(1f, 0f);
        contentRect.pivot = new Vector2(0.5f, 0f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, totalContentHeight);

        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;
        scrollRect.onValueChanged.AddListener(HandleScrollValueChanged);

        // 4. Tạo các ChapterSection (từ đáy Ch.1 -> đỉnh Ch.4)
        sections.Clear();
        for (int c = 0; c < count; c++)
        {
            sections.Add(BuildChapterSection(c, chapters[c]));
        }

        // 5. Tạo các dải mây tách riêng nằm TRÊN toàn bộ nền Chapter
        seams.Clear();
        for (int s = 0; s < count - 1; s++)
        {
            seams.Add(BuildCloudSeam(s, chapters[s], chapters[s + 1]));
        }

        // 6. Gộp gọn tiêu đề Chapter + Sao + Cốt truyện vào thẳng giữa TopUI (không đè 2 khung!) & đặt thanh nhảy nhanh gọn ở đáy màn hình
        BuildUnifiedTopAndBottomBar(selectLevelUI != null ? selectLevelUI : selectLevelRoot);
    }

    private ChapterSectionView BuildChapterSection(int chapterIdx, ChapterConfigSO cfg)
    {
        float bottomY = chapterIdx * SECTION_STEP;

        GameObject secObj = new GameObject($"ChapterSection_{cfg.ChapterID}");
        secObj.transform.SetParent(contentRect, false);
        RectTransform secRt = secObj.AddComponent<RectTransform>();
        secRt.anchorMin = new Vector2(0f, 0f);
        secRt.anchorMax = new Vector2(1f, 0f);
        secRt.pivot = new Vector2(0.5f, 0f);
        secRt.anchoredPosition = new Vector2(0f, bottomY);
        secRt.sizeDelta = new Vector2(0f, SECTION_HEIGHT);

        // Ảnh bản đồ nền (nạp lazy ở UpdateViewportCulling)
        GameObject mapObj = new GameObject("MapBackground");
        mapObj.transform.SetParent(secObj.transform, false);
        RectTransform mapRt = mapObj.AddComponent<RectTransform>();
        mapRt.anchorMin = Vector2.zero;
        mapRt.anchorMax = Vector2.one;
        mapRt.offsetMin = Vector2.zero;
        mapRt.offsetMax = Vector2.zero;

        UnityEngine.UI.Image mapImg = mapObj.AddComponent<UnityEngine.UI.Image>();
        mapImg.raycastTarget = false;
        mapImg.preserveAspect = false;
        mapImg.color = cfg.MapBackgroundTint.a > 0.01f ? cfg.MapBackgroundTint : Color.white;

        // Dải chuyển mềm ở mép đáy cho Chapter 2..4 để tránh đường cắt cứng trước khi mây phủ lên
        if (chapterIdx > 0)
        {
            GameObject fadeObj = new GameObject("BottomSoftBlend");
            fadeObj.transform.SetParent(secObj.transform, false);
            RectTransform fadeRt = fadeObj.AddComponent<RectTransform>();
            fadeRt.anchorMin = new Vector2(0f, 0f);
            fadeRt.anchorMax = new Vector2(1f, 0f);
            fadeRt.pivot = new Vector2(0.5f, 0f);
            fadeRt.anchoredPosition = Vector2.zero;
            fadeRt.sizeDelta = new Vector2(0f, SEAM_OVERLAP + 36f);

            UnityEngine.UI.Image fadeImg = fadeObj.AddComponent<UnityEngine.UI.Image>();
            fadeImg.sprite = GetOrCreateVerticalFadeSprite();
            fadeImg.color = new Color(cfg.CloudSeamColor.r * 0.25f, cfg.CloudSeamColor.g * 0.25f, cfg.CloudSeamColor.b * 0.28f, 0.55f);
            fadeImg.raycastTarget = false;
        }

        // 5 Node LevelUI clone từ template gốc
        ChapterSectionView view = new ChapterSectionView
        {
            ChapterIndex = chapterIdx,
            Config = cfg,
            SectionRect = secRt,
            BottomY = bottomY,
            TopY = bottomY + SECTION_HEIGHT,
            MapImage = mapImg,
            SpriteLoaded = false
        };

        int stageCount = cfg.Levels != null ? cfg.Levels.Length : 0;
        for (int j = 0; j < stageCount; j++)
        {
            LevelConfig lvCfg = cfg.Levels[j];
            if (lvCfg == null) continue;

            bool isBoss = lvCfg.IsBossLevel || j == stageCount - 1;
            LevelUI template = (isBoss && bossNodeTemplate != null) ? bossNodeTemplate : normalNodeTemplate;
            if (template == null) continue;

            LevelUI nodeInstance = Instantiate(template, secObj.transform);
            nodeInstance.gameObject.name = $"Node_Lv{lvCfg.LevelID}";
            nodeInstance.gameObject.SetActive(true);

            Vector2 normPos = GetNodeNormalizedPos(cfg, j);
            RectTransform nodeRt = nodeInstance.GetComponent<RectTransform>();
            if (nodeRt != null)
            {
                nodeRt.anchorMin = normPos;
                nodeRt.anchorMax = normPos;
                nodeRt.pivot = new Vector2(0.5f, 0.5f);
                nodeRt.anchoredPosition = Vector2.zero;
            }

            int globalIdx = FindGlobalLevelIndex(lvCfg.LevelID);
            view.Nodes.Add(nodeInstance);
            view.GlobalLevelIndices.Add(globalIdx);
        }

        // Lớp sương mờ phủ vùng Chapter chưa mở khóa (vẫn nhìn thấy lờ mờ địa hình)
        GameObject fogObj = new GameObject("LockedRegionFog");
        fogObj.transform.SetParent(secObj.transform, false);
        RectTransform fogRt = fogObj.AddComponent<RectTransform>();
        fogRt.anchorMin = Vector2.zero;
        fogRt.anchorMax = Vector2.one;
        fogRt.offsetMin = Vector2.zero;
        fogRt.offsetMax = Vector2.zero;

        UnityEngine.UI.Image fogImg = fogObj.AddComponent<UnityEngine.UI.Image>();
        fogImg.sprite = MetaUIHelper.GetWhiteSprite();
        fogImg.color = new Color(0.06f, 0.08f, 0.14f, 0.42f);
        fogImg.raycastTarget = false;
        fogObj.SetActive(false);
        view.LockedFogObj = fogObj;

        return view;
    }

    private CloudSeamView BuildCloudSeam(int lowerIdx, ChapterConfigSO lowerCfg, ChapterConfigSO upperCfg)
    {
        float centerY = (lowerIdx + 1) * SECTION_STEP + SEAM_OVERLAP * 0.5f;

        GameObject seamObj = new GameObject($"CloudSeam_{lowerCfg.ChapterID}_to_{upperCfg.ChapterID}");
        seamObj.transform.SetParent(contentRect, false);
        RectTransform seamRt = seamObj.AddComponent<RectTransform>();
        seamRt.anchorMin = new Vector2(0f, 0f);
        seamRt.anchorMax = new Vector2(1f, 0f);
        seamRt.pivot = new Vector2(0.5f, 0.5f);
        seamRt.anchoredPosition = new Vector2(0f, centerY);
        seamRt.sizeDelta = new Vector2(0f, 340f);

        Sprite cloudSprite = lowerCfg.CloudSeamSpriteOverride != null
            ? lowerCfg.CloudSeamSpriteOverride
            : GetOrCreateSoftCloudSprite();

        Color seamColor = lowerCfg.CloudSeamColor.a > 0.01f
            ? lowerCfg.CloudSeamColor
            : new Color(0.92f, 0.90f, 0.86f, 0.92f);

        // ---- LỚP 1: Mây giáp ranh mỏng ở 2 bên cánh (giữ tâm đường thông thoáng, luôn trôi nhẹ) ----
        RectTransform mistLeft = CreateCloudSpriteLayer(
            seamObj.transform,
            "SeamMistLeft",
            cloudSprite,
            new Color(seamColor.r, seamColor.g, seamColor.b, 0.62f),
            new Vector2(-320f, 0f),
            new Vector2(680f, 220f));

        RectTransform mistRight = CreateCloudSpriteLayer(
            seamObj.transform,
            "SeamMistRight",
            cloudSprite,
            new Color(seamColor.r, seamColor.g, seamColor.b, 0.62f),
            new Vector2(320f, 8f),
            new Vector2(680f, 220f));

        // Nhãn tên vùng đất nhỏ tinh tế đặt lệch bên phải khi đã mở khóa
        RectTransform unlockedRibbon = MetaUIHelper.CreateFramedCard(
            seamObj.transform,
            "UnlockedRegionTag",
            new Color(0.08f, 0.10f, 0.16f, 0.86f),
            upperCfg.AccentColor,
            3f,
            "panel_summary_dark");
        unlockedRibbon.anchorMin = new Vector2(0.5f, 0.5f);
        unlockedRibbon.anchorMax = new Vector2(0.5f, 0.5f);
        unlockedRibbon.pivot = new Vector2(0.5f, 0.5f);
        unlockedRibbon.sizeDelta = new Vector2(460f, 54f);
        unlockedRibbon.anchoredPosition = new Vector2(0f, 86f);
        Transform ribbonFill = unlockedRibbon.Find("Fill");
        TextMeshProUGUI ribbonTxt = MetaUIHelper.CreateText(
            ribbonFill != null ? ribbonFill : unlockedRibbon,
            "RegionTxt",
            $"CHAPTER {upperCfg.ChapterID}  ·  {upperCfg.ChapterName}",
            20f,
            upperCfg.AccentColor,
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        ribbonTxt.raycastTarget = false;
        ribbonTxt.enableAutoSizing = true;
        ribbonTxt.fontSizeMin = 14f;
        ribbonTxt.fontSizeMax = 20f;

        // ---- LỚP 2: Cụm mây khóa chương (che kín đường nối, dạt sang 2 bên + fade khi mở khóa) ----
        GameObject lockGateObj = new GameObject("ChapterLockCloudGate");
        lockGateObj.transform.SetParent(seamObj.transform, false);
        RectTransform lockGateRt = lockGateObj.AddComponent<RectTransform>();
        lockGateRt.anchorMin = Vector2.zero;
        lockGateRt.anchorMax = Vector2.one;
        lockGateRt.offsetMin = Vector2.zero;
        lockGateRt.offsetMax = Vector2.zero;
        CanvasGroup lockCg = lockGateObj.AddComponent<CanvasGroup>();
        lockCg.blocksRaycasts = false;

        RectTransform lockLeft = CreateCloudSpriteLayer(
            lockGateObj.transform,
            "LockCloudLeft",
            cloudSprite,
            new Color(seamColor.r, seamColor.g, seamColor.b, 0.96f),
            new Vector2(-180f, 4f),
            new Vector2(760f, 290f));

        RectTransform lockRight = CreateCloudSpriteLayer(
            lockGateObj.transform,
            "LockCloudRight",
            cloudSprite,
            new Color(seamColor.r, seamColor.g, seamColor.b, 0.96f),
            new Vector2(180f, -6f),
            new Vector2(760f, 290f));

        RectTransform lockBanner = MetaUIHelper.CreateFramedCard(
            lockGateObj.transform,
            "LockBanner",
            new Color(0.10f, 0.12f, 0.18f, 0.94f),
            new Color(0.95f, 0.72f, 0.24f, 1f),
            4f,
            "panel_summary_dark");
        lockBanner.anchorMin = new Vector2(0.5f, 0.5f);
        lockBanner.anchorMax = new Vector2(0.5f, 0.5f);
        lockBanner.pivot = new Vector2(0.5f, 0.5f);
        lockBanner.sizeDelta = new Vector2(560f, 76f);
        lockBanner.anchoredPosition = Vector2.zero;

        Transform lockFill = lockBanner.Find("Fill");
        int reqLv = upperCfg.GetRequiredClearLevelToUnlock();
        TextMeshProUGUI lockTxt = MetaUIHelper.CreateText(
            lockFill != null ? lockFill : lockBanner,
            "LockTxt",
            $"LOCKED · CLEAR LV.{reqLv} TO ENTER {upperCfg.ChapterName}",
            19f,
            new Color(1f, 0.86f, 0.44f, 1f),
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        lockTxt.raycastTarget = false;
        lockTxt.enableAutoSizing = true;
        lockTxt.fontSizeMin = 13f;
        lockTxt.fontSizeMax = 19f;

        return new CloudSeamView
        {
            TargetChapterID = upperCfg.ChapterID,
            RequiredClearLevel = reqLv,
            SeamRoot = seamRt,
            CenterY = centerY,
            MistLeft = mistLeft,
            MistRight = mistRight,
            MistLeftBaseX = -320f,
            MistRightBaseX = 320f,
            DriftPhase = lowerIdx * 1.9f,
            LockGateRoot = lockGateObj,
            LockCloudLeft = lockLeft,
            LockCloudRight = lockRight,
            LockGateCanvasGroup = lockCg,
            LockLabelText = lockTxt,
            UnlockedRibbonObj = unlockedRibbon.gameObject,
            IsPlayingUnlockAnim = false
        };
    }

    private void BuildUnifiedTopAndBottomBar(Transform parentUI)
    {
        Transform oldHeader = parentUI.Find("StoryMapChapterHeader");
        if (oldHeader != null) Destroy(oldHeader.gameObject);
        Transform oldDock = parentUI.Find("StoryMapBottomChapterDock");
        if (oldDock != null) Destroy(oldDock.gameObject);

        // ---- 1. Gộp gọn vào thẳng giữa TopUI sẵn có (thay ảnh có chữ ADVENTURE cứng bằng khung MetaSkin đồng bộ) ----
        Transform topUi = parentUI.Find("TopUI");
        Transform headerHost = topUi != null ? topUi : parentUI;

        if (topUi != null)
        {
            Transform oldMerged = topUi.Find("UnifiedChapterCenter");
            if (oldMerged != null) Destroy(oldMerged.gameObject);

            Transform topBgTf = topUi.Find("Background");
            if (topBgTf != null)
            {
                UnityEngine.UI.Image topBgImg = topBgTf.GetComponent<UnityEngine.UI.Image>();
                if (topBgImg != null)
                {
                    MetaUIHelper.ApplySlicedSprite(topBgImg, "panel_summary_dark", MetaUIHelper.CardBgDark);
                    topBgImg.color = Color.white;
                }
            }
        }

        GameObject centerObj = new GameObject("UnifiedChapterCenter");
        centerObj.transform.SetParent(headerHost, false);
        RectTransform centerRt = centerObj.AddComponent<RectTransform>();
        if (topUi != null)
        {
            // Nằm gọn chính giữa giữa nút Back (trái) và nút Setting (phải), tuyệt đối không đè lên nút!
            centerRt.anchorMin = Vector2.zero;
            centerRt.anchorMax = Vector2.one;
            centerRt.offsetMin = new Vector2(156f, 12f);
            centerRt.offsetMax = new Vector2(-156f, -12f);
        }
        else
        {
            centerRt.anchorMin = new Vector2(0.5f, 1f);
            centerRt.anchorMax = new Vector2(0.5f, 1f);
            centerRt.pivot = new Vector2(0.5f, 1f);
            centerRt.sizeDelta = new Vector2(760f, 126f);
            centerRt.anchoredPosition = new Vector2(0f, -12f);
        }

        // Dòng trên: Tên Chapter to, sắc nét, căn giữa
        headerChapterTitle = MetaUIHelper.CreateText(
            centerObj.transform,
            "ChapterTitle",
            "CH.1 · FRONTIER FOREST",
            30f,
            MetaUIHelper.TextGold,
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        headerChapterTitle.rectTransform.anchorMin = new Vector2(0f, 0.44f);
        headerChapterTitle.rectTransform.anchorMax = new Vector2(1f, 0.96f);
        headerChapterTitle.rectTransform.offsetMin = Vector2.zero;
        headerChapterTitle.rectTransform.offsetMax = Vector2.zero;
        headerChapterTitle.enableAutoSizing = true;
        headerChapterTitle.fontSizeMin = 20f;
        headerChapterTitle.fontSizeMax = 30f;
        headerChapterTitle.enableWordWrapping = false;
        headerChapterTitle.raycastTarget = false;

        // Dòng dưới: Số sao + 1 dòng cốt truyện ngắn gọn căn giữa
        headerStoryHook = MetaUIHelper.CreateText(
            centerObj.transform,
            "StoryAndStars",
            "",
            18f,
            new Color(0.88f, 0.91f, 0.96f, 0.95f),
            TextAlignmentOptions.Center,
            FontStyles.Normal);
        headerStoryHook.rectTransform.anchorMin = new Vector2(0f, 0.04f);
        headerStoryHook.rectTransform.anchorMax = new Vector2(1f, 0.44f);
        headerStoryHook.rectTransform.offsetMin = new Vector2(6f, 0f);
        headerStoryHook.rectTransform.offsetMax = new Vector2(-6f, 0f);
        headerStoryHook.enableAutoSizing = true;
        headerStoryHook.fontSizeMin = 12f;
        headerStoryHook.fontSizeMax = 18f;
        headerStoryHook.enableWordWrapping = false;
        headerStoryHook.raycastTarget = false;

        headerStarCount = null;
        headerAccentBar = null;

        // ---- 2. Dải nút nhảy nhanh 4 Chapter gọn mỏng ở đáy màn hình (vừa tầm ngón cái, không che bản đồ trên) ----
        RectTransform dock = MetaUIHelper.CreateFramedCard(
            parentUI,
            "StoryMapBottomChapterDock",
            new Color(0.07f, 0.09f, 0.15f, 0.90f),
            MetaUIHelper.CardBorderGold,
            6f,
            "panel_summary_dark");
        dock.anchorMin = new Vector2(0.5f, 0f);
        dock.anchorMax = new Vector2(0.5f, 0f);
        dock.pivot = new Vector2(0.5f, 0f);
        dock.sizeDelta = new Vector2(980f, 74f);
        dock.anchoredPosition = new Vector2(0f, 22f);

        Transform dockFill = dock.Find("Fill");
        Transform dockBody = dockFill != null ? dockFill : dock;

        GameObject pillRow = new GameObject("QuickJumpRow");
        pillRow.transform.SetParent(dockBody, false);
        RectTransform pillRt = pillRow.AddComponent<RectTransform>();
        pillRt.anchorMin = Vector2.zero;
        pillRt.anchorMax = Vector2.one;
        pillRt.offsetMin = new Vector2(12f, 10f);
        pillRt.offsetMax = new Vector2(-12f, -10f);

        HorizontalLayoutGroup hlg = pillRow.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        quickJumpButtons.Clear();
        quickJumpBgs.Clear();
        quickJumpLabels.Clear();

        string[] shortNames = { "1. FOREST", "2. DESERT", "3. VOLCANO", "4. CITADEL" };
        for (int c = 0; c < chapters.Length; c++)
        {
            int capturedIdx = c;
            string pillText = c < shortNames.Length ? shortNames[c] : $"CH.{c + 1}";
            UnityEngine.UI.Button btn = MetaUIHelper.CreateButton(
                pillRow.transform,
                $"JumpCh{c + 1}",
                pillText,
                18f,
                MetaUIHelper.CardBgDark,
                out TextMeshProUGUI lbl,
                out UnityEngine.UI.Image bg,
                "btn_navy");
            lbl.enableAutoSizing = true;
            lbl.fontSizeMin = 13f;
            lbl.fontSizeMax = 18f;
            lbl.enableWordWrapping = false;
            btn.onClick.AddListener(() => ScrollToChapter(capturedIdx, animated: true));
            quickJumpButtons.Add(btn);
            quickJumpBgs.Add(bg);
            quickJumpLabels.Add(lbl);
        }

        // Nut STORY gon mau vang ben phai dock de mo xem lai Prologue / 4 Boss / Epilogue
        UnityEngine.UI.Button storyBtn = MetaUIHelper.CreateButton(
            pillRow.transform,
            "StoryArchiveBtn",
            "STORY",
            18f,
            MetaUIHelper.BtnGoldAction,
            out TextMeshProUGUI storyLbl,
            out _,
            "btn_gold");
        if (storyLbl != null)
        {
            storyLbl.enableAutoSizing = true;
            storyLbl.fontSizeMin = 13f;
            storyLbl.fontSizeMax = 18f;
            storyLbl.enableWordWrapping = false;
        }
        storyBtn.onClick.AddListener(() =>
        {
            AudioManager.Instance?.PlaySoundButtonClick();
            StoryDialogueOverlay.ShowArchive();
        });
    }

    public void RefreshAll(bool scrollToFrontier)
    {
        if (!isBuilt || DataManager.Instance == null) return;

        SecureGameData data = DataManager.Instance.GameData;
        int maxUnlockedLv = data.MaxUnlockedLevel;
        int maxUnlockedChapter = data.GetMaxUnlockedChapter(5, chapters.Length);

        // 1. Cập nhật 20 nút màn chơi & lớp sương khóa vùng
        for (int s = 0; s < sections.Count; s++)
        {
            ChapterSectionView view = sections[s];
            int firstLv = view.Config.GetFirstLevelID();
            bool chapterUnlocked = maxUnlockedLv >= firstLv;

            if (view.LockedFogObj != null)
            {
                view.LockedFogObj.SetActive(!chapterUnlocked);
            }

            for (int n = 0; n < view.Nodes.Count; n++)
            {
                int globalIdx = view.GlobalLevelIndices[n];
                LevelConfig lvCfg = (allLevels != null && globalIdx >= 0 && globalIdx < allLevels.Length)
                    ? allLevels[globalIdx]
                    : null;
                int lvId = lvCfg != null ? lvCfg.LevelID : (globalIdx + 1);
                bool isUnlocked = lvId <= maxUnlockedLv;
                bool isBoss = lvCfg != null && lvCfg.IsBossLevel;
                bool isCurrentFrontier = lvId == Mathf.Min(maxUnlockedLv, MetaProgressionSystem.TOTAL_CAMPAIGN_LEVELS);

                Sprite lSp = (isBoss && lockedBossSprite != null) ? lockedBossSprite : lockedSprite;
                Sprite uSp = (isBoss && unlockedBossSprite != null) ? unlockedBossSprite : unlockedSprite;

                view.Nodes[n].Setup(globalIdx, lvId, isUnlocked, lSp, uSp, isCurrentFrontier);
            }
        }

        // 2. Cập nhật mây khóa Chapter + phát animation dạt mây nếu vừa mở khóa chương mới!
        int lastAnimatedCh = PlayerPrefs.GetInt(PREF_LAST_ANIMATED_CHAPTER, 1);
        bool shouldAnimateUnlock = maxUnlockedChapter > lastAnimatedCh;

        for (int i = 0; i < seams.Count; i++)
        {
            CloudSeamView seam = seams[i];
            bool unlocked = maxUnlockedLv > seam.RequiredClearLevel;

            if (!unlocked)
            {
                seam.IsPlayingUnlockAnim = false;
                if (seam.LockGateRoot != null) seam.LockGateRoot.SetActive(true);
                if (seam.LockGateCanvasGroup != null) seam.LockGateCanvasGroup.alpha = 1f;
                if (seam.LockCloudLeft != null) seam.LockCloudLeft.anchoredPosition = new Vector2(-180f, 4f);
                if (seam.LockCloudRight != null) seam.LockCloudRight.anchoredPosition = new Vector2(180f, -6f);
                if (seam.UnlockedRibbonObj != null) seam.UnlockedRibbonObj.SetActive(false);
            }
            else if (shouldAnimateUnlock && seam.TargetChapterID > lastAnimatedCh && seam.TargetChapterID <= maxUnlockedChapter)
            {
                PlayCloudPartingUnlockAnimation(seam);
            }
            else
            {
                seam.IsPlayingUnlockAnim = false;
                if (seam.LockGateRoot != null) seam.LockGateRoot.SetActive(false);
                if (seam.UnlockedRibbonObj != null) seam.UnlockedRibbonObj.SetActive(true);
            }
        }

        if (shouldAnimateUnlock)
        {
            PlayerPrefs.SetInt(PREF_LAST_ANIMATED_CHAPTER, maxUnlockedChapter);
            PlayerPrefs.Save();
        }

        // 3. Cuộn tới màn cao nhất đang mở + chạy Viewport Culling (reset activeHeaderChapterIdx để luôn làm mới số sao)
        activeHeaderChapterIdx = -1;
        if (scrollToFrontier)
        {
            ScrollToLevel(Mathf.Clamp(maxUnlockedLv, 1, MetaProgressionSystem.TOTAL_CAMPAIGN_LEVELS), animated: false);
        }

        UpdateViewportCulling();
        UpdateStickyHeaderFromScroll();
    }

    private void PlayCloudPartingUnlockAnimation(CloudSeamView seam)
    {
        if (seam.LockGateRoot == null || seam.LockGateCanvasGroup == null) return;

        seam.IsPlayingUnlockAnim = true;
        seam.LockGateRoot.SetActive(true);
        if (seam.UnlockedRibbonObj != null) seam.UnlockedRibbonObj.SetActive(false);

        seam.LockGateCanvasGroup.DOKill();
        seam.LockGateCanvasGroup.alpha = 1f;
        if (seam.LockCloudLeft != null)
        {
            seam.LockCloudLeft.DOKill();
            seam.LockCloudLeft.anchoredPosition = new Vector2(-180f, 4f);
        }
        if (seam.LockCloudRight != null)
        {
            seam.LockCloudRight.DOKill();
            seam.LockCloudRight.anchoredPosition = new Vector2(180f, -6f);
        }

        Sequence seq = DOTween.Sequence().SetUpdate(true);
        seq.AppendInterval(0.32f);
        if (seam.LockCloudLeft != null)
            seq.Append(seam.LockCloudLeft.DOAnchorPosX(-520f, 1.05f).SetEase(Ease.InOutCubic));
        if (seam.LockCloudRight != null)
            seq.Join(seam.LockCloudRight.DOAnchorPosX(520f, 1.05f).SetEase(Ease.InOutCubic));
        seq.Join(seam.LockGateCanvasGroup.DOFade(0f, 0.95f).SetEase(Ease.InQuad));
        seq.OnComplete(() =>
        {
            seam.IsPlayingUnlockAnim = false;
            if (seam.LockGateRoot != null) seam.LockGateRoot.SetActive(false);
            if (seam.UnlockedRibbonObj != null) seam.UnlockedRibbonObj.SetActive(true);
        });
    }

    public void ScrollToChapter(int chapterIndex, bool animated)
    {
        if (!isBuilt || scrollRect == null || sections.Count == 0) return;
        int idx = Mathf.Clamp(chapterIndex, 0, sections.Count - 1);
        if (animated) AudioManager.Instance?.PlaySoundButtonClick();

        float targetCenterY = sections[idx].BottomY + SECTION_HEIGHT * 0.48f;
        ScrollToContentY(targetCenterY, animated);
    }

    public void ScrollToLevel(int levelId, bool animated)
    {
        if (!isBuilt || scrollRect == null || sections.Count == 0) return;
        int chapterIdx = Mathf.Clamp((Mathf.Max(1, levelId) - 1) / 5, 0, sections.Count - 1);
        int localIdx = Mathf.Clamp((Mathf.Max(1, levelId) - 1) % 5, 0, 4);
        Vector2 normPos = GetNodeNormalizedPos(sections[chapterIdx].Config, localIdx);
        float targetY = sections[chapterIdx].BottomY + normPos.y * SECTION_HEIGHT;
        ScrollToContentY(targetY, animated);
    }

    private void ScrollToContentY(float targetCenterY, bool animated)
    {
        Canvas.ForceUpdateCanvases();
        float vpHeight = viewportRect != null && viewportRect.rect.height > 10f ? viewportRect.rect.height : 1920f;
        float scrollableRange = Mathf.Max(1f, totalContentHeight - vpHeight);
        float desiredBottom = Mathf.Clamp(targetCenterY - vpHeight * 0.45f, 0f, scrollableRange);
        float normalizedY = Mathf.Clamp01(desiredBottom / scrollableRange);

        if (autoScrollTween != null)
        {
            autoScrollTween.Kill();
            autoScrollTween = null;
        }

        if (animated)
        {
            autoScrollTween = DOTween
                .To(() => scrollRect.verticalNormalizedPosition, v => scrollRect.verticalNormalizedPosition = v, normalizedY, 0.48f)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .OnUpdate(() =>
                {
                    UpdateViewportCulling();
                    UpdateStickyHeaderFromScroll();
                });
        }
        else
        {
            scrollRect.verticalNormalizedPosition = normalizedY;
            UpdateViewportCulling();
            UpdateStickyHeaderFromScroll();
        }
    }

    private void HandleScrollValueChanged(Vector2 _)
    {
        UpdateViewportCulling();
        UpdateStickyHeaderFromScroll();
    }

    /// <summary>
    /// Viewport Culling + Lazy Load: chỉ bật & nạp texture cho các Chapter nằm trong hoặc sát khung nhìn.
    /// </summary>
    private void UpdateViewportCulling()
    {
        if (!isBuilt || scrollRect == null || viewportRect == null) return;

        float vpHeight = viewportRect.rect.height > 10f ? viewportRect.rect.height : 1920f;
        float scrollableRange = Mathf.Max(0f, totalContentHeight - vpHeight);
        float visibleBottom = Mathf.Clamp01(scrollRect.verticalNormalizedPosition) * scrollableRange;
        float visibleTop = visibleBottom + vpHeight;

        float cullMin = visibleBottom - CULL_PADDING;
        float cullMax = visibleTop + CULL_PADDING;

        for (int i = 0; i < sections.Count; i++)
        {
            ChapterSectionView view = sections[i];
            bool inRange = view.TopY >= cullMin && view.BottomY <= cullMax;

            if (view.SectionRect != null && view.SectionRect.gameObject.activeSelf != inRange)
            {
                view.SectionRect.gameObject.SetActive(inRange);
            }

            if (inRange && !view.SpriteLoaded && view.MapImage != null)
            {
                Sprite loaded = view.Config.LoadMapBackgroundSprite();
                view.MapImage.sprite = loaded != null ? loaded : fallbackMapSprite;
                view.SpriteLoaded = true;
            }
        }

        for (int i = 0; i < seams.Count; i++)
        {
            CloudSeamView seam = seams[i];
            bool inRange = (seam.CenterY + 200f) >= cullMin && (seam.CenterY - 200f) <= cullMax;
            if (seam.SeamRoot != null && seam.SeamRoot.gameObject.activeSelf != inRange)
            {
                seam.SeamRoot.gameObject.SetActive(inRange);
            }
        }
    }

    private void UpdateStickyHeaderFromScroll()
    {
        if (!isBuilt || scrollRect == null || sections.Count == 0) return;

        float vpHeight = viewportRect != null && viewportRect.rect.height > 10f ? viewportRect.rect.height : 1920f;
        float scrollableRange = Mathf.Max(0f, totalContentHeight - vpHeight);
        float centerY = Mathf.Clamp01(scrollRect.verticalNormalizedPosition) * scrollableRange + vpHeight * 0.48f;

        int detectedIdx = 0;
        for (int i = 0; i < sections.Count; i++)
        {
            if (centerY >= sections[i].BottomY)
            {
                detectedIdx = i;
            }
        }

        if (detectedIdx == activeHeaderChapterIdx && headerChapterTitle != null && !string.IsNullOrEmpty(headerChapterTitle.text))
        {
            return;
        }

        activeHeaderChapterIdx = detectedIdx;
        ChapterConfigSO cfg = sections[detectedIdx].Config;
        SecureGameData data = DataManager.Instance?.GameData;

        int chStars = 0;
        int chMaxStars = (cfg.Levels != null ? cfg.Levels.Length : 5) * 3;
        if (data != null && cfg.Levels != null)
        {
            for (int j = 0; j < cfg.Levels.Length; j++)
            {
                if (cfg.Levels[j] != null)
                {
                    chStars += data.GetLevelStar(cfg.Levels[j].LevelID - 1);
                }
            }
        }

        if (headerChapterTitle != null)
        {
            headerChapterTitle.text = $"CH.{cfg.ChapterID} · {cfg.ChapterName}";
            headerChapterTitle.color = cfg.AccentColor;
        }
        if (headerAccentBar != null)
        {
            headerAccentBar.color = cfg.AccentColor;
        }
        if (headerStarCount != null)
        {
            headerStarCount.text = $"<color=#FAD15C>STARS {chStars}/{chMaxStars}</color>";
        }
        if (headerStoryHook != null)
        {
            bool unlocked = data == null || data.MaxUnlockedLevel >= cfg.GetFirstLevelID();
            string starPart = $"<color=#FAD15C><b>STARS {chStars}/{chMaxStars}</b></color>";
            headerStoryHook.text = unlocked
                ? $"{starPart}   ·   {cfg.StoryHook}"
                : $"{starPart}   ·   <color=#FCA5A5>Clear Lv.{cfg.GetRequiredClearLevelToUnlock()} to unlock</color>";
        }

        int maxUnlockedCh = data != null ? data.GetMaxUnlockedChapter(5, sections.Count) : 1;
        for (int i = 0; i < quickJumpBgs.Count; i++)
        {
            bool isSelected = i == detectedIdx;
            bool isChUnlocked = (i + 1) <= maxUnlockedCh;
            if (isSelected)
            {
                MetaUIHelper.SetButtonSkin(quickJumpBgs[i], "btn_gold", MetaUIHelper.BtnGoldAction);
            }
            else if (isChUnlocked)
            {
                MetaUIHelper.SetButtonSkin(quickJumpBgs[i], "btn_navy", MetaUIHelper.CardBgDark);
            }
            else
            {
                MetaUIHelper.SetButtonSkin(quickJumpBgs[i], "btn_disabled", MetaUIHelper.BtnDisabled);
            }
        }
    }

    private void Update()
    {
        if (!isBuilt || !gameObject.activeInHierarchy) return;

        // Trôi mây giáp ranh nhẹ nhàng CHỈ cho các dải mây đang nằm trong khung nhìn (đã qua Culling)
        float t = Time.unscaledTime;
        for (int i = 0; i < seams.Count; i++)
        {
            CloudSeamView seam = seams[i];
            if (seam.SeamRoot == null || !seam.SeamRoot.gameObject.activeInHierarchy) continue;

            float drift = Mathf.Sin(t * 0.42f + seam.DriftPhase) * 28f;
            if (seam.MistLeft != null)
            {
                Vector2 p = seam.MistLeft.anchoredPosition;
                p.x = seam.MistLeftBaseX + drift;
                seam.MistLeft.anchoredPosition = p;
            }
            if (seam.MistRight != null)
            {
                Vector2 p = seam.MistRight.anchoredPosition;
                p.x = seam.MistRightBaseX - drift;
                seam.MistRight.anchoredPosition = p;
            }
        }
    }

    /// <summary>
    /// Giải phóng sprite bản đồ lớn khi đóng SelectLevelPanel (vào trận hoặc về MainMenu) để tiết kiệm VRAM.
    /// </summary>
    public void ReleaseMapTextures()
    {
        if (!isBuilt) return;
        if (autoScrollTween != null)
        {
            autoScrollTween.Kill();
            autoScrollTween = null;
        }

        for (int i = 0; i < sections.Count; i++)
        {
            ChapterSectionView view = sections[i];
            if (view.MapImage != null) view.MapImage.sprite = null;
            view.SpriteLoaded = false;
        }
        Resources.UnloadUnusedAssets();
    }

    private void OnDestroy()
    {
        if (autoScrollTween != null) autoScrollTween.Kill();
        if (scrollRect != null) scrollRect.onValueChanged.RemoveAllListeners();
    }

    private int FindGlobalLevelIndex(int levelId)
    {
        if (allLevels != null)
        {
            for (int i = 0; i < allLevels.Length; i++)
            {
                if (allLevels[i] != null && allLevels[i].LevelID == levelId) return i;
            }
        }
        return Mathf.Max(0, levelId - 1);
    }

    private static Vector2 GetNodeNormalizedPos(ChapterConfigSO cfg, int localIndex)
    {
        if (cfg != null && cfg.NodeNormalizedPositions != null && localIndex < cfg.NodeNormalizedPositions.Length)
        {
            Vector2 p = cfg.NodeNormalizedPositions[localIndex];
            if (p.sqrMagnitude > 0.001f) return p;
        }
        switch (localIndex)
        {
            case 0: return new Vector2(0.46f, 0.14f);
            case 1: return new Vector2(0.56f, 0.28f);
            case 2: return new Vector2(0.45f, 0.43f);
            case 3: return new Vector2(0.56f, 0.56f);
            default: return new Vector2(0.50f, 0.69f);
        }
    }

    private static RectTransform CreateCloudSpriteLayer(Transform parent, string name, Sprite sprite, Color color, Vector2 anchoredPos, Vector2 size)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        UnityEngine.UI.Image img = obj.AddComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    private static Sprite GetOrCreateSoftCloudSprite()
    {
        if (cachedSoftCloudSprite != null) return cachedSoftCloudSprite;

        const int w = 256;
        const int h = 128;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        // 7 cụm mây mềm chồng lớp nhau tạo dải mây tự nhiên
        Vector4[] puffs = new Vector4[]
        {
            new Vector4(0.18f, 0.48f, 0.18f, 0.34f),
            new Vector4(0.32f, 0.56f, 0.22f, 0.42f),
            new Vector4(0.48f, 0.50f, 0.24f, 0.44f),
            new Vector4(0.64f, 0.55f, 0.22f, 0.42f),
            new Vector4(0.80f, 0.48f, 0.19f, 0.35f),
            new Vector4(0.40f, 0.36f, 0.24f, 0.30f),
            new Vector4(0.60f, 0.36f, 0.24f, 0.30f)
        };

        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float ny = (float)y / (h - 1);
            for (int x = 0; x < w; x++)
            {
                float nx = (float)x / (w - 1);
                float alpha = 0f;
                for (int p = 0; p < puffs.Length; p++)
                {
                    float dx = (nx - puffs[p].x) / puffs[p].z;
                    float dy = (ny - puffs[p].y) / puffs[p].w;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < 1f)
                    {
                        float a = Mathf.SmoothStep(1f, 0f, d);
                        alpha = Mathf.Max(alpha, a);
                    }
                }
                // Highlight nhẹ phía trên, đổ bóng nhẹ phía dưới khối mây
                float shade = Mathf.Lerp(0.82f, 1.0f, ny);
                pixels[y * w + x] = new Color(shade, shade, shade, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        cachedSoftCloudSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        cachedSoftCloudSprite.name = "ProceduralSoftCloudSeam";
        return cachedSoftCloudSprite;
    }

    private static Sprite GetOrCreateVerticalFadeSprite()
    {
        if (cachedVerticalFadeSprite != null) return cachedVerticalFadeSprite;

        const int w = 4;
        const int h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int y = 0; y < h; y++)
        {
            float ny = (float)y / (h - 1);
            float a = Mathf.SmoothStep(1f, 0f, ny);
            Color c = new Color(1f, 1f, 1f, a);
            for (int x = 0; x < w; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        cachedVerticalFadeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        cachedVerticalFadeSprite.name = "ProceduralVerticalFade";
        return cachedVerticalFadeSprite;
    }
}
