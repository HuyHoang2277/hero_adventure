using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Thanh HP / Shield và thanh Mana gắn trực tiếp dưới chân nhân vật trong không gian 2D.
/// Tự nạp bộ sprite pixel-art dark_dungeon từ Resources/UI/DarkDungeonBars (kèm fallback màu phẳng an toàn).
/// </summary>
public class CharacterWorldHUD : MonoBehaviour
{
    [Header("Layout")]
    [SerializeField] private Vector3 barLocalOffset = new Vector3(0f, -0.52f, 0f);
    [SerializeField] private string sortingLayerName = "Character";
    [SerializeField] private int sortingOrder = 20;

    private static Sprite cachedWhiteSprite;
    private static Sprite cachedFrameSprite;
    private static Sprite cachedPlayerHpFillSprite;
    private static Sprite cachedEnemyHpFillSprite;
    private static Sprite cachedShieldFillSprite;
    private static Sprite cachedManaFillSprite;
    private static bool hasAttemptedBarAssetLoad = false;

    private GameObject hudRoot;
    private UnityEngine.UI.Image hpFillImage;
    private UnityEngine.UI.Image shieldFillImage;
    private UnityEngine.UI.Image manaFillImage;
    private TextMeshProUGUI hpValueText;
    private Tween manaReadyPulseTween;

    private bool isInitialized = false;
    private bool isEnemyStyle = false;
    private bool isManaHighPulsing = false;

    private static readonly Color PlayerHpFallbackColor = new Color(0.16f, 0.72f, 0.42f, 1f);
    private static readonly Color EnemyHpFallbackColor = new Color(0.84f, 0.22f, 0.22f, 1f);
    private static readonly Color ShieldFallbackColor = new Color(0.95f, 0.78f, 0.22f, 1f);
    private static readonly Color ManaFallbackColor = new Color(0.24f, 0.56f, 0.96f, 1f);
    private static readonly Color BarBgFallbackColor = new Color(0.08f, 0.10f, 0.15f, 0.94f);

    public static Sprite GetRuntimeWhiteSprite()
    {
        if (cachedWhiteSprite != null) return cachedWhiteSprite;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();

        cachedWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
        cachedWhiteSprite.name = "RuntimeWhiteSprite";
        return cachedWhiteSprite;
    }

    private static void EnsureDarkDungeonSpritesLoaded()
    {
        if (hasAttemptedBarAssetLoad && cachedFrameSprite != null) return;
        hasAttemptedBarAssetLoad = true;

        cachedFrameSprite = Resources.Load<Sprite>("UI/DarkDungeonBars/bar_frame_64x12");
        cachedPlayerHpFillSprite = Resources.Load<Sprite>("UI/DarkDungeonBars/bar_fill_stamina");
        cachedEnemyHpFillSprite = Resources.Load<Sprite>("UI/DarkDungeonBars/bar_fill_hp");
        cachedShieldFillSprite = Resources.Load<Sprite>("UI/DarkDungeonBars/bar_fill_xp");
        cachedManaFillSprite = Resources.Load<Sprite>("UI/DarkDungeonBars/bar_fill_mp");
    }

    public void Initialize(bool isEnemy)
    {
        isEnemyStyle = isEnemy;
        EnsureDarkDungeonSpritesLoaded();

        if (!isInitialized)
        {
            BuildHUDHierarchy();
            isInitialized = true;
        }

        ApplyHpFillVisual();
        SetVisible(true);
    }

    private void ApplyHpFillVisual()
    {
        if (hpFillImage == null) return;

        Sprite desiredFill = isEnemyStyle ? cachedEnemyHpFillSprite : cachedPlayerHpFillSprite;
        if (desiredFill != null)
        {
            hpFillImage.sprite = desiredFill;
            hpFillImage.color = Color.white;
        }
        else
        {
            hpFillImage.sprite = GetRuntimeWhiteSprite();
            hpFillImage.color = isEnemyStyle ? EnemyHpFallbackColor : PlayerHpFallbackColor;
        }
    }

