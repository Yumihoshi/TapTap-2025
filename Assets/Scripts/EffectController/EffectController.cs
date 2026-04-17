using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using HoshiVerseFramework.Configs;
using HoshiVerseFramework.Components.Factory;

/// <summary>
/// 管理多种特效（冲击波、三种爆炸粒子、震屏、慢动作等）
/// </summary>
public class EffectController : MonoBehaviour
{
    #region Singleton
    private static EffectController _instance;
    public static EffectController Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<EffectController>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("EffectController");
                    _instance = go.AddComponent<EffectController>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }
    #endregion

    [Header("对象池配置")]
    public VFXPoolConfig shockwavePoolConfig;
    public VFXPoolConfig orangeExplosionPoolConfig;  // 橙色爆炸粒子
    public VFXPoolConfig greenExplosionPoolConfig;   // 绿色爆炸粒子
    public VFXPoolConfig metalExplosionPoolConfig;   // 金属色爆炸粒子

    [Header("冲击波默认设置")]
    public Color shockwaveColor = Color.white;
    public float shockwaveDuration = 1f;
    public float shockwaveStartRadius = 0f;
    public float shockwaveEndRadius = 3f;

    [Header("爆炸粒子默认设置")]
    public float defaultExplosionXRotation = 0f; // 默认X轴旋转值
    public float explosionScale = 1f; // 爆炸粒子缩放

    [Header("屏幕震动设置")]
    public float shakeDuration = 0.5f;
    public float shakeMagnitude = 0.1f;

    [Header("时间缩放设置")]
    public float slowMotionTimeScale = 0.2f;
    public float slowMotionDuration = 0.5f;

    // 每种特效的对象池
    private ObjectPoolHandler shockwavePoolHandler;
    private ObjectPoolHandler orangeExplosionPoolHandler;
    private ObjectPoolHandler greenExplosionPoolHandler;
    private ObjectPoolHandler metalExplosionPoolHandler;

    private Coroutine currentShakeCoroutine;
    private Coroutine currentSlowMotionCoroutine;
    private Vector3 originalCameraPosition;
    private Camera mainCamera;

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        InitializePools();
        FindMainCamera();
    }

    void InitializePools()
    {
        // 冲击波对象池
        if (shockwavePoolConfig != null)
            shockwavePoolHandler = new ObjectPoolHandler(shockwavePoolConfig);
        else
            Debug.LogWarning("Shockwave VFXPoolConfig is not assigned!");

        // 橙色爆炸粒子对象池
        if (orangeExplosionPoolConfig != null)
            orangeExplosionPoolHandler = new ObjectPoolHandler(orangeExplosionPoolConfig);
        else
            Debug.LogWarning("Orange Explosion VFXPoolConfig is not assigned!");

        // 绿色爆炸粒子对象池
        if (greenExplosionPoolConfig != null)
            greenExplosionPoolHandler = new ObjectPoolHandler(greenExplosionPoolConfig);
        else
            Debug.LogWarning("Green Explosion VFXPoolConfig is not assigned!");

        // 金属爆炸粒子对象池
        if (metalExplosionPoolConfig != null)
            metalExplosionPoolHandler = new ObjectPoolHandler(metalExplosionPoolConfig);
        else
            Debug.LogWarning("Metal Explosion VFXPoolConfig is not assigned!");
    }

    void FindMainCamera()
    {
        mainCamera = Camera.main;
        if (mainCamera != null)
        {
            originalCameraPosition = mainCamera.transform.localPosition;
        }
    }

    void Update()
    {
        // 摄像机丢失时重新查找
        if (mainCamera == null)
            FindMainCamera();
    }

    #region 冲击波特效
    public GameObject SpawnShockwave(Vector3 pos, Quaternion rot)
    {
        if (shockwavePoolHandler != null)
        {
            GameObject obj = shockwavePoolHandler.Spawn(pos, rot);
            if (obj != null)
            {
                float scale = Random.Range(2.5f, 4f);
                obj.transform.localScale = Vector3.one * scale;
            }
            return obj;
        }
        Debug.LogWarning("ShockwavePoolHandler is not initialized!");
        return null;
    }

    public void PlayShockwave(Vector3 pos, Color? color = null, float duration = -1f,
                              float startRadius = -1f, float endRadius = -1f)
    {
        GameObject shockwave = SpawnShockwave(pos, Quaternion.identity);
        if (shockwave == null) return;

        ShockwaveEffect shockwaveEffect = shockwave.GetComponent<ShockwaveEffect>();
        if (shockwaveEffect != null)
        {
            shockwaveEffect.Play(
                pos,
                color ?? shockwaveColor,
                duration > 0 ? duration : shockwaveDuration,
                startRadius >= 0 ? startRadius : shockwaveStartRadius,
                endRadius >= 0 ? endRadius : shockwaveEndRadius
            );
        }
    }
    #endregion

    #region 橙色爆炸粒子
    public GameObject SpawnOrangeExplosion(Vector3 pos, Quaternion rot)
    {
        if (orangeExplosionPoolHandler != null)
        {
            GameObject obj = orangeExplosionPoolHandler.Spawn(pos, rot);
            if (obj != null)
                obj.transform.localScale = Vector3.one * explosionScale;
            return obj;
        }
        Debug.LogWarning("OrangeExplosionPoolHandler is not initialized!");
        return null;
    }

    public void PlayOrangeExplosion(Vector3 pos, float xRotation = -999f)
    {
        float rotationX = (xRotation == -999f) ? defaultExplosionXRotation : xRotation;
        Quaternion rotation = Quaternion.Euler(rotationX, 90f, -90f);

        GameObject explosion = SpawnOrangeExplosion(pos, rotation);
        if (explosion == null) return;

        ParticleSystem ps = explosion.GetComponent<ParticleSystem>();
        if (ps != null) ps.Play();

        ExplosionEffect effect = explosion.GetComponent<ExplosionEffect>();
        if (effect != null) effect.Play();
    }
    #endregion

    #region 绿色爆炸粒子
    public GameObject SpawnGreenExplosion(Vector3 pos, Quaternion rot)
    {
        if (greenExplosionPoolHandler != null)
        {
            GameObject obj = greenExplosionPoolHandler.Spawn(pos, rot);
            if (obj != null)
                obj.transform.localScale = Vector3.one * explosionScale;
            return obj;
        }
        Debug.LogWarning("GreenExplosionPoolHandler is not initialized!");
        return null;
    }

    public void PlayGreenExplosion(Vector3 pos, float xRotation = -999f)
    {
        float rotationX = (xRotation == -999f) ? defaultExplosionXRotation : xRotation;
        Quaternion rotation = Quaternion.Euler(rotationX, 90f, -90f);

        GameObject explosion = SpawnGreenExplosion(pos, rotation);
        if (explosion == null) return;

        ParticleSystem ps = explosion.GetComponent<ParticleSystem>();
        if (ps != null) ps.Play();

        ExplosionEffect effect = explosion.GetComponent<ExplosionEffect>();
        if (effect != null) effect.Play();
    }
    #endregion

    #region 金属爆炸粒子
    public GameObject SpawnMetalExplosion(Vector3 pos, Quaternion rot)
    {
        if (metalExplosionPoolHandler != null)
        {
            GameObject obj = metalExplosionPoolHandler.Spawn(pos, rot);
            if (obj != null)
                obj.transform.localScale = Vector3.one * explosionScale;
            return obj;
        }
        Debug.LogWarning("MetalExplosionPoolHandler is not initialized!");
        return null;
    }

    public void PlayMetalExplosion(Vector3 pos, float xRotation = -999f)
    {
        float rotationX = (xRotation == -999f) ? defaultExplosionXRotation : xRotation;
        Quaternion rotation = Quaternion.Euler(rotationX, 90f, -90f);

        GameObject explosion = SpawnMetalExplosion(pos, rotation);
        if (explosion == null) return;

        ParticleSystem ps = explosion.GetComponent<ParticleSystem>();
        if (ps != null) ps.Play();

        ExplosionEffect effect = explosion.GetComponent<ExplosionEffect>();
        if (effect != null) effect.Play();
    }
    #endregion

    #region 组合爆炸效果
    /// <summary>
    /// 播放三种爆炸粒子的组合（带冲击波和震屏可选）
    /// </summary>
    public void PlayExplosionCombo(Vector3 pos, int type = 0, float xRotation = -999f, bool withShockwave = true, bool withShake = true)
    {
        // type: 0=橙色, 1=绿色, 2=金属
        switch (type)
        {
            case 1:
                PlayGreenExplosion(pos, xRotation);
                break;
            case 2:
                PlayMetalExplosion(pos, xRotation);
                break;
            default:
                PlayOrangeExplosion(pos, xRotation);
                break;
        }
        if (withShockwave) PlayShockwave(pos);
        if (withShake) ShakeCamera();
    }
    #endregion

    #region 屏幕震动
    public void ShakeCamera(float duration = -1f, float magnitude = -1f)
    {
        if (mainCamera == null) return;
        float shakeDuration = duration > 0 ? duration : this.shakeDuration;
        float shakeMagnitude = magnitude > 0 ? magnitude : this.shakeMagnitude;
        if (currentShakeCoroutine != null)
            StopCoroutine(currentShakeCoroutine);
        currentShakeCoroutine = StartCoroutine(ShakeCoroutine(shakeDuration, shakeMagnitude));
    }

    private IEnumerator ShakeCoroutine(float duration, float magnitude)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;
            mainCamera.transform.localPosition = originalCameraPosition + new Vector3(x, y, 0f);
            elapsed += Time.deltaTime;
            yield return null;
        }
        mainCamera.transform.localPosition = originalCameraPosition;
        currentShakeCoroutine = null;
    }
    #endregion

    #region 时间缩放特效
    public void StartSlowMotion(float timeScale = -1f, float duration = -1f)
    {
        float targetTimeScale = timeScale > 0 ? timeScale : slowMotionTimeScale;
        float targetDuration = duration > 0 ? duration : slowMotionDuration;

        if (currentSlowMotionCoroutine != null)
            StopCoroutine(currentSlowMotionCoroutine);

        currentSlowMotionCoroutine = StartCoroutine(SlowMotionCoroutine(targetTimeScale, targetDuration));
    }

    private IEnumerator SlowMotionCoroutine(float timeScale, float duration)
    {
        Time.timeScale = timeScale;
        Time.fixedDeltaTime = 0.02f * timeScale;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        currentSlowMotionCoroutine = null;
    }

    public void StopSlowMotion()
    {
        if (currentSlowMotionCoroutine != null)
        {
            StopCoroutine(currentSlowMotionCoroutine);
            currentSlowMotionCoroutine = null;
        }
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
    }
    #endregion

    #region 实用方法
    public void ClearAllEffects()
    {
        StopAllCoroutines();
        if (mainCamera != null)
            mainCamera.transform.localPosition = originalCameraPosition;
        StopSlowMotion();
    }
    #endregion
}