using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Lop phu hien thi Cot truyen & Hoi thoai RPG cho Hero's Adventure:
/// - Chronicle Card giua man hinh cho Prologue & Epilogue (co anh nen chuong, typewriter, bang tong ket hanh trinh).
/// - Khung thoai day man hinh co chan dung Hero/Boss cho 4 man doi dau Boss L05/L10/L15/L20.
/// - Popup Story Archive cho phep bam xem lai bat ky phan doan nao da mo khoa tu man hinh Map.
/// Tat ca animation/typewriter chay theo unscaled time va luon co nut SKIP chong ket luong.
/// </summary>
public class StoryDialogueOverlay : MonoBehaviour
{
    private static StoryDialogueOverlay instance;

    private Canvas overlayCanvas;
    private GameObject activeRoot;

    // Chronicle Card widgets (Prologue & Epilogue)
    private GameObject chronicleRoot;
    private RectTransform chronicleCardRt;
    private UnityEngine.UI.Image chronicleBackdropImg;
    private TextMeshProUGUI chronicleTitleTxt;
    private TextMeshProUGUI chroniclePageTxt;
    private UnityEngine.UI.Image chroniclePortraitFrame;
    private UnityEngine.UI.Image chroniclePortraitImg;
    private TextMeshProUGUI chronicleSpeakerTxt;
    private TextMeshProUGUI chronicleBodyTxt;
    private GameObject chronicleStatsBox;
    private TextMeshProUGUI chronicleStatsTxt;
    private UnityEngine.UI.Button chronicleNextBtn;
    private TextMeshProUGUI chronicleNextBtnTxt;

    // Boss Dialogue widgets (bottom RPG dialogue box)
    private GameObject dialogueRoot;
    private RectTransform dialogueBoxRt;
    private GameObject leftPortraitWrap;
    private UnityEngine.UI.Image leftPortraitImg;
    private GameObject rightPortraitWrap;
    private UnityEngine.UI.Image rightPortraitImg;
    private UnityEngine.UI.Image speakerPillBg;
    private TextMeshProUGUI dialogueSpeakerTxt;
    private TextMeshProUGUI dialogueBodyTxt;
    private TextMeshProUGUI dialogueTapHintTxt;

    // Shared Skip button
    private UnityEngine.UI.Button skipBtn;

    // Archive Replay popup
    private GameObject archiveRoot;
    private RectTransform archiveCardRt;
    private Transform archiveListContainer;

    private bool isPlayingSequence = false;
    private bool advanceRequested = false;
    private bool skipRequested = false;
    private Coroutine playRoutine;
    private Action pendingOnComplete;
    private Action archiveOnClosed;

    public static bool IsPlaying => instance != null && instance.isPlayingSequence;

    public static StoryDialogueOverlay EnsureInstance()
    {
        if (instance != null) return instance;

        GameObject go = new GameObject("StoryDialogueOverlayCanvas");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<StoryDialogueOverlay>();
        instance.BuildUI();
        return instance;
    }

    public static IEnumerator PlaySequenceRoutine(StoryEventId id, bool markSeen = true)
    {
        StoryDialogueOverlay overlay = EnsureInstance();
        if (!StoryDatabase.TryGetSequence(id, out StorySequenceData seq)) yield break;
        yield return overlay.RunSequenceInternal(seq, markSeen, null);
    }

    public static void PlaySequence(StoryEventId id, Action onCompleted = null, bool markSeen = true)
    {
        StoryDialogueOverlay overlay = EnsureInstance();
        if (!StoryDatabase.TryGetSequence(id, out StorySequenceData seq))
        {
            onCompleted?.Invoke();
            return;
        }

        if (overlay.playRoutine != null)
        {
            overlay.StopCoroutine(overlay.playRoutine);
            overlay.playRoutine = null;
        }
        overlay.playRoutine = overlay.StartCoroutine(overlay.RunSequenceInternal(seq, markSeen, onCompleted));
    }

