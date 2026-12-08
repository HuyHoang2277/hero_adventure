using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Quản lý Tab Shop phong cách RPG mobile hiện đại:
/// - 2 bệ Rương Gacha lớn đặt song song (IRON CHEST dùng Gold & DRAGON CHEST dùng Kim Cương), hỗ trợ roll x1 / x5 (-10%).
/// - Thanh Pity S-Tier trực quan & nút ? RATES ẩn bảng tỷ lệ chi tiết để màn chính tối giản, thoáng mắt.
/// - 1 hàng nhỏ 3 gói Supplies (Gold Pouch / Gold Vault / Hero Tome) phía dưới.
/// - Chuỗi hoạt ảnh mở rương (rung tích lực -> chớp flash + 24 hạt nổ tia sáng -> lật từng món theo độ hiếm + ROLL AGAIN + chạm để Skip).
/// </summary>
public class ShopTabController : MonoBehaviour
{
    private class RollButtonBinding
    {
        public ShopOfferDefinition Offer;
        public UnityEngine.UI.Button Button;
        public UnityEngine.UI.Image Background;
        public TextMeshProUGUI PriceText;
        public RectTransform CardRoot;
    }

    private class SupplyCardBinding
    {
        public ShopOfferDefinition Offer;
        public UnityEngine.UI.Button BuyButton;
        public UnityEngine.UI.Image BuyBg;
        public RectTransform CardRoot;
    }

    private readonly List<RollButtonBinding> rollBindings = new List<RollButtonBinding>();
    private readonly List<SupplyCardBinding> supplyBindings = new List<SupplyCardBinding>();

    private bool isBuilt = false;
    private Coroutine toastRoutine;

    // Top utility bar
    private TextMeshProUGUI bagStatusText;
    private RectTransform dragonPityFillRt;
    private TextMeshProUGUI dragonPityLabel;

    // Rates Info Popup
    private GameObject ratesOverlay;
    private RectTransform ratesCardRect;
    private bool isRatesOpen = false;

    // Animated Chest Opening & Reveal Overlay
    private GameObject gachaOverlay;
    private UnityEngine.UI.Image gachaFlashImage;
    private RectTransform chestAnimStage;
    private RectTransform chestAnimSunburst;
    private UnityEngine.UI.Image chestAnimSunburstImg;
    private RectTransform chestAnimImageRt;
    private UnityEngine.UI.Image chestAnimImage;
    private TextMeshProUGUI chestAnimTapHint;
    private RectTransform burstParticlesLayer;

    private RectTransform revealCard;
    private TextMeshProUGUI revealTitleText;
    private TextMeshProUGUI revealFooterText;
    private Transform revealItemsContainer;
    private UnityEngine.UI.Button revealClaimBtn;
    private UnityEngine.UI.Button revealRollAgainBtn;
    private UnityEngine.UI.Image revealRollAgainBg;
    private UnityEngine.UI.Image revealRollAgainCurrencyIcon;
    private TextMeshProUGUI revealRollAgainLabel;

    private ShopOfferDefinition lastChestOffer;
    private bool hasLastChestOffer = false;
    private bool isOpeningChest = false;
    private bool skipRollRequested = false;
    private Coroutine chestAnimRoutine;

    // Procedural cached UI sprites (radial glow, sunburst rays, crisp star spark)
    private static Sprite s_cachedHaloSprite;
    private static Sprite s_cachedSunburstSprite;
    private static Sprite s_cachedSparkSprite;

    public void Initialize()
    {
        if (isBuilt)
        {
            Refresh();
            return;
        }

        BuildModernShopLayout();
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
        StopChestSequenceImmediate();
        CloseRatesPopup(playSound: false);
    }

    private void Update()
    {
        if (chestAnimSunburst != null && chestAnimSunburst.gameObject.activeInHierarchy)
        {
            chestAnimSunburst.Rotate(0f, 0f, -48f * Time.unscaledDeltaTime);
        }
    }

    private void HandleExternalUpdate(object param)
    {
        if (isBuilt && gameObject.activeInHierarchy) Refresh();
    }

    private void BuildModernShopLayout()
    {
        rollBindings.Clear();
        supplyBindings.Clear();

        Transform mainContent = transform.Find("MainContent");
        if (mainContent == null) mainContent = transform;

        // Ẩn sạch 3 khu 12 ô cũ để giữ màn Shop gọn hiện đại
        HideLegacySection(mainContent.Find("CoinPurchase"));
        HideLegacySection(mainContent.Find("DiamondPurchase"));
        HideLegacySection(mainContent.Find("OtherPurchase"));

        Transform existingRoot = mainContent.Find("ModernShopRoot");
        if (existingRoot != null) Destroy(existingRoot.gameObject);

        GameObject rootObj = new GameObject("ModernShopRoot");
        rootObj.transform.SetParent(mainContent, false);
        RectTransform rootRt = rootObj.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        // 1. Thanh tiện ích mỏng phía trên (Trái: BAG X/24 · Phải: ? RATES)
        BuildTopUtilityRow(rootRt);

        // 2. Khu trung tâm: 2 bệ Rương lớn đặt song song (IRON CHEST | DRAGON CHEST)
        ShopOfferDefinition ironX1 = FindOffer(ShopRewardType.GoldChestSingle);
        ShopOfferDefinition ironX5 = FindOffer(ShopRewardType.GoldChestFive);
        ShopOfferDefinition dragX1 = FindOffer(ShopRewardType.DiamondChestSingle);
        ShopOfferDefinition dragX5 = FindOffer(ShopRewardType.DiamondChestFive);

        BuildFeaturedChestCard(
            rootRt,
            name: "IronChestBanner",
            isLeft: true,
            title: "IRON CHEST",
            titleColor: MetaUIHelper.TextGold,
            subtitle: "Common – Epic Gear",
            subtitleColor: MetaUIHelper.TextCyan,
            chestSpriteName: "shop_iron_chest",
            haloColor: new Color(0.32f, 0.72f, 1.00f, 0.42f),
            isDragonChest: false,
            x1Offer: ironX1,
            x5Offer: ironX5);

        BuildFeaturedChestCard(
            rootRt,
            name: "DragonChestBanner",
            isLeft: false,
            title: "DRAGON CHEST",
            titleColor: new Color(1.00f, 0.58f, 0.20f, 1f),
            subtitle: "S-Tier Exclusive",
            subtitleColor: MetaUIHelper.TextGold,
            chestSpriteName: "shop_epic_chest",
            haloColor: new Color(1.00f, 0.48f, 0.14f, 0.52f),
            isDragonChest: true,
            x1Offer: dragX1,
            x5Offer: dragX5);

        // 3. Hàng gọn phía dưới: SUPPLIES (3 gói đổi tài nguyên Gold / EXP)
        BuildSuppliesStrip(rootRt);

        // 4. Popup tỷ lệ rơi (? RATES) & Overlay hoạt ảnh nổ rương
        BuildRatesPopup();
        BuildGachaOverlay();
    }

    private static void HideLegacySection(Transform t)
    {
        if (t != null) t.gameObject.SetActive(false);
    }

    private static ShopOfferDefinition FindOffer(ShopRewardType type)
    {
        for (int i = 0; i < MetaProgressionSystem.ShopOffers.Length; i++)
        {
            if (MetaProgressionSystem.ShopOffers[i].RewardType == type)
            {
                return MetaProgressionSystem.ShopOffers[i];
            }
        }
        return MetaProgressionSystem.ShopOffers[0];
    }

