using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Quản lý Tab Shop — đấu nối đúng hierarchy IconItem/Button của prefab ItemShop,
/// hiển thị đúng icon vật phẩm, tên gói, Pity S-Tier, nút tiền Vàng/Kim Cương chuẩn
/// và popup kết quả mở Rương Gacha.
/// </summary>
public class ShopTabController : MonoBehaviour
{
    private class ShopCardBinding
    {
        public ShopOfferDefinition Offer;
        public Transform CardRoot;
        public UnityEngine.UI.Button BuyButton;
        public UnityEngine.UI.Image ItemBorderImage;
        public UnityEngine.UI.Image ItemIconImage;
        public UnityEngine.UI.Image PriceCurrencyIcon;
        public TextMeshProUGUI PriceText;
        public TextMeshProUGUI ItemAmountText;
        public TextMeshProUGUI ItemNameHeader;
    }

    private readonly List<ShopCardBinding> bindings = new List<ShopCardBinding>();
    private bool isBuilt = false;
    private Coroutine toastRoutine;

    private GameObject revealOverlay;
    private RectTransform revealCard;
    private TextMeshProUGUI revealTitleText;
    private TextMeshProUGUI revealFooterText;
    private Transform revealItemsContainer;

    public void Initialize()
    {
        if (isBuilt)
        {
            Refresh();
            return;
        }

        BindExistingShopCards();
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
        if (revealOverlay != null) revealOverlay.SetActive(false);
    }

    private void HandleExternalUpdate(object param)
    {
        if (isBuilt && gameObject.activeInHierarchy) Refresh();
    }

    private void BindExistingShopCards()
    {
        bindings.Clear();

        Transform mainContent = transform.Find("MainContent");
        if (mainContent == null) mainContent = transform;

        Transform coinRoot = mainContent.Find("CoinPurchase");
        Transform diamondRoot = mainContent.Find("DiamondPurchase");
        Transform otherRoot = mainContent.Find("OtherPurchase");

        SetSectionTitle(coinRoot, "GOLD SHOP");
        SetSectionTitle(diamondRoot, "DIAMOND GACHA");
        SetSectionTitle(otherRoot, "SPECIAL GEAR");

        BindSection(coinRoot != null ? coinRoot.Find("ListItem") : null, ShopOfferSection.Coin);
        BindSection(diamondRoot != null ? diamondRoot.Find("ListItem") : null, ShopOfferSection.Diamond);
        BindSection(otherRoot != null ? otherRoot.Find("ListItem") : null, ShopOfferSection.Other);
    }

