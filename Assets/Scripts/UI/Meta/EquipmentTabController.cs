using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Quản lý Tab Equipment — túi đồ 24 ô rời (không cộng dồn bản sao), 4 bộ trang bị 24 món
/// (Iron / Frost / Paladin / Crimson Dragon S-Tier độc quyền Kim Cương), Set Bonus 2/4/6,
/// đập ghép 3->1 có tỉ lệ xịt (70% / 55%) và bán trang bị thừa lấy Gold.
/// </summary>
public class EquipmentTabController : MonoBehaviour
{
    private class SlotVisual
    {
        public Transform Root;
        public UnityEngine.UI.Button Button;
        public UnityEngine.UI.Image Background;
        public UnityEngine.UI.Image IconImage;
        public GameObject BadgeBg;
        public TextMeshProUGUI BadgeText;
    }

    private readonly SlotVisual[] equippedSlots = new SlotVisual[SecureGameData.EQUIPMENT_SLOT_COUNT];
    private readonly List<SlotVisual> storageSlots = new List<SlotVisual>();
    private readonly List<EquipmentInstance> sortedBagCache = new List<EquipmentInstance>();

    private TextMeshProUGUI bagCountText;
    private UnityEngine.UI.Button quickCleanBagBtn;
    private UnityEngine.UI.Image quickCleanBagBg;
    private TextMeshProUGUI quickCleanBagLabel;
    private TextMeshProUGUI statsRow1Text;
    private TextMeshProUGUI statsRow2Text;

    // Center Hero Showcase (UI Canvas animated Idle — không bao giờ đè Popup/Toast)
    private UnityEngine.UI.Image heroShowcaseImage;
    private Sprite[] heroIdleFrames;
    private int heroAnimFrameIdx = 0;
    private float heroAnimTimer = 0f;
    private TextMeshProUGUI heroHintText;

    // On-demand Item Detail Popup
    private GameObject detailPopupOverlay;
    private RectTransform detailCardRect;
    private UnityEngine.UI.Image detailIconFrame;
    private UnityEngine.UI.Image detailIconImage;
    private TextMeshProUGUI detailNameText;
    private TextMeshProUGUI detailRarityText;
    private TextMeshProUGUI detailStatsText;
    private TextMeshProUGUI detailSetBonusText;

    // On-demand Full Hero Stats Popup
    private GameObject heroStatsPopupOverlay;
    private RectTransform heroStatsCardRect;
    private TextMeshProUGUI heroStatsHeaderText;
    private TextMeshProUGUI heroStatsLeftColText;
    private TextMeshProUGUI heroStatsRightColText;
    private TextMeshProUGUI heroStatsSetDetailsText;
    private bool isHeroStatsPopupOpen = false;

    // On-demand Quick Clean Bag Popup (dọn đồ nhanh 1 chạm theo bậc/đồ trùng yếu hơn)
    private GameObject quickCleanPopupOverlay;
    private RectTransform quickCleanCardRect;
    private TextMeshProUGUI quickCleanSubText;
    private readonly UnityEngine.UI.Button[] quickCleanOptionBtns = new UnityEngine.UI.Button[4];
    private readonly UnityEngine.UI.Image[] quickCleanOptionBgs = new UnityEngine.UI.Image[4];
    private readonly TextMeshProUGUI[] quickCleanOptionLabels = new TextMeshProUGUI[4];
    private bool isQuickCleanPopupOpen = false;

    private UnityEngine.UI.Button equipToggleBtn;
    private UnityEngine.UI.Image equipToggleBg;
    private TextMeshProUGUI equipToggleLabel;

    private UnityEngine.UI.Button upgradeGearBtn;
    private UnityEngine.UI.Image upgradeGearBg;
    private TextMeshProUGUI upgradeGearLabel;

    private UnityEngine.UI.Button fuseGearBtn;
    private UnityEngine.UI.Image fuseGearBg;
    private TextMeshProUGUI fuseGearLabel;

    private UnityEngine.UI.Button sellGearBtn;
    private UnityEngine.UI.Image sellGearBg;
    private TextMeshProUGUI sellGearLabel;

    private int selectedInstanceUid = -1;
    private bool isDetailPopupOpen = false;
    private bool isBuilt = false;
    private Coroutine toastRoutine;

    public void Initialize()
    {
        if (isBuilt)
        {
            Refresh();
            return;
        }

        BindExistingHierarchy();
        isBuilt = true;
        Refresh();
    }

    private void OnEnable()
    {
        ObserverManager<EventID>.AddRegisterEvent(EventID.OnResourcesChanged, HandleExternalUpdate);
        ObserverManager<EventID>.AddRegisterEvent(EventID.OnMetaProgressionChanged, HandleExternalUpdate);
        if (isBuilt) Refresh();
    }

    private void OnDisable()
    {
        ObserverManager<EventID>.RemoveAddListener(EventID.OnResourcesChanged, HandleExternalUpdate);
        ObserverManager<EventID>.RemoveAddListener(EventID.OnMetaProgressionChanged, HandleExternalUpdate);
        CloseDetailPopup(playSound: false);
        CloseHeroStatsPopup(playSound: false);
        CloseQuickCleanPopup(playSound: false);
    }

    private void Update()
    {
        if (heroShowcaseImage == null || heroIdleFrames == null || heroIdleFrames.Length <= 1) return;

        heroAnimTimer += Time.unscaledDeltaTime;
        if (heroAnimTimer >= 0.10f)
        {
            heroAnimTimer -= 0.10f;
            heroAnimFrameIdx = (heroAnimFrameIdx + 1) % heroIdleFrames.Length;
            Sprite next = heroIdleFrames[heroAnimFrameIdx];
            if (next != null) heroShowcaseImage.sprite = next;
        }
    }

    private void HandleExternalUpdate(object param)
    {
        if (isBuilt && gameObject.activeInHierarchy) Refresh();
    }

    private void BindExistingHierarchy()
    {
        // Ẩn PlayerModel cũ trong EquipmentUI để không đứng đè lên thẻ chi tiết trang bị
        Transform[] allNodes = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < allNodes.Length; i++)
        {
            if (allNodes[i].name == "PlayerModel")
            {
                allNodes[i].gameObject.SetActive(false);
            }
        }

        Transform mainContent = transform.Find("MainContent");
        if (mainContent == null) mainContent = transform;

        Transform equippedRoot = mainContent.Find("EquippedItem");
        if (equippedRoot != null)
        {
            Transform left = equippedRoot.Find("Left");
            Transform right = equippedRoot.Find("Right");

            NormalizeEquippedColumnLayout(left);
            NormalizeEquippedColumnLayout(right);

            int slotIdx = 0;
            if (left != null)
            {
                for (int i = 0; i < left.childCount && slotIdx < 3; i++)
                {
                    int capturedSlot = slotIdx;
                    Transform child = left.GetChild(i);
                    if (child is RectTransform cRt) cRt.sizeDelta = new Vector2(138f, 138f);
                    equippedSlots[slotIdx] = BindSlotVisual(child, () => OnEquippedSlotClicked(capturedSlot));
                    slotIdx++;
                }
            }
            if (right != null)
            {
                for (int i = 0; i < right.childCount && slotIdx < 6; i++)
                {
                    int capturedSlot = slotIdx;
                    Transform child = right.GetChild(i);
                    if (child is RectTransform cRt) cRt.sizeDelta = new Vector2(138f, 138f);
                    equippedSlots[slotIdx] = BindSlotVisual(child, () => OnEquippedSlotClicked(capturedSlot));
                    slotIdx++;
                }
            }

            BuildCenterHeroShowcase(equippedRoot);
        }

        Transform statContainer = mainContent.Find("CharacterStat");
        if (statContainer != null)
        {
            // Thu gọn thanh chỉ số từ 200px -> 156px và đẩy nhẹ lên +20 để loại bỏ khoảng trống thừa, nhường chỗ cho lưới túi đồ
            if (statContainer is RectTransform statRt)
            {
                statRt.sizeDelta = new Vector2(statRt.sizeDelta.x, 156f);
                statRt.anchoredPosition = new Vector2(statRt.anchoredPosition.x, 20f);
            }
            BuildCleanCharacterStatPanel(statContainer);
        }

        Transform itemStorage = mainContent.Find("ItemStorage");
        if (itemStorage != null)
        {
            if (itemStorage is RectTransform storageRt)
            {
                storageRt.sizeDelta = new Vector2(storageRt.sizeDelta.x, 646f);
            }

            BuildBagHeaderBar(itemStorage);
            Transform listItem = itemStorage.Find("ListItem");
            if (listItem != null)
            {
                if (listItem is RectTransform listRt)
                {
                    listRt.anchorMin = Vector2.zero;
                    listRt.anchorMax = Vector2.one;
                    listRt.offsetMin = new Vector2(44f, 42f);
                    listRt.offsetMax = new Vector2(-44f, -62f);
                }
                GridLayoutGroup glg = listItem.GetComponent<GridLayoutGroup>();
                if (glg != null)
                {
                    glg.cellSize = new Vector2(126f, 118f);
                    glg.spacing = new Vector2(14f, 12f);
                    glg.childAlignment = TextAnchor.MiddleCenter;
                }

                storageSlots.Clear();
                for (int i = 0; i < listItem.childCount; i++)
                {
                    int storageIdx = i;
                    storageSlots.Add(BindSlotVisual(listItem.GetChild(i), () => OnStorageSlotClicked(storageIdx)));
                }
            }
        }

