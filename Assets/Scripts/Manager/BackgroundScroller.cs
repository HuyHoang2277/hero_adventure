using System.Collections;
using UnityEngine;

public class BackgroundScroller : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform bgRectTransform;

    [Header("Settings")]
    [SerializeField] private float scrollSpeed = 200f;

    [SerializeField] private float tileWidth = 1000f;

    private Coroutine scrollCoroutine;
    private Vector2 startPosition;
    private UnityEngine.UI.Image[] cachedBgImages;
    private Sprite[] defaultImageSprites;
    private Color[] defaultImageColors;
    private SpriteRenderer[] cachedBgRenderers;
    private Sprite[] defaultRendererSprites;
    private Color[] defaultRendererColors;
    private bool hasCachedVisuals = false;

    private void Awake()
    {
        if (bgRectTransform != null)
        {
            startPosition = bgRectTransform.anchoredPosition;
        }
        CacheDefaultVisuals();
    }

    private void CacheDefaultVisuals()
    {
        if (hasCachedVisuals || bgRectTransform == null) return;
        hasCachedVisuals = true;

        cachedBgImages = bgRectTransform.GetComponentsInChildren<UnityEngine.UI.Image>(true);
        defaultImageSprites = new Sprite[cachedBgImages.Length];
        defaultImageColors = new Color[cachedBgImages.Length];
        for (int i = 0; i < cachedBgImages.Length; i++)
        {
            defaultImageSprites[i] = cachedBgImages[i] != null ? cachedBgImages[i].sprite : null;
            defaultImageColors[i] = cachedBgImages[i] != null ? cachedBgImages[i].color : Color.white;
        }

        cachedBgRenderers = bgRectTransform.GetComponentsInChildren<SpriteRenderer>(true);
        defaultRendererSprites = new Sprite[cachedBgRenderers.Length];
        defaultRendererColors = new Color[cachedBgRenderers.Length];
        for (int i = 0; i < cachedBgRenderers.Length; i++)
        {
            defaultRendererSprites[i] = cachedBgRenderers[i] != null ? cachedBgRenderers[i].sprite : null;
            defaultRendererColors[i] = cachedBgRenderers[i] != null ? cachedBgRenderers[i].color : Color.white;
        }
    }

    public void ResetBiomeVisual()
    {
        CacheDefaultVisuals();
        if (cachedBgImages != null)
        {
            for (int i = 0; i < cachedBgImages.Length; i++)
            {
                if (cachedBgImages[i] == null) continue;
                cachedBgImages[i].sprite = defaultImageSprites[i];
                cachedBgImages[i].color = defaultImageColors[i];
            }
        }
        if (cachedBgRenderers != null)
        {
            for (int i = 0; i < cachedBgRenderers.Length; i++)
            {
                if (cachedBgRenderers[i] == null) continue;
                cachedBgRenderers[i].sprite = defaultRendererSprites[i];
                cachedBgRenderers[i].color = defaultRendererColors[i];
            }
        }
    }

    public void ApplyBiomeVisual(Sprite overrideSprite, Color tintColor)
    {
        CacheDefaultVisuals();
        Color effectiveTint = tintColor.a <= 0.01f ? Color.white : tintColor;

        if (cachedBgImages != null)
        {
            for (int i = 0; i < cachedBgImages.Length; i++)
            {
                if (cachedBgImages[i] == null) continue;
                cachedBgImages[i].sprite = overrideSprite != null ? overrideSprite : defaultImageSprites[i];
                cachedBgImages[i].color = effectiveTint;
            }
        }
        if (cachedBgRenderers != null)
        {
            for (int i = 0; i < cachedBgRenderers.Length; i++)
            {
                if (cachedBgRenderers[i] == null) continue;
                cachedBgRenderers[i].sprite = overrideSprite != null ? overrideSprite : defaultRendererSprites[i];
                cachedBgRenderers[i].color = effectiveTint;
            }
        }
    }

    public void Init()
    {
        StopScrolling();
        if (bgRectTransform != null)
        {
            bgRectTransform.anchoredPosition = startPosition;
        }
    }

    public void StartScrolling()
    {
        if (scrollCoroutine == null)
        {
            scrollCoroutine = StartCoroutine(ScrollRoutine());
        }
    }

    public void StopScrolling()
    {
        if (scrollCoroutine != null)
        {
            StopCoroutine(scrollCoroutine);
            scrollCoroutine = null;
        }
    }

    private IEnumerator ScrollRoutine()
    {
        while (true)
        {
            if (bgRectTransform != null)
            {
                bgRectTransform.anchoredPosition += Vector2.left * scrollSpeed * Time.deltaTime;

                if (bgRectTransform.anchoredPosition.x <= startPosition.x - tileWidth)
                {
                    float overshoot = (startPosition.x - tileWidth) - bgRectTransform.anchoredPosition.x;
                    bgRectTransform.anchoredPosition = new Vector2(startPosition.x - overshoot, startPosition.y);
                }
            }
            yield return null;
        }
    }
}