    public void SetVisible(bool visible)
    {
        if (hudRoot != null)
        {
            hudRoot.SetActive(visible);
        }
        if (!visible)
        {
            StopManaPulse();
        }
    }

    public void RefreshStats(float currentHp, float maxHp, float currentShield)
    {
        if (!isInitialized) return;

        float safeMaxHp = Mathf.Max(1f, maxHp);
        float hpRatio = Mathf.Clamp01(currentHp / safeMaxHp);
        float shieldRatio = Mathf.Clamp01(currentShield / (safeMaxHp * 0.5f));

        if (hpFillImage != null)
        {
            hpFillImage.DOKill();
            hpFillImage.DOFillAmount(hpRatio, 0.25f).SetEase(Ease.OutCubic);
        }

        if (shieldFillImage != null)
        {
            shieldFillImage.gameObject.SetActive(currentShield > 0.05f);
            shieldFillImage.DOKill();
            shieldFillImage.DOFillAmount(shieldRatio, 0.25f).SetEase(Ease.OutCubic);
        }

        if (hpValueText != null)
        {
            int displayHp = Mathf.CeilToInt(Mathf.Max(0f, currentHp));
            int displayShield = Mathf.RoundToInt(Mathf.Max(0f, currentShield));
            hpValueText.text = displayShield > 0
                ? $"{displayHp} <color=#FDE68A>+{displayShield}</color>"
                : displayHp.ToString();
        }
    }

    public void RefreshMana(float currentMana, float maxMana)
    {
        if (!isInitialized || manaFillImage == null) return;

        float safeMax = Mathf.Max(1f, maxMana);
        float manaRatio = Mathf.Clamp01(currentMana / safeMax);

        manaFillImage.DOKill(false);
        manaFillImage.DOFillAmount(manaRatio, 0.25f).SetEase(Ease.OutCubic);

        if (manaRatio >= 0.70f && gameObject.activeInHierarchy)
        {
            StartManaPulse();
        }
        else
        {
            StopManaPulse();
        }
    }

    private void StartManaPulse()
    {
        if (isManaHighPulsing || manaFillImage == null) return;
        isManaHighPulsing = true;

        Color baseCol = cachedManaFillSprite != null ? Color.white : ManaFallbackColor;
        Color pulseCol = cachedManaFillSprite != null
            ? new Color(0.68f, 0.92f, 1f, 1f)
            : new Color(0.55f, 0.88f, 1f, 1f);

        manaFillImage.color = baseCol;
        manaReadyPulseTween = manaFillImage
            .DOColor(pulseCol, 0.36f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);
    }

    private void StopManaPulse()
    {
        isManaHighPulsing = false;
        if (manaReadyPulseTween != null)
        {
            manaReadyPulseTween.Kill();
            manaReadyPulseTween = null;
        }
        if (manaFillImage != null)
        {
            manaFillImage.color = cachedManaFillSprite != null ? Color.white : ManaFallbackColor;
        }
    }

    public void UpdateIntent(bool isActingNext, int supportCooldown)
    {
        // Giữ hook cho hiệu ứng Intent trực quan (vòng hổ phách dưới chân đã báo lượt đi cờ).
    }