    private void BuildTopUtilityRow(RectTransform parent)
    {
        GameObject rowObj = new GameObject("TopUtilityRow");
        rowObj.transform.SetParent(parent, false);
        RectTransform rowRt = rowObj.AddComponent<RectTransform>();
        rowRt.anchorMin = new Vector2(0f, 1f);
        rowRt.anchorMax = new Vector2(1f, 1f);
        rowRt.pivot = new Vector2(0.5f, 1f);
        rowRt.sizeDelta = new Vector2(-112f, 48f);
        rowRt.anchoredPosition = new Vector2(0f, -138f);

        // Bag count pill (trái)
        UnityEngine.UI.Image bagBg = MetaUIHelper.CreatePanel(rowRt, "ShopBagBadge", new Color(0.08f, 0.10f, 0.16f, 0.94f), false);
        MetaUIHelper.ApplySlicedSprite(bagBg, "btn_navy", new Color(0.08f, 0.10f, 0.16f, 0.94f));
        RectTransform bagRt = bagBg.rectTransform;
        bagRt.anchorMin = new Vector2(0f, 0.5f);
        bagRt.anchorMax = new Vector2(0f, 0.5f);
        bagRt.pivot = new Vector2(0f, 0.5f);
        bagRt.sizeDelta = new Vector2(196f, 44f);
        bagRt.anchoredPosition = Vector2.zero;

        bagStatusText = MetaUIHelper.CreateText(bagBg.transform, "BagTxt", "BAG 0/24", 19f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        bagStatusText.enableAutoSizing = true;
        bagStatusText.fontSizeMin = 13f;
        bagStatusText.fontSizeMax = 19f;

        // Nút ? RATES gọn (phải)
        UnityEngine.UI.Button ratesBtn = MetaUIHelper.CreateButton(
            rowRt,
            "RatesInfoBtn",
            "?  RATES",
            18f,
            new Color(0.14f, 0.18f, 0.28f, 0.95f),
            out TextMeshProUGUI ratesLbl,
            out _,
            "btn_navy");
        RectTransform rRt = ratesBtn.GetComponent<RectTransform>();
        rRt.anchorMin = new Vector2(1f, 0.5f);
        rRt.anchorMax = new Vector2(1f, 0.5f);
        rRt.pivot = new Vector2(1f, 0.5f);
        rRt.sizeDelta = new Vector2(162f, 44f);
        rRt.anchoredPosition = Vector2.zero;
        if (ratesLbl != null) ratesLbl.color = new Color(0.84f, 0.90f, 0.98f, 1f);
        ratesBtn.onClick.AddListener(OpenRatesPopup);
    }

    private void BuildFeaturedChestCard(
        RectTransform parent,
        string name,
        bool isLeft,
        string title,
        Color titleColor,
        string subtitle,
        Color subtitleColor,
        string chestSpriteName,
        Color haloColor,
        bool isDragonChest,
        ShopOfferDefinition x1Offer,
        ShopOfferDefinition x5Offer)
    {
        // 2 cột lớn đối xứng dưới Title SHOP (y=-20..-120) và TopUtilityRow (y=-138..-186):
        // mỗi thẻ 472x750, cách nhau 24px (x = 56..1024, y = -206..-956)
        RectTransform cardRt = MetaUIHelper.CreateFramedCard(
            parent,
            name,
            MetaUIHelper.CardBgDark,
            isDragonChest ? new Color(1.00f, 0.56f, 0.18f, 0.95f) : MetaUIHelper.CardBorderGold,
            14f,
            "panel_equip_detail");
        cardRt.anchorMin = new Vector2(0.5f, 1f);
        cardRt.anchorMax = new Vector2(0.5f, 1f);
        cardRt.pivot = new Vector2(0.5f, 1f);
        cardRt.sizeDelta = new Vector2(472f, 750f);
        cardRt.anchoredPosition = new Vector2(isLeft ? -248f : 248f, -206f);

        Transform fill = cardRt.Find("Fill");
        if (fill == null) fill = cardRt;

        // Tiêu đề rương gọn ở đỉnh thẻ
        TextMeshProUGUI titleTxt = MetaUIHelper.CreateText(fill, "ChestTitle", title, 28f, titleColor, TextAlignmentOptions.Center, FontStyles.Bold);
        titleTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.87f);
        titleTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
        titleTxt.rectTransform.offsetMin = Vector2.zero;
        titleTxt.rectTransform.offsetMax = Vector2.zero;
        titleTxt.enableAutoSizing = true;
        titleTxt.fontSizeMin = 18f;
        titleTxt.fontSizeMax = 28f;
        titleTxt.enableWordWrapping = false;

        TextMeshProUGUI subTxt = MetaUIHelper.CreateText(fill, "ChestSub", subtitle, 18f, subtitleColor, TextAlignmentOptions.Center, FontStyles.Bold);
        subTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.805f);
        subTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.870f);
        subTxt.rectTransform.offsetMin = Vector2.zero;
        subTxt.rectTransform.offsetMax = Vector2.zero;
        subTxt.enableAutoSizing = true;
        subTxt.fontSizeMin = 13f;
        subTxt.fontSizeMax = 18f;
        subTxt.enableWordWrapping = false;

        // Quầng sáng dịu phía sau rương (tĩnh, sang, không nhấp nháy gây rối)
        GameObject haloObj = new GameObject("ChestHalo");
        haloObj.transform.SetParent(fill, false);
        RectTransform haloRt = haloObj.AddComponent<RectTransform>();
        haloRt.anchorMin = new Vector2(0.5f, 0.56f);
        haloRt.anchorMax = new Vector2(0.5f, 0.56f);
        haloRt.pivot = new Vector2(0.5f, 0.5f);
        haloRt.sizeDelta = new Vector2(310f, 310f);
        haloRt.anchoredPosition = Vector2.zero;
        UnityEngine.UI.Image haloImg = haloObj.AddComponent<UnityEngine.UI.Image>();
        haloImg.sprite = GetOrCreateHaloSprite();
        haloImg.color = haloColor;
        haloImg.raycastTarget = false;

        // Icon rương lớn sắc nét giữa thẻ (256x256 khớp 1:1 ảnh nguồn trên 1080x1920)
        GameObject chestObj = new GameObject("ChestArt");
        chestObj.transform.SetParent(fill, false);
        RectTransform chestRt = chestObj.AddComponent<RectTransform>();
        chestRt.anchorMin = new Vector2(0.5f, 0.56f);
        chestRt.anchorMax = new Vector2(0.5f, 0.56f);
        chestRt.pivot = new Vector2(0.5f, 0.5f);
        chestRt.sizeDelta = new Vector2(256f, 256f);
        chestRt.anchoredPosition = Vector2.zero;
        UnityEngine.UI.Image chestImg = chestObj.AddComponent<UnityEngine.UI.Image>();
        Sprite sp = MetaUIHelper.GetSkinSprite(chestSpriteName);
        if (sp != null) chestImg.sprite = sp;
        chestImg.preserveAspect = true;
        chestImg.color = Color.white;
        chestImg.raycastTarget = false;

        // Dải trạng thái gọn dưới chân rương (Pity bar cho Rồng / 1 dòng gọn cho Rương Vàng)
        if (isDragonChest)
        {
            UnityEngine.UI.Image trackBg = MetaUIHelper.CreatePanel(fill, "PityTrack", new Color(0.06f, 0.08f, 0.14f, 0.94f), false);
            RectTransform trackRt = trackBg.rectTransform;
            trackRt.anchorMin = new Vector2(0.09f, 0.275f);
            trackRt.anchorMax = new Vector2(0.91f, 0.340f);
            trackRt.offsetMin = Vector2.zero;
            trackRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Image fillBar = MetaUIHelper.CreatePanel(trackRt, "PityFill", new Color(0.96f, 0.48f, 0.12f, 0.94f), false);
            dragonPityFillRt = fillBar.rectTransform;
            dragonPityFillRt.anchorMin = new Vector2(0.015f, 0.12f);
            dragonPityFillRt.anchorMax = new Vector2(0.015f, 0.88f);
            dragonPityFillRt.offsetMin = Vector2.zero;
            dragonPityFillRt.offsetMax = Vector2.zero;

            dragonPityLabel = MetaUIHelper.CreateText(trackRt, "PityTxt", "S-TIER PITY 0/10", 17f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            dragonPityLabel.enableAutoSizing = true;
            dragonPityLabel.fontSizeMin = 12f;
            dragonPityLabel.fontSizeMax = 17f;
            dragonPityLabel.enableWordWrapping = false;
        }
        else
        {
            UnityEngine.UI.Image tagBg = MetaUIHelper.CreatePanel(fill, "IronInfoPill", new Color(0.07f, 0.10f, 0.16f, 0.90f), false);
            RectTransform tagRt = tagBg.rectTransform;
            tagRt.anchorMin = new Vector2(0.12f, 0.275f);
            tagRt.anchorMax = new Vector2(0.88f, 0.340f);
            tagRt.offsetMin = Vector2.zero;
            tagRt.offsetMax = Vector2.zero;

            TextMeshProUGUI tagTxt = MetaUIHelper.CreateText(tagRt, "IronInfoTxt", "GOLD SUMMON", 17f, MetaUIHelper.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            tagTxt.enableAutoSizing = true;
            tagTxt.fontSizeMin = 12f;
            tagTxt.fontSizeMax = 17f;
        }

        // 2 nút Roll đặt ngang đối xứng dưới đáy thẻ: [ x1 ] | [ x5 (-10%) ]
        CreateChestRollButton(fill, cardRt, x1Offer, isX5: false);
        CreateChestRollButton(fill, cardRt, x5Offer, isX5: true);
    }

    private void CreateChestRollButton(Transform parent, RectTransform cardRoot, ShopOfferDefinition offer, bool isX5)
    {
        string skin = isX5 ? "btn_gold" : "btn_blue";
        Color fallback = isX5 ? MetaUIHelper.BtnGoldAction : MetaUIHelper.BtnBlueAction;

        UnityEngine.UI.Button btn = MetaUIHelper.CreateButton(
            parent,
            isX5 ? "RollX5Btn" : "RollX1Btn",
            "",
            20f,
            fallback,
            out TextMeshProUGUI unusedLbl,
            out UnityEngine.UI.Image bg,
            skin);
        if (unusedLbl != null) unusedLbl.gameObject.SetActive(false);

        RectTransform brt = btn.GetComponent<RectTransform>();
        brt.anchorMin = isX5 ? new Vector2(0.515f, 0.045f) : new Vector2(0.055f, 0.045f);
        brt.anchorMax = isX5 ? new Vector2(0.945f, 0.230f) : new Vector2(0.485f, 0.230f);
        brt.offsetMin = Vector2.zero;
        brt.offsetMax = Vector2.zero;

        // Dòng trên: x1 hoặc x5 (-10%)
        TextMeshProUGUI topTxt = MetaUIHelper.CreateText(
            btn.transform,
            "RollCountTxt",
            isX5 ? "x5  <size=72%><color=#FEF08A>-10%</color></size>" : "x1",
            25f,
            Color.white,
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        topTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.48f);
        topTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
        topTxt.rectTransform.offsetMin = Vector2.zero;
        topTxt.rectTransform.offsetMax = Vector2.zero;
        topTxt.enableAutoSizing = true;
        topTxt.fontSizeMin = 15f;
        topTxt.fontSizeMax = 25f;
        topTxt.enableWordWrapping = false;

        // Hàng dưới: Icon tiền + Giá
        GameObject priceRow = new GameObject("PriceRow");
        priceRow.transform.SetParent(btn.transform, false);
        RectTransform prRt = priceRow.AddComponent<RectTransform>();
        prRt.anchorMin = new Vector2(0.08f, 0.08f);
        prRt.anchorMax = new Vector2(0.92f, 0.48f);
        prRt.offsetMin = Vector2.zero;
        prRt.offsetMax = Vector2.zero;

        HorizontalLayoutGroup hlg = priceRow.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject cIcoObj = new GameObject("CurrencyIcon");
        cIcoObj.transform.SetParent(prRt, false);
        RectTransform ciRt = cIcoObj.AddComponent<RectTransform>();
        ciRt.sizeDelta = new Vector2(28f, 28f);
        LayoutElement ciLe = cIcoObj.AddComponent<LayoutElement>();
        ciLe.minWidth = 28f;
        ciLe.preferredWidth = 28f;
        ciLe.preferredHeight = 28f;
        UnityEngine.UI.Image ciImg = cIcoObj.AddComponent<UnityEngine.UI.Image>();
        Sprite curSp = MetaUIHelper.GetSkinSprite(offer.UsesDiamond ? "shop_diamond" : "shop_gold");
        if (curSp != null) ciImg.sprite = curSp;
        ciImg.preserveAspect = true;
        ciImg.raycastTarget = false;

        TextMeshProUGUI priceTxt = MetaUIHelper.CreateText(prRt, "PriceTxt", offer.Price.ToString(), 22f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        priceTxt.rectTransform.sizeDelta = new Vector2(0f, 32f);
        priceTxt.enableWordWrapping = false;

        ShopOfferDefinition capturedOffer = offer;
        RectTransform capturedCard = cardRoot;
        btn.onClick.AddListener(() => OnBuyClicked(capturedOffer, capturedCard));

        rollBindings.Add(new RollButtonBinding
        {
            Offer = offer,
            Button = btn,
            Background = bg,
            PriceText = priceTxt,
            CardRoot = cardRoot
        });
    }

    private void BuildSuppliesStrip(RectTransform parent)
    {
        // Dòng phân tách tinh gọn + tiêu đề SUPPLIES
        GameObject hdrObj = new GameObject("SuppliesHeader");
        hdrObj.transform.SetParent(parent, false);
        RectTransform hdrRt = hdrObj.AddComponent<RectTransform>();
        hdrRt.anchorMin = new Vector2(0f, 1f);
        hdrRt.anchorMax = new Vector2(1f, 1f);
        hdrRt.pivot = new Vector2(0.5f, 1f);
        hdrRt.sizeDelta = new Vector2(-112f, 40f);
        hdrRt.anchoredPosition = new Vector2(0f, -988f);

        UnityEngine.UI.Image lineL = MetaUIHelper.CreatePanel(hdrRt, "LineL", new Color(0.84f, 0.66f, 0.28f, 0.34f), false);
        lineL.rectTransform.anchorMin = new Vector2(0f, 0.48f);
        lineL.rectTransform.anchorMax = new Vector2(0.34f, 0.54f);
        lineL.rectTransform.offsetMin = Vector2.zero;
        lineL.rectTransform.offsetMax = Vector2.zero;

        UnityEngine.UI.Image lineR = MetaUIHelper.CreatePanel(hdrRt, "LineR", new Color(0.84f, 0.66f, 0.28f, 0.34f), false);
        lineR.rectTransform.anchorMin = new Vector2(0.66f, 0.48f);
        lineR.rectTransform.anchorMax = new Vector2(1f, 0.54f);
        lineR.rectTransform.offsetMin = Vector2.zero;
        lineR.rectTransform.offsetMax = Vector2.zero;

        TextMeshProUGUI hdrTxt = MetaUIHelper.CreateText(hdrRt, "SuppliesTitle", "SUPPLIES", 22f, MetaUIHelper.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
        hdrTxt.rectTransform.anchorMin = new Vector2(0.34f, 0f);
        hdrTxt.rectTransform.anchorMax = new Vector2(0.66f, 1f);
        hdrTxt.rectTransform.offsetMin = Vector2.zero;
        hdrTxt.rectTransform.offsetMax = Vector2.zero;

        // Hàng 3 gói gọn: Gold Pouch | Gold Vault | Hero Tome
        List<ShopOfferDefinition> supplies = new List<ShopOfferDefinition>();
        for (int i = 0; i < MetaProgressionSystem.ShopOffers.Length; i++)
        {
            if (MetaProgressionSystem.ShopOffers[i].Section == ShopOfferSection.Other)
            {
                supplies.Add(MetaProgressionSystem.ShopOffers[i]);
            }
        }

        GameObject rowObj = new GameObject("SuppliesRow");
        rowObj.transform.SetParent(parent, false);
        RectTransform rowRt = rowObj.AddComponent<RectTransform>();
        rowRt.anchorMin = new Vector2(0f, 1f);
        rowRt.anchorMax = new Vector2(1f, 1f);
        rowRt.pivot = new Vector2(0.5f, 1f);
        rowRt.sizeDelta = new Vector2(-112f, 316f);
        rowRt.anchoredPosition = new Vector2(0f, -1042f);

        HorizontalLayoutGroup hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 24f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        for (int i = 0; i < supplies.Count; i++)
        {
            ShopOfferDefinition offer = supplies[i];
            RectTransform cardRt = MetaUIHelper.CreateFramedCard(
                rowRt,
                $"SupplyCard_{i}",
                MetaUIHelper.CardBgDark,
                MetaUIHelper.CardBorderGold,
                10f,
                "panel_equip_detail");
            cardRt.sizeDelta = new Vector2(306f, 316f);

            Transform fill = cardRt.Find("Fill");
            if (fill == null) fill = cardRt;

            TextMeshProUGUI nameTxt = MetaUIHelper.CreateText(fill, "Name", offer.Label, 21f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
            nameTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.80f);
            nameTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            nameTxt.rectTransform.offsetMin = Vector2.zero;
            nameTxt.rectTransform.offsetMax = Vector2.zero;
            nameTxt.enableAutoSizing = true;
            nameTxt.fontSizeMin = 14f;
            nameTxt.fontSizeMax = 21f;

            GameObject icoObj = new GameObject("Icon");
            icoObj.transform.SetParent(fill, false);
            RectTransform icoRt = icoObj.AddComponent<RectTransform>();
            icoRt.anchorMin = new Vector2(0.5f, 0.56f);
            icoRt.anchorMax = new Vector2(0.5f, 0.56f);
            icoRt.pivot = new Vector2(0.5f, 0.5f);
            icoRt.sizeDelta = new Vector2(100f, 100f);
            UnityEngine.UI.Image icoImg = icoObj.AddComponent<UnityEngine.UI.Image>();
            Sprite icoSp = MetaUIHelper.GetShopOfferIconSprite(offer);
            if (icoSp != null) icoImg.sprite = icoSp;
            icoImg.preserveAspect = true;
            icoImg.raycastTarget = false;

            TextMeshProUGUI amtTxt = MetaUIHelper.CreateText(fill, "Amt", offer.AmountLabel, 20f, MetaUIHelper.TextCyan, TextAlignmentOptions.Center, FontStyles.Bold);
            amtTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.26f);
            amtTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.38f);
            amtTxt.rectTransform.offsetMin = Vector2.zero;
            amtTxt.rectTransform.offsetMax = Vector2.zero;

            UnityEngine.UI.Button buyBtn = MetaUIHelper.CreateButton(fill, "BuyBtn", "", 20f, MetaUIHelper.BtnBlueAction, out TextMeshProUGUI dummyLbl, out UnityEngine.UI.Image buyBg, "btn_navy");
            if (dummyLbl != null) dummyLbl.gameObject.SetActive(false);
            RectTransform bRt = buyBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.10f, 0.05f);
            bRt.anchorMax = new Vector2(0.90f, 0.24f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;

            GameObject prObj = new GameObject("PriceRow");
            prObj.transform.SetParent(buyBtn.transform, false);
            RectTransform prRt = prObj.AddComponent<RectTransform>();
            prRt.anchorMin = Vector2.zero;
            prRt.anchorMax = Vector2.one;
            prRt.offsetMin = Vector2.zero;
            prRt.offsetMax = Vector2.zero;
            HorizontalLayoutGroup phlg = prObj.AddComponent<HorizontalLayoutGroup>();
            phlg.spacing = 8f;
            phlg.childAlignment = TextAnchor.MiddleCenter;
            phlg.childControlWidth = true;
            phlg.childControlHeight = false;
            phlg.childForceExpandWidth = false;
            phlg.childForceExpandHeight = false;

            GameObject cObj = new GameObject("CurIcon");
            cObj.transform.SetParent(prRt, false);
            cObj.AddComponent<RectTransform>().sizeDelta = new Vector2(28f, 28f);
            LayoutElement cLe = cObj.AddComponent<LayoutElement>();
            cLe.minWidth = 28f;
            cLe.preferredWidth = 28f;
            cLe.preferredHeight = 28f;
            UnityEngine.UI.Image cImg = cObj.AddComponent<UnityEngine.UI.Image>();
            Sprite cSp = MetaUIHelper.GetSkinSprite(offer.UsesDiamond ? "shop_diamond" : "shop_gold");
            if (cSp != null) cImg.sprite = cSp;
            cImg.preserveAspect = true;
            cImg.raycastTarget = false;

            TextMeshProUGUI pTxt = MetaUIHelper.CreateText(prRt, "Price", offer.Price.ToString(), 22f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            pTxt.rectTransform.sizeDelta = new Vector2(0f, 34f);
            pTxt.enableWordWrapping = false;

            ShopOfferDefinition captured = offer;
            RectTransform capturedCard = cardRt;
            buyBtn.onClick.AddListener(() => OnBuyClicked(captured, capturedCard));

            supplyBindings.Add(new SupplyCardBinding
            {
                Offer = offer,
                BuyButton = buyBtn,
                BuyBg = buyBg,
                CardRoot = cardRt
            });
        }
    }

    private void BuildRatesPopup()
    {
        Transform existing = transform.Find("ShopRatesOverlay");
        if (existing != null) Destroy(existing.gameObject);

        ratesOverlay = new GameObject("ShopRatesOverlay");
        ratesOverlay.transform.SetParent(transform, false);
        RectTransform ovRt = ratesOverlay.AddComponent<RectTransform>();
        ovRt.anchorMin = Vector2.zero;
        ovRt.anchorMax = Vector2.one;
        ovRt.offsetMin = Vector2.zero;
        ovRt.offsetMax = Vector2.zero;

        UnityEngine.UI.Image scrim = ratesOverlay.AddComponent<UnityEngine.UI.Image>();
        scrim.sprite = MetaUIHelper.GetWhiteSprite();
        scrim.color = new Color(0.02f, 0.03f, 0.07f, 0.76f);
        scrim.raycastTarget = true;

        UnityEngine.UI.Button scrimBtn = ratesOverlay.AddComponent<UnityEngine.UI.Button>();
        scrimBtn.transition = Selectable.Transition.None;
        scrimBtn.onClick.AddListener(() => CloseRatesPopup(playSound: true));

        ratesCardRect = MetaUIHelper.CreateFramedCard(
            ratesOverlay.transform,
            "RatesCard",
            MetaUIHelper.CardBgDark,
            MetaUIHelper.CardBorderGold,
            14f,
            "panel_equip_detail");
        ratesCardRect.anchorMin = new Vector2(0.5f, 0.5f);
        ratesCardRect.anchorMax = new Vector2(0.5f, 0.5f);
        ratesCardRect.pivot = new Vector2(0.5f, 0.5f);
        ratesCardRect.sizeDelta = new Vector2(740f, 470f);
        ratesCardRect.anchoredPosition = new Vector2(0f, 20f);

        UnityEngine.UI.Image cardImg = ratesCardRect.GetComponent<UnityEngine.UI.Image>();
        if (cardImg != null) cardImg.raycastTarget = true;

        Transform fill = ratesCardRect.Find("Fill");
        if (fill != null)
        {
            UnityEngine.UI.Image fi = fill.GetComponent<UnityEngine.UI.Image>();
            if (fi != null) fi.raycastTarget = true;
        }

        UnityEngine.UI.Button closeBtn = MetaUIHelper.CreateButton(fill ?? ratesCardRect, "CloseRatesBtn", "X", 24f, MetaUIHelper.BtnCrimsonAction, out _, out _, "btn_crimson");
        RectTransform cRt = closeBtn.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(1f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(1f, 1f);
        cRt.sizeDelta = new Vector2(54f, 54f);
        cRt.anchoredPosition = new Vector2(-14f, -14f);
        closeBtn.onClick.AddListener(() => CloseRatesPopup(playSound: true));

        TextMeshProUGUI hdr = MetaUIHelper.CreateText(fill, "Hdr", "CHEST DROP RATES", 30f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        hdr.rectTransform.anchorMin = new Vector2(0.08f, 0.80f);
        hdr.rectTransform.anchorMax = new Vector2(0.92f, 0.95f);
        hdr.rectTransform.offsetMin = Vector2.zero;
        hdr.rectTransform.offsetMax = Vector2.zero;

        string ratesBody =
            "<color=#FAD15C><b>IRON CHEST</b></color>  <color=#94A3B8>(Gold)</color>\n" +
            "  •  <color=#CBD5E1>Common:</color> <b>78%</b>   ·   <color=#60A5FA>Rare:</color> <b>20%</b>   ·   <color=#C084FC>Epic:</color> <b>2%</b>\n" +
            "  •  <color=#94A3B8>0% S-Tier (Farmable gear pool)</color>\n\n" +
            "<color=#FB923C><b>DRAGON CHEST</b></color>  <color=#94A3B8>(Diamond)</color>\n" +
            "  •  <color=#60A5FA>Rare:</color> <b>55%</b>   ·   <color=#C084FC>Epic:</color> <b>33%</b>   ·   <color=#FB923C>S-Tier:</color> <b>12%</b>\n" +
            "  •  <color=#FDE047>Guaranteed S-Tier every 10 rolls (Pity 10)</color>";

        TextMeshProUGUI bodyTxt = MetaUIHelper.CreateText(fill, "Body", ratesBody, 21f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        bodyTxt.rectTransform.anchorMin = new Vector2(0.07f, 0.08f);
        bodyTxt.rectTransform.anchorMax = new Vector2(0.93f, 0.76f);
        bodyTxt.rectTransform.offsetMin = Vector2.zero;
        bodyTxt.rectTransform.offsetMax = Vector2.zero;
        bodyTxt.lineSpacing = 12f;
        bodyTxt.enableAutoSizing = true;
        bodyTxt.fontSizeMin = 14f;
        bodyTxt.fontSizeMax = 21f;

        ratesOverlay.SetActive(false);
        isRatesOpen = false;
    }

    private void OpenRatesPopup()
    {
        if (ratesOverlay == null || isOpeningChest) return;
        AudioManager.Instance?.PlaySoundButtonClick();
        isRatesOpen = true;
        ratesOverlay.SetActive(true);
        ratesOverlay.transform.SetAsLastSibling();
        if (ratesCardRect != null)
        {
            ratesCardRect.DOKill();
            ratesCardRect.localScale = Vector3.one * 0.88f;
            ratesCardRect.DOScale(Vector3.one, 0.18f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    private void CloseRatesPopup(bool playSound)
    {
        if (playSound && isRatesOpen) AudioManager.Instance?.PlaySoundButtonClick();
        isRatesOpen = false;
        if (ratesCardRect != null) ratesCardRect.DOKill();
        if (ratesOverlay != null) ratesOverlay.SetActive(false);
    }

    private void BuildGachaOverlay()
    {
        Transform existing = transform.Find("GachaRevealOverlay");
        if (existing != null) Destroy(existing.gameObject);

        UnityEngine.UI.Image dim = MetaUIHelper.CreatePanel(transform, "GachaRevealOverlay", new Color(0.02f, 0.03f, 0.06f, 0.88f), true);
        dim.rectTransform.anchorMin = Vector2.zero;
        dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.offsetMin = Vector2.zero;
        dim.rectTransform.offsetMax = Vector2.zero;
        gachaOverlay = dim.gameObject;

        // Chạm bất kỳ đâu trong lúc rương đang rung/nổ để Skip nhanh sang kết quả
        UnityEngine.UI.Button skipBtn = gachaOverlay.AddComponent<UnityEngine.UI.Button>();
        skipBtn.transition = Selectable.Transition.None;
        skipBtn.onClick.AddListener(() =>
        {
            if (isOpeningChest) skipRollRequested = true;
        });

        // 1. Sân khấu hoạt ảnh mở rương ở tâm màn hình
        GameObject stageObj = new GameObject("ChestAnimStage");
        stageObj.transform.SetParent(dim.transform, false);
        chestAnimStage = stageObj.AddComponent<RectTransform>();
        chestAnimStage.anchorMin = Vector2.zero;
        chestAnimStage.anchorMax = Vector2.one;
        chestAnimStage.offsetMin = Vector2.zero;
        chestAnimStage.offsetMax = Vector2.zero;

        GameObject rayObj = new GameObject("SunburstRays");
        rayObj.transform.SetParent(chestAnimStage, false);
        chestAnimSunburst = rayObj.AddComponent<RectTransform>();
        chestAnimSunburst.anchorMin = new Vector2(0.5f, 0.54f);
        chestAnimSunburst.anchorMax = new Vector2(0.5f, 0.54f);
        chestAnimSunburst.pivot = new Vector2(0.5f, 0.5f);
        chestAnimSunburst.sizeDelta = new Vector2(640f, 640f);
        chestAnimSunburstImg = rayObj.AddComponent<UnityEngine.UI.Image>();
        chestAnimSunburstImg.sprite = GetOrCreateSunburstSprite();
        chestAnimSunburstImg.color = new Color(1f, 0.84f, 0.36f, 0.75f);
        chestAnimSunburstImg.raycastTarget = false;

        GameObject chestObj = new GameObject("OpeningChestArt");
        chestObj.transform.SetParent(chestAnimStage, false);
        chestAnimImageRt = chestObj.AddComponent<RectTransform>();
        chestAnimImageRt.anchorMin = new Vector2(0.5f, 0.54f);
        chestAnimImageRt.anchorMax = new Vector2(0.5f, 0.54f);
        chestAnimImageRt.pivot = new Vector2(0.5f, 0.5f);
        chestAnimImageRt.sizeDelta = new Vector2(288f, 288f);
        chestAnimImage = chestObj.AddComponent<UnityEngine.UI.Image>();
        chestAnimImage.preserveAspect = true;
        chestAnimImage.raycastTarget = false;

        chestAnimTapHint = MetaUIHelper.CreateText(chestAnimStage, "TapSkipHint", "Tap to skip", 20f, new Color(0.84f, 0.88f, 0.94f, 0.72f), TextAlignmentOptions.Center, FontStyles.Normal);
        chestAnimTapHint.rectTransform.anchorMin = new Vector2(0.2f, 0.22f);
        chestAnimTapHint.rectTransform.anchorMax = new Vector2(0.8f, 0.28f);
        chestAnimTapHint.rectTransform.offsetMin = Vector2.zero;
        chestAnimTapHint.rectTransform.offsetMax = Vector2.zero;

        // 2. Bảng kết quả mở rương (hiện ngay sau pha bùng nổ)
        revealCard = MetaUIHelper.CreateFramedCard(
            dim.transform,
            "RevealCard",
            MetaUIHelper.CardBgPanel,
            MetaUIHelper.CardBorderGold,
            18f,
            "panel_equip_detail");
        revealCard.anchorMin = new Vector2(0.5f, 0.5f);
        revealCard.anchorMax = new Vector2(0.5f, 0.5f);
        revealCard.pivot = new Vector2(0.5f, 0.5f);
        revealCard.sizeDelta = new Vector2(920f, 570f);
        revealCard.anchoredPosition = new Vector2(0f, 20f);

        UnityEngine.UI.Image revCardImg = revealCard.GetComponent<UnityEngine.UI.Image>();
        if (revCardImg != null) revCardImg.raycastTarget = true;

        Transform fill = revealCard.Find("Fill");
        if (fill != null)
        {
            UnityEngine.UI.Image fi = fill.GetComponent<UnityEngine.UI.Image>();
            if (fi != null) fi.raycastTarget = true;
        }

        revealTitleText = MetaUIHelper.CreateText(fill, "Title", "DRAGON CHEST", 34f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        revealTitleText.rectTransform.anchorMin = new Vector2(0.04f, 0.81f);
        revealTitleText.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
        revealTitleText.rectTransform.offsetMin = Vector2.zero;
        revealTitleText.rectTransform.offsetMax = Vector2.zero;
        revealTitleText.enableAutoSizing = true;
        revealTitleText.fontSizeMin = 22f;
        revealTitleText.fontSizeMax = 34f;

        GameObject itemsObj = new GameObject("ItemsRow");
        itemsObj.transform.SetParent(fill, false);
        RectTransform itemsRt = itemsObj.AddComponent<RectTransform>();
        itemsRt.anchorMin = new Vector2(0.03f, 0.29f);
        itemsRt.anchorMax = new Vector2(0.97f, 0.80f);
        itemsRt.offsetMin = Vector2.zero;
        itemsRt.offsetMax = Vector2.zero;

        HorizontalLayoutGroup hlg = itemsObj.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        revealItemsContainer = itemsObj.transform;

        revealFooterText = MetaUIHelper.CreateText(fill, "Footer", "", 21f, MetaUIHelper.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
        revealFooterText.rectTransform.anchorMin = new Vector2(0.04f, 0.20f);
        revealFooterText.rectTransform.anchorMax = new Vector2(0.96f, 0.29f);
        revealFooterText.rectTransform.offsetMin = Vector2.zero;
        revealFooterText.rectTransform.offsetMax = Vector2.zero;
        revealFooterText.enableAutoSizing = true;
        revealFooterText.fontSizeMin = 15f;
        revealFooterText.fontSizeMax = 21f;

        // Hàng 2 nút cuối Popup: CLAIM | ROLL AGAIN
        revealClaimBtn = MetaUIHelper.CreateButton(fill, "ClaimBtn", "CLAIM", 24f, MetaUIHelper.BtnConfirmGreen, out _, out _, "btn_green");
        RectTransform clRt = revealClaimBtn.GetComponent<RectTransform>();
        clRt.anchorMin = new Vector2(0.08f, 0.04f);
        clRt.anchorMax = new Vector2(0.47f, 0.18f);
        clRt.offsetMin = Vector2.zero;
        clRt.offsetMax = Vector2.zero;
        revealClaimBtn.onClick.AddListener(() =>
        {
            AudioManager.Instance?.PlaySoundButtonClick();
            StopChestSequenceImmediate();
        });

        revealRollAgainBtn = MetaUIHelper.CreateButton(fill, "RollAgainBtn", "", 22f, MetaUIHelper.BtnGoldAction, out TextMeshProUGUI dummyRollLbl, out revealRollAgainBg, "btn_gold");
        if (dummyRollLbl != null) dummyRollLbl.gameObject.SetActive(false);
        RectTransform raRt = revealRollAgainBtn.GetComponent<RectTransform>();
        raRt.anchorMin = new Vector2(0.53f, 0.04f);
        raRt.anchorMax = new Vector2(0.92f, 0.18f);
        raRt.offsetMin = Vector2.zero;
        raRt.offsetMax = Vector2.zero;

        GameObject raRow = new GameObject("RollAgainRow");
        raRow.transform.SetParent(revealRollAgainBtn.transform, false);
        RectTransform raRowRt = raRow.AddComponent<RectTransform>();
        raRowRt.anchorMin = Vector2.zero;
        raRowRt.anchorMax = Vector2.one;
        raRowRt.offsetMin = Vector2.zero;
        raRowRt.offsetMax = Vector2.zero;
        HorizontalLayoutGroup raHlg = raRow.AddComponent<HorizontalLayoutGroup>();
        raHlg.spacing = 8f;
        raHlg.childAlignment = TextAnchor.MiddleCenter;
        raHlg.childControlWidth = true;
        raHlg.childControlHeight = false;
        raHlg.childForceExpandWidth = false;
        raHlg.childForceExpandHeight = false;

        GameObject raIcoObj = new GameObject("CurIcon");
        raIcoObj.transform.SetParent(raRowRt, false);
        raIcoObj.AddComponent<RectTransform>().sizeDelta = new Vector2(28f, 28f);
        LayoutElement raLe = raIcoObj.AddComponent<LayoutElement>();
        raLe.minWidth = 28f;
        raLe.preferredWidth = 28f;
        raLe.preferredHeight = 28f;
        revealRollAgainCurrencyIcon = raIcoObj.AddComponent<UnityEngine.UI.Image>();
        revealRollAgainCurrencyIcon.preserveAspect = true;
        revealRollAgainCurrencyIcon.raycastTarget = false;

        revealRollAgainLabel = MetaUIHelper.CreateText(raRowRt, "RollAgainTxt", "x5 AGAIN (45)", 20f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        revealRollAgainLabel.rectTransform.sizeDelta = new Vector2(0f, 38f);
        revealRollAgainLabel.enableWordWrapping = false;

        revealRollAgainBtn.onClick.AddListener(() =>
        {
            if (hasLastChestOffer && !isOpeningChest)
            {
                OnBuyClicked(lastChestOffer, null);
            }
        });

        // 3. Lớp hạt nổ UI + lớp Flash toàn màn hình nằm trên cùng
        GameObject burstObj = new GameObject("BurstParticlesLayer");
        burstObj.transform.SetParent(dim.transform, false);
        burstParticlesLayer = burstObj.AddComponent<RectTransform>();
        burstParticlesLayer.anchorMin = Vector2.zero;
        burstParticlesLayer.anchorMax = Vector2.one;
        burstParticlesLayer.offsetMin = Vector2.zero;
        burstParticlesLayer.offsetMax = Vector2.zero;

        gachaFlashImage = MetaUIHelper.CreatePanel(dim.transform, "ExplosionFlash", new Color(1f, 0.96f, 0.82f, 0f), false);
        gachaFlashImage.rectTransform.anchorMin = Vector2.zero;
        gachaFlashImage.rectTransform.anchorMax = Vector2.one;
        gachaFlashImage.rectTransform.offsetMin = Vector2.zero;
        gachaFlashImage.rectTransform.offsetMax = Vector2.zero;
        gachaFlashImage.raycastTarget = false;

        gachaOverlay.SetActive(false);
    }

    private void OnBuyClicked(ShopOfferDefinition offer, RectTransform cardRoot)
    {
        if (isOpeningChest) return;

        bool ok = MetaProgressionSystem.TryPurchaseShopOffer(offer, out string feedback, out List<int> pulledIds);
        if (!ok)
        {
            AudioManager.Instance?.PlaySoundButtonClick();
            MetaUIHelper.ShowToast(this, transform, ref toastRoutine, feedback, false);
            Refresh();
            return;
        }

        if (cardRoot != null)
        {
            cardRoot.DOKill();
            cardRoot.localScale = Vector3.one;
            cardRoot.DOPunchScale(Vector3.one * 0.04f, 0.18f, 6, 0.6f).SetUpdate(true);
        }

        bool isChest = offer.RewardType == ShopRewardType.GoldChestSingle
            || offer.RewardType == ShopRewardType.GoldChestTriple
            || offer.RewardType == ShopRewardType.GoldChestFive
            || offer.RewardType == ShopRewardType.DiamondChestSingle
            || offer.RewardType == ShopRewardType.DiamondChestFive;

        if (isChest && pulledIds != null && pulledIds.Count > 0)
        {
            lastChestOffer = offer;
            hasLastChestOffer = true;
            if (chestAnimRoutine != null) StopCoroutine(chestAnimRoutine);
            chestAnimRoutine = StartCoroutine(PlayChestOpenSequenceRoutine(offer, pulledIds));
        }
        else
        {
            AudioManager.Instance?.PlayWaveClear();
            MetaUIHelper.ShowToast(this, transform, ref toastRoutine, feedback, true);
        }

        Refresh();
    }

    private IEnumerator PlayChestOpenSequenceRoutine(ShopOfferDefinition offer, List<int> pulledIds)
    {
        isOpeningChest = true;
        skipRollRequested = false;

        bool isDiamondChest = offer.RewardType == ShopRewardType.DiamondChestSingle || offer.RewardType == ShopRewardType.DiamondChestFive;
        ItemRarity bestRarity = ItemRarity.Common;
        for (int i = 0; i < pulledIds.Count; i++)
        {
            ItemRarity r = MetaProgressionSystem.Equipments[pulledIds[i]].Rarity;
            if ((int)r > (int)bestRarity) bestRarity = r;
        }
        bool hitSTier = bestRarity == ItemRarity.Legendary;
        Color burstColor = hitSTier
            ? new Color(1.00f, 0.56f, 0.16f, 1f)
            : (bestRarity == ItemRarity.Epic ? new Color(0.76f, 0.36f, 1.00f, 1f)
            : (bestRarity == ItemRarity.Rare ? new Color(0.32f, 0.76f, 1.00f, 1f) : MetaUIHelper.TextGold));

        ClearBurstParticles();
        gachaOverlay.SetActive(true);
        gachaOverlay.transform.SetAsLastSibling();
        revealCard.gameObject.SetActive(false);
        chestAnimStage.gameObject.SetActive(true);

        Sprite chestSp = MetaUIHelper.GetSkinSprite(isDiamondChest ? "shop_epic_chest" : "shop_iron_chest");
        if (chestAnimImage != null && chestSp != null) chestAnimImage.sprite = chestSp;
        if (chestAnimSunburstImg != null)
        {
            Color rc = burstColor;
            rc.a = 0.25f;
            chestAnimSunburstImg.color = rc;
        }

        // Pha 1: Rương phóng vào tâm + rung tích lực 2 nhịp mạnh dần
        chestAnimImageRt.DOKill();
        chestAnimSunburst.DOKill();
        chestAnimImageRt.localRotation = Quaternion.identity;
        chestAnimImageRt.localScale = Vector3.one * 0.25f;
        chestAnimSunburst.localScale = Vector3.one * 0.35f;

        chestAnimImageRt.DOScale(Vector3.one, 0.20f).SetEase(Ease.OutBack).SetUpdate(true);
        chestAnimSunburst.DOScale(Vector3.one * 0.92f, 0.28f).SetEase(Ease.OutQuad).SetUpdate(true);
        AudioManager.Instance?.PlayTargetSelected();

        yield return WaitUnscaledOrSkip(0.20f);

        if (!skipRollRequested)
        {
            // Nhịp rung 1 + nén lực
            chestAnimImageRt.DOScale(new Vector3(1.16f, 0.84f, 1f), 0.12f).SetEase(Ease.InOutQuad).SetUpdate(true);
            chestAnimImageRt.DOShakeRotation(0.18f, new Vector3(0f, 0f, 14f), 20, 90f, false).SetUpdate(true);
            if (chestAnimSunburstImg != null) chestAnimSunburstImg.DOFade(0.62f, 0.18f).SetUpdate(true);
            AudioManager.Instance?.PlayTargetSelected();
            yield return WaitUnscaledOrSkip(0.18f);
        }

        if (!skipRollRequested)
        {
            // Nhịp rung 2 mạnh hơn + bật căng trước khi nổ tung
            chestAnimImageRt.DOScale(new Vector3(0.86f, 1.24f, 1f), 0.14f).SetEase(Ease.OutQuad).SetUpdate(true);
            chestAnimImageRt.DOShakeRotation(0.18f, new Vector3(0f, 0f, 22f), 28, 90f, false).SetUpdate(true);
            chestAnimSunburst.DOScale(Vector3.one * 1.35f, 0.18f).SetEase(Ease.OutQuad).SetUpdate(true);
            if (chestAnimSunburstImg != null) chestAnimSunburstImg.DOFade(0.95f, 0.16f).SetUpdate(true);
            AudioManager.Instance?.PlayAttackCritSwing();
            yield return WaitUnscaledOrSkip(0.18f);
        }

        // Pha 2: BÙNG NỔ FLASH + 24 HẠT TIA SÁNG
        chestAnimImageRt.DOKill();
        chestAnimSunburst.DOKill();
        chestAnimStage.gameObject.SetActive(false);

        if (hitSTier || bestRarity == ItemRarity.Epic) AudioManager.Instance?.PlaySoundWin();
        else AudioManager.Instance?.PlayWaveClear();

        SpawnUIBurstParticles(burstColor, hitSTier ? 30 : 20);

        if (gachaFlashImage != null)
        {
            gachaFlashImage.DOKill();
            Color fc = Color.Lerp(Color.white, burstColor, 0.28f);
            fc.a = hitSTier ? 0.78f : 0.48f;
            gachaFlashImage.color = fc;
            gachaFlashImage.DOFade(0f, 0.30f).SetEase(Ease.OutQuad).SetUpdate(true);
        }

        // Pha 3: Hiện bảng kết quả và bật nảy từng thẻ đồ tuần tự
        List<RectTransform> itemCards = PopulateRevealCard(offer, pulledIds, isDiamondChest, bestRarity);
        revealCard.gameObject.SetActive(true);
        revealCard.DOKill();
        revealCard.localScale = Vector3.one * 0.84f;
        revealCard.DOScale(Vector3.one, 0.22f).SetEase(Ease.OutBack).SetUpdate(true);

        if (revealClaimBtn != null) revealClaimBtn.interactable = false;
        if (revealRollAgainBtn != null) revealRollAgainBtn.interactable = false;

        if (!skipRollRequested)
        {
            yield return WaitUnscaledOrSkip(0.12f);
        }

        for (int i = 0; i < itemCards.Count; i++)
        {
            RectTransform rt = itemCards[i];
            if (rt == null) continue;
            bool itemIsSTier = MetaProgressionSystem.Equipments[pulledIds[i]].Rarity == ItemRarity.Legendary;

            rt.DOKill();
            if (skipRollRequested)
            {
                rt.localScale = Vector3.one;
            }
            else
            {
                rt.localScale = Vector3.zero;
                rt.DOScale(Vector3.one, itemIsSTier ? 0.26f : 0.18f).SetEase(Ease.OutBack).SetUpdate(true);
                if (itemIsSTier)
                {
                    AudioManager.Instance?.PlaySoundWin();
                    revealCard.DOPunchScale(Vector3.one * 0.03f, 0.22f, 6, 0.6f).SetUpdate(true);
                }
                else
                {
                    AudioManager.Instance?.PlayTargetSelected();
                }
                yield return WaitUnscaledOrSkip(itemIsSTier ? 0.18f : 0.10f);
            }
        }

        if (revealClaimBtn != null) revealClaimBtn.interactable = true;
        RefreshRevealRollAgainButton();
        isOpeningChest = false;
        chestAnimRoutine = null;
    }

    private IEnumerator WaitUnscaledOrSkip(float duration)
    {
        float end = Time.unscaledTime + duration;
        while (Time.unscaledTime < end && !skipRollRequested)
        {
            yield return null;
        }
    }

    private List<RectTransform> PopulateRevealCard(ShopOfferDefinition offer, List<int> pulledIds, bool isDiamondChest, ItemRarity bestRarity)
    {
        List<RectTransform> cards = new List<RectTransform>(pulledIds.Count);
        for (int i = revealItemsContainer.childCount - 1; i >= 0; i--)
        {
            Transform oldChild = revealItemsContainer.GetChild(i);
            oldChild.SetParent(null);
            Destroy(oldChild.gameObject);
        }

        revealTitleText.text = bestRarity == ItemRarity.Legendary
            ? $"<color=#FB923C>S-TIER JACKPOT!</color>"
            : (bestRarity == ItemRarity.Epic ? "<color=#C084FC>EPIC PULL!</color>" : offer.Label.ToUpperInvariant());

        float tileW = pulledIds.Count >= 5 ? 152f : 220f;
        float iconSize = pulledIds.Count >= 5 ? 126f : 148f;

        for (int i = 0; i < pulledIds.Count; i++)
        {
            int itemId = pulledIds[i];
            EquipmentDefinition eq = MetaProgressionSystem.Equipments[itemId];
            bool isSTier = eq.Rarity == ItemRarity.Legendary;

            GameObject itemCol = new GameObject($"Pull_{i}");
            itemCol.transform.SetParent(revealItemsContainer, false);
            RectTransform colRt = itemCol.AddComponent<RectTransform>();
            colRt.sizeDelta = new Vector2(tileW, 256f);
            colRt.localScale = Vector3.zero;
            cards.Add(colRt);

            if (isSTier)
            {
                GameObject glowObj = new GameObject("STierHalo");
                glowObj.transform.SetParent(itemCol.transform, false);
                RectTransform gRt = glowObj.AddComponent<RectTransform>();
                gRt.anchorMin = new Vector2(0.5f, 1f);
                gRt.anchorMax = new Vector2(0.5f, 1f);
                gRt.pivot = new Vector2(0.5f, 0.5f);
                gRt.sizeDelta = new Vector2(iconSize + 64f, iconSize + 64f);
                gRt.anchoredPosition = new Vector2(0f, -(iconSize * 0.5f + 6f));
                UnityEngine.UI.Image gImg = glowObj.AddComponent<UnityEngine.UI.Image>();
                gImg.sprite = GetOrCreateHaloSprite();
                gImg.color = new Color(1.00f, 0.56f, 0.14f, 0.78f);
                gImg.raycastTarget = false;
            }

            GameObject frameObj = new GameObject("Frame");
            frameObj.transform.SetParent(itemCol.transform, false);
            RectTransform frameRt = frameObj.AddComponent<RectTransform>();
            frameRt.anchorMin = new Vector2(0.5f, 1f);
            frameRt.anchorMax = new Vector2(0.5f, 1f);
            frameRt.pivot = new Vector2(0.5f, 1f);
            frameRt.sizeDelta = new Vector2(iconSize, iconSize);
            frameRt.anchoredPosition = new Vector2(0f, -6f);

            UnityEngine.UI.Image frameImg = frameObj.AddComponent<UnityEngine.UI.Image>();
            MetaUIHelper.ApplySlicedSprite(frameImg, MetaUIHelper.GetRaritySlotSpriteName(eq.Rarity, false), MetaProgressionSystem.GetRarityColor(eq.Rarity));
            frameImg.raycastTarget = false;

            GameObject icoObj = new GameObject("Icon");
            icoObj.transform.SetParent(frameObj.transform, false);
            RectTransform icoRt = icoObj.AddComponent<RectTransform>();
            icoRt.anchorMin = new Vector2(0.14f, 0.14f);
            icoRt.anchorMax = new Vector2(0.86f, 0.86f);
            icoRt.offsetMin = Vector2.zero;
            icoRt.offsetMax = Vector2.zero;
            UnityEngine.UI.Image icoImg = icoObj.AddComponent<UnityEngine.UI.Image>();
            icoImg.sprite = MetaUIHelper.GetEquipmentIconSprite(itemId);
            icoImg.preserveAspect = true;
            icoImg.color = Color.white;
            icoImg.raycastTarget = false;

            string hex = MetaProgressionSystem.GetRarityHex(eq.Rarity);
            TextMeshProUGUI nameTxt = MetaUIHelper.CreateText(itemCol.transform, "Name", $"<color={hex}>{eq.Name}</color>", 17f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            nameTxt.rectTransform.anchorMin = new Vector2(0f, 0.14f);
            nameTxt.rectTransform.anchorMax = new Vector2(1f, 0.37f);
            nameTxt.rectTransform.offsetMin = Vector2.zero;
            nameTxt.rectTransform.offsetMax = Vector2.zero;
            nameTxt.enableAutoSizing = true;
            nameTxt.fontSizeMin = 11f;
            nameTxt.fontSizeMax = 17f;

            string tierTxt = eq.IsDiamondGachaExclusive ? "S-TIER" : MetaProgressionSystem.GetRarityDisplayName(eq.Rarity);
            TextMeshProUGUI subTxt = MetaUIHelper.CreateText(itemCol.transform, "Tier", tierTxt, 15f, MetaProgressionSystem.GetRarityColor(eq.Rarity), TextAlignmentOptions.Center, FontStyles.Bold);
            subTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            subTxt.rectTransform.anchorMax = new Vector2(1f, 0.14f);
            subTxt.rectTransform.offsetMin = Vector2.zero;
            subTxt.rectTransform.offsetMax = Vector2.zero;
            subTxt.enableAutoSizing = true;
            subTxt.fontSizeMin = 11f;
            subTxt.fontSizeMax = 15f;
        }

        SecureGameData data = DataManager.Instance?.GameData;
        if (data != null && revealFooterText != null)
        {
            string pityStr = isDiamondChest
                ? $"S-Tier Pity: <color=#FB923C>{data.DiamondChestPity}/{MetaProgressionSystem.DIAMOND_CHEST_PITY_MAX}</color>   •   "
                : "";
            revealFooterText.text = $"{pityStr}Bag: <color=#FAD15C>{data.BagCount}/{SecureGameData.MAX_BAG_CAPACITY}</color>";
        }

        return cards;
    }

    private void RefreshRevealRollAgainButton()
    {
        if (revealRollAgainBtn == null || !hasLastChestOffer) return;

        SecureGameData data = DataManager.Instance?.GameData;
        int needSlots = MetaProgressionSystem.GetOfferRequiredBagSlots(lastChestOffer.RewardType);
        bool hasSpace = data != null && data.FreeBagSlots >= needSlots;
        bool hasMoney = data != null && (lastChestOffer.UsesDiamond ? data.Diamond >= lastChestOffer.Price : data.Gold >= lastChestOffer.Price);
        bool canAgain = hasSpace && hasMoney;

        if (revealRollAgainCurrencyIcon != null)
        {
            Sprite curSp = MetaUIHelper.GetSkinSprite(lastChestOffer.UsesDiamond ? "shop_diamond" : "shop_gold");
            if (curSp != null) revealRollAgainCurrencyIcon.sprite = curSp;
        }
        if (revealRollAgainLabel != null)
        {
            int cnt = lastChestOffer.RewardParam > 1 ? lastChestOffer.RewardParam : 1;
            revealRollAgainLabel.text = $"x{cnt} AGAIN ({lastChestOffer.Price})";
        }
        if (revealRollAgainBg != null)
        {
            MetaUIHelper.SetButtonSkin(
                revealRollAgainBg,
                canAgain ? "btn_gold" : "btn_disabled",
                canAgain ? MetaUIHelper.BtnGoldAction : MetaUIHelper.BtnDisabled);
        }
        revealRollAgainBtn.interactable = true; // giữ bấm được để báo toast nếu hết chỗ túi/thiếu tiền
    }

    private void SpawnUIBurstParticles(Color tint, int count)
    {
        if (burstParticlesLayer == null) return;
        Sprite sparkSp = GetOrCreateSparkSprite();

        for (int i = 0; i < count; i++)
        {
            GameObject pObj = new GameObject($"Spark_{i}");
            pObj.transform.SetParent(burstParticlesLayer, false);
            RectTransform prt = pObj.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.54f);
            prt.anchorMax = new Vector2(0.5f, 0.54f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            float sz = Random.Range(18f, 40f);
            prt.sizeDelta = new Vector2(sz, sz);
            prt.anchoredPosition = Vector2.zero;

            UnityEngine.UI.Image pImg = pObj.AddComponent<UnityEngine.UI.Image>();
            pImg.sprite = sparkSp;
            pImg.color = (i % 3 == 0) ? Color.white : Color.Lerp(tint, Color.white, Random.Range(0f, 0.35f));
            pImg.raycastTarget = false;

            float angle = (Mathf.PI * 2f * i) / count + Random.Range(-0.18f, 0.18f);
            float dist = Random.Range(210f, 490f);
            Vector2 target = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);
            float dur = Random.Range(0.36f, 0.62f);

            prt.DOAnchorPos(target, dur).SetEase(Ease.OutCubic).SetUpdate(true);
            prt.DORotate(new Vector3(0f, 0f, Random.Range(-360f, 360f)), dur, RotateMode.FastBeyond360).SetUpdate(true);
            prt.DOScale(Vector3.zero, dur).SetEase(Ease.InQuad).SetUpdate(true);
            pImg.DOFade(0f, dur).SetEase(Ease.InQuad).SetUpdate(true).OnComplete(() =>
            {
                if (pObj != null) Destroy(pObj);
            });
        }
    }

    private void ClearBurstParticles()
    {
        if (burstParticlesLayer == null) return;
        for (int i = burstParticlesLayer.childCount - 1; i >= 0; i--)
        {
            Transform child = burstParticlesLayer.GetChild(i);
            child.DOKill();
            Destroy(child.gameObject);
        }
    }

    private void StopChestSequenceImmediate()
    {
        if (chestAnimRoutine != null)
        {
            StopCoroutine(chestAnimRoutine);
            chestAnimRoutine = null;
        }
        isOpeningChest = false;
        skipRollRequested = false;
        if (chestAnimImageRt != null) chestAnimImageRt.DOKill();
        if (chestAnimSunburst != null) chestAnimSunburst.DOKill();
        if (revealCard != null) revealCard.DOKill();
        if (gachaFlashImage != null) gachaFlashImage.DOKill();
        ClearBurstParticles();
        if (gachaOverlay != null) gachaOverlay.SetActive(false);
    }

    public void Refresh()
    {
        if (!isBuilt) return;

        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) return;

        if (bagStatusText != null)
        {
            bool full = data.IsBagFull;
            bagStatusText.text = full
                ? $"BAG {data.BagCount}/{SecureGameData.MAX_BAG_CAPACITY} FULL"
                : $"BAG {data.BagCount}/{SecureGameData.MAX_BAG_CAPACITY}";
            bagStatusText.color = full
                ? new Color(1f, 0.42f, 0.42f, 1f)
                : (data.FreeBagSlots < 5 ? new Color(1f, 0.72f, 0.28f, 1f) : MetaUIHelper.TextGold);
        }

        if (dragonPityFillRt != null && dragonPityLabel != null)
        {
            int pity = Mathf.Clamp(data.DiamondChestPity, 0, MetaProgressionSystem.DIAMOND_CHEST_PITY_MAX);
            float ratio = (float)pity / Mathf.Max(1, MetaProgressionSystem.DIAMOND_CHEST_PITY_MAX);
            dragonPityFillRt.anchorMax = new Vector2(Mathf.Lerp(0.015f, 0.985f, ratio), 0.88f);
            dragonPityLabel.text = pity >= MetaProgressionSystem.DIAMOND_CHEST_PITY_MAX - 1
                ? "S-TIER NEXT ROLL!"
                : $"S-TIER PITY  {pity}/{MetaProgressionSystem.DIAMOND_CHEST_PITY_MAX}";
            dragonPityLabel.color = pity >= MetaProgressionSystem.DIAMOND_CHEST_PITY_MAX - 1
                ? new Color(1f, 0.92f, 0.40f, 1f)
                : Color.white;
        }

        for (int i = 0; i < rollBindings.Count; i++)
        {
            RollButtonBinding rb = rollBindings[i];
            bool canAfford = rb.Offer.UsesDiamond ? data.Diamond >= rb.Offer.Price : data.Gold >= rb.Offer.Price;
            int needSlots = MetaProgressionSystem.GetOfferRequiredBagSlots(rb.Offer.RewardType);
            bool hasSpace = data.FreeBagSlots >= needSlots;
            bool ready = canAfford && hasSpace;
            bool isX5 = rb.Offer.RewardParam >= 5;

            if (rb.Background != null)
            {
                string activeSkin = isX5 ? "btn_gold" : "btn_blue";
                Color activeCol = isX5 ? MetaUIHelper.BtnGoldAction : MetaUIHelper.BtnBlueAction;
                MetaUIHelper.SetButtonSkin(
                    rb.Background,
                    ready ? activeSkin : "btn_disabled",
                    ready ? activeCol : MetaUIHelper.BtnDisabled);
            }
            if (rb.PriceText != null)
            {
                rb.PriceText.color = canAfford ? Color.white : new Color(1f, 0.56f, 0.56f, 1f);
            }
        }

        for (int i = 0; i < supplyBindings.Count; i++)
        {
            SupplyCardBinding sb = supplyBindings[i];
            bool canAfford = sb.Offer.UsesDiamond ? data.Diamond >= sb.Offer.Price : data.Gold >= sb.Offer.Price;
            if (sb.BuyBg != null)
            {
                MetaUIHelper.SetButtonSkin(
                    sb.BuyBg,
                    canAfford ? "btn_navy" : "btn_disabled",
                    canAfford ? new Color(0.14f, 0.20f, 0.34f, 0.96f) : MetaUIHelper.BtnDisabled);
            }
        }

        if (gachaOverlay != null && gachaOverlay.activeInHierarchy && !isOpeningChest)
        {
            RefreshRevealRollAgainButton();
        }
    }

    private static Sprite GetOrCreateHaloSprite()
    {
        if (s_cachedHaloSprite != null) return s_cachedHaloSprite;

        const int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Clamp01(Mathf.Pow(Mathf.Max(0f, 1f - d), 2.1f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        s_cachedHaloSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        s_cachedHaloSprite.name = "ShopProceduralHalo";
        return s_cachedHaloSprite;
    }

    private static Sprite GetOrCreateSunburstSprite()
    {
        if (s_cachedSunburstSprite != null) return s_cachedSunburstSprite;

        const int s = 128;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 1f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                float angle = Mathf.Atan2(dy, dx);
                float rays = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(angle * 12f), 3.2f);
                float radialFade = Mathf.Pow(1f - r, 1.4f);
                float coreGlow = Mathf.Exp(-r * r * 7.5f);
                float a = Mathf.Clamp01(Mathf.Max(coreGlow, rays * radialFade * 0.92f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        s_cachedSunburstSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        s_cachedSunburstSprite.name = "ShopProceduralSunburst";
        return s_cachedSunburstSprite;
    }

    private static Sprite GetOrCreateSparkSprite()
    {
        if (s_cachedSparkSprite != null) return s_cachedSparkSprite;

        const int s = 24;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = Mathf.Abs(x - c) / c;
                float dy = Mathf.Abs(y - c) / c;
                // Hình sao 4 cánh sắc nét cho hạt nổ Gacha
                float star = Mathf.Pow(dx, 0.65f) + Mathf.Pow(dy, 0.65f);
                float a = Mathf.Clamp01(1f - star);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        s_cachedSparkSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        s_cachedSparkSprite.name = "ShopProceduralSpark";
        return s_cachedSparkSprite;
    }
}