    public static void ShowArchive(Action onClosed = null)
    {
        StoryDialogueOverlay overlay = EnsureInstance();
        overlay.OpenArchiveInternal(onClosed);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void BuildUI()
    {
        overlayCanvas = gameObject.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 220;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        BuildChronicleUI();
        BuildDialogueUI();
        BuildSkipButton();
        BuildArchiveUI();

        HideAllImmediate();
    }

    private void BuildChronicleUI()
    {
        UnityEngine.UI.Image scrim = MetaUIHelper.CreatePanel(transform, "ChronicleRoot", new Color(0.02f, 0.03f, 0.06f, 0.90f), true);
        scrim.rectTransform.anchorMin = Vector2.zero;
        scrim.rectTransform.anchorMax = Vector2.one;
        scrim.rectTransform.offsetMin = Vector2.zero;
        scrim.rectTransform.offsetMax = Vector2.zero;
        chronicleRoot = scrim.gameObject;

        UnityEngine.UI.Button scrimTap = chronicleRoot.AddComponent<UnityEngine.UI.Button>();
        scrimTap.transition = Selectable.Transition.None;
        scrimTap.onClick.AddListener(RequestAdvance);

        chronicleCardRt = MetaUIHelper.CreateFramedCard(
            chronicleRoot.transform,
            "ChronicleCard",
            MetaUIHelper.CardBgDark,
            MetaUIHelper.CardBorderGold,
            16f,
            "panel_equip_detail");
        chronicleCardRt.anchorMin = new Vector2(0.5f, 0.5f);
        chronicleCardRt.anchorMax = new Vector2(0.5f, 0.5f);
        chronicleCardRt.pivot = new Vector2(0.5f, 0.5f);
        chronicleCardRt.sizeDelta = new Vector2(936f, 840f);
        chronicleCardRt.anchoredPosition = new Vector2(0f, 20f);

        Transform fill = chronicleCardRt.Find("Fill");
        if (fill == null) fill = chronicleCardRt;

        // Top artwork preview frame
        UnityEngine.UI.Image artFrame = MetaUIHelper.CreatePanel(fill, "ArtFrame", new Color(0.05f, 0.07f, 0.12f, 1f), false);
        RectTransform afRt = artFrame.rectTransform;
        afRt.anchorMin = new Vector2(0.04f, 0.59f);
        afRt.anchorMax = new Vector2(0.96f, 0.95f);
        afRt.offsetMin = Vector2.zero;
        afRt.offsetMax = Vector2.zero;
        artFrame.gameObject.AddComponent<RectMask2D>();

        GameObject bgObj = new GameObject("BackdropArt");
        bgObj.transform.SetParent(afRt, false);
        RectTransform bgRt = bgObj.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        chronicleBackdropImg = bgObj.AddComponent<UnityEngine.UI.Image>();
        chronicleBackdropImg.preserveAspect = false;
        chronicleBackdropImg.color = new Color(0.88f, 0.90f, 0.96f, 1f);
        chronicleBackdropImg.raycastTarget = false;

        // Bottom dark ribbon on artwork for Title + Page
        UnityEngine.UI.Image titleRibbon = MetaUIHelper.CreatePanel(afRt, "TitleRibbon", new Color(0.03f, 0.05f, 0.10f, 0.82f), false);
        titleRibbon.rectTransform.anchorMin = new Vector2(0f, 0f);
        titleRibbon.rectTransform.anchorMax = new Vector2(1f, 0.28f);
        titleRibbon.rectTransform.offsetMin = Vector2.zero;
        titleRibbon.rectTransform.offsetMax = Vector2.zero;

        chronicleTitleTxt = MetaUIHelper.CreateText(titleRibbon.transform, "TitleTxt", "THE KING'S DECREE", 34f, MetaUIHelper.TextGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        chronicleTitleTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.05f);
        chronicleTitleTxt.rectTransform.anchorMax = new Vector2(0.76f, 0.95f);
        chronicleTitleTxt.rectTransform.offsetMin = Vector2.zero;
        chronicleTitleTxt.rectTransform.offsetMax = Vector2.zero;
        chronicleTitleTxt.enableAutoSizing = true;
        chronicleTitleTxt.fontSizeMin = 20f;
        chronicleTitleTxt.fontSizeMax = 34f;

        chroniclePageTxt = MetaUIHelper.CreateText(titleRibbon.transform, "PageTxt", "1 / 3", 22f, MetaUIHelper.TextMuted, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        chroniclePageTxt.rectTransform.anchorMin = new Vector2(0.78f, 0.05f);
        chroniclePageTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.95f);
        chroniclePageTxt.rectTransform.offsetMin = Vector2.zero;
        chroniclePageTxt.rectTransform.offsetMax = Vector2.zero;

        // Optional small portrait on left of speaker line
        chroniclePortraitFrame = MetaUIHelper.CreatePanel(fill, "SpeakerPortraitFrame", new Color(0.08f, 0.10f, 0.17f, 0.96f), false);
        MetaUIHelper.ApplySlicedSprite(chroniclePortraitFrame, "slot_legendary", MetaUIHelper.CardBorderGold);
        RectTransform pfRt = chroniclePortraitFrame.rectTransform;
        pfRt.anchorMin = new Vector2(0.04f, 0.34f);
        pfRt.anchorMax = new Vector2(0.04f, 0.34f);
        pfRt.pivot = new Vector2(0f, 0.5f);
        pfRt.sizeDelta = new Vector2(128f, 128f);
        pfRt.anchoredPosition = new Vector2(0f, 36f);

        GameObject cpObj = new GameObject("Portrait");
        cpObj.transform.SetParent(pfRt, false);
        RectTransform cpRt = cpObj.AddComponent<RectTransform>();
        cpRt.anchorMin = new Vector2(0.10f, 0.10f);
        cpRt.anchorMax = new Vector2(0.90f, 0.90f);
        cpRt.offsetMin = Vector2.zero;
        cpRt.offsetMax = Vector2.zero;
        chroniclePortraitImg = cpObj.AddComponent<UnityEngine.UI.Image>();
        chroniclePortraitImg.preserveAspect = true;
        chroniclePortraitImg.raycastTarget = false;

        // Speaker name & body text
        chronicleSpeakerTxt = MetaUIHelper.CreateText(fill, "SpeakerTxt", "ROYAL CHRONICLE", 25f, MetaUIHelper.TextCyan, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        chronicleSpeakerTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.48f);
        chronicleSpeakerTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.56f);
        chronicleSpeakerTxt.rectTransform.offsetMin = Vector2.zero;
        chronicleSpeakerTxt.rectTransform.offsetMax = Vector2.zero;

        chronicleBodyTxt = MetaUIHelper.CreateText(fill, "BodyTxt", "", 26f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        chronicleBodyTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.24f);
        chronicleBodyTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.47f);
        chronicleBodyTxt.rectTransform.offsetMin = Vector2.zero;
        chronicleBodyTxt.rectTransform.offsetMax = Vector2.zero;
        chronicleBodyTxt.lineSpacing = 12f;
        chronicleBodyTxt.enableAutoSizing = true;
        chronicleBodyTxt.fontSizeMin = 18f;
        chronicleBodyTxt.fontSizeMax = 26f;

