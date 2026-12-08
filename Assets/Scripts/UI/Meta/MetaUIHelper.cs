using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Tiện ích dựng UI đồng bộ theo bộ đồ họa pixel-art viền vàng đinh tán của Hero's Adventure
/// (tự động nạp bộ sprite 9-slice & icon từ Resources/UI/MetaSkin kèm fallback màu phẳng an toàn).
/// </summary>
public static class MetaUIHelper
{
    public static readonly Color CardBgDark = new Color(0.10f, 0.12f, 0.18f, 0.94f);
    public static readonly Color CardBgPanel = new Color(0.14f, 0.16f, 0.24f, 0.95f);
    public static readonly Color CardBorderGold = new Color(0.84f, 0.66f, 0.28f, 0.88f);
    public static readonly Color IconSlotBg = new Color(0.08f, 0.10f, 0.15f, 0.95f);

    public static readonly Color BtnConfirmGreen = new Color(0.18f, 0.60f, 0.34f, 1f);
    public static readonly Color BtnGoldAction = new Color(0.84f, 0.56f, 0.14f, 1f);
    public static readonly Color BtnCrimsonAction = new Color(0.72f, 0.20f, 0.20f, 1f);
    public static readonly Color BtnBlueAction = new Color(0.18f, 0.48f, 0.82f, 1f);
    public static readonly Color BtnDisabled = new Color(0.28f, 0.30f, 0.36f, 0.94f);

    public static readonly Color TextMuted = new Color(0.78f, 0.82f, 0.88f, 1f);
    public static readonly Color TextGold = new Color(0.99f, 0.84f, 0.38f, 1f);
    public static readonly Color TextCyan = new Color(0.48f, 0.86f, 1.00f, 1f);

    private static CharacterInfoSO cachedPlayerBaseSO;
    private static readonly Dictionary<string, Sprite> skinCache = new Dictionary<string, Sprite>();

    public static Sprite GetSkinSprite(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return null;

        if (skinCache.TryGetValue(spriteName, out Sprite cached))
        {
            if (cached != null) return cached;
            skinCache.Remove(spriteName);
        }

        Sprite loaded = Resources.Load<Sprite>($"UI/MetaSkin/{spriteName}");
        if (loaded != null)
        {
            skinCache[spriteName] = loaded;
        }
        return loaded;
    }

    public static Sprite GetTalentIconSprite(int talentIndex)
    {
        if (talentIndex == 0) return GetSkinSprite("icon_talent_atk");
        if (talentIndex == 1) return GetSkinSprite("icon_talent_def");
        return GetSkinSprite("icon_talent_gem");
    }

    public static Sprite GetRewardIconSprite(bool isEndless)
    {
        return GetSkinSprite(isEndless ? "icon_reward_endless" : "icon_reward_star");
    }

    public static Sprite GetEquipmentIconSprite(int itemId)
    {
        if (itemId < 0) return null;
        return GetSkinSprite($"eq_{itemId}");
    }

    public static Sprite GetRaritySlotSprite(ItemRarity rarity, bool isSelected)
    {
        if (isSelected) return GetSkinSprite("slot_selected");
        switch (rarity)
        {
            case ItemRarity.Legendary: return GetSkinSprite("slot_legendary");
            case ItemRarity.Epic: return GetSkinSprite("slot_epic");
            case ItemRarity.Rare: return GetSkinSprite("slot_rare");
            default: return GetSkinSprite("slot_common");
        }
    }

    public static string GetRaritySlotSpriteName(ItemRarity rarity, bool isSelected)
    {
        if (isSelected) return "slot_selected";
        switch (rarity)
        {
            case ItemRarity.Legendary: return "slot_legendary";
            case ItemRarity.Epic: return "slot_epic";
            case ItemRarity.Rare: return "slot_rare";
            default: return "slot_common";
        }
    }

