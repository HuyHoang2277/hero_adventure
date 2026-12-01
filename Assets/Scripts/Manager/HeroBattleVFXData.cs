using UnityEngine;

/// <summary>
/// Lưu trữ các chuỗi sprite VFX cho bộ kỹ năng HeroBattle (AOE & ULT Single),
/// được nạp từ Resources/HeroBattleVFX.asset.
/// </summary>
public class HeroBattleVFXData : ScriptableObject
{
    public Sprite[] fxAoeFrames;
    public Sprite[] fxSingleProjectileFrames;
    public Sprite[] fxSingleHitFrames;
    public Sprite[] fxHurtFrames;
}
