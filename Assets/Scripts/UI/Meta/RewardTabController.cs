using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Quản lý Tab Reward — sử dụng bộ sprite viền vàng ElementRewardUI (khung thẻ dài, huy hiệu tròn,
/// thanh tiến độ xanh lá và nút CLAIM 9-slice đồng bộ với toàn bộ Menu).
/// </summary>
public class RewardTabController : MonoBehaviour
{
    private class MilestoneRowView
    {
        public int Index;
        public RectTransform RowRect;
        public UnityEngine.UI.Image ProgressFill;
        public TextMeshProUGUI ProgressText;
        public UnityEngine.UI.Button ClaimButton;
        public UnityEngine.UI.Image ClaimButtonBg;
        public TextMeshProUGUI ClaimButtonLabel;
    }

    private TextMeshProUGUI headerSummaryText;
    private readonly List<MilestoneRowView> rows = new List<MilestoneRowView>();
    private bool isBuilt = false;
    private Coroutine toastRoutine;

    public void Initialize()
    {
        if (isBuilt)
        {
            Refresh();
            return;
        }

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
        Transform mainContent = transform.Find("MainContent");
        if (mainContent == null) mainContent = transform;

        Transform existing = mainContent.Find("RewardRuntimeBody");
        if (existing != null) Destroy(existing.gameObject);

        GameObject body = new GameObject("RewardRuntimeBody");
        body.transform.SetParent(mainContent, false);
        RectTransform bodyRt = body.AddComponent<RectTransform>();
        bodyRt.anchorMin = Vector2.zero;
        bodyRt.anchorMax = Vector2.one;
        bodyRt.offsetMin = new Vector2(56f, 52f);
        bodyRt.offsetMax = new Vector2(-56f, -142f);

        // 1. Thanh tổng hợp thành tích ở trên cùng (panel_summary_dark)
        RectTransform headerCard = MetaUIHelper.CreateFramedCard(
            body.transform,
            "MilestoneHeader",
            MetaUIHelper.CardBgDark,
            MetaUIHelper.CardBorderGold,
            12f,
            "panel_summary_dark");
        headerCard.anchorMin = new Vector2(0f, 1f);
        headerCard.anchorMax = new Vector2(1f, 1f);
        headerCard.pivot = new Vector2(0.5f, 1f);
        headerCard.sizeDelta = new Vector2(0f, 92f);
        headerCard.anchoredPosition = Vector2.zero;

        headerSummaryText = MetaUIHelper.CreateText(headerCard.Find("Fill"), "SummaryTxt", "", 27f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        headerSummaryText.enableAutoSizing = true;
        headerSummaryText.fontSizeMin = 18f;
        headerSummaryText.fontSizeMax = 27f;

        // 2. ScrollView chứa danh sách 8 Mốc thưởng
        GameObject scrollObj = new GameObject("MilestoneScrollView");
        scrollObj.transform.SetParent(body.transform, false);
        RectTransform scrollRt = scrollObj.AddComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero;
        scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = Vector2.zero;
        scrollRt.offsetMax = new Vector2(0f, -106f);

        ScrollRect scrollRect = scrollObj.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.scrollSensitivity = 35f;

        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollObj.transform, false);
        RectTransform vpRt = viewport.AddComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = Vector2.zero;
        vpRt.offsetMax = Vector2.zero;
        viewport.AddComponent<RectMask2D>();

        UnityEngine.UI.Image vpBg = viewport.AddComponent<UnityEngine.UI.Image>();
        vpBg.sprite = MetaUIHelper.GetWhiteSprite();
        vpBg.color = new Color(0f, 0f, 0f, 0.01f);

        GameObject content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);
        RectTransform contentRt = content.AddComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = Vector2.zero;

        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 20f;
        vlg.padding = new RectOffset(0, 0, 8, 20);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.viewport = vpRt;
        scrollRect.content = contentRt;

        rows.Clear();
        for (int i = 0; i < MetaProgressionSystem.Milestones.Length; i++)
        {
            rows.Add(BuildMilestoneRow(content.transform, MetaProgressionSystem.Milestones[i]));
        }
    }

    private MilestoneRowView BuildMilestoneRow(Transform parent, RewardMilestoneDefinition m)
    {
        RectTransform rowRt = MetaUIHelper.CreateFramedCard(
            parent,
            $"Milestone_{m.Index}",
            MetaUIHelper.CardBgPanel,
            MetaUIHelper.CardBorderGold,
            18f,
            "panel_reward_card");
        LayoutElement le = rowRt.gameObject.AddComponent<LayoutElement>();
        le.minHeight = 166f;
        le.preferredHeight = 166f;

        Transform fill = rowRt.Find("Fill");
        Color tagColor = m.IsEndlessMilestone ? new Color(0.58f, 0.34f, 0.86f, 1f) : new Color(0.92f, 0.64f, 0.16f, 1f);

        // Cột trái: Huy hiệu tròn pixel-art (98x98)
        GameObject iconObj = new GameObject("MilestoneMedallion");
        iconObj.transform.SetParent(fill, false);
        RectTransform iconRt = iconObj.AddComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.sizeDelta = new Vector2(98f, 98f);
        iconRt.anchoredPosition = new Vector2(14f, 0f);

        UnityEngine.UI.Image medalImg = iconObj.AddComponent<UnityEngine.UI.Image>();
        Sprite medalSp = MetaUIHelper.GetRewardIconSprite(m.IsEndlessMilestone);
        if (medalSp != null)
        {
            medalImg.sprite = medalSp;
            medalImg.preserveAspect = true;
            medalImg.color = Color.white;
        }
        else
        {
            medalImg.sprite = MetaUIHelper.GetWhiteSprite();
            medalImg.color = MetaUIHelper.IconSlotBg;
            string badgeTag = m.IsEndlessMilestone ? $"R{m.TargetValue}" : $"{m.TargetValue}*";
            MetaUIHelper.CreateText(iconObj.transform, "IconPlaceholder", badgeTag, 26f, tagColor, TextAlignmentOptions.Center, FontStyles.Bold);
        }
        medalImg.raycastTarget = false;

        // Cột giữa: Tiêu đề + Phần thưởng + Thanh tiến độ xanh
        GameObject infoCol = new GameObject("InfoColumn");
        infoCol.transform.SetParent(fill, false);
        RectTransform infoRt = infoCol.AddComponent<RectTransform>();
        infoRt.anchorMin = Vector2.zero;
        infoRt.anchorMax = Vector2.one;
        infoRt.offsetMin = new Vector2(130f, 12f);
        infoRt.offsetMax = new Vector2(-214f, -12f);

        TextMeshProUGUI titleTxt = MetaUIHelper.CreateText(infoCol.transform, "Title", m.ConditionText, 25f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
        titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.66f);
        titleTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        titleTxt.enableAutoSizing = true;
        titleTxt.fontSizeMin = 17f;
        titleTxt.fontSizeMax = 25f;

        string rewardLine = $"+{m.GoldReward}G   +{m.DiamondReward}D";
        if (m.BonusEquipmentId >= 0 && m.BonusEquipmentId < MetaProgressionSystem.Equipments.Length)
        {
            rewardLine += $"   +{MetaProgressionSystem.Equipments[m.BonusEquipmentId].Name}";
        }
        TextMeshProUGUI rewardTxt = MetaUIHelper.CreateText(infoCol.transform, "RewardLine", rewardLine, 21f, MetaUIHelper.TextGold, TextAlignmentOptions.Left, FontStyles.Bold);
        rewardTxt.rectTransform.anchorMin = new Vector2(0f, 0.34f);
        rewardTxt.rectTransform.anchorMax = new Vector2(1f, 0.64f);
        rewardTxt.enableAutoSizing = true;
        rewardTxt.fontSizeMin = 15f;
        rewardTxt.fontSizeMax = 21f;

        UnityEngine.UI.Image progBg = MetaUIHelper.CreatePanel(infoCol.transform, "ProgBg", MetaUIHelper.IconSlotBg, false);
        MetaUIHelper.ApplySlicedSprite(progBg, "prog_bg", MetaUIHelper.IconSlotBg);
        progBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        progBg.rectTransform.anchorMax = new Vector2(1f, 0.30f);
        progBg.rectTransform.offsetMin = Vector2.zero;
        progBg.rectTransform.offsetMax = Vector2.zero;

        UnityEngine.UI.Image progFill = MetaUIHelper.CreatePanel(progBg.transform, "ProgFill", tagColor, false);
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
        progFill.rectTransform.offsetMin = new Vector2(6f, 5f);
        progFill.rectTransform.offsetMax = new Vector2(-6f, -5f);

        TextMeshProUGUI progTxt = MetaUIHelper.CreateText(progBg.transform, "ProgTxt", "0/3", 17f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);

        // Cột phải: Nút CLAIM khung 9-slice nổi khối
        UnityEngine.UI.Button claimBtn = MetaUIHelper.CreateButton(
            fill,
            "ClaimBtn",
            "0/3",
            23f,
            MetaUIHelper.BtnDisabled,
            out TextMeshProUGUI claimLabel,
            out UnityEngine.UI.Image claimBg,
            "btn_disabled");
        RectTransform btnRt = claimBtn.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(1f, 0.5f);
        btnRt.anchorMax = new Vector2(1f, 0.5f);
        btnRt.pivot = new Vector2(1f, 0.5f);
        btnRt.sizeDelta = new Vector2(180f, 84f);
        btnRt.anchoredPosition = new Vector2(-14f, 0f);

        int capturedIdx = m.Index;
        claimBtn.onClick.AddListener(() => OnClaimClicked(capturedIdx));

        return new MilestoneRowView
        {
            Index = m.Index,
            RowRect = rowRt,
            ProgressFill = progFill,
            ProgressText = progTxt,
            ClaimButton = claimBtn,
            ClaimButtonBg = claimBg,
            ClaimButtonLabel = claimLabel
        };
    }

    private void OnClaimClicked(int index)
    {
        bool ok = MetaProgressionSystem.TryClaimMilestone(index, out string feedback);
        if (ok)
        {
            AudioManager.Instance?.PlaySoundWin();
            if (index >= 0 && index < rows.Count && rows[index].RowRect != null)
            {
                rows[index].RowRect.DOKill();
                rows[index].RowRect.localScale = Vector3.one;
                rows[index].RowRect.DOPunchScale(Vector3.one * 0.03f, 0.20f, 6, 0.6f).SetUpdate(true);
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
        if (data == null) return;

        int totalStars = data.GetTotalStars();
        int bestEndless = data.BestEndlessRound;

        if (headerSummaryText != null)
        {
            headerSummaryText.text = $"<color=#FAD15C>CAMPAIGN STARS: {totalStars} / {MetaProgressionSystem.TOTAL_CAMPAIGN_STARS}</color>     |     <color=#D8B4FE>ENDLESS BEST: R{bestEndless}</color>";
        }

        for (int i = 0; i < rows.Count; i++)
        {
            MilestoneRowView view = rows[i];
            RewardMilestoneDefinition m = MetaProgressionSystem.Milestones[i];
            int current = MetaProgressionSystem.GetMilestoneCurrentProgress(m, data);
            bool claimed = data.IsRewardClaimed(i);
            bool ready = !claimed && current >= m.TargetValue;

            view.ProgressFill.fillAmount = Mathf.Clamp01((float)current / Mathf.Max(1, m.TargetValue));
            view.ProgressText.text = $"{Mathf.Min(current, m.TargetValue)} / {m.TargetValue}";

            if (claimed)
            {
                view.ClaimButtonLabel.text = "CLAIMED";
                MetaUIHelper.SetButtonSkin(view.ClaimButtonBg, "btn_green", MetaUIHelper.BtnConfirmGreen);
                view.ClaimButton.interactable = false;
            }
            else if (ready)
            {
                view.ClaimButtonLabel.text = "CLAIM";
                MetaUIHelper.SetButtonSkin(view.ClaimButtonBg, "btn_gold", MetaUIHelper.BtnGoldAction);
                view.ClaimButton.interactable = true;
            }
            else
            {
                view.ClaimButtonLabel.text = $"{current}/{m.TargetValue}";
                MetaUIHelper.SetButtonSkin(view.ClaimButtonBg, "btn_disabled", MetaUIHelper.BtnDisabled);
                view.ClaimButton.interactable = false;
            }
        }
    }
}
