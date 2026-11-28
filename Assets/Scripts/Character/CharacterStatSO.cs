using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacterInfo", menuName = "ScriptableObjects/CharacterInfo")]
public class CharacterInfoSO : ScriptableObject
{
    [Header("Health & Defense")]
    public float maxHealth = 100f;
    public float baseShield = 10f;
    public float baseBlockRate = 5f;

    [Header("Offense")]
    public float baseDamage = 10f;
    public float baseCritRate = 5f;
    public float baseCritDamage = 50f;

    [Header("Other Attribute")]
    public RuntimeAnimatorController characterAnim;
    public Sprite defaultCharacterSprite;

    [Header("Visual Tuning (Optional)")]
    public Sprite portraitSprite;
    public bool needsRuntimeShadow = false;
    public Vector2 shadowLocalOffset = new Vector2(0f, -0.37f);
    public Vector2 shadowLocalScale = new Vector2(0.76f, 0.24f);
}