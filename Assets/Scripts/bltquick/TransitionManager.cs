using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AdvancedImageTransition : MonoBehaviour
{
    [Header("转场时间设置")]
    public float fadeInDuration = 2.0f;
    public float titleDisplayTime = 3.0f;
    public float fadeOutDuration = 2.0f;
    public string nextSceneName = "MainScene";
    
    [Header("UI组件")]
    public Image fadeImage;
    public Image titleImage;
    
    [Header("标题动画效果")]
    public bool enableScaleAnimation = true;    // 是否启用缩放动画
    public float titleStartScale = 0.8f;        // 标题开始缩放
    public float titleEndScale = 1.0f;          // 标题结束缩放
    
    [Header("音效")]
    public AudioSource audioSource;
    public AudioClip fadeInSound;
    public AudioClip fadeOutSound;
    
    private Vector3 originalTitleScale;
    
    private void Start()
    {
        // 保存标题原始缩放
        if (titleImage != null)
        {
            originalTitleScale = titleImage.transform.localScale;
        }
        
        StartCoroutine(EnhancedImageTransition());
    }
    
    private IEnumerator EnhancedImageTransition()
    {
        // 初始化
        InitializeEnhancedTransition();
        yield return null;
        
        // 第一步：渐变进入显示标题
        yield return StartCoroutine(EnhancedFadeFromBlack());
        
        // 第二步：显示标题
        yield return new WaitForSeconds(titleDisplayTime);
        
        // 第三步：渐变退出
        yield return StartCoroutine(EnhancedFadeToBlack());
        
        // 第四步：加载场景
        LoadNextSceneAsync();
    }
    
    private void InitializeEnhancedTransition()
    {
        // 黑屏
        fadeImage.color = Color.black;
        
        // 隐藏标题
        if (titleImage != null)
        {
            titleImage.color = new Color(1, 1, 1, 0);
            
            // 设置起始缩放（如果启用动画）
            if (enableScaleAnimation)
            {
                titleImage.transform.localScale = originalTitleScale * titleStartScale;
            }
        }
    }
    
    private IEnumerator EnhancedFadeFromBlack()
    {
        // 播放进入音效
        if (audioSource != null && fadeInSound != null)
        {
            audioSource.PlayOneShot(fadeInSound);
        }
        
        float timer = 0f;
        
        while (timer < fadeInDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / fadeInDuration;
            
            // 计算缓动进度（可选）
            float easedProgress = EaseOutCubic(progress);
            
            // 渐变黑屏
            float fadeAlpha = Mathf.Lerp(1f, 0f, easedProgress);
            fadeImage.color = new Color(0, 0, 0, fadeAlpha);
            
            // 渐变显示标题
            if (titleImage != null)
            {
                float titleAlpha = Mathf.Lerp(0f, 1f, easedProgress);
                titleImage.color = new Color(1, 1, 1, titleAlpha);
                
                // 标题缩放动画
                if (enableScaleAnimation)
                {
                    float scale = Mathf.Lerp(titleStartScale, titleEndScale, easedProgress);
                    titleImage.transform.localScale = originalTitleScale * scale;
                }
            }
            
            yield return null;
        }
        
        // 确保最终状态
        fadeImage.color = new Color(0, 0, 0, 0);
        if (titleImage != null)
        {
            titleImage.color = Color.white;
            if (enableScaleAnimation)
            {
                titleImage.transform.localScale = originalTitleScale * titleEndScale;
            }
        }
    }
    
    private IEnumerator EnhancedFadeToBlack()
    {
        // 播放退出音效
        if (audioSource != null && fadeOutSound != null)
        {
            audioSource.PlayOneShot(fadeOutSound);
        }
        
        float timer = 0f;
        
        while (timer < fadeOutDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / fadeOutDuration;
            
            // 计算缓动进度
            float easedProgress = EaseInCubic(progress);
            
            // 渐变到黑屏
            float fadeAlpha = Mathf.Lerp(0f, 1f, easedProgress);
            fadeImage.color = new Color(0, 0, 0, fadeAlpha);
            
            // 渐变隐藏标题
            if (titleImage != null)
            {
                float titleAlpha = Mathf.Lerp(1f, 0f, easedProgress);
                titleImage.color = new Color(1, 1, 1, titleAlpha);
                
                // 可选的退出缩放动画
                if (enableScaleAnimation)
                {
                    float scale = Mathf.Lerp(titleEndScale, titleEndScale * 0.9f, easedProgress);
                    titleImage.transform.localScale = originalTitleScale * scale;
                }
            }
            
            yield return null;
        }
        
        fadeImage.color = Color.black;
    }
    
    // 缓动函数
    private float EaseOutCubic(float x)
    {
        return 1f - Mathf.Pow(1f - x, 3f);
    }
    
    private float EaseInCubic(float x)
    {
        return x * x * x;
    }
    
    private void LoadNextSceneAsync()
    {
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            // 使用异步加载避免卡顿
            StartCoroutine(LoadSceneAsync());
        }
        else
        {
            Debug.LogWarning("下一个场景名称未设置！");
        }
    }
    
    private IEnumerator LoadSceneAsync()
    {
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(nextSceneName);
        asyncLoad.allowSceneActivation = false;
        
        // 等待黑屏完全显示
        while (fadeImage.color.a < 0.99f)
        {
            yield return null;
        }
        
        // 等待场景加载
        while (asyncLoad.progress < 0.9f)
        {
            yield return null;
        }
        
        // 激活场景
        asyncLoad.allowSceneActivation = true;
    }
}