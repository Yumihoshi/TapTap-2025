// SmoothFloatingElement.cs
using UnityEngine;
using System.Collections;

public class SmoothFloatingElement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed;
    public float amplitude;
    public float rotationSpeed;
    public Vector3 startPosition;
    public float parallaxFactor = 1f;
    public Transform player;
    public float targetAlpha = 0.7f;
    
    private float timeOffset;
    private SpriteRenderer spriteRenderer;
    private Vector3 basePosition;
    private Vector3 targetScale;
    private bool isFadingIn = false;
    private bool isFadingOut = false;
    private Coroutine fadeCoroutine;
    
    void Start()
    {
        timeOffset = Random.Range(0f, 100f);
        spriteRenderer = GetComponent<SpriteRenderer>();
        
        // 确保spriteRenderer不为空
        if (spriteRenderer == null)
        {
            Debug.LogError("SpriteRenderer is missing on " + gameObject.name);
            enabled = false;
            return;
        }
        
        basePosition = startPosition;
        
        // 设置目标大小
        float randomSize = Random.Range(0.3f, 1.2f);
        targetScale = Vector3.one * randomSize;
    }
    
    public void FadeIn(float fadeDuration, float scaleDuration, AnimationCurve curve)
    {
        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);
            
        fadeCoroutine = StartCoroutine(FadeInRoutine(fadeDuration, scaleDuration, curve));
    }
    
    public void FadeOutAndDestroy(float fadeDuration)
    {
        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);
            
        fadeCoroutine = StartCoroutine(FadeOutRoutine(fadeDuration));
    }
    
    public bool IsFadingOut()
    {
        return isFadingOut;
    }
    
    private IEnumerator FadeInRoutine(float fadeDuration, float scaleDuration, AnimationCurve curve)
    {
        // 安全检查
        if (spriteRenderer == null || transform == null)
        {
            Debug.LogWarning("FadeInRoutine: Component is null, stopping coroutine");
            yield break;
        }
        
        isFadingIn = true;
        
        float fadeElapsed = 0f;
        float scaleElapsed = 0f;
        Color currentColor = spriteRenderer.color;
        
        while ((fadeElapsed < fadeDuration || scaleElapsed < scaleDuration) && 
               spriteRenderer != null && transform != null)
        {
            // 淡入
            if (fadeElapsed < fadeDuration)
            {
                fadeElapsed += Time.deltaTime;
                float fadeT = Mathf.Clamp01(fadeElapsed / fadeDuration);
                float curveValue = curve.Evaluate(fadeT);
                currentColor.a = Mathf.Lerp(0f, targetAlpha, curveValue);
                spriteRenderer.color = currentColor;
            }
            
            // 缩放
            if (scaleElapsed < scaleDuration)
            {
                scaleElapsed += Time.deltaTime;
                float scaleT = Mathf.Clamp01(scaleElapsed / scaleDuration);
                float curveValue = curve.Evaluate(scaleT);
                transform.localScale = Vector3.Lerp(Vector3.zero, targetScale, curveValue);
            }
            
            yield return null;
        }
        
        // 确保最终状态正确（再次检查组件是否存在）
        if (spriteRenderer != null && transform != null)
        {
            currentColor.a = targetAlpha;
            spriteRenderer.color = currentColor;
            transform.localScale = targetScale;
        }
        
        isFadingIn = false;
    }
    
    private IEnumerator FadeOutRoutine(float fadeDuration)
    {
        // 安全检查
        if (spriteRenderer == null || transform == null)
        {
            Debug.LogWarning("FadeOutRoutine: Component is null, stopping coroutine");
            yield break;
        }
        
        isFadingOut = true;
        
        float elapsed = 0f;
        Color startColor = spriteRenderer.color;
        Vector3 startScale = transform.localScale;
        
        while (elapsed < fadeDuration && spriteRenderer != null && transform != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            
            // 淡出
            Color currentColor = startColor;
            currentColor.a = Mathf.Lerp(startColor.a, 0f, t);
            spriteRenderer.color = currentColor;
            
            // 缩小
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            
            yield return null;
        }
        
        // 销毁对象前再次检查
        if (gameObject != null)
            Destroy(gameObject);
    }
    
    void Update()
    {
        // 如果组件为空，直接返回
        if (spriteRenderer == null || transform == null) return;
        
        // 如果正在淡入或淡出，不执行正常运动
        if (isFadingIn || isFadingOut) return;
        
        float time = Time.time + timeOffset;
        
        // 基础浮动运动 - 增强视差对运动的影响
        float parallaxAdjustedSpeed = moveSpeed * (0.5f + 0.5f * parallaxFactor);
        float parallaxAdjustedAmplitude = amplitude * (0.3f + 0.7f * parallaxFactor);
        
        float moveX = Mathf.Sin(time * parallaxAdjustedSpeed) * parallaxAdjustedAmplitude;
        float moveY = Mathf.Cos(time * parallaxAdjustedSpeed * 0.7f) * parallaxAdjustedAmplitude * 0.5f;
        
        Vector3 floatOffset = new Vector3(moveX, moveY, 0);
        
        // 应用位置
        transform.position = basePosition + floatOffset;
        
        // 旋转 - 增强视差对旋转的影响
        float parallaxAdjustedRotation = rotationSpeed * (0.3f + 0.7f * parallaxFactor);
        transform.Rotate(0, 0, parallaxAdjustedRotation * Time.deltaTime);
        
        // 脉动透明度
        float pulse = (Mathf.Sin(time * moveSpeed * 1.5f) + 1f) * 0.5f;
        float alphaVariation = 0.1f;
        float alpha = targetAlpha * (0.9f + alphaVariation * pulse);
        
        Color color = spriteRenderer.color;
        color.a = alpha;
        spriteRenderer.color = color;
        
        // 轻微的尺寸变化
        float scalePulse = 1f + 0.05f * Mathf.Sin(time * moveSpeed * 0.5f);
        transform.localScale = targetScale * scalePulse;
    }
    
    void OnDestroy()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
    }
}