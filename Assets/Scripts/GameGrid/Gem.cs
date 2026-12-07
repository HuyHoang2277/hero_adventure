using UnityEngine;
using DG.Tweening;

public class Gem : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _spriteRenderer;
    private GemData _gemData;
    private Tween _hintTween;
    private Tween _lockGlowTween;
    private int _lockedTurns = 0;
    private Color _lockAccentColor = new Color(0.76f, 0.34f, 1.00f, 1f);
    private SpriteRenderer _lockGlowOverlay;
    private SpriteRenderer _lockOverlay;
    private SpriteRenderer _lockBadgeOverlay;

    private static Sprite s_cachedChainLockSprite;
    private static Sprite s_cachedGlowBorderSprite;
    private static Sprite[] s_cachedDigitBadgeSprites;

    public Vector2Int gridPosition { get; set; }
    public int LockedTurns => _lockedTurns;
    public bool IsLocked => _lockedTurns > 0;

    public void SetGridPosition(Vector2Int gridPos)
    {
        gridPosition = gridPos;
    }

    public void SetSelected(bool isSelected)
    {
        StopHintPulse();
        transform.localScale = isSelected ? Vector3.one * 1.15f : Vector3.one;
    }

    public void SetHintPulse(bool active)
    {
        if (!active)
        {
            StopHintPulse();
            return;
        }

        if (IsLocked) return;
        if (_hintTween != null && _hintTween.IsActive()) return;

        transform.localScale = Vector3.one;
        _hintTween = transform
            .DOScale(Vector3.one * 1.11f, 0.45f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);
    }

    private void StopHintPulse()
    {
        if (_hintTween != null)
        {
            _hintTween.Kill();
            _hintTween = null;
        }
        transform.localScale = Vector3.one;
    }

    public void SetLocked(int turns, Color? accentColor = null, bool playUnlockFx = false)
    {
        bool wasLocked = _lockedTurns > 0;
        _lockedTurns = Mathf.Max(0, turns);
        if (accentColor.HasValue)
        {
            _lockAccentColor = accentColor.Value;
        }
        else if (!wasLocked && _lockedTurns > 0)
        {
            _lockAccentColor = new Color(0.76f, 0.34f, 1.00f, 1f);
        }

        if (_lockedTurns > 0)
        {
            StopHintPulse();
            EnsureLockOverlay();

            if (_lockGlowOverlay != null)
            {
                _lockGlowOverlay.gameObject.SetActive(true);
                Color glowCol = _lockAccentColor;
                glowCol.a = 0.88f;
                _lockGlowOverlay.color = glowCol;

                _lockGlowTween?.Kill();
                _lockGlowTween = _lockGlowOverlay
                    .DOFade(0.45f, 0.65f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo);
            }

            if (_lockOverlay != null)
            {
                _lockOverlay.gameObject.SetActive(true);
                _lockOverlay.color = Color.white;
                if (!wasLocked)
                {
                    _lockOverlay.transform.DOKill();
                    _lockOverlay.transform.localScale = Vector3.one * 1.25f;
                    _lockOverlay.transform.DOScale(Vector3.one, 0.22f).SetEase(Ease.OutBack);
                }
            }

            if (_lockBadgeOverlay != null)
            {
                _lockBadgeOverlay.gameObject.SetActive(true);
                _lockBadgeOverlay.sprite = GetOrCreateDigitBadgeSprite(_lockedTurns);
                _lockBadgeOverlay.color = Color.white;
            }

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = new Color(0.68f, 0.64f, 0.76f, 1f);
            }
        }
        else
        {
            _lockGlowTween?.Kill();
            _lockGlowTween = null;

            if (_lockGlowOverlay != null) _lockGlowOverlay.gameObject.SetActive(false);
            if (_lockOverlay != null)
            {
                _lockOverlay.transform.DOKill();
                _lockOverlay.transform.localScale = Vector3.one;
                _lockOverlay.gameObject.SetActive(false);
            }
            if (_lockBadgeOverlay != null) _lockBadgeOverlay.gameObject.SetActive(false);
            if (_spriteRenderer != null) _spriteRenderer.color = Color.white;

            if (wasLocked && playUnlockFx && gameObject.activeInHierarchy)
            {
                CombatVFXManager.Instance?.PlayGemBurst(transform.position, _lockAccentColor, 8);
                transform.DOKill();
                transform.localScale = Vector3.one;
                transform.DOPunchScale(Vector3.one * 0.14f, 0.18f, 6, 0.5f);
            }
        }
    }

    public void TickLockTurn()
    {
        if (_lockedTurns > 0)
        {
            SetLocked(_lockedTurns - 1, _lockAccentColor, playUnlockFx: true);
        }
    }

    public void PlayLockedFeedback()
    {
        transform.DOKill();
        transform.localScale = Vector3.one;
        transform.DOPunchPosition(new Vector3(0.08f, 0f, 0f), 0.22f, 14, 0.6f);
    }

    private void EnsureLockOverlay()
    {
        if (_lockOverlay != null) return;

        int layerId = _spriteRenderer != null ? _spriteRenderer.sortingLayerID : 0;
        int baseOrder = _spriteRenderer != null ? _spriteRenderer.sortingOrder : 8;

        // 1. Viền ấn nguyền phát sáng
        GameObject glowObj = new GameObject("BossLockGlow");
        glowObj.transform.SetParent(transform, false);
        glowObj.transform.localPosition = Vector3.zero;
        glowObj.transform.localScale = Vector3.one;
        _lockGlowOverlay = glowObj.AddComponent<SpriteRenderer>();
        _lockGlowOverlay.sprite = GetOrCreateGlowBorderSprite();
        _lockGlowOverlay.sortingLayerID = layerId;
        _lockGlowOverlay.sortingOrder = baseOrder + 1;
        glowObj.SetActive(false);

        // 2. Hai dải xích sắt chéo + ổ khóa trung tâm đáy (giữ thoáng giữa để vẫn nhìn rõ icon ngọc)
        GameObject chainObj = new GameObject("BossLockOverlay");
        chainObj.transform.SetParent(transform, false);
        chainObj.transform.localPosition = Vector3.zero;
        chainObj.transform.localScale = Vector3.one;
        _lockOverlay = chainObj.AddComponent<SpriteRenderer>();
        _lockOverlay.sprite = GetOrCreateChainLockSprite();
        _lockOverlay.sortingLayerID = layerId;
        _lockOverlay.sortingOrder = baseOrder + 2;
        chainObj.SetActive(false);

        // 3. Badge đếm số lượt khóa (1..9) ở góc phải trên
        GameObject badgeObj = new GameObject("BossLockTurnBadge");
        badgeObj.transform.SetParent(transform, false);
        badgeObj.transform.localPosition = new Vector3(0.22f, 0.22f, 0f);
        badgeObj.transform.localScale = Vector3.one;
        _lockBadgeOverlay = badgeObj.AddComponent<SpriteRenderer>();
        _lockBadgeOverlay.sprite = GetOrCreateDigitBadgeSprite(1);
        _lockBadgeOverlay.sortingLayerID = layerId;
        _lockBadgeOverlay.sortingOrder = baseOrder + 3;
        badgeObj.SetActive(false);
    }

    private static Sprite GetOrCreateGlowBorderSprite()
    {
        if (s_cachedGlowBorderSprite != null) return s_cachedGlowBorderSprite;

        const int s = 48;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color clear = new Color(0f, 0f, 0f, 0f);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                int distEdge = Mathf.Min(Mathf.Min(x, s - 1 - x), Mathf.Min(y, s - 1 - y));
                bool isCorner = (x < 10 || x >= s - 10) && (y < 10 || y >= s - 10);
                if (distEdge == 1 || distEdge == 2)
                {
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, isCorner ? 0.95f : 0.72f));
                }
                else if (distEdge == 0 || distEdge == 3 || (isCorner && distEdge <= 5))
                {
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.32f));
                }
                else
                {
                    tex.SetPixel(x, y, clear);
                }
            }
        }
        tex.Apply();
        s_cachedGlowBorderSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        s_cachedGlowBorderSprite.name = "ProceduralLockGlowBorder";
        return s_cachedGlowBorderSprite;
    }

    private static Sprite GetOrCreateChainLockSprite()
    {
        if (s_cachedChainLockSprite != null) return s_cachedChainLockSprite;

        const int s = 48;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color ironOutline = new Color(0.08f, 0.06f, 0.12f, 0.96f);
        Color ironMid = new Color(0.36f, 0.34f, 0.46f, 0.96f);
        Color ironHi = new Color(0.76f, 0.74f, 0.88f, 0.98f);
        Color lockGold = new Color(0.95f, 0.74f, 0.28f, 1f);
        Color lockBody = new Color(0.24f, 0.16f, 0.34f, 1f);
        Color lockKeyhole = new Color(0.96f, 0.56f, 1.00f, 1f);

        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
                tex.SetPixel(x, y, clear);

        // Vẽ 2 dải xích sắt chéo (để hở khoảng tâm 12px để vẫn thấy rõ biểu tượng ngọc bên dưới)
        for (int y = 3; y < s - 3; y++)
        {
            for (int x = 3; x < s - 3; x++)
            {
                float dxCenter = x - 23.5f;
                float dyCenter = y - 24.5f;
                float distCenter = Mathf.Sqrt(dxCenter * dxCenter + dyCenter * dyCenter);
                if (distCenter < 9.5f) continue;

                int d1 = Mathf.Abs(x - y);
                int d2 = Mathf.Abs((s - 1 - x) - y);
                int d = Mathf.Min(d1, d2);
                if (d <= 3)
                {
                    int along = (d1 <= d2) ? (x + y) : ((s - 1 - x) + y);
                    bool linkSeam = (along % 8 == 0);
                    if (d == 3 || linkSeam)
                        tex.SetPixel(x, y, ironOutline);
                    else if (d == 0 || (d == 1 && (along % 8 == 3 || along % 8 == 4)))
                        tex.SetPixel(x, y, ironHi);
                    else
                        tex.SetPixel(x, y, ironMid);
                }
            }
        }

        // Vẽ ổ khóa pixel nhỏ gọn ở cạnh dưới trung tâm (x=18..29, y=4..18)
        for (int y = 12; y <= 18; y++)
        {
            for (int x = 20; x <= 27; x++)
            {
                bool shackleRing = (y == 18 && x >= 21 && x <= 26)
                    || (y >= 13 && y <= 17 && (x == 20 || x == 21 || x == 26 || x == 27));
                if (shackleRing)
                {
                    bool outer = (x == 20 || x == 27 || y == 18);
                    tex.SetPixel(x, y, outer ? ironOutline : ironHi);
                }
            }
        }

        for (int y = 4; y <= 13; y++)
        {
            for (int x = 18; x <= 29; x++)
            {
                bool edge = (x == 18 || x == 29 || y == 4 || y == 13);
                bool innerRim = (x == 19 || x == 28 || y == 5 || y == 12);
                if (edge) tex.SetPixel(x, y, ironOutline);
                else if (innerRim) tex.SetPixel(x, y, lockGold);
                else tex.SetPixel(x, y, lockBody);
            }
        }
        // Lỗ khóa phát sáng tím ở giữa ổ khóa
        tex.SetPixel(23, 9, lockKeyhole);
        tex.SetPixel(24, 9, lockKeyhole);
        tex.SetPixel(23, 8, lockKeyhole);
        tex.SetPixel(24, 8, lockKeyhole);
        tex.SetPixel(23, 7, lockGold);
        tex.SetPixel(24, 7, lockGold);

        tex.Apply();
        s_cachedChainLockSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        s_cachedChainLockSprite.name = "ProceduralCursedChainLock";
        return s_cachedChainLockSprite;
    }

    private static Sprite GetOrCreateDigitBadgeSprite(int digit)
    {
        if (s_cachedDigitBadgeSprites == null)
        {
            s_cachedDigitBadgeSprites = new Sprite[10];
        }

        int d = Mathf.Clamp(digit, 0, 9);
        if (s_cachedDigitBadgeSprites[d] != null) return s_cachedDigitBadgeSprites[d];

        const int s = 16;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color border = new Color(0.88f, 0.58f, 1.00f, 1f);
        Color fill = new Color(0.14f, 0.08f, 0.24f, 0.96f);
        Color fg = Color.white;

        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                if (r > 7.4f) tex.SetPixel(x, y, clear);
                else if (r > 5.9f) tex.SetPixel(x, y, border);
                else tex.SetPixel(x, y, fill);
            }
        }

        // Bitmap 3x5 cực nét cho các chữ số 0..9
        string[][] glyphs = new string[][]
        {
            new[] { "111", "101", "101", "101", "111" }, // 0
            new[] { "010", "110", "010", "010", "111" }, // 1
            new[] { "111", "001", "111", "100", "111" }, // 2
            new[] { "111", "001", "111", "001", "111" }, // 3
            new[] { "101", "101", "111", "001", "001" }, // 4
            new[] { "111", "100", "111", "001", "111" }, // 5
            new[] { "111", "100", "111", "101", "111" }, // 6
            new[] { "111", "001", "001", "010", "010" }, // 7
            new[] { "111", "101", "111", "101", "111" }, // 8
            new[] { "111", "101", "111", "001", "111" }  // 9
        };

        string[] g = glyphs[d];
        for (int row = 0; row < 5; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                if (g[row][col] == '1')
                {
                    int px = 5 + col * 2;
                    int py = 12 - row * 2;
                    tex.SetPixel(px, py, fg);
                    tex.SetPixel(px + 1, py, fg);
                    tex.SetPixel(px, py - 1, fg);
                    tex.SetPixel(px + 1, py - 1, fg);
                }
            }
        }

        tex.Apply();
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 58f);
        sp.name = $"ProceduralTurnBadge_{d}";
        s_cachedDigitBadgeSprites[d] = sp;
        return sp;
    }

    public void Init(GemData data, Vector2Int gridPos)
    {
        StopHintPulse();
        SetLocked(0);
        _gemData = data;
        gridPosition = gridPos;
        transform.localScale = Vector3.one;

        if (_spriteRenderer != null && _gemData != null)
        {
            _spriteRenderer.sprite = _gemData.gemSprite;
            _spriteRenderer.color = Color.white;
        }
    }

    private void OnDisable()
    {
        StopHintPulse();
        SetLocked(0);
    }

    public GemData GetGemData() => _gemData;
}
