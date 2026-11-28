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
    private TextMeshProUGUI statsRow1Text;
    private TextMeshProUGUI statsRow2Text;

    private RectTransform detailCardRect;
    private UnityEngine.UI.Image detailIconFrame;
    private UnityEngine.UI.Image detailIconImage;
    private TextMeshProUGUI detailNameText;
    private TextMeshProUGUI detailRarityText;
    private TextMeshProUGUI detailStatsText;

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

            int slotIdx = 0;
            if (left != null)
            {
                for (int i = 0; i < left.childCount && slotIdx < 3; i++)
                {
                    int capturedSlot = slotIdx;
                    equippedSlots[slotIdx] = BindSlotVisual(left.GetChild(i), () => OnEquippedSlotClicked(capturedSlot));
                    slotIdx++;
                }
            }
            if (right != null)
            {
                for (int i = 0; i < right.childCount && slotIdx < 6; i++)
                {
                    int capturedSlot = slotIdx;
                    equippedSlots[slotIdx] = BindSlotVisual(right.GetChild(i), () => OnEquippedSlotClicked(capturedSlot));
                    slotIdx++;
                }
            }

            BuildCenterGearDetailCard(equippedRoot);
        }

        Transform statContainer = mainContent.Find("CharacterStat");
        if (statContainer != null)
        {
            BuildCleanCharacterStatPanel(statContainer);
        }

        Transform itemStorage = mainContent.Find("ItemStorage");
        if (itemStorage != null)
        {
            BuildBagCapacityBadge(itemStorage);
            Transform listItem = itemStorage.Find("ListItem");
            if (listItem != null)
            {
                storageSlots.Clear();
                for (int i = 0; i < listItem.childCount; i++)
                {
                    int storageIdx = i;
                    storageSlots.Add(BindSlotVisual(listItem.GetChild(i), () => OnStorageSlotClicked(storageIdx)));
                }
            }
        }
    }

    private void BuildBagCapacityBadge(Transform itemStorage)
    {
        Transform existing = itemStorage.Find("BagCapacityBadge");
        if (existing != null) Destroy(existing.gameObject);

        UnityEngine.UI.Image bg = MetaUIHelper.CreatePanel(itemStorage, "BagCapacityBadge", new Color(0.08f, 0.10f, 0.16f, 0.92f), false);
        MetaUIHelper.ApplySlicedSprite(bg, "btn_navy", new Color(0.08f, 0.10f, 0.16f, 0.92f));
        RectTransform rt = bg.rectTransform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(168f, 40f);
        rt.anchoredPosition = new Vector2(-34f, -4f);

        bagCountText = MetaUIHelper.CreateText(bg.transform, "BagCountTxt", "BAG 0/24", 19f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        bagCountText.enableAutoSizing = true;
        bagCountText.fontSizeMin = 13f;
        bagCountText.fontSizeMax = 19f;
    }

    private SlotVisual BindSlotVisual(Transform root, UnityEngine.Events.UnityAction onClick)
    {
        UnityEngine.UI.Image bg = root.Find("Background")?.GetComponent<UnityEngine.UI.Image>();
        UnityEngine.UI.Image icon = root.Find("IconItem")?.GetComponent<UnityEngine.UI.Image>();

        if (icon != null)
        {
            icon.preserveAspect = true;
            RectTransform iconRt = icon.rectTransform;
            iconRt.anchorMin = new Vector2(0.14f, 0.28f);
            iconRt.anchorMax = new Vector2(0.86f, 0.88f);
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

    private void BuildCenterGearDetailCard(Transform equippedRoot)
    {
        Transform existing = equippedRoot.Find("CenterGearDetail");
        if (existing != null) Destroy(existing.gameObject);

        detailCardRect = MetaUIHelper.CreateFramedCard(
            equippedRoot,
            "CenterGearDetail",
            MetaUIHelper.CardBgDark,
            MetaUIHelper.CardBorderGold,
            14f,
            "panel_equip_detail");
        detailCardRect.anchorMin = new Vector2(0f, 0.03f);
        detailCardRect.anchorMax = new Vector2(1f, 0.97f);
        detailCardRect.offsetMin = new Vector2(210f, 0f);
        detailCardRect.offsetMax = new Vector2(-210f, 0f);

        Transform fill = detailCardRect.Find("Fill");

        // Preview Icon nhỏ gọn phía trên cùng (76x76)
        GameObject iconFrameObj = new GameObject("SelectedIconFrame");
        iconFrameObj.transform.SetParent(fill, false);
        RectTransform iconFrameRt = iconFrameObj.AddComponent<RectTransform>();
        iconFrameRt.anchorMin = new Vector2(0.5f, 0.84f);
        iconFrameRt.anchorMax = new Vector2(0.5f, 0.84f);
        iconFrameRt.pivot = new Vector2(0.5f, 0.5f);
        iconFrameRt.sizeDelta = new Vector2(76f, 76f);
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

        detailNameText = MetaUIHelper.CreateText(fill, "ItemName", "Iron Sword", 25f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        detailNameText.rectTransform.anchorMin = new Vector2(0f, 0.61f);
        detailNameText.rectTransform.anchorMax = new Vector2(1f, 0.72f);
        detailNameText.rectTransform.offsetMin = new Vector2(10f, 0f);
        detailNameText.rectTransform.offsetMax = new Vector2(-10f, 0f);
        detailNameText.enableAutoSizing = true;
        detailNameText.fontSizeMin = 15f;
        detailNameText.fontSizeMax = 25f;

        detailRarityText = MetaUIHelper.CreateText(fill, "ItemMeta", "Weapon • Common • Lv.1/5", 18f, MetaUIHelper.TextMuted, TextAlignmentOptions.Center, FontStyles.Normal);
        detailRarityText.rectTransform.anchorMin = new Vector2(0f, 0.52f);
        detailRarityText.rectTransform.anchorMax = new Vector2(1f, 0.61f);
        detailRarityText.rectTransform.offsetMin = new Vector2(10f, 0f);
        detailRarityText.rectTransform.offsetMax = new Vector2(-10f, 0f);
        detailRarityText.enableAutoSizing = true;
        detailRarityText.fontSizeMin = 12f;
        detailRarityText.fontSizeMax = 18f;

        detailStatsText = MetaUIHelper.CreateText(fill, "ItemStats", "+3 DMG | +2% Crit", 20f, MetaUIHelper.TextCyan, TextAlignmentOptions.Center, FontStyles.Bold);
        detailStatsText.rectTransform.anchorMin = new Vector2(0f, 0.37f);
        detailStatsText.rectTransform.anchorMax = new Vector2(1f, 0.51f);
        detailStatsText.rectTransform.offsetMin = new Vector2(10f, 0f);
        detailStatsText.rectTransform.offsetMax = new Vector2(-10f, 0f);
        detailStatsText.enableAutoSizing = true;
        detailStatsText.fontSizeMin = 13f;
        detailStatsText.fontSizeMax = 20f;

        // Hàng nút 1: EQUIP | UPGRADE
        equipToggleBtn = MetaUIHelper.CreateButton(fill, "EquipBtn", "EQUIP", 19f, MetaUIHelper.BtnConfirmGreen, out equipToggleLabel, out equipToggleBg, "btn_green");
        RectTransform eqRt = equipToggleBtn.GetComponent<RectTransform>();
        eqRt.anchorMin = new Vector2(0.03f, 0.20f);
        eqRt.anchorMax = new Vector2(0.485f, 0.35f);
        eqRt.offsetMin = Vector2.zero;
        eqRt.offsetMax = Vector2.zero;
        equipToggleBtn.onClick.AddListener(OnEquipButtonClicked);

        upgradeGearBtn = MetaUIHelper.CreateButton(fill, "UpgradeBtn", "UP 45G", 19f, MetaUIHelper.BtnGoldAction, out upgradeGearLabel, out upgradeGearBg, "btn_gold");
        RectTransform upRt = upgradeGearBtn.GetComponent<RectTransform>();
        upRt.anchorMin = new Vector2(0.515f, 0.20f);
        upRt.anchorMax = new Vector2(0.97f, 0.35f);
        upRt.offsetMin = Vector2.zero;
        upRt.offsetMax = Vector2.zero;
        upgradeGearBtn.onClick.AddListener(OnUpgradeButtonClicked);

        // Hàng nút 2: FUSE 3->1 (có tỉ lệ xịt) | SELL (+Gold)
        fuseGearBtn = MetaUIHelper.CreateButton(fill, "FuseBtn", "FUSE 70%", 18f, MetaUIHelper.BtnBlueAction, out fuseGearLabel, out fuseGearBg, "btn_blue");
        RectTransform fuseRt = fuseGearBtn.GetComponent<RectTransform>();
        fuseRt.anchorMin = new Vector2(0.03f, 0.03f);
        fuseRt.anchorMax = new Vector2(0.56f, 0.18f);
        fuseRt.offsetMin = Vector2.zero;
        fuseRt.offsetMax = Vector2.zero;
        fuseGearBtn.onClick.AddListener(OnFuseButtonClicked);

        sellGearBtn = MetaUIHelper.CreateButton(fill, "SellBtn", "SELL +20G", 18f, MetaUIHelper.BtnCrimsonAction, out sellGearLabel, out sellGearBg, "btn_crimson");
        RectTransform sellRt = sellGearBtn.GetComponent<RectTransform>();
        sellRt.anchorMin = new Vector2(0.59f, 0.03f);
        sellRt.anchorMax = new Vector2(0.97f, 0.18f);
        sellRt.offsetMin = Vector2.zero;
        sellRt.offsetMax = Vector2.zero;
        sellGearBtn.onClick.AddListener(OnSellButtonClicked);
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
        rt.offsetMin = new Vector2(36f, 20f);
        rt.offsetMax = new Vector2(-36f, -20f);

        statsRow1Text = MetaUIHelper.CreateText(panel.transform, "StatsRow1", "", 27f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        statsRow1Text.rectTransform.anchorMin = new Vector2(0f, 0.52f);
        statsRow1Text.rectTransform.anchorMax = new Vector2(1f, 1f);
        statsRow1Text.enableAutoSizing = true;
        statsRow1Text.fontSizeMin = 17f;
        statsRow1Text.fontSizeMax = 27f;

        statsRow2Text = MetaUIHelper.CreateText(panel.transform, "StatsRow2", "", 23f, MetaUIHelper.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
        statsRow2Text.rectTransform.anchorMin = new Vector2(0f, 0f);
        statsRow2Text.rectTransform.anchorMax = new Vector2(1f, 0.48f);
        statsRow2Text.enableAutoSizing = true;
        statsRow2Text.fontSizeMin = 15f;
        statsRow2Text.fontSizeMax = 23f;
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
            Refresh();
        }
    }

    private void OnStorageSlotClicked(int storageIdx)
    {
        if (storageIdx < 0 || storageIdx >= sortedBagCache.Count) return;

        AudioManager.Instance?.PlaySoundButtonClick();
        selectedInstanceUid = sortedBagCache[storageIdx].uid;
        Refresh();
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

        if (selectedInstanceUid <= 0 || !data.TryGetEquipmentInstance(selectedInstanceUid, out _))
        {
            selectedInstanceUid = sortedBagCache.Count > 0 ? sortedBagCache[0].uid : -1;
        }

        if (bagCountText != null)
        {
            bool full = data.IsBagFull;
            bagCountText.text = full
                ? $"BAG {data.BagCount}/{SecureGameData.MAX_BAG_CAPACITY} FULL"
                : $"BAG {data.BagCount}/{SecureGameData.MAX_BAG_CAPACITY}";
            bagCountText.color = full ? new Color(1f, 0.42f, 0.42f, 1f) : MetaUIHelper.TextGold;
        }

        // 1. 6 ô trang bị đang mặc
        for (int slot = 0; slot < equippedSlots.Length; slot++)
        {
            SlotVisual view = equippedSlots[slot];
            if (view == null) continue;

            int eqUid = data.GetEquippedInstanceUid(slot);
            if (eqUid > 0 && data.TryGetEquipmentInstance(eqUid, out EquipmentInstance inst))
            {
                EquipmentDefinition eq = MetaProgressionSystem.Equipments[inst.itemId];
                bool isSel = (eqUid == selectedInstanceUid);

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

        // 2. 24 ô kho đồ rời (mỗi bản sao chiếm 1 ô độc lập)
        for (int i = 0; i < storageSlots.Count; i++)
        {
            SlotVisual view = storageSlots[i];
            if (i < sortedBagCache.Count)
            {
                EquipmentInstance inst = sortedBagCache[i];
                EquipmentDefinition eq = MetaProgressionSystem.Equipments[inst.itemId];
                bool isEquipped = data.IsInstanceEquipped(inst.uid);
                bool isSelected = (inst.uid == selectedInstanceUid);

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

        // 3. Bảng CharacterStat + Set Bonus
        PlayerTotalStatsPreview total = MetaProgressionSystem.CalculateTotalPlayerStats(MetaUIHelper.GetPlayerBaseStatSO(), data);
        if (statsRow1Text != null)
        {
            string mpPart = total.StartBattleMana > 0f ? $"   MP <color=#60A5FA>+{Mathf.RoundToInt(total.StartBattleMana)}</color>" : "";
            statsRow1Text.text = $"LV.{total.PlayerLevel}   HP <color=#4ADE80>{total.MaxHealth:0.#}</color>   SHD <color=#CBD5E1>{total.Shield:0.#}</color>   DMG <color=#FCA5A5>{total.Damage:0.#}</color>{mpPart}";
        }
        if (statsRow2Text != null)
        {
            int gemPct = Mathf.RoundToInt(total.GemPowerBonusPercent * 100f);
            string setSummary = MetaProgressionSystem.BuildActiveSetBonusSummary(data);
            if (!setSummary.StartsWith("No Set"))
            {
                statsRow2Text.text = setSummary;
            }
            else
            {
                statsRow2Text.text = $"Crit {total.CritRate:0.#}%   CDmg {total.CritDamage:0.#}%   Dodge {total.Dodge:0.#}%   Gem +{gemPct}%";
            }
        }

        // 4. Thẻ chi tiết trang bị đang chọn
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

            // EQUIP / UNEQUIP
            equipToggleBtn.gameObject.SetActive(true);
            equipToggleLabel.text = isEquipped ? "UNEQUIP" : "EQUIP";
            MetaUIHelper.SetButtonSkin(
                equipToggleBg,
                isEquipped ? "btn_crimson" : "btn_green",
                isEquipped ? MetaUIHelper.BtnCrimsonAction : MetaUIHelper.BtnConfirmGreen);

            // UPGRADE
            upgradeGearBtn.gameObject.SetActive(true);
            if (isMax)
            {
                upgradeGearLabel.text = "MAX";
                MetaUIHelper.SetButtonSkin(upgradeGearBg, "btn_disabled", MetaUIHelper.BtnDisabled);
                upgradeGearBtn.interactable = false;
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