        // Epilogue Journey Summary Box
        UnityEngine.UI.Image statsBg = MetaUIHelper.CreatePanel(fill, "JourneyStatsBox", new Color(0.07f, 0.10f, 0.17f, 0.95f), false);
        MetaUIHelper.ApplySlicedSprite(statsBg, "btn_navy", new Color(0.07f, 0.10f, 0.17f, 0.95f));
        statsBg.rectTransform.anchorMin = new Vector2(0.05f, 0.16f);
        statsBg.rectTransform.anchorMax = new Vector2(0.95f, 0.24f);
        statsBg.rectTransform.offsetMin = Vector2.zero;
        statsBg.rectTransform.offsetMax = Vector2.zero;
        chronicleStatsBox = statsBg.gameObject;

        chronicleStatsTxt = MetaUIHelper.CreateText(statsBg.transform, "StatsTxt", "", 21f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        chronicleStatsTxt.enableAutoSizing = true;
        chronicleStatsTxt.fontSizeMin = 14f;
        chronicleStatsTxt.fontSizeMax = 21f;

        // Bottom Continue / Begin button
        chronicleNextBtn = MetaUIHelper.CreateButton(fill, "ChronicleNextBtn", "CONTINUE", 25f, MetaUIHelper.BtnGoldAction, out chronicleNextBtnTxt, out _, "btn_gold");
        RectTransform nbRt = chronicleNextBtn.GetComponent<RectTransform>();
        nbRt.anchorMin = new Vector2(0.24f, 0.035f);
        nbRt.anchorMax = new Vector2(0.76f, 0.135f);
        nbRt.offsetMin = Vector2.zero;
        nbRt.offsetMax = Vector2.zero;
        chronicleNextBtn.onClick.AddListener(RequestAdvance);
    }

