using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;

public class LevelUI : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.Button levelButton;
    [SerializeField] private UnityEngine.UI.Image bgImage;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private List<UnityEngine.UI.Image> listStars;
    [SerializeField] private Sprite filledStarSprite;
    [SerializeField] private Sprite emptyStarSprite;

    private int levelIndex;
    private Sprite cachedDefaultEmptyStar;
    private Vector3 cachedBaseScale = Vector3.one;
    private bool hasCachedDefaults = false;
    private Tween frontierPulseTween;

    private void Awake()
    {
        CacheDefaults();
    }

    private void CacheDefaults()
    {
        if (hasCachedDefaults) return;
        hasCachedDefaults = true;
        cachedBaseScale = transform.localScale;
        if (cachedBaseScale.sqrMagnitude < 0.0001f) cachedBaseScale = Vector3.one;

        if (emptyStarSprite != null)
        {
            cachedDefaultEmptyStar = emptyStarSprite;
        }
        else if (listStars != null)
        {
            for (int i = 0; i < listStars.Count; i++)
            {
                if (listStars[i] != null && listStars[i].sprite != null && listStars[i].sprite != filledStarSprite)
                {
                    cachedDefaultEmptyStar = listStars[i].sprite;
                    break;
                }
            }
        }
    }

    public void Setup(int index, bool isUnlocked, Sprite lockedSprite, Sprite unlockedSprite)
    {
        Setup(index, index + 1, isUnlocked, lockedSprite, unlockedSprite, false);
    }

    public void Setup(
        int globalLevelIndex,
        int displayLevelNumber,
        bool isUnlocked,
        Sprite lockedSprite,
        Sprite unlockedSprite,
        bool isCurrentFrontier)
    {
        CacheDefaults();
        levelIndex = globalLevelIndex;

        if (levelButton != null)
        {
            levelButton.interactable = isUnlocked;
            levelButton.onClick.RemoveAllListeners();
            levelButton.onClick.AddListener(OnClicked);
        }

        if (bgImage != null && lockedSprite != null && unlockedSprite != null)
        {
            bgImage.sprite = isUnlocked ? unlockedSprite : lockedSprite;
        }

        if (levelText != null)
        {
            levelText.gameObject.SetActive(isUnlocked);
            levelText.text = displayLevelNumber.ToString();
        }

        if (listStars != null && listStars.Count > 0)
        {
            int earnedStars = DataManager.Instance != null ? DataManager.Instance.GameData.GetLevelStar(levelIndex) : 0;
            for (int i = 0; i < listStars.Count; i++)
            {
                if (listStars[i] == null) continue;
                listStars[i].gameObject.SetActive(isUnlocked);

                if (isUnlocked && i < earnedStars && filledStarSprite != null)
                {
                    listStars[i].sprite = filledStarSprite;
                    listStars[i].color = Color.white;
                }
                else if (cachedDefaultEmptyStar != null)
                {
                    listStars[i].sprite = cachedDefaultEmptyStar;
                    listStars[i].color = new Color(1f, 1f, 1f, 0.72f);
                }
                else
                {
                    listStars[i].color = new Color(0.25f, 0.25f, 0.30f, 0.65f);
                }
            }
        }

        ApplyFrontierPulse(isUnlocked && isCurrentFrontier);
    }

    private void ApplyFrontierPulse(bool active)
    {
        if (frontierPulseTween != null)
        {
            frontierPulseTween.Kill();
            frontierPulseTween = null;
        }
        transform.localScale = cachedBaseScale;

        if (active && gameObject.activeInHierarchy)
        {
            frontierPulseTween = transform
                .DOScale(cachedBaseScale * 1.07f, 0.72f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }
    }

    private void OnClicked()
    {
        AudioManager.Instance?.PlaySoundButtonClick();
        GameSceneManager.Instance.OnLevelNodeClicked(levelIndex);
    }

    private void OnDisable()
    {
        if (frontierPulseTween != null)
        {
            frontierPulseTween.Kill();
            frontierPulseTween = null;
        }
        transform.localScale = cachedBaseScale;
    }

    private void OnDestroy()
    {
        if (frontierPulseTween != null) frontierPulseTween.Kill();
        if (levelButton != null)
        {
            levelButton.onClick.RemoveAllListeners();
        }
    }
}