    public static Sprite GetShopOfferIconSprite(ShopOfferDefinition offer)
    {
        switch (offer.RewardType)
        {
            case ShopRewardType.GoldChestSingle:
            case ShopRewardType.GoldChestTriple:
            case ShopRewardType.GoldChestFive:
                return GetSkinSprite("shop_iron_chest");
            case ShopRewardType.DiamondChestSingle:
            case ShopRewardType.DiamondChestFive:
                return GetSkinSprite("shop_epic_chest");
            case ShopRewardType.Gold:
                return GetSkinSprite("shop_gold");
            case ShopRewardType.Exp:
                return GetSkinSprite("shop_tome");
            case ShopRewardType.SpecificEquipment:
                return GetEquipmentIconSprite(offer.RewardParam);
            default:
                return GetSkinSprite("shop_iron_chest");
        }
    }

    public static bool ApplySlicedSprite(UnityEngine.UI.Image img, string spriteName, Color fallbackColor)
    {
        if (img == null) return false;

        Sprite sp = GetSkinSprite(spriteName);
        if (sp != null)
        {
            img.sprite = sp;
            img.type = sp.border.sqrMagnitude > 0.1f ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = Color.white;
            img.pixelsPerUnitMultiplier = 1f;
            return true;
        }

        img.sprite = GetWhiteSprite();
        img.type = UnityEngine.UI.Image.Type.Simple;
        img.color = fallbackColor;
        return false;
    }

    public static void SetButtonSkin(UnityEngine.UI.Image bgImage, string spriteName, Color fallbackColor)
    {
        ApplySlicedSprite(bgImage, spriteName, fallbackColor);
    }

    public static TMP_FontAsset GetFont()
    {
        if (GameSceneManager.Instance != null && GameSceneManager.Instance.MenuDefaultFont != null)
        {
            return GameSceneManager.Instance.MenuDefaultFont;
        }
        return TMP_Settings.defaultFontAsset;
    }

    public static Sprite GetWhiteSprite()
    {
        return CharacterWorldHUD.GetRuntimeWhiteSprite();
    }

    public static CharacterInfoSO GetPlayerBaseStatSO()
    {
        if (cachedPlayerBaseSO == null)
        {
            cachedPlayerBaseSO = Resources.Load<CharacterInfoSO>("SO/CharacterInfo/Player1");
        }
        return cachedPlayerBaseSO;
    }

    public static TextMeshProUGUI CreateText(
        Transform parent,
        string name,
        string content,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Left,
        FontStyles style = FontStyles.Bold)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = GetFont();
        if (font != null) tmp.font = font;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static UnityEngine.UI.Image CreatePanel(Transform parent, string name, Color color, bool raycastTarget = false)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<RectTransform>();