    private void BuildDialogueUI()
    {
        UnityEngine.UI.Image scrim = MetaUIHelper.CreatePanel(transform, "DialogueRoot", new Color(0.02f, 0.03f, 0.06f, 0.56f), true);
        scrim.rectTransform.anchorMin = Vector2.zero;
        scrim.rectTransform.anchorMax = Vector2.one;
        scrim.rectTransform.offsetMin = Vector2.zero;
        scrim.rectTransform.offsetMax = Vector2.zero;
        dialogueRoot = scrim.gameObject;

        UnityEngine.UI.Button tapAll = dialogueRoot.AddComponent<UnityEngine.UI.Button>();
        tapAll.transition = Selectable.Transition.None;
        tapAll.onClick.AddListener(RequestAdvance);

        // Bottom dialogue card
        dialogueBoxRt = MetaUIHelper.CreateFramedCard(
            dialogueRoot.transform,
            "DialogueCard",
            new Color(0.08f, 0.10f, 0.16f, 0.97f),
            MetaUIHelper.CardBorderGold,
            14f,
            "panel_equip_detail");
        dialogueBoxRt.anchorMin = new Vector2(0.5f, 0f);
        dialogueBoxRt.anchorMax = new Vector2(0.5f, 0f);
        dialogueBoxRt.pivot = new Vector2(0.5f, 0f);
        dialogueBoxRt.sizeDelta = new Vector2(980f, 340f);
        dialogueBoxRt.anchoredPosition = new Vector2(0f, 84f);

        // Left Portrait (Hero) perched cleanly above left edge of dialogue box
        leftPortraitWrap = CreatePortraitBadge(dialogueBoxRt, "LeftPortrait", isLeft: true, out leftPortraitImg);
        // Right Portrait (Boss) perched cleanly above right edge of dialogue box
        rightPortraitWrap = CreatePortraitBadge(dialogueBoxRt, "RightPortrait", isLeft: false, out rightPortraitImg);

        Transform fill = dialogueBoxRt.Find("Fill");
        if (fill == null) fill = dialogueBoxRt;

        speakerPillBg = MetaUIHelper.CreatePanel(fill, "SpeakerPill", new Color(0.11f, 0.15f, 0.25f, 0.96f), false);
        MetaUIHelper.ApplySlicedSprite(speakerPillBg, "btn_navy", new Color(0.11f, 0.15f, 0.25f, 0.96f));
        RectTransform spRt = speakerPillBg.rectTransform;
        spRt.anchorMin = new Vector2(0.035f, 0.74f);
        spRt.anchorMax = new Vector2(0.56f, 0.93f);
        spRt.offsetMin = Vector2.zero;
        spRt.offsetMax = Vector2.zero;

        dialogueSpeakerTxt = MetaUIHelper.CreateText(speakerPillBg.transform, "SpeakerName", "VANGUARD KNIGHT", 25f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        dialogueSpeakerTxt.enableAutoSizing = true;
        dialogueSpeakerTxt.fontSizeMin = 16f;
        dialogueSpeakerTxt.fontSizeMax = 25f;

        dialogueBodyTxt = MetaUIHelper.CreateText(fill, "DialogueBody", "", 27f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        dialogueBodyTxt.rectTransform.anchorMin = new Vector2(0.045f, 0.18f);
        dialogueBodyTxt.rectTransform.anchorMax = new Vector2(0.955f, 0.70f);
        dialogueBodyTxt.rectTransform.offsetMin = Vector2.zero;
        dialogueBodyTxt.rectTransform.offsetMax = Vector2.zero;
        dialogueBodyTxt.lineSpacing = 10f;
        dialogueBodyTxt.enableAutoSizing = true;
        dialogueBodyTxt.fontSizeMin = 18f;
        dialogueBodyTxt.fontSizeMax = 27f;

        dialogueTapHintTxt = MetaUIHelper.CreateText(fill, "TapHint", "TAP TO CONTINUE >>", 19f, MetaUIHelper.TextGold, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        dialogueTapHintTxt.rectTransform.anchorMin = new Vector2(0.52f, 0.04f);
        dialogueTapHintTxt.rectTransform.anchorMax = new Vector2(0.955f, 0.16f);
        dialogueTapHintTxt.rectTransform.offsetMin = Vector2.zero;
        dialogueTapHintTxt.rectTransform.offsetMax = Vector2.zero;
    }

    private GameObject CreatePortraitBadge(RectTransform dialogueParent, string name, bool isLeft, out UnityEngine.UI.Image portraitImg)
    {
        RectTransform frame = MetaUIHelper.CreateFramedCard(
            dialogueParent,
            name,
            new Color(0.07f, 0.09f, 0.15f, 0.98f),
            isLeft ? MetaUIHelper.CardBorderGold : new Color(0.95f, 0.42f, 0.24f, 1f),
            8f,
            isLeft ? "slot_legendary" : "slot_epic");
        frame.anchorMin = new Vector2(isLeft ? 0f : 1f, 1f);
        frame.anchorMax = new Vector2(isLeft ? 0f : 1f, 1f);
        frame.pivot = new Vector2(isLeft ? 0f : 1f, 0f);
        frame.sizeDelta = new Vector2(188f, 188f);
        frame.anchoredPosition = new Vector2(isLeft ? 20f : -20f, 10f);

        Transform fill = frame.Find("Fill");
        if (fill == null) fill = frame;

        GameObject imgObj = new GameObject("PortraitSprite");
        imgObj.transform.SetParent(fill, false);
        RectTransform rt = imgObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.06f, 0.06f);
        rt.anchorMax = new Vector2(0.94f, 0.94f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        portraitImg = imgObj.AddComponent<UnityEngine.UI.Image>();
        portraitImg.preserveAspect = true;
        portraitImg.raycastTarget = false;
        return frame.gameObject;
    }

    private void BuildSkipButton()
    {
        skipBtn = MetaUIHelper.CreateButton(transform, "StorySkipBtn", "SKIP >>", 22f, new Color(0.14f, 0.18f, 0.28f, 0.95f), out TextMeshProUGUI lbl, out _, "btn_navy");
        RectTransform sRt = skipBtn.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(1f, 1f);
        sRt.anchorMax = new Vector2(1f, 1f);
        sRt.pivot = new Vector2(1f, 1f);
        sRt.sizeDelta = new Vector2(174f, 60f);
        sRt.anchoredPosition = new Vector2(-32f, -84f);
        if (lbl != null) lbl.color = new Color(0.90f, 0.94f, 1f, 1f);
        skipBtn.onClick.AddListener(RequestSkip);
    }

    private void BuildArchiveUI()
    {
        UnityEngine.UI.Image scrim = MetaUIHelper.CreatePanel(transform, "StoryArchiveRoot", new Color(0.02f, 0.03f, 0.06f, 0.82f), true);
        scrim.rectTransform.anchorMin = Vector2.zero;
        scrim.rectTransform.anchorMax = Vector2.one;
        scrim.rectTransform.offsetMin = Vector2.zero;
        scrim.rectTransform.offsetMax = Vector2.zero;
        archiveRoot = scrim.gameObject;

        UnityEngine.UI.Button scrimClose = archiveRoot.AddComponent<UnityEngine.UI.Button>();
        scrimClose.transition = Selectable.Transition.None;
        scrimClose.onClick.AddListener(CloseArchive);

        archiveCardRt = MetaUIHelper.CreateFramedCard(
            archiveRoot.transform,
            "ArchiveCard",
            MetaUIHelper.CardBgDark,
            MetaUIHelper.CardBorderGold,
            14f,
            "panel_equip_detail");
        archiveCardRt.anchorMin = new Vector2(0.5f, 0.5f);
        archiveCardRt.anchorMax = new Vector2(0.5f, 0.5f);
        archiveCardRt.pivot = new Vector2(0.5f, 0.5f);
        archiveCardRt.sizeDelta = new Vector2(840f, 820f);
        archiveCardRt.anchoredPosition = new Vector2(0f, 10f);

        UnityEngine.UI.Image cardImg = archiveCardRt.GetComponent<UnityEngine.UI.Image>();
        if (cardImg != null) cardImg.raycastTarget = true;

        Transform fill = archiveCardRt.Find("Fill");
        if (fill == null) fill = archiveCardRt;
        UnityEngine.UI.Image fillImg = fill.GetComponent<UnityEngine.UI.Image>();
        if (fillImg != null) fillImg.raycastTarget = true;

        TextMeshProUGUI hdr = MetaUIHelper.CreateText(fill, "ArchiveHdr", "STORY CHRONICLE", 32f, MetaUIHelper.TextGold, TextAlignmentOptions.Center, FontStyles.Bold);
        hdr.rectTransform.anchorMin = new Vector2(0.08f, 0.87f);
        hdr.rectTransform.anchorMax = new Vector2(0.92f, 0.96f);
        hdr.rectTransform.offsetMin = Vector2.zero;
        hdr.rectTransform.offsetMax = Vector2.zero;

        UnityEngine.UI.Button closeBtn = MetaUIHelper.CreateButton(fill, "CloseArchiveBtn", "X", 24f, MetaUIHelper.BtnCrimsonAction, out _, out _, "btn_crimson");
        RectTransform cRt = closeBtn.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(1f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(1f, 1f);
        cRt.sizeDelta = new Vector2(56f, 56f);
        cRt.anchoredPosition = new Vector2(-14f, -14f);
        closeBtn.onClick.AddListener(CloseArchive);

        GameObject listObj = new GameObject("ArchiveList");
        listObj.transform.SetParent(fill, false);
        RectTransform lRt = listObj.AddComponent<RectTransform>();
        lRt.anchorMin = new Vector2(0.05f, 0.05f);
        lRt.anchorMax = new Vector2(0.95f, 0.85f);
        lRt.offsetMin = Vector2.zero;
        lRt.offsetMax = Vector2.zero;

        VerticalLayoutGroup vlg = listObj.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        archiveListContainer = listObj.transform;
    }

    private void RequestAdvance()
    {
        if (!isPlayingSequence) return;
        advanceRequested = true;
    }

    private void RequestSkip()
    {
        if (!isPlayingSequence) return;
        AudioManager.Instance?.PlaySoundButtonClick();
        skipRequested = true;
        advanceRequested = true;
    }

    private void HideAllImmediate()
    {
        if (chronicleRoot != null) chronicleRoot.SetActive(false);
        if (dialogueRoot != null) dialogueRoot.SetActive(false);
        if (skipBtn != null) skipBtn.gameObject.SetActive(false);
        if (archiveRoot != null) archiveRoot.SetActive(false);
    }

    private IEnumerator RunSequenceInternal(StorySequenceData seq, bool markSeen, Action onCompleted)
    {
        isPlayingSequence = true;
        skipRequested = false;
        advanceRequested = false;
        pendingOnComplete = onCompleted;

        if (archiveRoot != null) archiveRoot.SetActive(false);

        if (seq.IsChronicleCard)
        {
            dialogueRoot.SetActive(false);
            chronicleRoot.SetActive(true);
            chronicleCardRt.DOKill();
            chronicleCardRt.localScale = Vector3.one * 0.90f;
            chronicleCardRt.DOScale(Vector3.one, 0.22f).SetEase(Ease.OutBack).SetUpdate(true);
        }
        else
        {
            chronicleRoot.SetActive(false);
            dialogueRoot.SetActive(true);
            dialogueBoxRt.DOKill();
            dialogueBoxRt.localScale = new Vector3(0.95f, 0.85f, 1f);
            dialogueBoxRt.DOScale(Vector3.one, 0.20f).SetEase(Ease.OutBack).SetUpdate(true);
        }

        skipBtn.gameObject.SetActive(true);
        skipBtn.transform.SetAsLastSibling();
        AudioManager.Instance?.PlayPopupOpen();

        int totalLines = seq.Lines != null ? seq.Lines.Length : 0;
        for (int i = 0; i < totalLines; i++)
        {
            if (skipRequested) break;

            StoryLine line = seq.Lines[i];
            bool isLast = (i == totalLines - 1);
            TextMeshProUGUI targetBody = SetupLineVisuals(seq, line, i, totalLines, isLast);

            // Smooth typewriter (unscaled time); tap once finishes line, tap again advances
            advanceRequested = false;
            string fullText = line.Text ?? "";
            float charsPerSec = 52f;
            float elapsed = 0f;
            int shown = 0;

            while (shown < fullText.Length)
            {
                if (skipRequested) break;
                if (advanceRequested)
                {
                    advanceRequested = false;
                    shown = fullText.Length;
                    targetBody.text = fullText;
                    break;
                }

                elapsed += Time.unscaledDeltaTime;
                int nextShown = Mathf.Min(fullText.Length, Mathf.FloorToInt(elapsed * charsPerSec));
                if (nextShown != shown)
                {
                    shown = nextShown;
                    targetBody.text = fullText.Substring(0, shown);
                }
                yield return null;
            }

            if (skipRequested) break;

            targetBody.text = fullText;
            if (!seq.IsChronicleCard && dialogueTapHintTxt != null)
            {
                dialogueTapHintTxt.gameObject.SetActive(true);
            }

            // Wait for tap / button to move to next line
            advanceRequested = false;
            while (!advanceRequested && !skipRequested)
            {
                yield return null;
            }
            if (!skipRequested) AudioManager.Instance?.PlaySoundButtonClick();
        }

        if (markSeen && DataManager.Instance?.GameData != null)
        {
            DataManager.Instance.GameData.MarkStoryFlagSeen(seq.SeenFlagBit, save: true);
        }

        chronicleRoot.SetActive(false);
        dialogueRoot.SetActive(false);
        skipBtn.gameObject.SetActive(false);

        isPlayingSequence = false;
        playRoutine = null;

        Action cb = pendingOnComplete;
        pendingOnComplete = null;
        cb?.Invoke();
    }

    private TextMeshProUGUI SetupLineVisuals(StorySequenceData seq, StoryLine line, int index, int total, bool isLast)
    {
        Sprite portraitSp = StoryDatabase.LoadPortraitSprite(line.PortraitResourceSO);

        if (seq.IsChronicleCard)
        {
            chronicleTitleTxt.text = seq.Title;
            chronicleTitleTxt.color = seq.AccentColor;
            chroniclePageTxt.text = $"{index + 1} / {total}";

            Sprite bgSp = StoryDatabase.LoadBackdropSprite(line.BackdropResourcePath);
            if (chronicleBackdropImg != null && bgSp != null)
            {
                chronicleBackdropImg.sprite = bgSp;
            }

            bool hasPortrait = portraitSp != null;
            chroniclePortraitFrame.gameObject.SetActive(hasPortrait);
            if (hasPortrait)
            {
                chroniclePortraitImg.sprite = portraitSp;
                chronicleSpeakerTxt.rectTransform.anchorMin = new Vector2(0.21f, 0.48f);
                chronicleBodyTxt.rectTransform.anchorMin = new Vector2(0.21f, 0.25f);
            }
            else
            {
                chronicleSpeakerTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.48f);
                chronicleBodyTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.25f);
            }

            chronicleSpeakerTxt.text = line.Speaker;
            chronicleSpeakerTxt.color = line.NameColor;
            chronicleBodyTxt.text = "";

            bool showStats = seq.ShowJourneyStatsOnEnd && isLast;
            chronicleStatsBox.SetActive(showStats);
            if (showStats)
            {
                chronicleStatsTxt.text = BuildJourneyStatsLine();
            }

            if (chronicleNextBtnTxt != null)
            {
                if (!isLast) chronicleNextBtnTxt.text = "NEXT >>";
                else chronicleNextBtnTxt.text = seq.Id == StoryEventId.Prologue ? "BEGIN ADVENTURE" : "RETURN TO REALM";
            }

            return chronicleBodyTxt;
        }
        else
        {
            bool isHeroSide = line.Side == StorySpeakerSide.LeftHero;
            leftPortraitWrap.SetActive(isHeroSide && portraitSp != null);
            rightPortraitWrap.SetActive(!isHeroSide && portraitSp != null);

            if (portraitSp != null)
            {
                UnityEngine.UI.Image img = isHeroSide ? leftPortraitImg : rightPortraitImg;
                GameObject wrap = isHeroSide ? leftPortraitWrap : rightPortraitWrap;
                img.sprite = portraitSp;
                wrap.transform.DOKill();
                wrap.transform.localScale = Vector3.one * 0.88f;
                wrap.transform.DOScale(Vector3.one, 0.16f).SetEase(Ease.OutBack).SetUpdate(true);
            }

            // Align speaker name pill to active speaker side
            RectTransform spRt = speakerPillBg.rectTransform;
            if (isHeroSide)
            {
                spRt.anchorMin = new Vector2(0.035f, 0.74f);
                spRt.anchorMax = new Vector2(0.56f, 0.93f);
            }
            else
            {
                spRt.anchorMin = new Vector2(0.44f, 0.74f);
                spRt.anchorMax = new Vector2(0.965f, 0.93f);
            }
            spRt.offsetMin = Vector2.zero;
            spRt.offsetMax = Vector2.zero;

            dialogueSpeakerTxt.text = line.Speaker;
            dialogueSpeakerTxt.color = line.NameColor;
            dialogueBodyTxt.text = "";
            if (dialogueTapHintTxt != null)
            {
                dialogueTapHintTxt.text = isLast ? "TAP TO FIGHT >>" : "TAP TO CONTINUE >>";
                dialogueTapHintTxt.gameObject.SetActive(false);
            }

            return dialogueBodyTxt;
        }
    }

    private static string BuildJourneyStatsLine()
    {
        SecureGameData data = DataManager.Instance?.GameData;
        if (data == null) return "HERO OF THE REALM";

        int totalStars = 0;
        for (int i = 0; i < MetaProgressionSystem.TOTAL_CAMPAIGN_LEVELS; i++)
        {
            totalStars += data.GetLevelStar(i);
        }

        HashSet<int> uniqueSTier = new HashSet<int>();
        var bag = data.InventoryItems;
        for (int i = 0; i < bag.Count; i++)
        {
            int id = bag[i].itemId;
            if (id >= 0 && id < MetaProgressionSystem.Equipments.Length && MetaProgressionSystem.Equipments[id].Rarity == ItemRarity.Legendary)
            {
                uniqueSTier.Add(id);
            }
        }

        return $"HERO LV.{data.PlayerLevel}   |   STARS {totalStars}/{MetaProgressionSystem.TOTAL_CAMPAIGN_STARS}   |   S-TIER {uniqueSTier.Count}/6";
    }

    private void OpenArchiveInternal(Action onClosed)
    {
        if (isPlayingSequence) return;
        archiveOnClosed = onClosed;

        for (int i = archiveListContainer.childCount - 1; i >= 0; i--)
        {
            Transform child = archiveListContainer.GetChild(i);
            child.SetParent(null);
            Destroy(child.gameObject);
        }

        SecureGameData data = DataManager.Instance?.GameData;
        for (int i = 0; i < StoryDatabase.AllSequences.Length; i++)
        {
            StorySequenceData seq = StoryDatabase.AllSequences[i];
            bool unlocked = StoryDatabase.IsUnlockedForReplay(seq, data);

            UnityEngine.UI.Image rowBg = MetaUIHelper.CreatePanel(archiveListContainer, $"StoryRow_{i}", new Color(0.10f, 0.13f, 0.21f, 0.96f), false);
            MetaUIHelper.ApplySlicedSprite(rowBg, "btn_navy", new Color(0.10f, 0.13f, 0.21f, 0.96f));
            rowBg.rectTransform.sizeDelta = new Vector2(0f, 90f);

            TextMeshProUGUI titleTxt = MetaUIHelper.CreateText(rowBg.transform, "Title", seq.Title, 23f, unlocked ? seq.AccentColor : MetaUIHelper.TextMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            titleTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.48f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.68f, 0.92f);
            titleTxt.rectTransform.offsetMin = Vector2.zero;
            titleTxt.rectTransform.offsetMax = Vector2.zero;
            titleTxt.enableAutoSizing = true;
            titleTxt.fontSizeMin = 15f;
            titleTxt.fontSizeMax = 23f;

            TextMeshProUGUI subTxt = MetaUIHelper.CreateText(rowBg.transform, "Sub", seq.ArchiveSubtitle, 18f, MetaUIHelper.TextMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            subTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.08f);
            subTxt.rectTransform.anchorMax = new Vector2(0.68f, 0.48f);
            subTxt.rectTransform.offsetMin = Vector2.zero;
            subTxt.rectTransform.offsetMax = Vector2.zero;

            string btnLabel = unlocked ? "WATCH" : (seq.Id == StoryEventId.Epilogue ? "CLEAR L20" : $"STAGE {seq.UnlockRequiredMaxLevel}");
            UnityEngine.UI.Button watchBtn = MetaUIHelper.CreateButton(
                rowBg.transform,
                "WatchBtn",
                btnLabel,
                20f,
                unlocked ? MetaUIHelper.BtnGoldAction : MetaUIHelper.BtnDisabled,
                out _,
                out _,
                unlocked ? "btn_gold" : "btn_disabled");
            RectTransform bRt = watchBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.70f, 0.16f);
            bRt.anchorMax = new Vector2(0.96f, 0.84f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
            watchBtn.interactable = unlocked;

            if (unlocked)
            {
                StoryEventId capturedId = seq.Id;
                watchBtn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlaySoundButtonClick();
                    PlaySequence(capturedId, () => OpenArchiveInternal(archiveOnClosed), markSeen: false);
                });
            }
        }

        AudioManager.Instance?.PlayPopupOpen();
        archiveRoot.SetActive(true);
        archiveCardRt.DOKill();
        archiveCardRt.localScale = Vector3.one * 0.88f;
        archiveCardRt.DOScale(Vector3.one, 0.18f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    private void CloseArchive()
    {
        AudioManager.Instance?.PlayPopupClose();
        if (archiveRoot != null) archiveRoot.SetActive(false);
        Action cb = archiveOnClosed;
        archiveOnClosed = null;
        cb?.Invoke();
    }
}
