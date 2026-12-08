using System.Collections;
using UnityEngine;

/// <summary>
/// Quản lý tập trung VFX hạt 2D (dùng chung 1 ParticleSystem + Emit(), không Instantiate mỗi lần nổ),
/// Hit-Stop trên unscaled time (tôn trọng 2x Speed và Pause) và phản hồi rung thiết bị.
/// </summary>
public class CombatVFXManager : MonoBehaviour
{
    private static CombatVFXManager instance;

    public static CombatVFXManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<CombatVFXManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("CombatVFXManager");
                    instance = go.AddComponent<CombatVFXManager>();
                }
            }
            return instance;
        }
    }

    private ParticleSystem burstParticles;
    private Material particleMaterial;

    private Coroutine hitStopCoroutine;
    private float hitStopEndRealtime = 0f;
    private HeroBattleVFXData heroBattleVfxData;
    private Sprite[] cachedBringerSpellFrames;
    private Sprite[] cachedDragonFireballFrames;
    private Sprite[] cachedDemonSoulBreathFrames;
    private Sprite cachedBoulderSprite;
    private Sprite cachedShockwaveRingSprite;
    private Coroutine cameraShakeCoroutine;
    private Vector3 cameraRestPosition;
    private bool hasCameraRestPosition = false;

    private HeroBattleVFXData GetHeroBattleVfxData()
    {
        if (heroBattleVfxData == null)
        {
            heroBattleVfxData = Resources.Load<HeroBattleVFXData>("HeroBattleVFX");
        }
        return heroBattleVfxData;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        InitializeParticleSystem();
    }

    private void InitializeParticleSystem()
    {
        if (burstParticles != null) return;

        GameObject psObj = new GameObject("Pooled2DBurstVFX");
        psObj.transform.SetParent(transform, false);

        burstParticles = psObj.AddComponent<ParticleSystem>();
        burstParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = burstParticles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.30f, 0.50f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.gravityModifier = 0.65f;
        main.maxParticles = 240;

        var emission = burstParticles.emission;
        emission.enabled = false; // Chỉ phát bằng Emit() có kiểm soát

        var shape = burstParticles.shape;
        shape.enabled = false;

        // Thu nhỏ mượt về 0 để hạt không biến mất đột ngột (vfx.md)
        var sizeOverLifetime = burstParticles.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve shrinkCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.7f, 0.7f),
            new Keyframe(1f, 0f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, shrinkCurve);

        var colorOverLifetime = burstParticles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fadeGrad = new Gradient();
        fadeGrad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fadeGrad);

        ParticleSystemRenderer psr = psObj.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                particleMaterial = new Material(spriteShader);
                psr.material = particleMaterial;
            }
            psr.sortingLayerName = "Gem";
            psr.sortingOrder = 15;
        }
    }

    public void PlayGemBurst(Vector3 worldPos, Color gemColor, int count = 10)
    {
        if (burstParticles == null) InitializeParticleSystem();
        if (burstParticles == null) return;

        Color brightTint = Color.Lerp(gemColor, Color.white, 0.25f);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float speed = Random.Range(1.5f, 3.3f);
            Vector3 velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 0.6f, 0f);

            var emitParams = new ParticleSystem.EmitParams
            {
                position = worldPos + new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(-0.12f, 0.12f), 0f),
                velocity = velocity,
                startColor = (i % 3 == 0) ? brightTint : gemColor,
                startSize = Random.Range(0.09f, 0.16f),
                startLifetime = Random.Range(0.28f, 0.48f)
            };
            burstParticles.Emit(emitParams, 1);
        }
    }

    public void PlayHitImpact(Vector3 worldPos, bool isCritical)
    {
        if (burstParticles == null) InitializeParticleSystem();
        if (burstParticles == null) return;

        int count = isCritical ? 16 : 9;
        Color primary = isCritical ? new Color(1f, 0.30f, 0.22f, 1f) : new Color(1f, 0.85f, 0.35f, 1f);
        Color accent = new Color(1f, 0.96f, 0.78f, 1f);

        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float speed = isCritical ? Random.Range(2.4f, 4.8f) : Random.Range(1.6f, 3.2f);
            Vector3 velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 0.5f, 0f);

            var emitParams = new ParticleSystem.EmitParams
            {
                position = worldPos + new Vector3(0f, 0.15f, 0f),
                velocity = velocity,
                startColor = (i % 2 == 0) ? primary : accent,
                startSize = isCritical ? Random.Range(0.11f, 0.20f) : Random.Range(0.08f, 0.13f),
                startLifetime = isCritical ? Random.Range(0.32f, 0.52f) : Random.Range(0.22f, 0.38f)
            };
            burstParticles.Emit(emitParams, 1);
        }
    }

    public void PlaySupportSparkle(Vector3 worldPos, Color tint)
    {
        if (burstParticles == null) InitializeParticleSystem();
        if (burstParticles == null) return;

        for (int i = 0; i < 8; i++)
        {
            Vector3 velocity = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(1.2f, 2.5f), 0f);
            var emitParams = new ParticleSystem.EmitParams
            {
                position = worldPos + new Vector3(Random.Range(-0.28f, 0.28f), Random.Range(-0.15f, 0.25f), 0f),
                velocity = velocity,
                startColor = tint,
                startSize = Random.Range(0.08f, 0.14f),
                startLifetime = Random.Range(0.35f, 0.55f)
            };
            burstParticles.Emit(emitParams, 1);
        }
    }

    public void PlaySkillBurst(Vector3 worldPos, Color primaryColor)
    {
        if (burstParticles == null) InitializeParticleSystem();
        if (burstParticles == null) return;

        Color accent = Color.Lerp(primaryColor, Color.white, 0.45f);
        for (int i = 0; i < 24; i++)
        {
            float angle = (Mathf.PI * 2f * i) / 24f + Random.Range(-0.12f, 0.12f);
            float speed = Random.Range(2.6f, 5.4f);
            Vector3 velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 0.45f, 0f);
            var emitParams = new ParticleSystem.EmitParams
            {
                position = worldPos + new Vector3(0f, 0.15f, 0f),
                velocity = velocity,
                startColor = (i % 2 == 0) ? primaryColor : accent,
                startSize = Random.Range(0.12f, 0.22f),
                startLifetime = Random.Range(0.35f, 0.58f)
            };
            burstParticles.Emit(emitParams, 1);
        }
    }

    /// <summary>
    /// Hit-stop tập trung trên unscaled time — tự khôi phục đúng tốc độ 1x/2x của BattleManager và không đè Pause.
    /// </summary>
    public void TriggerHitStop(float unscaledDuration = 0.055f)
    {
        if (BattleManager.Instance != null &&
            (BattleManager.Instance.CurrentState == GameState.Paused ||
             BattleManager.Instance.CurrentState == GameState.Finished))
        {
            return;
        }

        float clampedDuration = Mathf.Clamp(unscaledDuration, 0.02f, 0.10f);
        hitStopEndRealtime = Mathf.Max(hitStopEndRealtime, Time.realtimeSinceStartup + clampedDuration);

        if (hitStopCoroutine == null && isActiveAndEnabled)
        {
            hitStopCoroutine = StartCoroutine(HitStopRoutine());
        }
    }

    private IEnumerator HitStopRoutine()
    {
        Time.timeScale = 0.05f;

        while (Time.realtimeSinceStartup < hitStopEndRealtime)
        {
            if (BattleManager.Instance != null && BattleManager.Instance.CurrentState == GameState.Paused)
            {
                hitStopCoroutine = null;
                yield break;
            }
            yield return null;
        }

        hitStopCoroutine = null;
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.ApplyCurrentTimeScale();
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    public void TriggerHaptic(long milliseconds = 35)
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.Vibrate(milliseconds);
        }
    }

    public void PlayAoeSkillEffect(Vector3 worldPos)
    {
        HeroBattleVFXData data = GetHeroBattleVfxData();
        if (data != null && data.fxAoeFrames != null && data.fxAoeFrames.Length > 0 && isActiveAndEnabled)
        {
            StartCoroutine(PlaySpriteSequenceRoutine(data.fxAoeFrames, worldPos, 12f, 1.05f, 30));
        }
    }

    public void PlaySingleProjectileAndHit(Vector3 fromPos, Vector3 toPos, float travelTime = 0.18f)
    {
        HeroBattleVFXData data = GetHeroBattleVfxData();
        if (data == null || !isActiveAndEnabled) return;

        if (data.fxSingleProjectileFrames != null && data.fxSingleProjectileFrames.Length > 0)
        {
            StartCoroutine(PlayProjectileAndHitRoutine(
                data.fxSingleProjectileFrames,
                data.fxSingleHitFrames,
                fromPos,
                toPos,
                travelTime));
        }
        else if (data.fxSingleHitFrames != null && data.fxSingleHitFrames.Length > 0)
        {
            StartCoroutine(PlaySpriteSequenceRoutine(data.fxSingleHitFrames, toPos, 14f, 0.95f, 32));
        }
    }

    public void PlayHurtFx(Vector3 worldPos)
    {
        HeroBattleVFXData data = GetHeroBattleVfxData();
        if (data != null && data.fxHurtFrames != null && data.fxHurtFrames.Length > 0 && isActiveAndEnabled)
        {
            StartCoroutine(PlaySpriteSequenceRoutine(data.fxHurtFrames, worldPos, 14f, 0.95f, 32));
        }
    }

    public IEnumerator PlayBoulderThrowRoutine(Vector3 fromPos, Vector3 toBoardPos, float flightDuration = 0.44f)
    {
        if (!isActiveAndEnabled) yield break;

        GameObject boulderObj = new GameObject("BossBoulderProjectile");
        Vector3 startPos = fromPos + new Vector3(-0.15f, 0.45f, 0f);
        boulderObj.transform.position = startPos;
        boulderObj.transform.localScale = Vector3.one * 0.82f;

        SpriteRenderer sr = boulderObj.AddComponent<SpriteRenderer>();
        sr.sprite = GetOrCreateBoulderSprite();
        sr.sortingLayerName = "Gem";
        sr.sortingOrder = 25;

        float dur = Mathf.Max(0.18f, flightDuration);
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            Vector3 pos = Vector3.Lerp(startPos, toBoardPos, t);
            float arcHeight = Mathf.Sin(t * Mathf.PI) * 1.45f;
            pos.y += arcHeight;
            boulderObj.transform.position = pos;
            boulderObj.transform.Rotate(0f, 0f, 680f * Time.deltaTime);
            float scl = Mathf.Lerp(0.82f, 1.32f, t * t);
            boulderObj.transform.localScale = new Vector3(scl, scl, 1f);
            yield return null;
        }

        Destroy(boulderObj);

        PlayBoulderImpactBurst(toBoardPos);
        StartCoroutine(PlayShockwaveRingRoutine(toBoardPos, new Color(0.95f, 0.66f, 0.28f, 0.95f), 0.35f, 2.25f, 0.28f, "Gem", 22));
        TriggerCameraShake(0.24f, 0.14f);
        TriggerHitStop(0.052f);
        TriggerHaptic(55);
    }

    public void PlayBoulderImpactBurst(Vector3 worldPos)
    {
        if (burstParticles == null) InitializeParticleSystem();
        if (burstParticles == null) return;

        Color rockDark = new Color(0.42f, 0.36f, 0.30f, 1f);
        Color rockLight = new Color(0.76f, 0.68f, 0.56f, 1f);
        Color ember = new Color(1.00f, 0.58f, 0.20f, 1f);

        for (int i = 0; i < 28; i++)
        {
            float angle = (Mathf.PI * 2f * i) / 28f + Random.Range(-0.18f, 0.18f);
            float speed = Random.Range(2.2f, 5.2f);
            Vector3 velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 0.65f, 0f);
            Color col = (i % 4 == 0) ? ember : ((i % 2 == 0) ? rockLight : rockDark);

            var emitParams = new ParticleSystem.EmitParams
            {
                position = worldPos + new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(-0.22f, 0.22f), 0f),
                velocity = velocity,
                startColor = col,
                startSize = Random.Range(0.11f, 0.24f),
                startLifetime = Random.Range(0.32f, 0.58f)
            };
            burstParticles.Emit(emitParams, 1);
        }
    }

    public void PlayBringerSpellEffect(Vector3 targetFloorPos, float scale = 1.48f, float fps = 16f)
    {
        if (!isActiveAndEnabled) return;
        Sprite[] frames = GetOrLoadBringerSpellFrames();
        if (frames == null || frames.Length == 0)
        {
            PlaySkillBurst(targetFloorPos + Vector3.up * 0.4f, new Color(0.74f, 0.32f, 1.00f, 1f));
            return;
        }
        StartCoroutine(PlayBringerSpellRoutine(frames, targetFloorPos, fps, scale));
    }

    private IEnumerator PlayBringerSpellRoutine(Sprite[] frames, Vector3 targetFloorPos, float fps, float scale)
    {
        GameObject obj = new GameObject("BringerSpellVFX");
        obj.transform.position = targetFloorPos;
        obj.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Character";
        sr.sortingOrder = 34;

        float frameDuration = 1f / Mathf.Max(1f, fps);
        for (int i = 0; i < frames.Length; i++)
        {
            sr.sprite = frames[i];
            if (i == 6)
            {
                StartCoroutine(PlayShockwaveRingRoutine(
                    targetFloorPos + new Vector3(0f, 0.05f, 0f),
                    new Color(0.78f, 0.34f, 1.00f, 0.90f),
                    0.25f,
                    1.35f,
                    0.26f,
                    "Character",
                    30));
                TriggerCameraShake(0.20f, 0.11f);
            }
            yield return new WaitForSeconds(frameDuration);
        }

        Destroy(obj);
    }

    private Sprite[] GetOrLoadBringerSpellFrames()
    {
        if (cachedBringerSpellFrames != null && cachedBringerSpellFrames.Length > 0)
        {
            return cachedBringerSpellFrames;
        }

        Sprite[] preSliced = Resources.LoadAll<Sprite>("VFX/BringerOfDeath_Spell");
        if (preSliced != null && preSliced.Length >= 16)
        {
            System.Array.Sort(preSliced, (a, b) => a.rect.x.CompareTo(b.rect.x));
            cachedBringerSpellFrames = preSliced;
            return cachedBringerSpellFrames;
        }

        Texture2D tex = Resources.Load<Texture2D>("VFX/BringerOfDeath_Spell");
        if (tex == null) return null;

        tex.filterMode = FilterMode.Point;
        const int frameCount = 16;
        int frameW = tex.width / frameCount;
        int frameH = tex.height;
        if (frameW <= 0 || frameH <= 0) return null;

        Sprite[] sliced = new Sprite[frameCount];
        for (int i = 0; i < frameCount; i++)
        {
            sliced[i] = Sprite.Create(
                tex,
                new Rect(i * frameW, 0f, frameW, frameH),
                new Vector2(0.5f, 0.0f),
                32f);
            sliced[i].name = $"BringerSpell_Runtime_{i}";
        }
        cachedBringerSpellFrames = sliced;
        return cachedBringerSpellFrames;
    }

    public IEnumerator PlayDragonFireballVolleyRoutine(Vector3 dragonPos, Vector3 targetPos, float travelTime = 0.32f)
    {
        if (!isActiveAndEnabled) yield break;
        Sprite[] frames = GetOrLoadDragonFireballFrames();
        Vector3 mouthPos = dragonPos + new Vector3(-0.72f, 0.24f, 0f);
        Vector3 hitPos = targetPos + new Vector3(0f, 0.12f, 0f);

        // Bắn nối tiếp 3 quả cầu lửa tạo cảm giác luồng hơi thở rồng dữ dội
        StartCoroutine(PlaySingleFireballRoutine(frames, mouthPos, hitPos + new Vector3(0f, 0.10f, 0f), travelTime, 1.25f));
        yield return new WaitForSeconds(0.07f);
        StartCoroutine(PlaySingleFireballRoutine(frames, mouthPos + new Vector3(0f, -0.06f, 0f), hitPos, travelTime, 1.38f));
        yield return new WaitForSeconds(0.07f);
        yield return StartCoroutine(PlaySingleFireballRoutine(frames, mouthPos + new Vector3(0f, 0.04f, 0f), hitPos + new Vector3(0f, -0.06f, 0f), travelTime, 1.18f));

        StartCoroutine(PlayShockwaveRingRoutine(hitPos, new Color(1.00f, 0.44f, 0.10f, 0.94f), 0.30f, 1.55f, 0.28f, "Character", 33));
        TriggerCameraShake(0.24f, 0.14f);
    }

    private IEnumerator PlaySingleFireballRoutine(Sprite[] frames, Vector3 fromPos, Vector3 toPos, float travelTime, float scale)
    {
        GameObject obj = new GameObject("DragonFireballVFX");
        obj.transform.position = fromPos;
        obj.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Character";
        sr.sortingOrder = 35;

        Vector3 dir = toPos - fromPos;
        if (dir.sqrMagnitude > 0.001f)
        {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            obj.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        Color fireCol = new Color(1.00f, 0.48f, 0.12f, 1f);
        float dur = Mathf.Max(0.12f, travelTime);
        float elapsed = 0f;
        float trailTimer = 0f;

        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            trailTimer += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            obj.transform.position = Vector3.Lerp(fromPos, toPos, t);

            if (frames != null && frames.Length > 0)
            {
                int idx = Mathf.FloorToInt(elapsed * 16f) % frames.Length;
                sr.sprite = frames[idx];
            }
            else
            {
                sr.sprite = GetOrCreateShockwaveRingSprite();
                sr.color = fireCol;
            }

            if (trailTimer >= 0.045f)
            {
                trailTimer = 0f;
                PlayGemBurst(obj.transform.position, fireCol, 3);
            }
            yield return null;
        }

        PlayGemBurst(toPos, fireCol, 9);
        Destroy(obj);
    }

    public void PlayEmberBoltEffect(Vector3 fromPos, Vector3 toPos, Color tint, float travelTime = 0.28f)
    {
        if (!isActiveAndEnabled) return;
        StartCoroutine(PlayEmberBoltRoutine(fromPos, toPos, tint, travelTime));
    }

    private IEnumerator PlayEmberBoltRoutine(Vector3 fromPos, Vector3 toPos, Color tint, float travelTime)
    {
        Sprite[] frames = GetOrLoadDragonFireballFrames();
        GameObject obj = new GameObject("EmberDetonationBolt");
        obj.transform.position = fromPos;
        obj.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Gem";
        sr.sortingOrder = 26;
        sr.color = Color.Lerp(Color.white, tint, 0.45f);

        Vector3 dir = toPos - fromPos;
        if (dir.sqrMagnitude > 0.001f)
        {
            obj.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        float dur = Mathf.Max(0.12f, travelTime);
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            Vector3 p = Vector3.Lerp(fromPos, toPos, t);
            p.y += Mathf.Sin(t * Mathf.PI) * 0.45f;
            obj.transform.position = p;
            if (frames != null && frames.Length > 0)
            {
                sr.sprite = frames[Mathf.FloorToInt(elapsed * 16f) % frames.Length];
            }
            else
            {
                sr.sprite = GetOrCreateShockwaveRingSprite();
            }
            yield return null;
        }

        PlayGemBurst(toPos, tint, 8);
        Destroy(obj);
    }

    private Sprite[] GetOrLoadDragonFireballFrames()
    {
        if (cachedDragonFireballFrames != null && cachedDragonFireballFrames.Length > 0)
        {
            return cachedDragonFireballFrames;
        }

        Sprite[] preSliced = Resources.LoadAll<Sprite>("VFX/DragonFireball");
        if (preSliced != null && preSliced.Length >= 3)
        {
            System.Array.Sort(preSliced, (a, b) => a.rect.x.CompareTo(b.rect.x));
            cachedDragonFireballFrames = preSliced;
            return cachedDragonFireballFrames;
        }

        Texture2D tex = Resources.Load<Texture2D>("VFX/DragonFireball");
        if (tex == null) return null;

        tex.filterMode = FilterMode.Point;
        const int frameCount = 3;
        int frameW = tex.width / frameCount;
        int frameH = tex.height;
        if (frameW <= 0 || frameH <= 0) return null;

        Sprite[] sliced = new Sprite[frameCount];
        for (int i = 0; i < frameCount; i++)
        {
            sliced[i] = Sprite.Create(
                tex,
                new Rect(i * frameW, 0f, frameW, frameH),
                new Vector2(0.5f, 0.5f),
                40f);
            sliced[i].name = $"DragonFireball_Runtime_{i}";
        }
        cachedDragonFireballFrames = sliced;
        return cachedDragonFireballFrames;
    }

    /// <summary>
    /// Luồng lửa linh hồn xanh Quỷ Vương: 2 tia hồn lao từ miệng Quỷ Vương sang Hero rồi bùng nổ 5 frame DemonSoulBreath ngay dưới chân Hero.
    /// </summary>
    public IEnumerator PlayDemonSoulBreathSequenceRoutine(Vector3 demonPos, Vector3 targetPos)
    {
        if (!isActiveAndEnabled) yield break;

        Vector3 mouthPos = demonPos + new Vector3(-0.56f, 0.36f, 0f);
        Vector3 hitCenter = targetPos + new Vector3(0f, 0.14f, 0f);
        Vector3 hitFloor = targetPos + new Vector3(0f, -0.34f, 0f);
        Color cyanSoul = new Color(0.28f, 0.94f, 1.00f, 1f);
        Color violetSoul = new Color(0.56f, 0.24f, 1.00f, 1f);

        StartCoroutine(PlaySoulBoltRoutine(mouthPos, hitCenter + new Vector3(0f, 0.08f, 0f), cyanSoul, 0.22f, 0.34f));
        yield return new WaitForSeconds(0.06f);
        StartCoroutine(PlaySoulBoltRoutine(mouthPos + new Vector3(0f, -0.06f, 0f), hitCenter, violetSoul, 0.22f, 0.22f));
        yield return new WaitForSeconds(0.16f);

        Sprite[] frames = GetOrLoadDemonSoulBreathFrames();
        if (frames != null && frames.Length > 0)
        {
            GameObject obj = new GameObject("DemonSoulBreathVFX");
            obj.transform.position = hitFloor;
            obj.transform.localScale = new Vector3(1.16f, 1.16f, 1f);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "Character";
            sr.sortingOrder = 36;

            float frameDuration = 1f / 11f;
            for (int i = 0; i < frames.Length; i++)
            {
                sr.sprite = frames[i];
                if (i == 1)
                {
                    StartCoroutine(PlayShockwaveRingRoutine(hitCenter, new Color(0.32f, 0.94f, 1.00f, 0.92f), 0.32f, 1.72f, 0.30f, "Character", 34));
                    PlayGemBurst(hitCenter, cyanSoul, 14);
                    TriggerCameraShake(0.26f, 0.16f);
                }
                yield return new WaitForSeconds(frameDuration);
            }

            Destroy(obj);
        }
        else
        {
            StartCoroutine(PlayShockwaveRingRoutine(hitCenter, cyanSoul, 0.30f, 1.65f, 0.28f, "Character", 34));
            PlaySkillBurst(hitCenter, cyanSoul);
            TriggerCameraShake(0.24f, 0.15f);
            yield return new WaitForSeconds(0.24f);
        }
    }

    public void PlaySoulBoltEffect(Vector3 fromPos, Vector3 toPos, Color tint, float travelTime = 0.28f)
    {
        if (!isActiveAndEnabled) return;
        StartCoroutine(PlaySoulBoltRoutine(fromPos, toPos, tint, travelTime, 0.42f));
    }

    private IEnumerator PlaySoulBoltRoutine(Vector3 fromPos, Vector3 toPos, Color tint, float travelTime, float arcHeight)
    {
        GameObject obj = new GameObject("SoulBoltVFX");
        obj.transform.position = fromPos;
        obj.transform.localScale = new Vector3(0.46f, 0.46f, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = GetOrCreateShockwaveRingSprite();
        sr.sortingLayerName = "Character";
        sr.sortingOrder = 35;
        sr.color = tint;

        float dur = Mathf.Max(0.12f, travelTime);
        float elapsed = 0f;
        float trailTimer = 0f;

        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            trailTimer += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            Vector3 p = Vector3.Lerp(fromPos, toPos, t);
            p.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
            obj.transform.position = p;
            obj.transform.Rotate(0f, 0f, 420f * Time.deltaTime);

            if (trailTimer >= 0.045f)
            {
                trailTimer = 0f;
                PlayGemBurst(p, tint, 2);
            }
            yield return null;
        }

        PlayGemBurst(toPos, tint, 8);
        Destroy(obj);
    }

    private Sprite[] GetOrLoadDemonSoulBreathFrames()
    {
        if (cachedDemonSoulBreathFrames != null && cachedDemonSoulBreathFrames.Length > 0)
        {
            return cachedDemonSoulBreathFrames;
        }

        Sprite[] preSliced = Resources.LoadAll<Sprite>("VFX/DemonSoulBreath");
        if (preSliced != null && preSliced.Length >= 5)
        {
            System.Array.Sort(preSliced, (a, b) => a.rect.x.CompareTo(b.rect.x));
            cachedDemonSoulBreathFrames = preSliced;
            return cachedDemonSoulBreathFrames;
        }

        Texture2D tex = Resources.Load<Texture2D>("VFX/DemonSoulBreath");
        if (tex == null) return null;

        tex.filterMode = FilterMode.Point;
        const int frameCount = 5;
        int frameW = tex.width / frameCount;
        int frameH = tex.height;
        if (frameW <= 0 || frameH <= 0) return null;

        Sprite[] sliced = new Sprite[frameCount];
        for (int i = 0; i < frameCount; i++)
        {
            sliced[i] = Sprite.Create(
                tex,
                new Rect(i * frameW, 0f, frameW, frameH),
                new Vector2(0.5f, 0.14f),
                54f);
            sliced[i].name = $"DemonSoulBreath_Runtime_{i}";
        }
        cachedDemonSoulBreathFrames = sliced;
        return cachedDemonSoulBreathFrames;
    }

    public void TriggerCameraShake(float duration = 0.22f, float magnitude = 0.12f)
    {
        if (!isActiveAndEnabled) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        if (!hasCameraRestPosition)
        {
            cameraRestPosition = cam.transform.position;
            hasCameraRestPosition = true;
        }

        if (cameraShakeCoroutine != null)
        {
            StopCoroutine(cameraShakeCoroutine);
            cam.transform.position = cameraRestPosition;
        }
        cameraShakeCoroutine = StartCoroutine(CameraShakeRoutine(cam, duration, magnitude));
    }

    private IEnumerator CameraShakeRoutine(Camera cam, float duration, float magnitude)
    {
        float elapsed = 0f;
        while (elapsed < duration && cam != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float decay = 1f - Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
            float ox = Random.Range(-1f, 1f) * magnitude * decay;
            float oy = Random.Range(-1f, 1f) * magnitude * decay;
            cam.transform.position = cameraRestPosition + new Vector3(ox, oy, 0f);
            yield return null;
        }

        if (cam != null)
        {
            cam.transform.position = cameraRestPosition;
        }
        cameraShakeCoroutine = null;
    }

    private IEnumerator PlayShockwaveRingRoutine(
        Vector3 worldPos,
        Color tint,
        float startScale,
        float endScale,
        float duration,
        string sortingLayer,
        int sortingOrder)
    {
        GameObject ringObj = new GameObject("ImpactShockwaveRing");
        ringObj.transform.position = worldPos;
        ringObj.transform.localScale = Vector3.one * startScale;

        SpriteRenderer sr = ringObj.AddComponent<SpriteRenderer>();
        sr.sprite = GetOrCreateShockwaveRingSprite();
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = sortingOrder;
        sr.color = tint;

        float dur = Mathf.Max(0.08f, duration);
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float easeOut = 1f - (1f - t) * (1f - t);
            float s = Mathf.Lerp(startScale, endScale, easeOut);
            ringObj.transform.localScale = new Vector3(s, s, 1f);
            Color c = tint;
            c.a = tint.a * (1f - t);
            sr.color = c;
            yield return null;
        }

        Destroy(ringObj);
    }

    private Sprite GetOrCreateBoulderSprite()
    {
        if (cachedBoulderSprite != null) return cachedBoulderSprite;

        const int s = 32;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color outline = new Color(0.14f, 0.11f, 0.09f, 1f);
        Color darkStone = new Color(0.36f, 0.31f, 0.27f, 1f);
        Color midStone = new Color(0.56f, 0.50f, 0.43f, 1f);
        Color lightStone = new Color(0.76f, 0.70f, 0.60f, 1f);
        Color magmaCrack = new Color(0.98f, 0.56f, 0.16f, 1f);

        float cx = 15.5f;
        float cy = 15.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = x - cx;
                float dy = y - cy;
                float angle = Mathf.Atan2(dy, dx);
                float jag = 1.6f * Mathf.Sin(angle * 5f + 0.4f) + 0.9f * Mathf.Cos(angle * 7f);
                float radius = 12.2f + jag;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                if (dist > radius)
                {
                    tex.SetPixel(x, y, clear);
                }
                else if (dist > radius - 1.5f)
                {
                    tex.SetPixel(x, y, outline);
                }
                else
                {
                    bool crack = (Mathf.Abs(x - y) <= 1 && dist < 8.5f) || (Mathf.Abs((x - 16) + (y - 16) * 2) <= 1 && x > 14 && dist < 9.5f);
                    if (crack) tex.SetPixel(x, y, magmaCrack);
                    else if (dx + dy > 5f) tex.SetPixel(x, y, lightStone);
                    else if (dx + dy < -5f) tex.SetPixel(x, y, darkStone);
                    else tex.SetPixel(x, y, midStone);
                }
            }
        }
        tex.Apply();

        cachedBoulderSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
        cachedBoulderSprite.name = "ProceduralBossBoulder";
        return cachedBoulderSprite;
    }

    private Sprite GetOrCreateShockwaveRingSprite()
    {
        if (cachedShockwaveRingSprite != null) return cachedShockwaveRingSprite;

        const int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float ring = Mathf.Exp(-Mathf.Pow((r - 0.82f) / 0.11f, 2f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(ring)));
            }
        }
        tex.Apply();

        cachedShockwaveRingSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        cachedShockwaveRingSprite.name = "ProceduralShockwaveRing";
        return cachedShockwaveRingSprite;
    }

    private IEnumerator PlayProjectileAndHitRoutine(
        Sprite[] projectileFrames,
        Sprite[] hitFrames,
        Vector3 fromPos,
        Vector3 toPos,
        float travelTime)
    {
        GameObject obj = new GameObject("HeroSingleProjectileVFX");
        obj.transform.position = fromPos;
        obj.transform.localScale = new Vector3(0.90f, 0.90f, 1f);
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Character";
        sr.sortingOrder = 32;

        Vector3 dir = toPos - fromPos;
        if (dir.sqrMagnitude > 0.001f)
        {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            obj.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        float duration = Mathf.Max(0.08f, travelTime);
        float elapsed = 0f;
        float fps = 14f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            obj.transform.position = Vector3.Lerp(fromPos, toPos, t);
            int idx = Mathf.FloorToInt(elapsed * fps) % projectileFrames.Length;
            sr.sprite = projectileFrames[idx];
            yield return null;
        }

        Destroy(obj);

        if (hitFrames != null && hitFrames.Length > 0)
        {
            yield return StartCoroutine(PlaySpriteSequenceRoutine(hitFrames, toPos, 14f, 0.95f, 34));
        }
    }

    private IEnumerator PlaySpriteSequenceRoutine(Sprite[] frames, Vector3 worldPos, float fps, float scale, int sortingOrder)
    {
        if (frames == null || frames.Length == 0) yield break;

        GameObject obj = new GameObject("HeroSkillVFX");
        obj.transform.position = worldPos;
        obj.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Character";
        sr.sortingOrder = sortingOrder;

        float frameDuration = 1f / Mathf.Max(1f, fps);
        for (int i = 0; i < frames.Length; i++)
        {
            sr.sprite = frames[i];
            yield return new WaitForSeconds(frameDuration);
        }

        Destroy(obj);
    }

    private void OnDestroy()
    {
        if (particleMaterial != null) Destroy(particleMaterial);
        if (instance == this) instance = null;
    }
}
