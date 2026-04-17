using UnityEngine;

public class UIParallaxEffect : MonoBehaviour
{
    [Header("外框元素")]
    public RectTransform[] borderRects; // 三个外边框
    [Header("外框视差参数")]
    public float[] borderStrengths = new float[3] { 8f, 10f, 12f }; // 每个边框不同强度
    public float[] borderMaxRanges = new float[3] { 20f, 30f, 40f }; // 每个边框不同最大移动范围

    [Header("中间元素")]
    public RectTransform centerRect;    // 中间图像
    public float centerStrength = 20f;  // 中间图像移动强度
    public float centerMaxRange = 50f;  // 中间图像最大移动范围（像素）

    private Vector2 canvasSize;
    private Vector3[] borderOriginalPositions;
    private Vector3 centerOriginalPosition;

    void Start()
    {
        borderOriginalPositions = new Vector3[borderRects.Length];
        for (int i = 0; i < borderRects.Length; i++)
        {
            borderOriginalPositions[i] = borderRects[i].anchoredPosition;
        }
        centerOriginalPosition = centerRect.anchoredPosition;

        Canvas canvas = GetComponentInParent<Canvas>();
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        canvasSize = canvasRect.sizeDelta;
    }

    void Update()
    {
        Vector2 mousePos = Input.mousePosition;
        Vector2 normPos = new Vector2(
            (mousePos.x / Screen.width) * 2f - 1f,
            (mousePos.y / Screen.height) * 2f - 1f
        );

        // 外框：每个边框单独计算视差
        for (int i = 0; i < borderRects.Length; i++)
        {
            float strength = borderStrengths.Length > i ? borderStrengths[i] : 10f;
            float maxRange = borderMaxRanges.Length > i ? borderMaxRanges[i] : 30f;
            Vector2 borderOffset = normPos * strength;
            borderOffset = Vector2.ClampMagnitude(borderOffset, maxRange);
            borderRects[i].anchoredPosition = borderOriginalPositions[i] + (Vector3)borderOffset;
        }

        // 中间图像
        Vector2 centerOffset = normPos * centerStrength;
        centerOffset = Vector2.ClampMagnitude(centerOffset, centerMaxRange);
        centerRect.anchoredPosition = centerOriginalPosition + (Vector3)centerOffset;
    }
}