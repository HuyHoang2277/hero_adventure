using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Quản lý Tab Talent — bố cục tối giản, thoáng sạch với sprite viền vàng đinh tán 9-slice,
/// 1 khung chỉ số tổng gọn gàng và 3 thẻ nhánh Talent rộng rãi (không chồng chữ).
/// </summary>
public class TalentTabController : MonoBehaviour
{
    private class TalentCardView
    {
        public int TalentIndex;
        public RectTransform CardRect;
        public UnityEngine.UI.Image CardFrameImage;
        public TextMeshProUGUI LevelText;
        public UnityEngine.UI.Image ProgressFill;
        public TextMeshProUGUI CurrentBonusText;
        public UnityEngine.UI.Button UpgradeButton;
        public UnityEngine.UI.Image UpgradeButtonBg;
        public TextMeshProUGUI UpgradeButtonLabel;
    }

    private Transform mainContent;
    private TextMeshProUGUI heroSummaryText;
    private TalentCardView[] cards;
    private bool isBuilt = false;
    private Coroutine toastRoutine;

    private static readonly string[] TalentFallbackTags = { "ATK", "DEF", "GEM" };

    public void Initialize()
    {
        if (isBuilt)
        {
            Refresh();
            return;
        }

        mainContent = transform.Find("MainContent");
        if (mainContent == null) mainContent = transform;

        BuildUI();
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

    private void BuildUI()
    {
        Transform existing = mainContent.Find("TalentRuntimeBody");
        if (existing != null) Destroy(existing.gameObject);

        GameObject body = new GameObject("TalentRuntimeBody");
        body.transform.SetParent(mainContent, false);
        RectTransform bodyRt = body.AddComponent<RectTransform>();
        bodyRt.anchorMin = Vector2.zero;
        bodyRt.anchorMax = Vector2.one;
        bodyRt.offsetMin = new Vector2(64f, 64f);
        bodyRt.offsetMax = new Vector2(-64f, -152f);

        VerticalLayoutGroup vlg = body.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 28f;
        vlg.padding = new RectOffset(0, 0, 12, 12);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // 1. Khung tổng quan chỉ số đơn giản 2 dòng sạch sẽ
        RectTransform summaryCard = MetaUIHelper.CreateFramedCard(
            body.transform,
            "HeroSummaryCard",
            MetaUIHelper.CardBgDark,
            MetaUIHelper.CardBorderGold,
            16f,
            "panel_summary_dark");
        LayoutElement summaryLe = summaryCard.gameObject.AddComponent<LayoutElement>();
        summaryLe.minHeight = 132f;
        summaryLe.preferredHeight = 132f;

        Transform summaryFill = summaryCard.Find("Fill");
        heroSummaryText = MetaUIHelper.CreateText(summaryFill, "SummaryText", "", 25f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        heroSummaryText.enableAutoSizing = true;
        heroSummaryText.fontSizeMin = 18f;
        heroSummaryText.fontSizeMax = 25f;
        heroSummaryText.lineSpacing = 12f;
        heroSummaryText.rectTransform.offsetMin = new Vector2(18f, 10f);
        heroSummaryText.rectTransform.offsetMax = new Vector2(-18f, -10f);

        // 2. 3 thẻ nâng cấp nhánh Talent rộng rãi, đơn giản, không chồng chữ
        cards = new TalentCardView[MetaProgressionSystem.Talents.Length];
        for (int i = 0; i < MetaProgressionSystem.Talents.Length; i++)
        {
            cards[i] = BuildTalentCard(body.transform, MetaProgressionSystem.Talents[i]);
        }
    }

    private TalentCardView BuildTalentCard(Transform parent, TalentDefinition def)
    {
        RectTransform cardRt = MetaUIHelper.CreateFramedCard(
            parent,
            $"TalentCard_{def.Index}",
            MetaUIHelper.CardBgPanel,
            MetaUIHelper.CardBorderGold,
            20f,
            "panel_talent_card");
        LayoutElement le = cardRt.gameObject.AddComponent<LayoutElement>();
        le.minHeight = 216f;
        le.preferredHeight = 216f;

        UnityEngine.UI.Image cardFrameImg = cardRt.GetComponent<UnityEngine.UI.Image>();
        Transform fill = cardRt.Find("Fill");

        // Cột trái: Huy hiệu tròn 112x112 nằm gọn hoàn toàn bên trong thẻ 216px
        GameObject iconObj = new GameObject("TalentMedallion");
        iconObj.transform.SetParent(fill, false);
        RectTransform iconRt = iconObj.AddComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.sizeDelta = new Vector2(112f, 112f);
        iconRt.anchoredPosition = new Vector2(16f, 0f);

        UnityEngine.UI.Image medallionImg = iconObj.AddComponent<UnityEngine.UI.Image>();
        Sprite medallionSp = MetaUIHelper.GetTalentIconSprite(def.Index);
        if (medallionSp != null)
        {
            medallionImg.sprite = medallionSp;
            medallionImg.preserveAspect = true;
            medallionImg.color = Color.white;
        }
        else
        {
            medallionImg.sprite = MetaUIHelper.GetWhiteSprite();
            medallionImg.color = MetaUIHelper.IconSlotBg;
            string tag = def.Index < TalentFallbackTags.Length ? TalentFallbackTags[def.Index] : "TAL";
            MetaUIHelper.CreateText(iconObj.transform, "FallbackTag", tag, 28f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        }
        medallionImg.raycastTarget = false;

        // Cột giữa: 3 tầng tách bạch (Tiêu đề + Lv | Thanh tiến độ | Chỉ số hiệu lực)
        GameObject infoCol = new GameObject("InfoColumn");
        infoCol.transform.SetParent(fill, false);
        RectTransform infoRt = infoCol.AddComponent<RectTransform>();
        infoRt.anchorMin = Vector2.zero;
        infoRt.anchorMax = Vector2.one;
        infoRt.offsetMin = new Vector2(146f, 18f);
        infoRt.offsetMax = new Vector2(-224f, -18f);

        TextMeshProUGUI titleTxt = MetaUIHelper.CreateText(infoCol.transform, "Title", def.Title, 30f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
        titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.66f);
        titleTxt.rectTransform.anchorMax = new Vector2(0.72f, 1f);
        titleTxt.enableAutoSizing = true;
        titleTxt.fontSizeMin = 20f;
        titleTxt.fontSizeMax = 30f;

        TextMeshProUGUI levelTxt = MetaUIHelper.CreateText(infoCol.transform, "Level", "Lv.0/10", 24f, MetaUIHelper.TextGold, TextAlignmentOptions.Right, FontStyles.Bold);
        levelTxt.rectTransform.anchorMin = new Vector2(0.72f, 0.66f);
        levelTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        levelTxt.enableAutoSizing = true;
        levelTxt.fontSizeMin = 18f;
        levelTxt.fontSizeMax = 24f;

        // Thanh tiến độ cấp Talent sạch gọn
        UnityEngine.UI.Image progBg = MetaUIHelper.CreatePanel(infoCol.transform, "ProgBg", MetaUIHelper.IconSlotBg, false);
        MetaUIHelper.ApplySlicedSprite(progBg, "prog_bg", MetaUIHelper.IconSlotBg);
        progBg.rectTransform.anchorMin = new Vector2(0f, 0.36f);
        progBg.rectTransform.anchorMax = new Vector2(1f, 0.56f);
        progBg.rectTransform.offsetMin = Vector2.zero;
        progBg.rectTransform.offsetMax = Vector2.zero;

        UnityEngine.UI.Image progFill = MetaUIHelper.CreatePanel(progBg.transform, "ProgFill", def.AccentColor, false);
        Sprite greenFillSp = MetaUIHelper.GetSkinSprite("prog_fill_green");
        if (greenFillSp != null)
        {
            progFill.sprite = greenFillSp;
            progFill.color = Color.white;
        }
        progFill.type = UnityEngine.UI.Image.Type.Filled;
        progFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        progFill.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
        progFill.fillAmount = 0f;
        progFill.rectTransform.anchorMin = Vector2.zero;
        progFill.rectTransform.anchorMax = Vector2.one;
        progFill.rectTransform.offsetMin = new Vector2(6f, 4f);
        progFill.rectTransform.offsetMax = new Vector2(-6f, -4f);

        TextMeshProUGUI bonusTxt = MetaUIHelper.CreateText(infoCol.transform, "CurrentBonus", "", 22f, MetaUIHelper.TextCyan, TextAlignmentOptions.Left, FontStyles.Bold);
        bonusTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
        bonusTxt.rectTransform.anchorMax = new Vector2(1f, 0.30f);
        bonusTxt.enableAutoSizing = true;
        bonusTxt.fontSizeMin = 15f;
        bonusTxt.fontSizeMax = 22f;

        // Cột phải: Nút UPGRADE gọn gàng nằm thoải mái trong thẻ
        UnityEngine.UI.Button btn = MetaUIHelper.CreateButton(
            fill,
            "UpgradeBtn",
            "UPGRADE\n40 G",
            23f,
            MetaUIHelper.BtnGoldAction,
            out TextMeshProUGUI btnLabel,
            out UnityEngine.UI.Image btnBg,
            "btn_gold");

        RectTransform btnRt = btn.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(1f, 0.5f);
        btnRt.anchorMax = new Vector2(1f, 0.5f);
        btnRt.pivot = new Vector2(1f, 0.5f);
        btnRt.sizeDelta = new Vector2(190f, 92f);
        btnRt.anchoredPosition = new Vector2(-16f, 0f);

        int capturedIndex = def.Index;
        btn.onClick.AddListener(() => OnUpgradeClicked(capturedIndex));

        return new TalentCardView
        {
            TalentIndex = def.Index,
            CardRect = cardRt,
            CardFrameImage = cardFrameImg,
            LevelText = levelTxt,
            ProgressFill = progFill,
            CurrentBonusText = bonusTxt,
            UpgradeButton = btn,
            UpgradeButtonBg = btnBg,
            UpgradeButtonLabel = btnLabel
        };
    }

    private void OnUpgradeClicked(int talentIndex)
    {
        bool ok = MetaProgressionSystem.TryUpgradeTalent(talentIndex, out string feedback);
        if (ok)
        {
            AudioManager.Instance?.PlayTargetSelected();
            if (cards != null && talentIndex >= 0 && talentIndex < cards.Length && cards[talentIndex].CardRect != null)
            {
                cards[talentIndex].CardRect.DOKill();
                cards[talentIndex].CardRect.localScale = Vector3.one;
                cards[talentIndex].CardRect.DOPunchScale(Vector3.one * 0.03f, 0.20f, 6, 0.6f).SetUpdate(true);
            }
        }
        else
        {
            AudioManager.Instance?.PlaySoundButtonClick();
        }

        MetaUIHelper.ShowToast(this, transform, ref toastRoutine, feedback, ok);
        Refresh();
    }

    public void Refresh()
    {
        if (!isBuilt) return;

        SecureGameData data = DataManager.Instance?.GameData;
        PlayerTotalStatsPreview stats = MetaProgressionSystem.CalculateTotalPlayerStats(MetaUIHelper.GetPlayerBaseStatSO(), data);

        if (heroSummaryText != null)
        {
            int gemPct = Mathf.RoundToInt(stats.GemPowerBonusPercent * 100f);
            heroSummaryText.text =
                $"<color=#FAD15C>HERO LV.{stats.PlayerLevel}</color>   •   HP <color=#4ADE80>{stats.MaxHealth:0.#}</color>   •   SHD <color=#CBD5E1>{stats.Shield:0.#}</color>   •   DMG <color=#FCA5A5>{stats.Damage:0.#}</color>\n" +
                $"Crit <color=#FDE047>{stats.CritRate:0.#}%</color>   •   Dodge <color=#D8B4FE>{stats.Dodge:0.#}%</color>   •   Gem <color=#7DD3FC>+{gemPct}%</color>";
        }

        if (cards == null || data == null) return;

        for (int i = 0; i < cards.Length; i++)
        {
            TalentCardView view = cards[i];
            TalentDefinition def = MetaProgressionSystem.Talents[i];
            int lv = data.GetTalentLevel(i);
            bool isMax = lv >= def.MaxLevel;
            int cost = MetaProgressionSystem.GetTalentUpgradeCost(i, lv);
            bool canAfford = !isMax && data.Gold >= cost;

            view.LevelText.text = $"Lv.{lv}/{def.MaxLevel}";
            if (view.ProgressFill != null)
            {
                view.ProgressFill.fillAmount = Mathf.Clamp01((float)lv / Mathf.Max(1, def.MaxLevel));
            }

            if (view.CardFrameImage != null)
            {
                MetaUIHelper.ApplySlicedSprite(
                    view.CardFrameImage,
                    isMax ? "panel_talent_card_glow" : "panel_talent_card",
                    MetaUIHelper.CardBorderGold);
            }

            if (i == 0) view.CurrentBonusText.text = $"+{(lv * 1.5f):0.#} DMG, +{(lv * 0.5f):0.#}% Crit   <color=#94A3B8>(+1.5 / +0.5%)</color>";
            else if (i == 1) view.CurrentBonusText.text = $"+{lv * 14} HP, +{lv * 2} SHD   <color=#94A3B8>(+14 / +2)</color>";
            else view.CurrentBonusText.text = $"+{lv * 5}% Gem Power   <color=#94A3B8>(+5% / Lv)</color>";

            if (isMax)
            {
                view.UpgradeButtonLabel.text = "MAX";
                MetaUIHelper.SetButtonSkin(view.UpgradeButtonBg, "btn_green", MetaUIHelper.BtnConfirmGreen);
                view.UpgradeButton.interactable = false;
            }
            else
            {
                view.UpgradeButtonLabel.text = $"UPGRADE\n{cost} G";
                MetaUIHelper.SetButtonSkin(
                    view.UpgradeButtonBg,
                    canAfford ? "btn_gold" : "btn_disabled",
                    canAfford ? MetaUIHelper.BtnGoldAction : MetaUIHelper.BtnDisabled);
                view.UpgradeButton.interactable = true;
            }
        }
    }
}
