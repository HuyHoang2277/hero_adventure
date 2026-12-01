using UnityEngine;
using UnityEngine.UI;

// Chay lap mot day sprite tren UI Image hoac SpriteRenderer.
// Tinh frame theo thoi gian chung nen cac lop luon dong bo.
public class SpriteLoop : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 12f;

    Image image;
    SpriteRenderer spriteRenderer;

    void Awake()
    {
        image = GetComponent<Image>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        int i = (int)(Time.unscaledTimeAsDouble * fps % frames.Length);
        if (image != null) image.sprite = frames[i];
        if (spriteRenderer != null) spriteRenderer.sprite = frames[i];
    }
}
