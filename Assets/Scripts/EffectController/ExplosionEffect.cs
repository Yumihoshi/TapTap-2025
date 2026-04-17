using UnityEngine;

public class ExplosionEffect : HoshiVerseFramework.Base.VFX.VFXBaseEntityWithPool
{
    [Header("爆炸参数")]
    public float duration = 2f;
    public float autoRecycleDelay = 3f;
    
    private ParticleSystem particleSystem;
    private bool isPlaying = false;
    private float currentTime = 0f;

    protected void Awake()
    {
        particleSystem = GetComponent<ParticleSystem>();
    }

    void Update()
    {
        if (!isPlaying) return;

        currentTime += Time.deltaTime;
        
        // 如果粒子系统播放完毕，自动回收
        if (particleSystem != null && !particleSystem.IsAlive() && currentTime > duration)
        {
            Recycle();
        }
    }

    /// <summary>
    /// 播放爆炸效果
    /// </summary>
    public void Play()
    {
        currentTime = 0f;
        isPlaying = true;
        gameObject.SetActive(true);
        
        if (particleSystem != null)
        {
            particleSystem.Play();
        }
        
        // 设置自动回收
        ExecuteDelay(autoRecycleDelay, Recycle);
    }

    /// <summary>
    /// 回收对象
    /// </summary>
    private void Recycle()
    {
        isPlaying = false;
        currentTime = 0f;
        
        if (pool != null)
        {
            pool.Release(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    void OnEnable()
    {
        // 重置状态
        isPlaying = false;
        currentTime = 0f;
    }

    void OnDisable()
    {
        isPlaying = false;
        currentTime = 0f;
    }
}