        BuildGearDetailPopup();
        BuildHeroStatsPopup();
        BuildQuickCleanPopup();
    }

    private static void NormalizeEquippedColumnLayout(Transform col)
    {
        if (col == null) return;
        VerticalLayoutGroup vlg = col.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            vlg.spacing = 20f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(0, 0, 10, 10);
        }
    }

    private void BuildBagHeaderBar(Transform itemStorage)
    {
        Transform existing = itemStorage.Find("BagCapacityBadge");
        if (existing != null) Destroy(existing.gameObject);
        Transform existingClean = itemStorage.Find("QuickCleanBagBtn");
        if (existingClean != null) Destroy(existingClean.gameObject);

        // Badge đếm ô túi gọn ở góc trên trái của khung túi
        UnityEngine.UI.Image bg = MetaUIHelper.CreatePanel(itemStorage, "BagCapacityBadge", new Color(0.08f, 0.10f, 0.16f, 0.94f), false);
        MetaUIHelper.ApplySlicedSprite(bg, "btn_navy", new Color(0.08f, 0.10f, 0.16f, 0.94f));
        RectTransform rt = bg.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(184f, 42f);
        rt.anchoredPosition = new Vector2(36f, -6f);

        bagCountText = MetaUIHelper.CreateText(bg.transform, "BagCountTxt", "BAG 0/24", 19f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        bagCountText.enableAutoSizing = true;
        bagCountText.fontSizeMin = 13f;
        bagCountText.fontSizeMax = 19f;

        // Nút Dọn Đồ Nhanh đối xứng ở góc trên phải của khung túi
        quickCleanBagBtn = MetaUIHelper.CreateButton(
            itemStorage,
            "QuickCleanBagBtn",
            "CLEAN",
            19f,
            MetaUIHelper.BtnGoldAction,
            out quickCleanBagLabel,
            out quickCleanBagBg,
            "btn_gold");
        RectTransform cleanRt = quickCleanBagBtn.GetComponent<RectTransform>();
        cleanRt.anchorMin = new Vector2(1f, 1f);
        cleanRt.anchorMax = new Vector2(1f, 1f);
        cleanRt.pivot = new Vector2(1f, 1f);
        cleanRt.sizeDelta = new Vector2(184f, 42f);
        cleanRt.anchoredPosition = new Vector2(-36f, -6f);
        if (quickCleanBagLabel != null)
        {
            quickCleanBagLabel.enableAutoSizing = true;
            quickCleanBagLabel.fontSizeMin = 13f;
            quickCleanBagLabel.fontSizeMax = 19f;
        }
        quickCleanBagBtn.onClick.AddListener(OpenQuickCleanPopup);
    }

    private SlotVisual BindSlotVisual(Transform root, UnityEngine.Events.UnityAction onClick)
    {
        UnityEngine.UI.Image bg = root.Find("Background")?.GetComponent<UnityEngine.UI.Image>();
        UnityEngine.UI.Image icon = root.Find("IconItem")?.GetComponent<UnityEngine.UI.Image>();

        if (icon != null)
        {
            icon.preserveAspect = true;
            RectTransform iconRt = icon.rectTransform;
            iconRt.anchorMin = new Vector2(0.14f, 0.30f);
            iconRt.anchorMax = new Vector2(0.86f, 0.90f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
        }

        Transform oldTop = root.Find("TopTagBg");
        if (oldTop != null) Destroy(oldTop.gameObject);
        Transform oldBottom = root.Find("BottomTagBg");
        if (oldBottom != null) Destroy(oldBottom.gameObject);

        UnityEngine.UI.Button btn = root.GetComponent<UnityEngine.UI.Button>();
        if (btn == null) btn = root.gameObject.AddComponent<UnityEngine.UI.Button>();
        if (bg != null) btn.targetGraphic = bg;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(onClick);

        Transform badgeTf = root.Find("SlotBadgeBg");
        GameObject badgeBgObj;
        TextMeshProUGUI badgeTxt;

        if (badgeTf != null)
        {
            badgeBgObj = badgeTf.gameObject;
            badgeTxt = badgeTf.GetComponentInChildren<TextMeshProUGUI>();
        }
        else
        {
            UnityEngine.UI.Image badgeImg = MetaUIHelper.CreatePanel(root, "SlotBadgeBg", new Color(0.06f, 0.08f, 0.12f, 0.88f), false);
            badgeImg.rectTransform.anchorMin = new Vector2(0.08f, 0.06f);
            badgeImg.rectTransform.anchorMax = new Vector2(0.92f, 0.27f);
            badgeImg.rectTransform.offsetMin = Vector2.zero;
            badgeImg.rectTransform.offsetMax = Vector2.zero;

            badgeBgObj = badgeImg.gameObject;
            badgeTxt = MetaUIHelper.CreateText(badgeImg.transform, "BadgeTxt", "", 16f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            badgeTxt.enableAutoSizing = true;
            badgeTxt.fontSizeMin = 10f;
            badgeTxt.fontSizeMax = 17f;
        }

        return new SlotVisual
        {
            Root = root,
            Button = btn,
            Background = bg,
            IconImage = icon,
            BadgeBg = badgeBgObj,
            BadgeText = badgeTxt
        };
    }

    private void BuildCenterHeroShowcase(Transform equippedRoot)
    {
        Transform oldDetail = equippedRoot.Find("CenterGearDetail");
        if (oldDetail != null) Destroy(oldDetail.gameObject);

        Transform existing = equippedRoot.Find("CenterHeroShowcase");
        if (existing != null) Destroy(existing.gameObject);

        GameObject showcaseObj = new GameObject("CenterHeroShowcase");
        showcaseObj.transform.SetParent(equippedRoot, false);
        RectTransform showcaseRt = showcaseObj.AddComponent<RectTransform>();
        showcaseRt.anchorMin = new Vector2(0f, 0f);
        showcaseRt.anchorMax = new Vector2(1f, 1f);
        showcaseRt.offsetMin = new Vector2(204f, 0f);
        showcaseRt.offsetMax = new Vector2(-204f, 0f);

        // 1. Dùng bộ HeroPixel (24 frame ring + hero) đứng đúng tâm vòng tròn đá trên bệ
        GameObject pixelDisplay = HeroPixelData.CreateUIHeroDisplay(showcaseRt, new Vector2(0f, -42f), 1.65f);
        if (pixelDisplay != null)
        {
            heroIdleFrames = System.Array.Empty<Sprite>();
            heroShowcaseImage = null;
        }
        else
        {
            // Fallback về bệ đá + hero_idle cũ nếu chưa có HeroPixelData
            Sprite shadowSprite = Resources.Load<Sprite>("UI/MetaSkin/hero_pedestal");
            if (shadowSprite != null)
            {
                GameObject pedObj = new GameObject("HeroGroundShadow");
                pedObj.transform.SetParent(showcaseRt, false);
                RectTransform pedRt = pedObj.AddComponent<RectTransform>();
                pedRt.anchorMin = new Vector2(0.5f, 0.34f);
                pedRt.anchorMax = new Vector2(0.5f, 0.34f);
                pedRt.pivot = new Vector2(0.5f, 0.5f);
                pedRt.sizeDelta = new Vector2(215f, 44f);
                pedRt.anchoredPosition = new Vector2(-10f, 0f);

                UnityEngine.UI.Image pedImg = pedObj.AddComponent<UnityEngine.UI.Image>();
                pedImg.sprite = shadowSprite;
                pedImg.preserveAspect = true;
                pedImg.raycastTarget = false;
                pedImg.color = Color.white;
            }

            List<Sprite> loadedFrames = new List<Sprite>(7);
            for (int i = 0; i < 7; i++)
            {
                Sprite frame = Resources.Load<Sprite>($"UI/MetaSkin/hero_idle_{i}");
                if (frame != null) loadedFrames.Add(frame);
            }

            if (loadedFrames.Count == 0)
            {
                CharacterInfoSO baseSo = MetaUIHelper.GetPlayerBaseStatSO();
                Sprite fallback = baseSo != null ? (baseSo.portraitSprite ?? baseSo.defaultCharacterSprite) : null;
                if (fallback != null) loadedFrames.Add(fallback);
            }

            heroIdleFrames = loadedFrames.ToArray();
            heroAnimFrameIdx = 0;
            heroAnimTimer = 0f;

            GameObject heroObj = new GameObject("HeroShowcaseImg");
            heroObj.transform.SetParent(showcaseRt, false);
            RectTransform heroRt = heroObj.AddComponent<RectTransform>();
            heroRt.anchorMin = new Vector2(0.08f, 0.32f);
            heroRt.anchorMax = new Vector2(0.92f, 0.96f);
            heroRt.offsetMin = Vector2.zero;
            heroRt.offsetMax = Vector2.zero;
            heroRt.anchoredPosition = new Vector2(-24f, 0f);

            heroShowcaseImage = heroObj.AddComponent<UnityEngine.UI.Image>();
            heroShowcaseImage.preserveAspect = true;
            heroShowcaseImage.raycastTarget = false;
            if (heroIdleFrames.Length > 0)
            {
                heroShowcaseImage.sprite = heroIdleFrames[0];
                heroShowcaseImage.color = Color.white;
            }
            else
            {
                heroShowcaseImage.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        // 3. Dòng nhắc gọn có nền mờ nhẹ để dễ đọc trên nền đá dưới bệ Hero
        UnityEngine.UI.Image hintPill = MetaUIHelper.CreatePanel(showcaseRt, "HintPill", new Color(0.05f, 0.07f, 0.12f, 0.56f), false);
        hintPill.rectTransform.anchorMin = new Vector2(0.14f, 0.015f);
        hintPill.rectTransform.anchorMax = new Vector2(0.86f, 0.095f);
        hintPill.rectTransform.offsetMin = Vector2.zero;
        hintPill.rectTransform.offsetMax = Vector2.zero;

        heroHintText = MetaUIHelper.CreateText(
            hintPill.transform,
            "HintTxt",
            "Tap any gear to inspect",
            16f,
            new Color(0.90f, 0.93f, 0.98f, 0.92f),
            TextAlignmentOptions.Center,
            FontStyles.Normal);
        heroHintText.enableAutoSizing = true;
        heroHintText.fontSizeMin = 12f;
        heroHintText.fontSizeMax = 16f;
        heroHintText.enableWordWrapping = false;
    }

    private void BuildGearDetailPopup()
    {
        Transform existing = transform.Find("GearDetailPopupOverlay");
        if (existing != null) Destroy(existing.gameObject);

        detailPopupOverlay = new GameObject("GearDetailPopupOverlay");
        detailPopupOverlay.transform.SetParent(transform, false);
        RectTransform overlayRt = detailPopupOverlay.AddComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;

        UnityEngine.UI.Image scrim = detailPopupOverlay.AddComponent<UnityEngine.UI.Image>();
        scrim.sprite = MetaUIHelper.GetWhiteSprite();
        scrim.color = new Color(0.02f, 0.03f, 0.07f, 0.74f);
        scrim.raycastTarget = true;

        UnityEngine.UI.Button scrimBtn = detailPopupOverlay.AddComponent<UnityEngine.UI.Button>();
        scrimBtn.transition = Selectable.Transition.None;
        scrimBtn.onClick.AddListener(() => CloseDetailPopup(playSound: true));

        detailCardRect = MetaUIHelper.CreateFramedCard(
            detailPopupOverlay.transform,
            "GearDetailCard",
            MetaUIHelper.CardBgDark,
            MetaUIHelper.CardBorderGold,
            14f,
            "panel_equip_detail");
        detailCardRect.anchorMin = new Vector2(0.5f, 0.5f);
        detailCardRect.anchorMax = new Vector2(0.5f, 0.5f);
        detailCardRect.pivot = new Vector2(0.5f, 0.5f);
        detailCardRect.sizeDelta = new Vector2(760f, 590f);
        detailCardRect.anchoredPosition = new Vector2(0f, 40f);

        // Chặn click xuyên từ card ra nền mờ phía sau
        UnityEngine.UI.Image cardImg = detailCardRect.GetComponent<UnityEngine.UI.Image>();
        if (cardImg != null) cardImg.raycastTarget = true;

        Transform fill = detailCardRect.Find("Fill");
        if (fill != null)
        {
            UnityEngine.UI.Image fillImg = fill.GetComponent<UnityEngine.UI.Image>();
            if (fillImg != null) fillImg.raycastTarget = true;
        }

        // Nút đóng X ở góc trên phải Popup
        UnityEngine.UI.Button closeBtn = MetaUIHelper.CreateButton(
            fill != null ? fill : detailCardRect,
            "ClosePopupBtn",
            "X",
            24f,
            MetaUIHelper.BtnCrimsonAction,
            out _,
            out _,
            "btn_crimson");
        RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 1f);
        closeRt.anchorMax = new Vector2(1f, 1f);
        closeRt.pivot = new Vector2(1f, 1f);
        closeRt.sizeDelta = new Vector2(58f, 58f);
        closeRt.anchoredPosition = new Vector2(-14f, -14f);
        closeBtn.onClick.AddListener(() => CloseDetailPopup(playSound: true));

        // Preview Icon lớn & sắc nét phía trên cùng (112x112)
        GameObject iconFrameObj = new GameObject("SelectedIconFrame");
        iconFrameObj.transform.SetParent(fill, false);
        RectTransform iconFrameRt = iconFrameObj.AddComponent<RectTransform>();
        iconFrameRt.anchorMin = new Vector2(0.5f, 0.84f);
        iconFrameRt.anchorMax = new Vector2(0.5f, 0.84f);
        iconFrameRt.pivot = new Vector2(0.5f, 0.5f);
        iconFrameRt.sizeDelta = new Vector2(112f, 112f);
        iconFrameRt.anchoredPosition = Vector2.zero;

        detailIconFrame = iconFrameObj.AddComponent<UnityEngine.UI.Image>();
        MetaUIHelper.ApplySlicedSprite(detailIconFrame, "slot_common", MetaUIHelper.IconSlotBg);
        detailIconFrame.raycastTarget = false;

        GameObject iconImgObj = new GameObject("SelectedIconImg");
        iconImgObj.transform.SetParent(iconFrameObj.transform, false);
        RectTransform iconImgRt = iconImgObj.AddComponent<RectTransform>();
        iconImgRt.anchorMin = new Vector2(0.14f, 0.14f);
        iconImgRt.anchorMax = new Vector2(0.86f, 0.86f);
        iconImgRt.offsetMin = Vector2.zero;
        iconImgRt.offsetMax = Vector2.zero;
        detailIconImage = iconImgObj.AddComponent<UnityEngine.UI.Image>();
        detailIconImage.preserveAspect = true;
        detailIconImage.raycastTarget = false;

        detailNameText = MetaUIHelper.CreateText(fill, "ItemName", "Iron Sword", 30f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        detailNameText.rectTransform.anchorMin = new Vector2(0f, 0.63f);
        detailNameText.rectTransform.anchorMax = new Vector2(1f, 0.72f);
        detailNameText.rectTransform.offsetMin = new Vector2(20f, 0f);
        detailNameText.rectTransform.offsetMax = new Vector2(-20f, 0f);
        detailNameText.enableAutoSizing = true;
        detailNameText.fontSizeMin = 18f;
        detailNameText.fontSizeMax = 30f;

        detailRarityText = MetaUIHelper.CreateText(fill, "ItemMeta", "Weapon • Common • Lv.1/5", 21f, MetaUIHelper.TextMuted, TextAlignmentOptions.Center, FontStyles.Normal);
        detailRarityText.rectTransform.anchorMin = new Vector2(0f, 0.55f);
        detailRarityText.rectTransform.anchorMax = new Vector2(1f, 0.63f);
        detailRarityText.rectTransform.offsetMin = new Vector2(20f, 0f);
        detailRarityText.rectTransform.offsetMax = new Vector2(-20f, 0f);
        detailRarityText.enableAutoSizing = true;
        detailRarityText.fontSizeMin = 14f;
        detailRarityText.fontSizeMax = 21f;

        detailStatsText = MetaUIHelper.CreateText(fill, "ItemStats", "+3 DMG | +2% Crit", 24f, MetaUIHelper.TextCyan, TextAlignmentOptions.Center, FontStyles.Bold);
        detailStatsText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
        detailStatsText.rectTransform.anchorMax = new Vector2(1f, 0.55f);
        detailStatsText.rectTransform.offsetMin = new Vector2(20f, 0f);
        detailStatsText.rectTransform.offsetMax = new Vector2(-20f, 0f);
        detailStatsText.enableAutoSizing = true;
        detailStatsText.fontSizeMin = 15f;
        detailStatsText.fontSizeMax = 24f;

        detailSetBonusText = MetaUIHelper.CreateText(fill, "ItemSetBonus", "", 18f, new Color(0.92f, 0.84f, 0.66f, 0.96f), TextAlignmentOptions.Center, FontStyles.Normal);
        detailSetBonusText.rectTransform.anchorMin = new Vector2(0f, 0.36f);
        detailSetBonusText.rectTransform.anchorMax = new Vector2(1f, 0.44f);
        detailSetBonusText.rectTransform.offsetMin = new Vector2(20f, 0f);
        detailSetBonusText.rectTransform.offsetMax = new Vector2(-20f, 0f);
        detailSetBonusText.enableAutoSizing = true;
        detailSetBonusText.fontSizeMin = 13f;
        detailSetBonusText.fontSizeMax = 18f;

        // Hàng nút 1: EQUIP | UPGRADE
        equipToggleBtn = MetaUIHelper.CreateButton(fill, "EquipBtn", "EQUIP", 22f, MetaUIHelper.BtnConfirmGreen, out equipToggleLabel, out equipToggleBg, "btn_green");
        RectTransform eqRt = equipToggleBtn.GetComponent<RectTransform>();
        eqRt.anchorMin = new Vector2(0.04f, 0.19f);
        eqRt.anchorMax = new Vector2(0.485f, 0.33f);
        eqRt.offsetMin = Vector2.zero;
        eqRt.offsetMax = Vector2.zero;
        equipToggleBtn.onClick.AddListener(OnEquipButtonClicked);

        upgradeGearBtn = MetaUIHelper.CreateButton(fill, "UpgradeBtn", "UP 45G", 22f, MetaUIHelper.BtnGoldAction, out upgradeGearLabel, out upgradeGearBg, "btn_gold");
        RectTransform upRt = upgradeGearBtn.GetComponent<RectTransform>();
        upRt.anchorMin = new Vector2(0.515f, 0.19f);
        upRt.anchorMax = new Vector2(0.96f, 0.33f);
        upRt.offsetMin = Vector2.zero;
        upRt.offsetMax = Vector2.zero;
        upgradeGearBtn.onClick.AddListener(OnUpgradeButtonClicked);

        // Hàng nút 2: FUSE 3->1 (có tỉ lệ xịt) | SELL (+Gold)
        fuseGearBtn = MetaUIHelper.CreateButton(fill, "FuseBtn", "FUSE 70%", 21f, MetaUIHelper.BtnBlueAction, out fuseGearLabel, out fuseGearBg, "btn_blue");
        RectTransform fuseRt = fuseGearBtn.GetComponent<RectTransform>();
        fuseRt.anchorMin = new Vector2(0.04f, 0.03f);
        fuseRt.anchorMax = new Vector2(0.565f, 0.17f);
        fuseRt.offsetMin = Vector2.zero;
        fuseRt.offsetMax = Vector2.zero;
        fuseGearBtn.onClick.AddListener(OnFuseButtonClicked);

        sellGearBtn = MetaUIHelper.CreateButton(fill, "SellBtn", "SELL +20G", 21f, MetaUIHelper.BtnCrimsonAction, out sellGearLabel, out sellGearBg, "btn_crimson");
        RectTransform sellRt = sellGearBtn.GetComponent<RectTransform>();
        sellRt.anchorMin = new Vector2(0.595f, 0.03f);
        sellRt.anchorMax = new Vector2(0.96f, 0.17f);
        sellRt.offsetMin = Vector2.zero;
        sellRt.offsetMax = Vector2.zero;
        sellGearBtn.onClick.AddListener(OnSellButtonClicked);

        detailPopupOverlay.SetActive(false);
        isDetailPopupOpen = false;
    }

    private void OpenDetailPopup()
    {
        if (detailPopupOverlay == null) return;
        CloseHeroStatsPopup(playSound: false);
        CloseQuickCleanPopup(playSound: false);

        isDetailPopupOpen = true;
        detailPopupOverlay.SetActive(true);
        detailPopupOverlay.transform.SetAsLastSibling();
        Refresh();

        if (detailCardRect != null)
        {
            detailCardRect.DOKill();
            detailCardRect.localScale = Vector3.one * 0.88f;
            detailCardRect.DOScale(Vector3.one, 0.18f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    private void CloseDetailPopup(bool playSound)
    {
        if (playSound && isDetailPopupOpen)
        {
            AudioManager.Instance?.PlaySoundButtonClick();
        }

        bool wasOpen = isDetailPopupOpen;
        isDetailPopupOpen = false;
        if (detailCardRect != null) detailCardRect.DOKill();
        if (detailPopupOverlay != null) detailPopupOverlay.SetActive(false);
        if (wasOpen && isBuilt && gameObject.activeInHierarchy)
        {
            Refresh();
        }
    }

    private void BuildHeroStatsPopup()
    {
        Transform existing = transform.Find("HeroStatsPopupOverlay");
        if (existing != null) Destroy(existing.gameObject);

        heroStatsPopupOverlay = new GameObject("HeroStatsPopupOverlay");
        heroStatsPopupOverlay.transform.SetParent(transform, false);
        RectTransform overlayRt = heroStatsPopupOverlay.AddComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;

        UnityEngine.UI.Image scrim = heroStatsPopupOverlay.AddComponent<UnityEngine.UI.Image>();
        scrim.sprite = MetaUIHelper.GetWhiteSprite();
        scrim.color = new Color(0.02f, 0.03f, 0.07f, 0.74f);
        scrim.raycastTarget = true;

        UnityEngine.UI.Button scrimBtn = heroStatsPopupOverlay.AddComponent<UnityEngine.UI.Button>();
        scrimBtn.transition = Selectable.Transition.None;
        scrimBtn.onClick.AddListener(() => CloseHeroStatsPopup(playSound: true));

        heroStatsCardRect = MetaUIHelper.CreateFramedCard(
            heroStatsPopupOverlay.transform,
            "HeroStatsCard",
            MetaUIHelper.CardBgDark,
            MetaUIHelper.CardBorderGold,
            14f,
            "panel_equip_detail");
        heroStatsCardRect.anchorMin = new Vector2(0.5f, 0.5f);
        heroStatsCardRect.anchorMax = new Vector2(0.5f, 0.5f);
        heroStatsCardRect.pivot = new Vector2(0.5f, 0.5f);
        heroStatsCardRect.sizeDelta = new Vector2(780f, 640f);
        heroStatsCardRect.anchoredPosition = new Vector2(0f, 35f);

        UnityEngine.UI.Image cardImg = heroStatsCardRect.GetComponent<UnityEngine.UI.Image>();
        if (cardImg != null) cardImg.raycastTarget = true;

        Transform fill = heroStatsCardRect.Find("Fill");
        if (fill != null)
        {
            UnityEngine.UI.Image fillImg = fill.GetComponent<UnityEngine.UI.Image>();
            if (fillImg != null) fillImg.raycastTarget = true;
        }

        UnityEngine.UI.Button closeBtn = MetaUIHelper.CreateButton(
            fill != null ? fill : heroStatsCardRect,
            "CloseStatsBtn",
            "X",
            24f,
            MetaUIHelper.BtnCrimsonAction,
            out _,
            out _,
            "btn_crimson");
        RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 1f);
        closeRt.anchorMax = new Vector2(1f, 1f);
        closeRt.pivot = new Vector2(1f, 1f);
        closeRt.sizeDelta = new Vector2(56f, 56f);
        closeRt.anchoredPosition = new Vector2(-14f, -14f);
        closeBtn.onClick.AddListener(() => CloseHeroStatsPopup(playSound: true));

        heroStatsHeaderText = MetaUIHelper.CreateText(fill, "HeaderTxt", "HERO STATS", 30f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        heroStatsHeaderText.rectTransform.anchorMin = new Vector2(0.08f, 0.85f);
        heroStatsHeaderText.rectTransform.anchorMax = new Vector2(0.92f, 0.96f);
        heroStatsHeaderText.rectTransform.offsetMin = Vector2.zero;
        heroStatsHeaderText.rectTransform.offsetMax = Vector2.zero;

        // Divider 1
        UnityEngine.UI.Image div1 = MetaUIHelper.CreatePanel(fill, "Div1", new Color(1f, 1f, 1f, 0.14f), false);
        div1.rectTransform.anchorMin = new Vector2(0.06f, 0.835f);
        div1.rectTransform.anchorMax = new Vector2(0.94f, 0.840f);
        div1.rectTransform.offsetMin = Vector2.zero;
        div1.rectTransform.offsetMax = Vector2.zero;

        // 2 cột chỉ số đầy đủ (trắng sáng sạch sẽ)
        heroStatsLeftColText = MetaUIHelper.CreateText(fill, "LeftStats", "", 22f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        heroStatsLeftColText.rectTransform.anchorMin = new Vector2(0.06f, 0.41f);
        heroStatsLeftColText.rectTransform.anchorMax = new Vector2(0.49f, 0.81f);
        heroStatsLeftColText.rectTransform.offsetMin = Vector2.zero;
        heroStatsLeftColText.rectTransform.offsetMax = Vector2.zero;
        heroStatsLeftColText.lineSpacing = 18f;
        heroStatsLeftColText.enableAutoSizing = true;
        heroStatsLeftColText.fontSizeMin = 15f;
        heroStatsLeftColText.fontSizeMax = 22f;

        heroStatsRightColText = MetaUIHelper.CreateText(fill, "RightStats", "", 22f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        heroStatsRightColText.rectTransform.anchorMin = new Vector2(0.52f, 0.41f);
        heroStatsRightColText.rectTransform.anchorMax = new Vector2(0.94f, 0.81f);
        heroStatsRightColText.rectTransform.offsetMin = Vector2.zero;
        heroStatsRightColText.rectTransform.offsetMax = Vector2.zero;
        heroStatsRightColText.lineSpacing = 18f;
        heroStatsRightColText.enableAutoSizing = true;
        heroStatsRightColText.fontSizeMin = 15f;
        heroStatsRightColText.fontSizeMax = 22f;

        // Divider 2
        UnityEngine.UI.Image div2 = MetaUIHelper.CreatePanel(fill, "Div2", new Color(1f, 1f, 1f, 0.14f), false);
        div2.rectTransform.anchorMin = new Vector2(0.06f, 0.385f);
        div2.rectTransform.anchorMax = new Vector2(0.94f, 0.390f);
        div2.rectTransform.offsetMin = Vector2.zero;
        div2.rectTransform.offsetMax = Vector2.zero;

        TextMeshProUGUI setHdr = MetaUIHelper.CreateText(fill, "SetBonusHeader", "ACTIVE SET BONUSES", 20f, new Color(0.78f, 0.84f, 0.92f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
        setHdr.rectTransform.anchorMin = new Vector2(0.06f, 0.30f);
        setHdr.rectTransform.anchorMax = new Vector2(0.94f, 0.37f);
        setHdr.rectTransform.offsetMin = Vector2.zero;
        setHdr.rectTransform.offsetMax = Vector2.zero;

        heroStatsSetDetailsText = MetaUIHelper.CreateText(fill, "SetBonusDetails", "", 20f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        heroStatsSetDetailsText.rectTransform.anchorMin = new Vector2(0.06f, 0.05f);
        heroStatsSetDetailsText.rectTransform.anchorMax = new Vector2(0.94f, 0.29f);
        heroStatsSetDetailsText.rectTransform.offsetMin = Vector2.zero;
        heroStatsSetDetailsText.rectTransform.offsetMax = Vector2.zero;
        heroStatsSetDetailsText.lineSpacing = 12f;
        heroStatsSetDetailsText.enableAutoSizing = true;
        heroStatsSetDetailsText.fontSizeMin = 14f;
        heroStatsSetDetailsText.fontSizeMax = 20f;

        heroStatsPopupOverlay.SetActive(false);
        isHeroStatsPopupOpen = false;
    }

    private void BuildQuickCleanPopup()
    {
        Transform existing = transform.Find("QuickCleanPopupOverlay");
        if (existing != null) Destroy(existing.gameObject);

        quickCleanPopupOverlay = new GameObject("QuickCleanPopupOverlay");
        quickCleanPopupOverlay.transform.SetParent(transform, false);
        RectTransform overlayRt = quickCleanPopupOverlay.AddComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;

        UnityEngine.UI.Image scrim = quickCleanPopupOverlay.AddComponent<UnityEngine.UI.Image>();
        scrim.sprite = MetaUIHelper.GetWhiteSprite();
        scrim.color = new Color(0.02f, 0.03f, 0.07f, 0.74f);
        scrim.raycastTarget = true;

        UnityEngine.UI.Button scrimBtn = quickCleanPopupOverlay.AddComponent<UnityEngine.UI.Button>();
        scrimBtn.transition = Selectable.Transition.None;
        scrimBtn.onClick.AddListener(() => CloseQuickCleanPopup(playSound: true));

        quickCleanCardRect = MetaUIHelper.CreateFramedCard(
            quickCleanPopupOverlay.transform,
            "QuickCleanCard",
            MetaUIHelper.CardBgDark,
            MetaUIHelper.CardBorderGold,
            14f,
            "panel_equip_detail");
        quickCleanCardRect.anchorMin = new Vector2(0.5f, 0.5f);
        quickCleanCardRect.anchorMax = new Vector2(0.5f, 0.5f);
        quickCleanCardRect.pivot = new Vector2(0.5f, 0.5f);
        quickCleanCardRect.sizeDelta = new Vector2(760f, 620f);
        quickCleanCardRect.anchoredPosition = new Vector2(0f, 35f);

        UnityEngine.UI.Image cardImg = quickCleanCardRect.GetComponent<UnityEngine.UI.Image>();
        if (cardImg != null) cardImg.raycastTarget = true;

        Transform fill = quickCleanCardRect.Find("Fill");
        if (fill != null)
        {
            UnityEngine.UI.Image fillImg = fill.GetComponent<UnityEngine.UI.Image>();
            if (fillImg != null) fillImg.raycastTarget = true;
        }

        UnityEngine.UI.Button closeBtn = MetaUIHelper.CreateButton(
            fill != null ? fill : quickCleanCardRect,
            "CloseCleanBtn",
            "X",
            24f,
            MetaUIHelper.BtnCrimsonAction,
            out _,
            out _,
            "btn_crimson");
        RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 1f);
        closeRt.anchorMax = new Vector2(1f, 1f);
        closeRt.pivot = new Vector2(1f, 1f);
        closeRt.sizeDelta = new Vector2(56f, 56f);
        closeRt.anchoredPosition = new Vector2(-14f, -14f);
        closeBtn.onClick.AddListener(() => CloseQuickCleanPopup(playSound: true));

        TextMeshProUGUI hdr = MetaUIHelper.CreateText(fill, "CleanHeaderTxt", "QUICK CLEAN BAG", 30f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        hdr.rectTransform.anchorMin = new Vector2(0.08f, 0.85f);
        hdr.rectTransform.anchorMax = new Vector2(0.92f, 0.96f);
        hdr.rectTransform.offsetMin = Vector2.zero;
        hdr.rectTransform.offsetMax = Vector2.zero;

        quickCleanSubText = MetaUIHelper.CreateText(
            fill,
            "CleanSubTxt",
            "Protects all Equipped gear & upgraded Lv.2+ items",
            19f,
            MetaUIHelper.TextCyan,
            TextAlignmentOptions.Center,
            FontStyles.Normal);
        quickCleanSubText.rectTransform.anchorMin = new Vector2(0.06f, 0.76f);
        quickCleanSubText.rectTransform.anchorMax = new Vector2(0.94f, 0.84f);
        quickCleanSubText.rectTransform.offsetMin = Vector2.zero;
        quickCleanSubText.rectTransform.offsetMax = Vector2.zero;
        quickCleanSubText.enableAutoSizing = true;
        quickCleanSubText.fontSizeMin = 13f;
        quickCleanSubText.fontSizeMax = 19f;

        BagCleanFilter[] filters =
        {
            BagCleanFilter.CommonOnly,
            BagCleanFilter.CommonAndRare,
            BagCleanFilter.NonLegendaryLv1,
            BagCleanFilter.WeakerAndDuplicates
        };
        string[] skins = { "btn_blue", "btn_blue", "btn_gold", "btn_crimson" };
        Color[] fallbacks = { MetaUIHelper.BtnBlueAction, MetaUIHelper.BtnBlueAction, MetaUIHelper.BtnGoldAction, MetaUIHelper.BtnCrimsonAction };

        for (int i = 0; i < filters.Length; i++)
        {
            BagCleanFilter capturedFilter = filters[i];
            UnityEngine.UI.Button btn = MetaUIHelper.CreateButton(
                fill,
                $"CleanOptBtn_{i}",
                "",
                21f,
                fallbacks[i],
                out TextMeshProUGUI lbl,
                out UnityEngine.UI.Image bg,
                skins[i]);

            float yTop = 0.72f - i * 0.168f;
            float yBot = yTop - 0.138f;
            RectTransform brt = btn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.06f, yBot);
            brt.anchorMax = new Vector2(0.94f, yTop);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            if (lbl != null)
            {
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = 14f;
                lbl.fontSizeMax = 21f;
                lbl.lineSpacing = 2f;
            }

            btn.onClick.AddListener(() => OnQuickCleanOptionClicked(capturedFilter));
            quickCleanOptionBtns[i] = btn;
            quickCleanOptionBgs[i] = bg;
            quickCleanOptionLabels[i] = lbl;
        }

        quickCleanPopupOverlay.SetActive(false);
        isQuickCleanPopupOpen = false;
    }

    private void OpenQuickCleanPopup()
    {
        if (quickCleanPopupOverlay == null) return;
        AudioManager.Instance?.PlaySoundButtonClick();
        CloseDetailPopup(playSound: false);
        CloseHeroStatsPopup(playSound: false);

        isQuickCleanPopupOpen = true;
        quickCleanPopupOverlay.SetActive(true);
        quickCleanPopupOverlay.transform.SetAsLastSibling();
        RefreshQuickCleanPopupContent();

        if (quickCleanCardRect != null)
        {
            quickCleanCardRect.DOKill();
            quickCleanCardRect.localScale = Vector3.one * 0.88f;
            quickCleanCardRect.DOScale(Vector3.one, 0.18f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    private void CloseQuickCleanPopup(bool playSound)
    {
        if (playSound && isQuickCleanPopupOpen)
        {
            AudioManager.Instance?.PlaySoundButtonClick();
        }
        isQuickCleanPopupOpen = false;
        if (quickCleanCardRect != null) quickCleanCardRect.DOKill();
        if (quickCleanPopupOverlay != null) quickCleanPopupOverlay.SetActive(false);
    }

    private void RefreshQuickCleanPopupContent()
    {
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) return;

        if (quickCleanSubText != null)
        {
            quickCleanSubText.text = $"Bag {data.BagCount}/{SecureGameData.MAX_BAG_CAPACITY}  •  Protects Equipped & Lv.2+ Gear";
        }

        BagCleanFilter[] filters =
        {
            BagCleanFilter.CommonOnly,
            BagCleanFilter.CommonAndRare,
            BagCleanFilter.NonLegendaryLv1,
            BagCleanFilter.WeakerAndDuplicates
        };
        string[] titles =
        {
            "SELL COMMON (Lv.1)",
            "SELL COMMON + RARE (Lv.1)",
            "SELL ALL NON-S TRASH (Lv.1)",
            "SELL WEAKER & DUPES (Lv.1 · incl. S-Dupes)"
        };
        string[] skins = { "btn_blue", "btn_blue", "btn_gold", "btn_crimson" };
        Color[] fallbacks = { MetaUIHelper.BtnBlueAction, MetaUIHelper.BtnBlueAction, MetaUIHelper.BtnGoldAction, MetaUIHelper.BtnCrimsonAction };

        for (int i = 0; i < filters.Length; i++)
        {
            MetaProgressionSystem.PreviewQuickClean(data, filters[i], out int cnt, out int gold);
            if (quickCleanOptionLabels[i] != null)
            {
                quickCleanOptionLabels[i].text = cnt > 0
                    ? $"{titles[i]}\n<size=85%><color=#FDE047>{cnt} item(s)  →  +{gold} G</color></size>"
                    : $"{titles[i]}\n<size=82%><color=#94A3B8>Nothing to clean</color></size>";
            }
            if (quickCleanOptionBgs[i] != null)
            {
                MetaUIHelper.SetButtonSkin(
                    quickCleanOptionBgs[i],
                    cnt > 0 ? skins[i] : "btn_disabled",
                    cnt > 0 ? fallbacks[i] : MetaUIHelper.BtnDisabled);
            }
            if (quickCleanOptionBtns[i] != null)
            {
                quickCleanOptionBtns[i].interactable = cnt > 0;
            }
        }
    }

    private void OnQuickCleanOptionClicked(BagCleanFilter filter)
    {
        bool ok = MetaProgressionSystem.TryQuickCleanBag(filter, out int soldCount, out _, out string feedback);
        if (ok && soldCount > 0)
        {
            AudioManager.Instance?.PlayWaveClear();
            if (quickCleanCardRect != null)
            {
                quickCleanCardRect.DOKill();
                quickCleanCardRect.localScale = Vector3.one;
                quickCleanCardRect.DOPunchScale(Vector3.one * 0.04f, 0.22f, 6, 0.6f).SetUpdate(true);
            }
        }
        else
        {
            AudioManager.Instance?.PlaySoundButtonClick();
        }

        MetaUIHelper.ShowToast(this, transform, ref toastRoutine, feedback, ok);
        Refresh();
    }

    private void OpenHeroStatsPopup()
    {
        if (heroStatsPopupOverlay == null) return;
        AudioManager.Instance?.PlaySoundButtonClick();
        CloseDetailPopup(playSound: false);
        CloseQuickCleanPopup(playSound: false);

        isHeroStatsPopupOpen = true;
        heroStatsPopupOverlay.SetActive(true);
        heroStatsPopupOverlay.transform.SetAsLastSibling();
        RefreshHeroStatsPopupContent();

        if (heroStatsCardRect != null)
        {
            heroStatsCardRect.DOKill();
            heroStatsCardRect.localScale = Vector3.one * 0.88f;
            heroStatsCardRect.DOScale(Vector3.one, 0.18f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    private void CloseHeroStatsPopup(bool playSound)
    {
        if (playSound && isHeroStatsPopupOpen)
        {
            AudioManager.Instance?.PlaySoundButtonClick();
        }
        isHeroStatsPopupOpen = false;
        if (heroStatsCardRect != null) heroStatsCardRect.DOKill();
        if (heroStatsPopupOverlay != null) heroStatsPopupOverlay.SetActive(false);
    }

    private void RefreshHeroStatsPopupContent()
    {
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) return;

        PlayerTotalStatsPreview total = MetaProgressionSystem.CalculateTotalPlayerStats(MetaUIHelper.GetPlayerBaseStatSO(), data);
        int gemPct = Mathf.RoundToInt(total.GemPowerBonusPercent * 100f);
        int eqCount = 0;
        for (int s = 0; s < SecureGameData.EQUIPMENT_SLOT_COUNT; s++)
        {
            if (data.GetEquippedInstanceUid(s) > 0) eqCount++;
        }

        if (heroStatsHeaderText != null)
        {
            heroStatsHeaderText.text = $"HERO ATTRIBUTES  •  LV.{total.PlayerLevel}";
        }

        if (heroStatsLeftColText != null)
        {
            heroStatsLeftColText.text =
                $"<color=#A8B6C8>Max HP:</color>  <b>{total.MaxHealth:0.#}</b>\n" +
                $"<color=#A8B6C8>Start Shield:</color>  <b>{total.Shield:0.#}</b>\n" +
                $"<color=#A8B6C8>Base Damage:</color>  <b>{total.Damage:0.#}</b>\n" +
                $"<color=#A8B6C8>Start Mana:</color>  <b>+{Mathf.RoundToInt(total.StartBattleMana)} MP</b>\n" +
                $"<color=#A8B6C8>Match-4 Heal:</color>  <b>+{total.Match4BonusHeal:0.#} HP</b>";
        }

        if (heroStatsRightColText != null)
        {
            heroStatsRightColText.text =
                $"<color=#A8B6C8>Crit Rate:</color>  <b>{total.CritRate:0.#}%</b>\n" +
                $"<color=#A8B6C8>Crit Damage:</color>  <b>{total.CritDamage:0.#}%</b>\n" +
                $"<color=#A8B6C8>Dodge Rate:</color>  <b>{total.Dodge:0.#}%</b>\n" +
                $"<color=#A8B6C8>Gem Power:</color>  <b>+{gemPct}%</b>\n" +
                $"<color=#A8B6C8>Equipped:</color>  <b>{eqCount}/6</b>";
        }

        if (heroStatsSetDetailsText != null)
        {
            int[] counts = MetaProgressionSystem.CountEquippedSetPieces(data);
            List<string> lines = new List<string>();
            if (counts[0] >= 2)
                lines.Add($"• <b>Iron Knight ({counts[0]}/6)</b>: " + (counts[0] >= 6 ? "+15 HP, +2.5 DMG, +12 Start SHD, -12% Shield Decay" : (counts[0] >= 4 ? "+15 HP, +2.5 DMG" : "+15 HP")));
            if (counts[1] >= 2)
                lines.Add($"• <b>Frost Vanguard ({counts[1]}/6)</b>: " + (counts[1] >= 6 ? "+25 HP, +5 SHD, +4 DMG, +3% Crit, +10 MP, +5% Gem, M4+ Delay Support +1T" : (counts[1] >= 4 ? "+25 HP, +5 SHD, +4 DMG, +3% Crit" : "+25 HP, +5 SHD")));
            if (counts[2] >= 2)
                lines.Add($"• <b>Royal Paladin ({counts[2]}/6)</b>: " + (counts[2] >= 6 ? "+40 HP, +8 SHD, +6 DMG, +5% Crit, +15 MP, +8% Gem, +15% Mana Gain" : (counts[2] >= 4 ? "+40 HP, +8 SHD, +6 DMG, +5% Crit" : "+40 HP, +8 SHD")));
            if (counts[3] >= 2)
                lines.Add($"• <b>Crimson Dragon ({counts[3]}/6)</b>: " + (counts[3] >= 6 ? "+52 HP, +5.5 DMG, +7% Crit, +10% Gem, +25 MP, +8 M4 Heal, +Blast & +15% Cleave" : (counts[3] >= 4 ? "+52 HP, +5.5 DMG, +7% Crit, +10% Gem" : "+52 HP, +5.5 DMG")));

            heroStatsSetDetailsText.text = lines.Count > 0
                ? string.Join("\n", lines)
                : "<color=#A8B6C8>No active set bonus. Equip 2, 4, or 6 pieces from the same set to unlock bonuses.</color>";
        }
    }

    private void BuildCleanCharacterStatPanel(Transform statContainer)
    {
        Transform oldOverlay = statContainer.Find("EquipmentInspectorOverlay");
        if (oldOverlay != null) Destroy(oldOverlay.gameObject);

        Transform existing = statContainer.Find("CleanHeroStats");
        if (existing != null) Destroy(existing.gameObject);

        GameObject panel = new GameObject("CleanHeroStats");
        panel.transform.SetParent(statContainer, false);
        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(36f, 18f);
        rt.offsetMax = new Vector2(-34f, -18f);

        // Vùng chữ bên trái (78% bề rộng): tông trắng sạch gọn 2 dòng sát nhau cân giữa theo chiều dọc
        statsRow1Text = MetaUIHelper.CreateText(panel.transform, "StatsRow1", "", 27f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        statsRow1Text.rectTransform.anchorMin = new Vector2(0f, 0.52f);
        statsRow1Text.rectTransform.anchorMax = new Vector2(0.79f, 0.94f);
        statsRow1Text.rectTransform.offsetMin = Vector2.zero;
        statsRow1Text.rectTransform.offsetMax = Vector2.zero;
        statsRow1Text.enableAutoSizing = true;
        statsRow1Text.fontSizeMin = 17f;
        statsRow1Text.fontSizeMax = 27f;
        statsRow1Text.enableWordWrapping = false;

        statsRow2Text = MetaUIHelper.CreateText(panel.transform, "StatsRow2", "", 20f, new Color(0.86f, 0.90f, 0.95f, 0.94f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        statsRow2Text.rectTransform.anchorMin = new Vector2(0f, 0.08f);
        statsRow2Text.rectTransform.anchorMax = new Vector2(0.79f, 0.48f);
        statsRow2Text.rectTransform.offsetMin = Vector2.zero;
        statsRow2Text.rectTransform.offsetMax = Vector2.zero;
        statsRow2Text.enableAutoSizing = true;
        statsRow2Text.fontSizeMin = 14f;
        statsRow2Text.fontSizeMax = 20f;
        statsRow2Text.enableWordWrapping = false;

        // Nút mở bảng chi tiết đầy đủ chỉ số + Set Bonus bên phải
        UnityEngine.UI.Button statsBtn = MetaUIHelper.CreateButton(
            panel.transform,
            "OpenStatsPopupBtn",
            "STATS",
            21f,
            new Color(0.16f, 0.22f, 0.34f, 0.96f),
            out _,
            out _,
            "btn_navy");
        RectTransform btnRt = statsBtn.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(1f, 0.5f);
        btnRt.anchorMax = new Vector2(1f, 0.5f);
        btnRt.pivot = new Vector2(1f, 0.5f);
        btnRt.sizeDelta = new Vector2(154f, 64f);
        btnRt.anchoredPosition = Vector2.zero;
        statsBtn.onClick.AddListener(OpenHeroStatsPopup);
    }

    private void OnEquippedSlotClicked(int slotIdx)
    {
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) return;

        int uid = data.GetEquippedInstanceUid(slotIdx);
        if (uid > 0)
        {
            AudioManager.Instance?.PlaySoundButtonClick();
            selectedInstanceUid = uid;
            OpenDetailPopup();
        }
        else
        {
            AudioManager.Instance?.PlaySoundButtonClick();
            string slotName = ((EquipmentSlotType)slotIdx).ToString();
            MetaUIHelper.ShowToast(this, transform, ref toastRoutine, $"Empty {slotName} slot — tap a {slotName} in your Bag to equip!", false);
        }
    }

    private void OnStorageSlotClicked(int storageIdx)
    {
        if (storageIdx < 0 || storageIdx >= sortedBagCache.Count) return;

        AudioManager.Instance?.PlaySoundButtonClick();
        selectedInstanceUid = sortedBagCache[storageIdx].uid;
        OpenDetailPopup();
    }

    private void OnEquipButtonClicked()
    {
        if (selectedInstanceUid <= 0) return;

        bool ok = MetaProgressionSystem.TryToggleEquipInstance(selectedInstanceUid, out string feedback);
        if (ok) AudioManager.Instance?.PlayTargetSelected();
        else AudioManager.Instance?.PlaySoundButtonClick();

        MetaUIHelper.ShowToast(this, transform, ref toastRoutine, feedback, ok);
        Refresh();
    }

    private void OnUpgradeButtonClicked()
    {
        if (selectedInstanceUid <= 0) return;

        bool ok = MetaProgressionSystem.TryUpgradeEquipmentInstance(selectedInstanceUid, out string feedback);
        if (ok)
        {
            AudioManager.Instance?.PlayTargetSelected();
            PunchDetailCard(0.05f);
        }
        else
        {
            AudioManager.Instance?.PlaySoundButtonClick();
        }

        MetaUIHelper.ShowToast(this, transform, ref toastRoutine, feedback, ok);
        Refresh();
    }

    private void OnFuseButtonClicked()
    {
        if (selectedInstanceUid <= 0) return;

        bool attempted = MetaProgressionSystem.TryFuseEquipmentInstance(
            selectedInstanceUid,
            out bool succeeded,
            out int resultUid,
            out string feedback);

        if (!attempted)
        {
            AudioManager.Instance?.PlaySoundButtonClick();
            MetaUIHelper.ShowToast(this, transform, ref toastRoutine, feedback, false);
            return;
        }

        selectedInstanceUid = resultUid;
        if (succeeded)
        {
            AudioManager.Instance?.PlaySoundWin();
            PunchDetailCard(0.08f);
        }
        else
        {
            AudioManager.Instance?.PlaySoundLose();
            ShakeDetailCard();
        }

        MetaUIHelper.ShowToast(this, transform, ref toastRoutine, feedback, succeeded);
        Refresh();
    }

    private void OnSellButtonClicked()
    {
        if (selectedInstanceUid <= 0) return;

        bool ok = MetaProgressionSystem.TrySellEquipmentInstance(selectedInstanceUid, out _, out string feedback);
        if (ok)
        {
            AudioManager.Instance?.PlayWaveClear();
            selectedInstanceUid = -1;
            isDetailPopupOpen = false;
            if (detailCardRect != null) detailCardRect.DOKill();
            if (detailPopupOverlay != null) detailPopupOverlay.SetActive(false);
        }
        else
        {
            AudioManager.Instance?.PlaySoundButtonClick();
        }

        MetaUIHelper.ShowToast(this, transform, ref toastRoutine, feedback, ok);
        Refresh();
    }

    private void PunchDetailCard(float strength)
    {
        if (detailCardRect == null) return;
        detailCardRect.DOKill();
        detailCardRect.localScale = Vector3.one;
        detailCardRect.DOPunchScale(Vector3.one * strength, 0.24f, 6, 0.6f).SetUpdate(true);
    }

    private void ShakeDetailCard()
    {
        if (detailCardRect == null) return;
        detailCardRect.DOKill();
        detailCardRect.DOPunchRotation(new Vector3(0f, 0f, 4f), 0.30f, 12, 0.8f).SetUpdate(true);
    }

    private static void ApplySlotFrame(UnityEngine.UI.Image bg, ItemRarity rarity, bool isSelected, bool isEmpty)
    {
        if (bg == null) return;

        if (isEmpty)
        {
            if (!MetaUIHelper.ApplySlicedSprite(bg, "slot_empty", new Color(0.20f, 0.22f, 0.28f, 0.72f)))
            {
                bg.color = new Color(0.20f, 0.22f, 0.28f, 0.72f);
            }
            return;
        }

        string slotKey = MetaUIHelper.GetRaritySlotSpriteName(rarity, isSelected);
        Color fallback = MetaProgressionSystem.GetRarityColor(rarity);
        if (isSelected) fallback = Color.Lerp(fallback, Color.white, 0.35f);
        MetaUIHelper.ApplySlicedSprite(bg, slotKey, fallback);
    }

    public void Refresh()
    {
        if (!isBuilt) return;

        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) return;

        // Sắp xếp danh sách túi đồ rời: Đang mặc -> Bậc cao nhất (S-Tier > Epic > Rare > Common) -> Slot -> Level
        sortedBagCache.Clear();
        IReadOnlyList<EquipmentInstance> rawBag = data.InventoryItems;
        for (int i = 0; i < rawBag.Count; i++)
        {
            sortedBagCache.Add(rawBag[i]);
        }
        sortedBagCache.Sort((a, b) =>
        {
            bool aEq = data.IsInstanceEquipped(a.uid);
            bool bEq = data.IsInstanceEquipped(b.uid);
            if (aEq != bEq) return bEq.CompareTo(aEq);

            EquipmentDefinition da = MetaProgressionSystem.Equipments[a.itemId];
            EquipmentDefinition db = MetaProgressionSystem.Equipments[b.itemId];
            int rCmp = ((int)db.Rarity).CompareTo((int)da.Rarity);
            if (rCmp != 0) return rCmp;

            int sCmp = ((int)da.Slot).CompareTo((int)db.Slot);
            if (sCmp != 0) return sCmp;

            int lCmp = b.level.CompareTo(a.level);
            if (lCmp != 0) return lCmp;

            return a.uid.CompareTo(b.uid);
        });

        if (selectedInstanceUid > 0 && !data.TryGetEquipmentInstance(selectedInstanceUid, out _))
        {
            selectedInstanceUid = -1;
            if (isDetailPopupOpen)
            {
                isDetailPopupOpen = false;
                if (detailPopupOverlay != null) detailPopupOverlay.SetActive(false);
            }
        }

        if (bagCountText != null)
        {
            bool full = data.IsBagFull;
            bagCountText.text = full
                ? $"BAG {data.BagCount}/{SecureGameData.MAX_BAG_CAPACITY} FULL"
                : $"BAG {data.BagCount}/{SecureGameData.MAX_BAG_CAPACITY}";
            bagCountText.color = full ? new Color(1f, 0.42f, 0.42f, 1f) : MetaUIHelper.TextGold;
        }

        if (quickCleanBagBtn != null)
        {
            MetaProgressionSystem.PreviewQuickClean(data, BagCleanFilter.WeakerAndDuplicates, out int dupeCnt, out _);
            MetaProgressionSystem.PreviewQuickClean(data, BagCleanFilter.NonLegendaryLv1, out int nonSCnt, out _);
            int cleanableCnt = Mathf.Max(dupeCnt, nonSCnt);
            if (quickCleanBagLabel != null)
            {
                quickCleanBagLabel.text = cleanableCnt > 0 ? $"CLEAN ({cleanableCnt})" : "CLEAN";
            }
            if (quickCleanBagBg != null)
            {
                MetaUIHelper.SetButtonSkin(
                    quickCleanBagBg,
                    cleanableCnt > 0 ? "btn_gold" : "btn_navy",
                    cleanableCnt > 0 ? MetaUIHelper.BtnGoldAction : new Color(0.14f, 0.18f, 0.28f, 0.92f));
            }
        }

        // 1. 6 ô trang bị đang mặc
        int equippedCount = 0;
        for (int slot = 0; slot < equippedSlots.Length; slot++)
        {
            SlotVisual view = equippedSlots[slot];
            if (view == null) continue;

            int eqUid = data.GetEquippedInstanceUid(slot);
            if (eqUid > 0 && data.TryGetEquipmentInstance(eqUid, out EquipmentInstance inst))
            {
                equippedCount++;
                EquipmentDefinition eq = MetaProgressionSystem.Equipments[inst.itemId];
                bool isSel = isDetailPopupOpen && (eqUid == selectedInstanceUid);

                ApplySlotFrame(view.Background, eq.Rarity, isSel, false);
                if (view.IconImage != null)
                {
                    view.IconImage.gameObject.SetActive(true);
                    Sprite iconSp = MetaUIHelper.GetEquipmentIconSprite(inst.itemId);
                    if (iconSp != null) view.IconImage.sprite = iconSp;
                    view.IconImage.color = Color.white;
                }
                if (view.BadgeBg != null)
                {
                    view.BadgeBg.SetActive(true);
                    RectTransform bRt = view.BadgeBg.GetComponent<RectTransform>();
                    if (bRt != null)
                    {
                        bRt.anchorMin = new Vector2(0.08f, 0.06f);
                        bRt.anchorMax = new Vector2(0.92f, 0.27f);
                    }
                }
                if (view.BadgeText != null)
                {
                    view.BadgeText.text = eq.IsDiamondGachaExclusive ? $"S·Lv.{inst.level}" : $"Lv.{inst.level}";
                    view.BadgeText.color = eq.IsDiamondGachaExclusive ? new Color(1f, 0.62f, 0.24f, 1f) : MetaUIHelper.TextGold;
                }
            }
            else
            {
                ApplySlotFrame(view.Background, ItemRarity.Common, false, true);
                if (view.IconImage != null) view.IconImage.gameObject.SetActive(false);
                if (view.BadgeBg != null)
                {
                    view.BadgeBg.SetActive(true);
                    RectTransform bRt = view.BadgeBg.GetComponent<RectTransform>();
                    if (bRt != null)
                    {
                        bRt.anchorMin = new Vector2(0.14f, 0.34f);
                        bRt.anchorMax = new Vector2(0.86f, 0.66f);
                    }
                }
                if (view.BadgeText != null)
                {
                    view.BadgeText.text = MetaProgressionSystem.GetSlotShortName((EquipmentSlotType)slot);
                    view.BadgeText.color = MetaUIHelper.TextMuted;
                }
            }
        }

        if (heroHintText != null)
        {
            heroHintText.text = "Tap any gear to inspect";
        }

        // 2. 24 ô kho đồ rời (mỗi bản sao chiếm 1 ô độc lập)
        for (int i = 0; i < storageSlots.Count; i++)
        {
            SlotVisual view = storageSlots[i];
            if (i < sortedBagCache.Count)
            {
                EquipmentInstance inst = sortedBagCache[i];
                EquipmentDefinition eq = MetaProgressionSystem.Equipments[inst.itemId];
                bool isEquipped = data.IsInstanceEquipped(inst.uid);
                bool isSelected = isDetailPopupOpen && (inst.uid == selectedInstanceUid);

                ApplySlotFrame(view.Background, eq.Rarity, isSelected, false);
                if (view.IconImage != null)
                {
                    view.IconImage.gameObject.SetActive(true);
                    Sprite iconSp = MetaUIHelper.GetEquipmentIconSprite(inst.itemId);
                    if (iconSp != null) view.IconImage.sprite = iconSp;
                    view.IconImage.color = Color.white;
                }
                if (view.BadgeBg != null) view.BadgeBg.SetActive(true);
                if (view.BadgeText != null)
                {
                    string prefix = isEquipped ? "EQ " : (eq.IsDiamondGachaExclusive ? "S " : "");
                    view.BadgeText.text = $"{prefix}Lv.{inst.level}";
                    view.BadgeText.color = isEquipped
                        ? MetaUIHelper.TextGold
                        : (eq.IsDiamondGachaExclusive ? new Color(1f, 0.62f, 0.24f, 1f) : Color.white);
                }
                view.Button.interactable = true;
            }
            else
            {
                ApplySlotFrame(view.Background, ItemRarity.Common, false, true);
                if (view.IconImage != null) view.IconImage.gameObject.SetActive(false);
                if (view.BadgeBg != null) view.BadgeBg.SetActive(false);
                view.Button.interactable = false;
            }
        }

        // 3. Bảng CharacterStat tối giản tông trắng sạch + cập nhật Popup chi tiết nếu đang mở
        PlayerTotalStatsPreview total = MetaProgressionSystem.CalculateTotalPlayerStats(MetaUIHelper.GetPlayerBaseStatSO(), data);
        if (statsRow1Text != null)
        {
            string mpPart = total.StartBattleMana > 0f ? $"   <color=#A8B6C8>MP</color> +{Mathf.RoundToInt(total.StartBattleMana)}" : "";
            statsRow1Text.text = $"<color=#A8B6C8>HP</color> {Mathf.RoundToInt(total.MaxHealth)}   <color=#A8B6C8>SHD</color> {Mathf.RoundToInt(total.Shield)}   <color=#A8B6C8>DMG</color> {Mathf.RoundToInt(total.Damage)}{mpPart}";
        }
        if (statsRow2Text != null)
        {
            int[] setCounts = MetaProgressionSystem.CountEquippedSetPieces(data);
            List<string> activeSets = new List<string>();
            for (int s = 0; s < setCounts.Length; s++)
            {
                if (setCounts[s] < 2) continue;
                int tier = setCounts[s] >= 6 ? 6 : (setCounts[s] >= 4 ? 4 : 2);
                string shortSet = s == 3 ? "Dragon" : (s == 2 ? "Paladin" : (s == 1 ? "Frost" : "Iron"));
                activeSets.Add($"{shortSet} {tier}pc");
            }

            string baseSec = $"Crit {Mathf.RoundToInt(total.CritRate)}%  ·  CDmg {Mathf.RoundToInt(total.CritDamage)}%  ·  Dodge {Mathf.RoundToInt(total.Dodge)}%";
            statsRow2Text.text = activeSets.Count > 0
                ? $"{baseSec}  ·  {string.Join(" + ", activeSets)}"
                : baseSec;
        }

        if (isHeroStatsPopupOpen)
        {
            RefreshHeroStatsPopupContent();
        }
        if (isQuickCleanPopupOpen)
        {
            RefreshQuickCleanPopupContent();
        }

        // 4. Popup chi tiết trang bị đang chọn (chỉ cập nhật khi mở Popup)
        if (!isDetailPopupOpen) return;

        if (selectedInstanceUid > 0 && data.TryGetEquipmentInstance(selectedInstanceUid, out EquipmentInstance sel))
        {
            EquipmentDefinition eq = MetaProgressionSystem.Equipments[sel.itemId];
            bool isEquipped = data.IsInstanceEquipped(sel.uid);
            bool isMax = sel.level >= MetaProgressionSystem.MAX_EQUIPMENT_LEVEL;
            int upCost = MetaProgressionSystem.GetEquipmentUpgradeCost(eq.Rarity, sel.level);
            int sellGold = MetaProgressionSystem.GetEquipmentSellValue(eq, sel.level);

            if (detailIconFrame != null)
            {
                detailIconFrame.gameObject.SetActive(true);
                ApplySlotFrame(detailIconFrame, eq.Rarity, false, false);
            }
            if (detailIconImage != null)
            {
                Sprite iconSp = MetaUIHelper.GetEquipmentIconSprite(sel.itemId);
                if (iconSp != null)
                {
                    detailIconImage.sprite = iconSp;
                    detailIconImage.color = Color.white;
                }
                else
                {
                    detailIconImage.color = new Color(1f, 1f, 1f, 0f);
                }
            }

            string rarityHex = MetaProgressionSystem.GetRarityHex(eq.Rarity);
            detailNameText.text = $"<color={rarityHex}>{eq.Name}</color>";
            string sourceTag = eq.IsDiamondGachaExclusive ? "S-TIER GACHA" : MetaProgressionSystem.GetSetDisplayName(eq.SetType);
            detailRarityText.text = $"{eq.Slot} • {MetaProgressionSystem.GetRarityDisplayName(eq.Rarity)} • Lv.{sel.level}/{MetaProgressionSystem.MAX_EQUIPMENT_LEVEL} • {sourceTag}";
            detailStatsText.text = MetaProgressionSystem.BuildEquipmentStatSummary(eq, sel.level);

            if (detailSetBonusText != null)
            {
                int[] setCounts = MetaProgressionSystem.CountEquippedSetPieces(data);
                int setIdx = (int)eq.SetType;
                int activeCnt = (setIdx >= 0 && setIdx < setCounts.Length) ? setCounts[setIdx] : 0;
                string nextHint = activeCnt >= 6 ? "Full 6pc Active!" : (activeCnt >= 4 ? "4pc Active • Next: 6pc" : (activeCnt >= 2 ? "2pc Active • Next: 4pc" : "Equip 2/4/6 for Set Bonus"));
                detailSetBonusText.text = $"{MetaProgressionSystem.GetSetDisplayName(eq.SetType)} ({activeCnt}/6) — {nextHint}";
            }

            // EQUIP / UNEQUIP
            equipToggleBtn.gameObject.SetActive(true);
            equipToggleLabel.text = isEquipped ? "UNEQUIP" : "EQUIP";
            MetaUIHelper.SetButtonSkin(
                equipToggleBg,
                isEquipped ? "btn_crimson" : "btn_green",
                isEquipped ? MetaUIHelper.BtnCrimsonAction : MetaUIHelper.BtnConfirmGreen);

            // UPGRADE (có khóa trần theo Chapter hiện tại)
            upgradeGearBtn.gameObject.SetActive(true);
            int chapterCap = MetaProgressionSystem.GetMaxAllowedEquipmentLevel(data);
            if (isMax)
            {
                upgradeGearLabel.text = "MAX";
                MetaUIHelper.SetButtonSkin(upgradeGearBg, "btn_disabled", MetaUIHelper.BtnDisabled);
                upgradeGearBtn.interactable = false;
            }
            else if (sel.level >= chapterCap)
            {
                int nextCh = MetaProgressionSystem.GetRequiredChapterForEquipmentLevel(sel.level + 1);
                upgradeGearLabel.text = $"CAP CH.{nextCh}";
                MetaUIHelper.SetButtonSkin(upgradeGearBg, "btn_disabled", MetaUIHelper.BtnDisabled);
                upgradeGearBtn.interactable = true; // giữ bật để bấm hiện toast giải thích điều kiện mở trần
            }
            else
            {
                upgradeGearLabel.text = $"UP {upCost}G";
                bool canUp = data.Gold >= upCost;
                MetaUIHelper.SetButtonSkin(
                    upgradeGearBg,
                    canUp ? "btn_gold" : "btn_disabled",
                    canUp ? MetaUIHelper.BtnGoldAction : MetaUIHelper.BtnDisabled);
                upgradeGearBtn.interactable = true;
            }

            // FUSE 3->1 (có tỉ lệ xịt, chặn ghép lên S-Tier)
            fuseGearBtn.gameObject.SetActive(true);
            if (eq.IsDiamondGachaExclusive)
            {
                fuseGearLabel.text = "S-TIER MAX";
                MetaUIHelper.SetButtonSkin(fuseGearBg, "btn_disabled", MetaUIHelper.BtnDisabled);
                fuseGearBtn.interactable = false;
            }
            else if (!MetaProgressionSystem.CanRarityFuse(eq.Rarity))
            {
                fuseGearLabel.text = "FUSE MAX";
                MetaUIHelper.SetButtonSkin(fuseGearBg, "btn_disabled", MetaUIHelper.BtnDisabled);
                fuseGearBtn.interactable = false;
            }
            else
            {
                int fodderCount = MetaProgressionSystem.CountAvailableFuseFodder(data, sel.uid);
                int fuseCost = MetaProgressionSystem.GetFuseGoldCost(eq.Rarity);
                int pct = Mathf.RoundToInt(MetaProgressionSystem.GetFuseSuccessRate(eq.Rarity) * 100f);
                bool canFuse = fodderCount >= 2 && data.Gold >= fuseCost;

                fuseGearLabel.text = fodderCount >= 2
                    ? $"FUSE {pct}% ({fuseCost}G)"
                    : $"FUSE ({fodderCount + 1}/3)";
                MetaUIHelper.SetButtonSkin(
                    fuseGearBg,
                    canFuse ? "btn_blue" : "btn_disabled",
                    canFuse ? MetaUIHelper.BtnBlueAction : MetaUIHelper.BtnDisabled);
                fuseGearBtn.interactable = true;
            }

            // SELL (+Gold giá thấp, khóa nếu đang mặc)
            sellGearBtn.gameObject.SetActive(true);
            if (isEquipped)
            {
                sellGearLabel.text = "EQUIPPED";
                MetaUIHelper.SetButtonSkin(sellGearBg, "btn_disabled", MetaUIHelper.BtnDisabled);
                sellGearBtn.interactable = true; // giữ bật để bấm hiện toast nhắc tháo trước khi bán
            }
            else
            {
                sellGearLabel.text = $"SELL +{sellGold}G";
                MetaUIHelper.SetButtonSkin(sellGearBg, "btn_crimson", MetaUIHelper.BtnCrimsonAction);
                sellGearBtn.interactable = true;
            }
        }
        else if (detailNameText != null)
        {
            if (detailIconFrame != null) detailIconFrame.gameObject.SetActive(false);
            detailNameText.text = "Bag Empty";
            detailRarityText.text = "Clear Stages or Open Chests in Shop";
            detailStatsText.text = "";
            if (equipToggleBtn != null) equipToggleBtn.gameObject.SetActive(false);
            if (upgradeGearBtn != null) upgradeGearBtn.gameObject.SetActive(false);
            if (fuseGearBtn != null) fuseGearBtn.gameObject.SetActive(false);
            if (sellGearBtn != null) sellGearBtn.gameObject.SetActive(false);
        }
    }
}