    private void BuildHUDHierarchy()
    {
        Sprite whiteSprite = GetRuntimeWhiteSprite();
        TMP_FontAsset fontAsset = ResolveFontAsset();
        bool hasPixelFrame = cachedFrameSprite != null;

        hudRoot = new GameObject("WorldHUDCanvas");
        hudRoot.transform.SetParent(transform, false);
        hudRoot.transform.localPosition = Vector3.zero;
        hudRoot.transform.localRotation = Quaternion.identity;
        hudRoot.transform.localScale = Vector3.one * 0.01f;

        Canvas canvas = hudRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingLayerName = sortingLayerName;
        canvas.sortingOrder = sortingOrder;

        RectTransform canvasRect = hudRoot.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(108f, 52f);

        float baseX = barLocalOffset.x * 100f;
        float baseY = barLocalOffset.y * 100f;

        // ===== 1. KHUNG THANH HP + KHIÊN (dark_dungeon 9-slice) =====
        GameObject barContainer = new GameObject("BarContainer");
        barContainer.transform.SetParent(hudRoot.transform, false);
        RectTransform barRect = barContainer.AddComponent<RectTransform>();
        barRect.anchoredPosition = new Vector2(baseX, baseY);
        barRect.sizeDelta = new Vector2(96f, 22f);

        UnityEngine.UI.Image hpFrameImg = barContainer.AddComponent<UnityEngine.UI.Image>();
        ConfigureFrameImage(hpFrameImg, whiteSprite, hasPixelFrame);

        float hpInsetX = hasPixelFrame ? 4f : 2f;
        float hpInsetY = hasPixelFrame ? 3.5f : 2f;

        // Ruột HP (74% chiều cao bên trong khung)
        GameObject hpFillObj = new GameObject("HPFill");
        hpFillObj.transform.SetParent(barContainer.transform, false);
        RectTransform hpFillRect = hpFillObj.AddComponent<RectTransform>();
        hpFillRect.anchorMin = new Vector2(0f, 0.24f);
        hpFillRect.anchorMax = new Vector2(1f, 1f);
        hpFillRect.offsetMin = new Vector2(hpInsetX, 0f);
        hpFillRect.offsetMax = new Vector2(-hpInsetX, -hpInsetY);

        hpFillImage = hpFillObj.AddComponent<UnityEngine.UI.Image>();
        hpFillImage.type = UnityEngine.UI.Image.Type.Filled;
        hpFillImage.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        hpFillImage.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
        hpFillImage.fillAmount = 1f;
        hpFillImage.raycastTarget = false;
        ApplyHpFillVisual();

        // Dải Khiên vàng kim mỏng gọn phía đáy bên trong khung HP
        GameObject shieldFillObj = new GameObject("ShieldFill");
        shieldFillObj.transform.SetParent(barContainer.transform, false);
        RectTransform shieldFillRect = shieldFillObj.AddComponent<RectTransform>();
        shieldFillRect.anchorMin = new Vector2(0f, 0f);
        shieldFillRect.anchorMax = new Vector2(1f, 0.24f);
        shieldFillRect.offsetMin = new Vector2(hpInsetX, hpInsetY * 0.7f);
        shieldFillRect.offsetMax = new Vector2(-hpInsetX, 0f);

        shieldFillImage = shieldFillObj.AddComponent<UnityEngine.UI.Image>();
        shieldFillImage.sprite = cachedShieldFillSprite != null ? cachedShieldFillSprite : whiteSprite;
        shieldFillImage.type = UnityEngine.UI.Image.Type.Filled;
        shieldFillImage.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        shieldFillImage.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
        shieldFillImage.fillAmount = 0f;
        shieldFillImage.color = cachedShieldFillSprite != null ? Color.white : ShieldFallbackColor;
        shieldFillImage.raycastTarget = false;

        // Số HP + Shield đặt gọn gàng trực tiếp bên trong thanh HP
        GameObject hpTextObj = new GameObject("HPText");
        hpTextObj.transform.SetParent(barContainer.transform, false);
        RectTransform hpTextRect = hpTextObj.AddComponent<RectTransform>();
        hpTextRect.anchorMin = new Vector2(0f, 0.14f);
        hpTextRect.anchorMax = new Vector2(1f, 1f);
        hpTextRect.offsetMin = new Vector2(4f, 0f);
        hpTextRect.offsetMax = new Vector2(-4f, -1f);

        hpValueText = hpTextObj.AddComponent<TextMeshProUGUI>();
        if (fontAsset != null) hpValueText.font = fontAsset;
        hpValueText.enableAutoSizing = true;
        hpValueText.fontSizeMin = 8f;
        hpValueText.fontSizeMax = 13f;
        hpValueText.fontStyle = FontStyles.Bold;
        hpValueText.alignment = TextAlignmentOptions.Center;
        hpValueText.color = Color.white;
        hpValueText.raycastTarget = false;
        hpValueText.enableWordWrapping = false;

        // ===== 2. KHUNG THANH MANA MỎNG SÁT DƯỚI THANH HP =====
        GameObject manaContainer = new GameObject("ManaBarContainer");
        manaContainer.transform.SetParent(hudRoot.transform, false);
        RectTransform manaRect = manaContainer.AddComponent<RectTransform>();
        manaRect.anchoredPosition = new Vector2(baseX, baseY - 17f);
        manaRect.sizeDelta = new Vector2(96f, 12f);

        UnityEngine.UI.Image manaFrameImg = manaContainer.AddComponent<UnityEngine.UI.Image>();
        ConfigureFrameImage(manaFrameImg, whiteSprite, hasPixelFrame);

        float mpInsetX = hasPixelFrame ? 4f : 2f;
        float mpInsetY = hasPixelFrame ? 2.8f : 2f;

        GameObject manaFillObj = new GameObject("ManaFill");
        manaFillObj.transform.SetParent(manaContainer.transform, false);
        RectTransform manaFillRect = manaFillObj.AddComponent<RectTransform>();
        manaFillRect.anchorMin = Vector2.zero;
        manaFillRect.anchorMax = Vector2.one;
        manaFillRect.offsetMin = new Vector2(mpInsetX, mpInsetY);
        manaFillRect.offsetMax = new Vector2(-mpInsetX, -mpInsetY);

        manaFillImage = manaFillObj.AddComponent<UnityEngine.UI.Image>();
        manaFillImage.sprite = cachedManaFillSprite != null ? cachedManaFillSprite : whiteSprite;
        manaFillImage.type = UnityEngine.UI.Image.Type.Filled;
        manaFillImage.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        manaFillImage.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
        manaFillImage.fillAmount = 0f;
        manaFillImage.color = cachedManaFillSprite != null ? Color.white : ManaFallbackColor;
        manaFillImage.raycastTarget = false;
    }