    private static void SetSectionTitle(Transform sectionRoot, string title)
    {
        if (sectionRoot == null) return;

        TextMeshProUGUI[] texts = sectionRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i].name != "TitleTxt") continue;
            texts[i].text = title;
            texts[i].enableWordWrapping = false;
            texts[i].enableAutoSizing = true;
            texts[i].fontSizeMin = 22f;
            texts[i].fontSizeMax = 38f;
            texts[i].alignment = TextAlignmentOptions.Center;

            RectTransform rt = texts[i].rectTransform;
            rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 360f), rt.sizeDelta.y);
            break;
        }
    }

    private void BindSection(Transform listRoot, ShopOfferSection section)
    {
        if (listRoot == null) return;

        List<ShopOfferDefinition> sectionOffers = new List<ShopOfferDefinition>();
        for (int i = 0; i < MetaProgressionSystem.ShopOffers.Length; i++)
        {
            if (MetaProgressionSystem.ShopOffers[i].Section == section)
            {
                sectionOffers.Add(MetaProgressionSystem.ShopOffers[i]);
            }
        }

        for (int i = 0; i < listRoot.childCount && i < sectionOffers.Count; i++)
        {
            Transform card = listRoot.GetChild(i);
            ShopOfferDefinition offer = sectionOffers[i];

            UnityEngine.UI.Button buyBtn = card.Find("Button")?.GetComponent<UnityEngine.UI.Button>();
            UnityEngine.UI.Image priceCurrencyIcon = card.Find("Button/Icon")?.GetComponent<UnityEngine.UI.Image>();
            TextMeshProUGUI priceTxt = card.Find("Button/Text (TMP)")?.GetComponent<TextMeshProUGUI>();

            // Prefab ItemShop đặt tên node ảnh là "IconItem" (fallback "Icon" để an toàn)
            Transform iconRoot = card.Find("IconItem") ?? card.Find("Icon");
            UnityEngine.UI.Image borderImg = iconRoot != null ? iconRoot.Find("Border")?.GetComponent<UnityEngine.UI.Image>() : null;
            UnityEngine.UI.Image itemIconImg = iconRoot != null ? iconRoot.Find("Icon")?.GetComponent<UnityEngine.UI.Image>() : null;
            TextMeshProUGUI numTxt = iconRoot != null ? iconRoot.Find("NumOfItem")?.GetComponent<TextMeshProUGUI>() : null;

            if (buyBtn == null) continue;

            if (itemIconImg != null)
            {
                RectTransform iconRt = itemIconImg.rectTransform;
                iconRt.anchorMin = new Vector2(0.5f, 0.5f);
                iconRt.anchorMax = new Vector2(0.5f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                iconRt.sizeDelta = new Vector2(82f, 82f);
                iconRt.anchoredPosition = new Vector2(0f, 4f);

                Sprite offerSp = MetaUIHelper.GetShopOfferIconSprite(offer);
                if (offerSp != null)
                {
                    itemIconImg.sprite = offerSp;
                    itemIconImg.preserveAspect = true;
                    itemIconImg.color = Color.white;
                }
            }

            if (numTxt != null)
            {
                RectTransform numRt = numTxt.rectTransform;
                numRt.anchorMin = new Vector2(0f, 0.5f);
                numRt.anchorMax = new Vector2(1f, 0.5f);
                numRt.pivot = new Vector2(0.5f, 0.5f);
                numRt.anchoredPosition = new Vector2(0f, -68f);
                numRt.sizeDelta = new Vector2(-16f, 38f);

                numTxt.enableAutoSizing = true;
                numTxt.fontSizeMin = 13f;
                numTxt.fontSizeMax = 21f;
                numTxt.alignment = TextAlignmentOptions.Center;
                numTxt.enableWordWrapping = false;
            }

            if (priceCurrencyIcon != null)
            {
                priceCurrencyIcon.rectTransform.sizeDelta = new Vector2(34f, 34f);
                priceCurrencyIcon.preserveAspect = true;
            }

            if (priceTxt != null)
            {
                priceTxt.enableAutoSizing = true;
                priceTxt.fontSizeMin = 18f;
                priceTxt.fontSizeMax = 28f;
                priceTxt.alignment = TextAlignmentOptions.Center;
                priceTxt.enableWordWrapping = false;
            }

            TextMeshProUGUI nameHeader = null;
            if (iconRoot != null)
            {
                Transform existingHeader = iconRoot.Find("OfferNameBg");
                if (existingHeader != null)
                {
                    UnityEngine.UI.Image existingImg = existingHeader.GetComponent<UnityEngine.UI.Image>();
                    MetaUIHelper.ApplySlicedSprite(existingImg, "btn_navy", new Color(0.06f, 0.08f, 0.13f, 0.90f));
                    nameHeader = existingHeader.GetComponentInChildren<TextMeshProUGUI>();
                }
                else
                {
                    UnityEngine.UI.Image hdrBg = MetaUIHelper.CreatePanel(iconRoot, "OfferNameBg", new Color(0.06f, 0.08f, 0.13f, 0.90f), false);
                    MetaUIHelper.ApplySlicedSprite(hdrBg, "btn_navy", new Color(0.06f, 0.08f, 0.13f, 0.90f));
                    hdrBg.rectTransform.anchorMin = new Vector2(0.04f, 0.76f);
                    hdrBg.rectTransform.anchorMax = new Vector2(0.96f, 0.97f);
                    hdrBg.rectTransform.offsetMin = Vector2.zero;
                    hdrBg.rectTransform.offsetMax = Vector2.zero;

                    nameHeader = MetaUIHelper.CreateText(hdrBg.transform, "OfferNameTxt", offer.Label, 16f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
                    nameHeader.enableAutoSizing = true;
                    nameHeader.fontSizeMin = 11f;
                    nameHeader.fontSizeMax = 16f;
                    nameHeader.enableWordWrapping = false;
                    nameHeader.rectTransform.offsetMin = new Vector2(6f, 2f);
                    nameHeader.rectTransform.offsetMax = new Vector2(-6f, -2f);
                }
            }

            ShopOfferDefinition capturedOffer = offer;
            Transform capturedCard = card;
            buyBtn.onClick.RemoveAllListeners();
            buyBtn.onClick.AddListener(() => OnBuyClicked(capturedOffer, capturedCard));

            bindings.Add(new ShopCardBinding
            {
                Offer = offer,
                CardRoot = card,
                BuyButton = buyBtn,
                ItemBorderImage = borderImg,
                ItemIconImage = itemIconImg,
                PriceCurrencyIcon = priceCurrencyIcon,
                PriceText = priceTxt,
                ItemAmountText = numTxt,
                ItemNameHeader = nameHeader
            });
        }
    }

    private void OnBuyClicked(ShopOfferDefinition offer, Transform cardRoot)
    {
        bool ok = MetaProgressionSystem.TryPurchaseShopOffer(offer, out string feedback, out List<int> pulledIds);
        if (ok)
        {
            bool isChest = offer.RewardType == ShopRewardType.GoldChestSingle
                || offer.RewardType == ShopRewardType.GoldChestTriple
                || offer.RewardType == ShopRewardType.DiamondChestSingle
                || offer.RewardType == ShopRewardType.DiamondChestFive;

            bool hitSTier = false;
            if (pulledIds != null)
            {
                for (int i = 0; i < pulledIds.Count; i++)
                {
                    if (MetaProgressionSystem.Equipments[pulledIds[i]].Rarity == ItemRarity.Legendary)
                    {
                        hitSTier = true;
                        break;
                    }
                }
            }

            if (hitSTier) AudioManager.Instance?.PlaySoundWin();
            else AudioManager.Instance?.PlayWaveClear();

            if (cardRoot != null)
            {
                cardRoot.DOKill();
                cardRoot.localScale = Vector3.one;
                cardRoot.DOPunchScale(Vector3.one * 0.06f, 0.20f, 6, 0.6f).SetUpdate(true);
            }

            if (isChest && pulledIds != null && pulledIds.Count > 0)
            {
                bool isDiamondChest = offer.RewardType == ShopRewardType.DiamondChestSingle || offer.RewardType == ShopRewardType.DiamondChestFive;
                ShowGachaRevealPopup(offer.Label, pulledIds, isDiamondChest, hitSTier);
            }
            else
            {
                MetaUIHelper.ShowToast(this, transform, ref toastRoutine, feedback, true);
            }
        }
        else
        {
            AudioManager.Instance?.PlaySoundButtonClick();
            MetaUIHelper.ShowToast(this, transform, ref toastRoutine, feedback, false);
        }

        Refresh();
    }

    private void EnsureGachaRevealPopup()
    {
        if (revealOverlay != null) return;

        UnityEngine.UI.Image dim = MetaUIHelper.CreatePanel(transform, "GachaRevealOverlay", new Color(0.02f, 0.03f, 0.06f, 0.84f), true);
        dim.rectTransform.anchorMin = Vector2.zero;
        dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.offsetMin = Vector2.zero;
        dim.rectTransform.offsetMax = Vector2.zero;
        revealOverlay = dim.gameObject;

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
        revealCard.sizeDelta = new Vector2(880f, 520f);
        revealCard.anchoredPosition = Vector2.zero;

        Transform fill = revealCard.Find("Fill");

        revealTitleText = MetaUIHelper.CreateText(fill, "Title", "DRAGON CHEST", 34f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        revealTitleText.rectTransform.anchorMin = new Vector2(0f, 0.80f);
        revealTitleText.rectTransform.anchorMax = new Vector2(1f, 0.96f);
        revealTitleText.enableAutoSizing = true;
        revealTitleText.fontSizeMin = 22f;
        revealTitleText.fontSizeMax = 34f;

        GameObject itemsObj = new GameObject("ItemsRow");
        itemsObj.transform.SetParent(fill, false);
        RectTransform itemsRt = itemsObj.AddComponent<RectTransform>();
        itemsRt.anchorMin = new Vector2(0.03f, 0.30f);
        itemsRt.anchorMax = new Vector2(0.97f, 0.78f);
        itemsRt.offsetMin = Vector2.zero;
        itemsRt.offsetMax = Vector2.zero;

        HorizontalLayoutGroup hlg = itemsObj.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        revealItemsContainer = itemsObj.transform;

        revealFooterText = MetaUIHelper.CreateText(fill, "Footer", "", 22f, MetaUIHelper.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
        revealFooterText.rectTransform.anchorMin = new Vector2(0.04f, 0.19f);
        revealFooterText.rectTransform.anchorMax = new Vector2(0.96f, 0.29f);
        revealFooterText.enableAutoSizing = true;
        revealFooterText.fontSizeMin = 15f;
        revealFooterText.fontSizeMax = 22f;

        UnityEngine.UI.Button okBtn = MetaUIHelper.CreateButton(fill, "OkBtn", "CLAIM", 26f, MetaUIHelper.BtnConfirmGreen, out _, out _, "btn_green");
        RectTransform okRt = okBtn.GetComponent<RectTransform>();
        okRt.anchorMin = new Vector2(0.5f, 0.04f);
        okRt.anchorMax = new Vector2(0.5f, 0.04f);
        okRt.pivot = new Vector2(0.5f, 0f);
        okRt.sizeDelta = new Vector2(240f, 68f);
        okRt.anchoredPosition = Vector2.zero;
        okBtn.onClick.AddListener(() =>
        {
            AudioManager.Instance?.PlaySoundButtonClick();
            revealOverlay.SetActive(false);
        });

        revealOverlay.SetActive(false);
    }

    private void ShowGachaRevealPopup(string chestLabel, List<int> pulledIds, bool isDiamondChest, bool hitSTier)
    {
        EnsureGachaRevealPopup();
        SecureGameData data = DataManager.Instance?.GameData;

        for (int i = revealItemsContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(revealItemsContainer.GetChild(i).gameObject);
        }

        revealTitleText.text = hitSTier
            ? $"<color=#FB923C>S-TIER JACKPOT!</color>  ({chestLabel})"
            : chestLabel.ToUpperInvariant();

        float tileW = pulledIds.Count >= 5 ? 148f : 176f;
        float iconSize = pulledIds.Count >= 5 ? 116f : 132f;

        for (int i = 0; i < pulledIds.Count; i++)
        {
            int itemId = pulledIds[i];
            EquipmentDefinition eq = MetaProgressionSystem.Equipments[itemId];

            GameObject itemCol = new GameObject($"Pull_{i}");
            itemCol.transform.SetParent(revealItemsContainer, false);
            RectTransform colRt = itemCol.AddComponent<RectTransform>();
            colRt.sizeDelta = new Vector2(tileW, 200f);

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
            nameTxt.rectTransform.anchorMax = new Vector2(1f, 0.34f);
            nameTxt.enableAutoSizing = true;
            nameTxt.fontSizeMin = 11f;
            nameTxt.fontSizeMax = 17f;

            string tierTxt = eq.IsDiamondGachaExclusive ? "S-TIER" : MetaProgressionSystem.GetRarityDisplayName(eq.Rarity);
            TextMeshProUGUI subTxt = MetaUIHelper.CreateText(itemCol.transform, "Tier", tierTxt, 15f, MetaProgressionSystem.GetRarityColor(eq.Rarity), TextAlignmentOptions.Center, FontStyles.Bold);
            subTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            subTxt.rectTransform.anchorMax = new Vector2(1f, 0.15f);
            subTxt.enableAutoSizing = true;
            subTxt.fontSizeMin = 11f;
            subTxt.fontSizeMax = 15f;
        }

        if (data != null)
        {
            string pityStr = isDiamondChest
                ? $"S-Tier Pity: <color=#FB923C>{data.DiamondChestPity}/{MetaProgressionSystem.DIAMOND_CHEST_PITY_MAX}</color>   •   "
                : "";
            revealFooterText.text = $"{pityStr}Bag: <color=#FAD15C>{data.BagCount}/{SecureGameData.MAX_BAG_CAPACITY}</color>";
        }

        revealOverlay.SetActive(true);
        revealOverlay.transform.SetAsLastSibling();
        revealCard.DOKill();
        revealCard.localScale = Vector3.one * 0.82f;
        revealCard.DOScale(Vector3.one, 0.24f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    public void Refresh()
    {
        if (!isBuilt) return;

        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) return;

        for (int i = 0; i < bindings.Count; i++)
        {
            ShopCardBinding b = bindings[i];
            ShopOfferDefinition offer = b.Offer;
            bool isDiamondChest = offer.RewardType == ShopRewardType.DiamondChestSingle || offer.RewardType == ShopRewardType.DiamondChestFive;

            if (b.ItemBorderImage != null)
            {
                if (isDiamondChest)
                {
                    b.ItemBorderImage.color = new Color(1.00f, 0.72f, 0.36f, 1f);
                }
                else if (offer.RewardType == ShopRewardType.SpecificEquipment && offer.RewardParam < MetaProgressionSystem.Equipments.Length)
                {
                    ItemRarity rarity = MetaProgressionSystem.Equipments[offer.RewardParam].Rarity;
                    b.ItemBorderImage.color = rarity == ItemRarity.Epic
                        ? new Color(0.92f, 0.68f, 1f, 1f)
                        : (rarity == ItemRarity.Rare ? new Color(0.68f, 0.88f, 1f, 1f) : Color.white);
                }
                else
                {
                    b.ItemBorderImage.color = Color.white;
                }
            }

            if (b.ItemIconImage != null)
            {
                Sprite offerSp = MetaUIHelper.GetShopOfferIconSprite(offer);
                if (offerSp != null)
                {
                    b.ItemIconImage.sprite = offerSp;
                    b.ItemIconImage.preserveAspect = true;
                    b.ItemIconImage.color = Color.white;
                }
            }

            if (b.ItemNameHeader != null)
            {
                b.ItemNameHeader.text = offer.Label;
                b.ItemNameHeader.color = isDiamondChest ? new Color(1f, 0.62f, 0.24f, 1f) : MetaUIHelper.TextGold;
            }

            if (b.ItemAmountText != null)
            {
                if (offer.RewardType == ShopRewardType.DiamondChestSingle)
                {
                    int pity = data.DiamondChestPity;
                    b.ItemAmountText.text = pity >= MetaProgressionSystem.DIAMOND_CHEST_PITY_MAX - 1
                        ? "S-TIER NEXT!"
                        : $"Pity {pity}/{MetaProgressionSystem.DIAMOND_CHEST_PITY_MAX}";
                    b.ItemAmountText.color = new Color(1f, 0.66f, 0.28f, 1f);
                }
                else if (offer.RewardType == ShopRewardType.DiamondChestFive)
                {
                    b.ItemAmountText.text = $"Pity {data.DiamondChestPity}/{MetaProgressionSystem.DIAMOND_CHEST_PITY_MAX}";
                    b.ItemAmountText.color = new Color(1f, 0.66f, 0.28f, 1f);
                }
                else if (offer.RewardType == ShopRewardType.SpecificEquipment)
                {
                    int ownedCount = data.CountInstancesOfItem(offer.RewardParam);
                    b.ItemAmountText.text = ownedCount > 0 ? $"Own x{ownedCount}" : offer.AmountLabel;
                    b.ItemAmountText.color = ownedCount > 0
                        ? MetaUIHelper.TextGold
                        : MetaProgressionSystem.GetRarityColor(MetaProgressionSystem.Equipments[offer.RewardParam].Rarity);
                }
                else
                {
                    b.ItemAmountText.text = offer.AmountLabel;
                    b.ItemAmountText.color = MetaUIHelper.TextCyan;
                }
            }

            if (b.PriceCurrencyIcon != null)
            {
                Sprite currencySp = MetaUIHelper.GetSkinSprite(offer.UsesDiamond ? "shop_diamond" : "shop_gold");
                if (currencySp != null)
                {
                    b.PriceCurrencyIcon.sprite = currencySp;
                    b.PriceCurrencyIcon.preserveAspect = true;
                    b.PriceCurrencyIcon.color = Color.white;
                }
            }

            if (b.PriceText != null)
            {
                b.PriceText.text = offer.Price.ToString();
            }

            if (b.BuyButton != null)
            {
                b.BuyButton.interactable = true;
            }
        }
    }
}