        UnityEngine.UI.Image img = obj.AddComponent<UnityEngine.UI.Image>();
        img.sprite = GetWhiteSprite();
        img.color = color;
        img.raycastTarget = raycastTarget;
        return img;
    }

    /// <summary>
    /// Tạo thẻ có khung viền 9-slice từ MetaSkin (nếu truyền skinSpriteName và đã import)
    /// hoặc fallback khung 2 lớp sắc nét để luôn tương thích mọi cấu trúc gọi .Find("Fill").
    /// </summary>
    public static RectTransform CreateFramedCard(
        Transform parent,
        string name,
        Color fillColor,
        Color borderColor,
        float borderThickness = 3f,
        string skinSpriteName = null)
    {
        UnityEngine.UI.Image rootImg = CreatePanel(parent, name, borderColor, false);
        bool hasSkin = !string.IsNullOrEmpty(skinSpriteName) && ApplySlicedSprite(rootImg, skinSpriteName, borderColor);

        if (hasSkin)
        {
            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(rootImg.transform, false);
            RectTransform fillRt = fillObj.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            float inset = Mathf.Max(8f, borderThickness);
            fillRt.offsetMin = new Vector2(inset, inset);
            fillRt.offsetMax = new Vector2(-inset, -inset);
        }
        else
        {
            UnityEngine.UI.Image fillImg = CreatePanel(rootImg.transform, "Fill", fillColor, false);
            RectTransform fillRt = fillImg.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(borderThickness, borderThickness);
            fillRt.offsetMax = new Vector2(-borderThickness, -borderThickness);
        }

        return rootImg.rectTransform;
    }

    public static UnityEngine.UI.Button CreateButton(
        Transform parent,
        string name,
        string label,
        float fontSize,
        Color bgColor,
        out TextMeshProUGUI labelText,
        out UnityEngine.UI.Image bgImage,
        string skinSpriteName = null)
    {
        bgImage = CreatePanel(parent, name, bgColor, true);
        if (!string.IsNullOrEmpty(skinSpriteName))
        {
            ApplySlicedSprite(bgImage, skinSpriteName, bgColor);
        }

        UnityEngine.UI.Button btn = bgImage.gameObject.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = bgImage;

        labelText = CreateText(bgImage.transform, "Label", label, fontSize, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        labelText.enableAutoSizing = true;
        labelText.fontSizeMin = Mathf.Max(15f, fontSize * 0.55f);
        labelText.fontSizeMax = fontSize;
        labelText.rectTransform.offsetMin = new Vector2(12f, 8f);
        labelText.rectTransform.offsetMax = new Vector2(-12f, -8f);

        return btn;
    }

    public static void ShowToast(MonoBehaviour host, Transform toastParent, ref Coroutine activeRoutine, string message, bool isSuccess)
    {
        if (host == null || toastParent == null || string.IsNullOrEmpty(message)) return;

        Transform existing = toastParent.Find("MetaToastBanner");
        CanvasGroup cg;
        UnityEngine.UI.Image bg;
        TextMeshProUGUI txt;

        if (existing != null)
        {
            cg = existing.GetComponent<CanvasGroup>();
            bg = existing.GetComponent<UnityEngine.UI.Image>();
            txt = existing.GetComponentInChildren<TextMeshProUGUI>();
        }
        else
        {
            bg = CreatePanel(toastParent, "MetaToastBanner", CardBgDark, false);
            RectTransform rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(680f, 74f);
            rt.anchoredPosition = new Vector2(0f, -215f);

            cg = bg.gameObject.AddComponent<CanvasGroup>();
            cg.interactable = false;
            cg.blocksRaycasts = false;

            txt = CreateText(bg.transform, "ToastText", "", 26f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 18f;
            txt.fontSizeMax = 26f;
            txt.rectTransform.offsetMin = new Vector2(22f, 8f);
            txt.rectTransform.offsetMax = new Vector2(-22f, -8f);
        }

        if (activeRoutine != null) host.StopCoroutine(activeRoutine);
        activeRoutine = host.StartCoroutine(ToastRoutine(cg, bg, txt, message, isSuccess));
    }

    public static void HideToast(Transform toastParent)
    {
        if (toastParent == null) return;
        Transform existing = toastParent.Find("MetaToastBanner");
        if (existing != null)
        {
            CanvasGroup cg = existing.GetComponent<CanvasGroup>();
            if (cg != null) cg.DOKill();
            existing.DOKill();
            existing.gameObject.SetActive(false);
        }
    }

    private static IEnumerator ToastRoutine(CanvasGroup cg, UnityEngine.UI.Image bg, TextMeshProUGUI txt, string msg, bool success)
    {
        cg.gameObject.SetActive(true);
        cg.transform.SetAsLastSibling();
        cg.DOKill();
        cg.transform.DOKill();

        string skin = success ? "btn_green" : "btn_crimson";
        Color fallback = success ? new Color(0.14f, 0.52f, 0.30f, 0.96f) : new Color(0.70f, 0.20f, 0.18f, 0.96f);
        ApplySlicedSprite(bg, skin, fallback);

        txt.text = msg;
        cg.alpha = 0f;
        cg.transform.localScale = Vector3.one * 0.92f;

        cg.DOFade(1f, 0.16f).SetUpdate(true);
        cg.transform.DOScale(1f, 0.20f).SetEase(Ease.OutBack).SetUpdate(true);

        yield return new WaitForSecondsRealtime(1.25f);

        yield return cg.DOFade(0f, 0.20f).SetUpdate(true).WaitForCompletion();
        cg.gameObject.SetActive(false);
    }
}
