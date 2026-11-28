using UnityEngine;
using DG.Tweening;

public class Gem : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _spriteRenderer;
    private GemData _gemData;
    private Tween _hintTween;
    private int _lockedTurns = 0;
    private SpriteRenderer _lockOverlay;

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

    public void SetLocked(int turns)
    {
        _lockedTurns = Mathf.Max(0, turns);
        if (_lockedTurns > 0)
        {
            StopHintPulse();
            EnsureLockOverlay();
            if (_lockOverlay != null)
            {
                _lockOverlay.gameObject.SetActive(true);
                _lockOverlay.color = new Color(0.98f, 0.56f, 0.14f, 0.85f);
            }
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = new Color(0.68f, 0.62f, 0.58f, 1f);
            }
        }
        else
        {
            if (_lockOverlay != null) _lockOverlay.gameObject.SetActive(false);
            if (_spriteRenderer != null) _spriteRenderer.color = Color.white;
        }
    }

    public void TickLockTurn()
    {
        if (_lockedTurns > 0)
        {
            SetLocked(_lockedTurns - 1);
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

        GameObject overlayObj = new GameObject("BossLockOverlay");
        overlayObj.transform.SetParent(transform, false);
        overlayObj.transform.localPosition = Vector3.zero;
        overlayObj.transform.localScale = new Vector3(0.56f, 0.56f, 1f);

        _lockOverlay = overlayObj.AddComponent<SpriteRenderer>();
        Sprite frameSp = MetaUIHelper.GetSkinSprite("slot_selected");
        _lockOverlay.sprite = frameSp != null ? frameSp : CharacterWorldHUD.GetRuntimeWhiteSprite();
        if (_spriteRenderer != null)
        {
            _lockOverlay.sortingLayerID = _spriteRenderer.sortingLayerID;
            _lockOverlay.sortingOrder = _spriteRenderer.sortingOrder + 2;
        }
        else
        {
            _lockOverlay.sortingOrder = 10;
        }
        overlayObj.SetActive(false);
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
