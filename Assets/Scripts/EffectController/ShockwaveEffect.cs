using UnityEngine;
using UnityEngine.Pool;

public class ShockwaveEffect : HoshiVerseFramework.Base.VFX.VFXBaseEntityWithPool
{
    [Header("冲击波参数")]
    public float startRadius = 0f;
    public float endRadius = 1f;
    public float duration = 1f;
    public Color waveColor = Color.white;
    public AnimationCurve radiusCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AnimationCurve alphaCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
    
    private Material material;
    private float currentTime = 0f;
    private bool isPlaying = false;

    protected  void Awake()
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            material = renderer.material;
        }
    }

    void Start()
    {
        // 确保材质参数初始化
        if (material != null)
        {
            material.SetFloat("_Radius", startRadius);
            material.SetColor("_Color", waveColor);
        }
    }

    void Update()
    {
        if (!isPlaying) return;

        currentTime += Time.deltaTime;
        float progress = currentTime / duration;
        
        if (progress >= 1f)
        {
            // 播放完成，回收到对象池
            isPlaying = false;
            if (pool != null)
            {
                pool.Release(gameObject);
            }
            else
            {
                // 如果没有对象池，直接禁用
                gameObject.SetActive(false);
            }
            return;
        }

        // 更新冲击波效果
        float radius = Mathf.Lerp(startRadius, endRadius, radiusCurve.Evaluate(progress));
        material.SetFloat("_Radius", radius);
        
        // 使用alpha曲线控制透明度
        Color currentColor = waveColor;
        currentColor.a = alphaCurve.Evaluate(progress);
        material.SetColor("_Color", currentColor);
    }

    /// <summary>
    /// 播放冲击波
    /// </summary>
    public void Play()
    {
        currentTime = 0f;
        isPlaying = true;
        gameObject.SetActive(true);
        
        if (material != null)
        {
            material.SetFloat("_Radius", startRadius);
            material.SetColor("_Color", waveColor);
        }
    }

    /// <summary>
    /// 带参数的播放方法
    /// </summary>
    public void Play(Vector3 position, Color? color = null, float customDuration = -1f, 
                    float customStartRadius = -1f, float customEndRadius = -1f)
    {
        transform.position = position;
        
        if (color.HasValue)
            waveColor = color.Value;
            
        if (customDuration > 0)
            duration = customDuration;
            
        if (customStartRadius >= 0)
            startRadius = customStartRadius;
            
        if (customEndRadius >= 0)
            endRadius = customEndRadius;
        
        Play();
    }

    /// <summary>
    /// 使用基类的延迟执行方法自动回收
    /// </summary>
    public void PlayWithAutoRecycle()
    {
        Play();
        
        // 使用基类的延迟执行方法，在duration后自动回收
        ExecuteDelay(duration, () => 
        {
            if (pool != null)
            {
                pool.Release(gameObject);
            }
        });
    }

    /// <summary>
    /// 当对象被激活时调用（从对象池取出）
    /// </summary>
    void OnEnable()
    {
        // 重置状态，准备播放
        currentTime = 0f;
        isPlaying = false; // 等待Play()调用
        
        // 确保材质参数重置
        if (material != null)
        {
            material.SetFloat("_Radius", startRadius);
            material.SetColor("_Color", waveColor);
        }
    }

    /// <summary>
    /// 当对象被禁用时调用（回收到对象池）
    /// </summary>
    void OnDisable()
    {
        isPlaying = false;
        currentTime = 0f;
    }

    /// <summary>
    /// 强制回收对象
    /// </summary>
    public void ForceRecycle()
    {
        if (pool != null)
        {
            pool.Release(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}