    private static void ConfigureFrameImage(UnityEngine.UI.Image img, Sprite fallbackSprite, bool hasPixelFrame)
    {
        if (hasPixelFrame && cachedFrameSprite != null)
        {
            img.sprite = cachedFrameSprite;
            img.type = cachedFrameSprite.border.sqrMagnitude > 0.1f
                ? UnityEngine.UI.Image.Type.Sliced
                : UnityEngine.UI.Image.Type.Simple;
            img.color = Color.white;
        }
        else
        {
            img.sprite = fallbackSprite;
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.color = BarBgFallbackColor;
        }
        img.raycastTarget = false;
    }

    private TMP_FontAsset ResolveFontAsset()
    {
        if (BattleManager.Instance != null && BattleManager.Instance.GameplayUIManager != null)
        {
            TMP_FontAsset uiFont = BattleManager.Instance.GameplayUIManager.DefaultFont;
            if (uiFont != null) return uiFont;
        }

        return TMP_Settings.defaultFontAsset;
    }

    private void OnDisable()
    {
        StopManaPulse();
        if (hpFillImage != null) hpFillImage.DOKill();
        if (shieldFillImage != null) shieldFillImage.DOKill();
        if (manaFillImage != null) manaFillImage.DOKill();
    }

    private void OnDestroy()
    {
        StopManaPulse();
        if (hpFillImage != null) hpFillImage.DOKill();
        if (shieldFillImage != null) shieldFillImage.DOKill();
        if (manaFillImage != null) manaFillImage.DOKill();
    }
}
