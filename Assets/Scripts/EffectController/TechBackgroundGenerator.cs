// SmoothTechBackground.cs
using UnityEngine;
using System.Collections.Generic;

public class SmoothTechBackground : MonoBehaviour
{
    [Header("Player Reference")]
    public Transform player;
    
    [Header("Element Settings")]
    public int elementCount = 50;
    public Vector2 elementSizeRange = new Vector2(0.3f, 1.2f);
    public Color[] colorPalette = new Color[]
    {
        new Color(0, 0.8f, 1f, 0.7f),
        new Color(0.2f, 1f, 1f, 0.7f),
        new Color(0, 0.5f, 1f, 0.7f),
        new Color(0.8f, 0.2f, 1f, 0.7f)
    };
    
    [Header("Spawn Settings")]
    public float spawnRadius = 15f;
    public float minSpawnRadius = 3f;
    public float spawnRate = 2f;
    public float maxSpawnDistance = 25f;
    
    [Header("Movement Settings")]
    public float moveSpeedMin = 0.2f;
    public float moveSpeedMax = 0.8f;
    public float amplitudeMin = 0.5f;
    public float amplitudeMax = 2f;
    public float rotationSpeedMin = 10f;
    public float rotationSpeedMax = 60f;
    
    [Header("Enhanced Parallax Settings")]
    public float parallaxStrength = 0.8f; // 增强视差强度
    public bool enableLayeredParallax = true;
    public int parallaxLayers = 5;
    public float minParallaxFactor = 0.2f; // 最远层的视差因子
    public float maxParallaxFactor = 1.0f; // 最近层的视差因子
    
    [Header("Smooth Appearance")]
    public float fadeInDuration = 2f;
    public float scaleInDuration = 1.5f;
    public AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    private List<GameObject> elements = new List<GameObject>();
    private Vector3 lastPlayerPosition;
    private float spawnTimer = 0f;
    private int currentElementCount = 0;

    void Start()
    {
        // 自动查找玩家
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                player = playerObj.transform;
            else
                Debug.LogWarning("Player reference not set and no GameObject with 'Player' tag found!");
        }
        
        lastPlayerPosition = player != null ? player.position : Vector3.zero;
        
        // 初始创建部分元素
        CreateInitialElements();
    }
    
    void CreateInitialElements()
    {
        int initialCount = Mathf.Min(elementCount / 2, 20);
        for (int i = 0; i < initialCount; i++)
        {
            CreateElement();
            currentElementCount++;
        }
    }
    
    void Update()
    {
        if (player == null) return;
        
        // 渐进式生成元素
        if (currentElementCount < elementCount)
        {
            spawnTimer += Time.deltaTime;
            if (spawnTimer >= 1f / spawnRate)
            {
                spawnTimer = 0f;
                CreateElement();
                currentElementCount++;
            }
        }
            
        // 应用增强的视差效果
        Vector3 playerMovementDelta = player.position - lastPlayerPosition;
        
        foreach (GameObject element in elements)
        {
            if (element != null)
            {
                SmoothFloatingElement behavior = element.GetComponent<SmoothFloatingElement>();
                if (behavior != null)
                {
                    // 增强视差效果 - 使用平方关系使效果更明显
                    float parallaxEffect = (1f - behavior.parallaxFactor) * parallaxStrength;
                    // 添加非线性变换，使视差效果更明显
                    parallaxEffect = Mathf.Pow(parallaxEffect, 0.7f);
                    
                    behavior.startPosition -= playerMovementDelta * parallaxEffect;
                }
            }
        }
        
        lastPlayerPosition = player.position;
        
        // 检查并重新生成超出范围太远的元素
        CleanupDistantElements();
    }
    
    void CleanupDistantElements()
    {
        for (int i = elements.Count - 1; i >= 0; i--)
        {
            GameObject element = elements[i];
            if (element == null)
            {
                elements.RemoveAt(i);
                currentElementCount--;
                continue;
            }
            
            float distanceToPlayer = Vector3.Distance(element.transform.position, player.position);
            if (distanceToPlayer > maxSpawnDistance)
            {
                SmoothFloatingElement behavior = element.GetComponent<SmoothFloatingElement>();
                if (behavior != null && !behavior.IsFadingOut())
                {
                    behavior.FadeOutAndDestroy(1f);
                    elements.RemoveAt(i);
                    currentElementCount--;
                }
            }
        }
    }
    
    void CreateElement()
    {
        GameObject element = new GameObject($"TechElement_{System.Guid.NewGuid()}");
        element.transform.SetParent(transform);
        
        Vector3 spawnPosition = GetSpawnPositionAroundPlayer();
        element.transform.position = spawnPosition;
        element.transform.localScale = Vector3.zero;
        
        // 添加精灵渲染器
        SpriteRenderer spriteRenderer = element.AddComponent<SpriteRenderer>();
        
        // 创建科技感图形
        Sprite sprite = CreateTechSprite(Random.Range(0, 4));
        if (sprite != null)
            spriteRenderer.sprite = sprite;
        
        // 随机颜色
        Color elementColor = colorPalette[Random.Range(0, colorPalette.Length)];
        elementColor.a = 0f;
        spriteRenderer.color = elementColor;
        
        // 设置增强的深度计算
        float depth = CalculateEnhancedDepth(spawnPosition);
        
        // 添加平滑浮动行为
        SmoothFloatingElement behavior = element.AddComponent<SmoothFloatingElement>();
        behavior.moveSpeed = Random.Range(moveSpeedMin, moveSpeedMax);
        behavior.amplitude = Random.Range(amplitudeMin, amplitudeMax);
        behavior.rotationSpeed = Random.Range(rotationSpeedMin, rotationSpeedMax);
        behavior.startPosition = spawnPosition;
        behavior.parallaxFactor = depth;
        behavior.player = player;
        behavior.targetAlpha = Random.Range(0.4f, 0.8f);
        
        // 启动淡入和缩放动画
        behavior.FadeIn(fadeInDuration, scaleInDuration, fadeCurve);
        
        // 根据深度设置渲染顺序
        spriteRenderer.sortingOrder = Mathf.RoundToInt(depth * 20) - 20; // 增加排序范围
        
        elements.Add(element);
    }
    
    Vector3 GetSpawnPositionAroundPlayer()
    {
        Vector3 playerPos = player != null ? player.position : Vector3.zero;
    
        Vector2 randomDir = Random.insideUnitCircle.normalized;
        // 调整生成范围，让更多元素生成在较近的位置
        float randomDist = Random.Range(minSpawnRadius, spawnRadius * 0.8f); // 减少最大距离
    
        return playerPos + new Vector3(randomDir.x, randomDir.y, 0) * randomDist;
    }
    
    float CalculateEnhancedDepth(Vector3 position)
    {
        if (player == null) return 1f;
            
        float distanceToPlayer = Vector3.Distance(position, player.position);
        float normalizedDistance = Mathf.Clamp01((distanceToPlayer - minSpawnRadius) / (spawnRadius - minSpawnRadius));
        
        if (enableLayeredParallax && parallaxLayers > 1)
        {
            // 分层视差 - 创建更明显的层次感
            int layer = Mathf.FloorToInt(normalizedDistance * parallaxLayers);
            layer = Mathf.Clamp(layer, 0, parallaxLayers - 1);
            
            // 使用非线性映射，使层次感更明显
            float layerFactor = (float)layer / (parallaxLayers - 1);
            return Mathf.Lerp(maxParallaxFactor, minParallaxFactor, layerFactor);
        }
        else
        {
            // 平滑视差
            return Mathf.Lerp(maxParallaxFactor, minParallaxFactor, normalizedDistance);
        }
    }
    
    Sprite CreateTechSprite(int shapeType)
    {
        int textureSize = 64;
        Texture2D texture = new Texture2D(textureSize, textureSize);
        
        // 清空纹理
        for (int x = 0; x < textureSize; x++)
        {
            for (int y = 0; y < textureSize; y++)
            {
                texture.SetPixel(x, y, Color.clear);
            }
        }
        
        Vector2 center = new Vector2(textureSize / 2, textureSize / 2);
        float maxDist = textureSize / 2;
        
        switch (shapeType)
        {
            case 0: // 圆环
                CreateRing(texture, center, maxDist * 0.4f, maxDist * 0.3f);
                break;
            case 1: // 十字
                CreateCross(texture, center, maxDist * 0.4f, maxDist * 0.1f);
                break;
            case 2: // 菱形
                CreateDiamond(texture, center, maxDist * 0.4f);
                break;
            case 3: // 六边形
                CreateHexagon(texture, center, maxDist * 0.4f);
                break;
        }
        
        texture.Apply();
        texture.filterMode = FilterMode.Bilinear;
        
        return Sprite.Create(texture, new Rect(0, 0, textureSize, textureSize), new Vector2(0.5f, 0.5f));
    }
    
    void CreateRing(Texture2D texture, Vector2 center, float outerRadius, float innerRadius)
    {
        for (int x = 0; x < texture.width; x++)
        {
            for (int y = 0; y < texture.height; y++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                if (dist <= outerRadius && dist >= innerRadius)
                {
                    float edge = 1f - Mathf.Abs(dist - (outerRadius + innerRadius) / 2f) / ((outerRadius - innerRadius) / 2f);
                    edge = Mathf.Clamp01(edge);
                    texture.SetPixel(x, y, new Color(1, 1, 1, edge));
                }
            }
        }
    }
    
    void CreateCross(Texture2D texture, Vector2 center, float size, float thickness)
    {
        for (int x = 0; x < texture.width; x++)
        {
            for (int y = 0; y < texture.height; y++)
            {
                Vector2 pos = new Vector2(x, y);
                float dx = Mathf.Abs(pos.x - center.x);
                float dy = Mathf.Abs(pos.y - center.y);
                
                bool inHorizontal = (dy <= thickness && dx <= size);
                bool inVertical = (dx <= thickness && dy <= size);
                
                if (inHorizontal || inVertical)
                {
                    float edge = 1f;
                    if (inHorizontal)
                        edge = Mathf.Min(edge, 1f - Mathf.Abs(dy) / thickness);
                    if (inVertical)
                        edge = Mathf.Min(edge, 1f - Mathf.Abs(dx) / thickness);
                    
                    texture.SetPixel(x, y, new Color(1, 1, 1, edge));
                }
            }
        }
    }
    
    void CreateDiamond(Texture2D texture, Vector2 center, float size)
    {
        for (int x = 0; x < texture.width; x++)
        {
            for (int y = 0; y < texture.height; y++)
            {
                Vector2 pos = new Vector2(x, y) - center;
                float diamondValue = Mathf.Abs(pos.x / size) + Mathf.Abs(pos.y / size);
                
                if (diamondValue <= 1f)
                {
                    float edge = 1f - diamondValue;
                    edge = Mathf.Pow(edge, 0.5f);
                    texture.SetPixel(x, y, new Color(1, 1, 1, edge));
                }
            }
        }
    }
    
    void CreateHexagon(Texture2D texture, Vector2 center, float size)
    {
        for (int x = 0; x < texture.width; x++)
        {
            for (int y = 0; y < texture.height; y++)
            {
                Vector2 pos = new Vector2(x, y) - center;
                
                Vector2 q = new Vector2(
                    Mathf.Abs(pos.x),
                    Mathf.Abs(pos.y * 0.866025f + pos.x * 0.5f)
                );
                
                float hexDist = Mathf.Max(
                    q.x * 0.866025f + q.y * 0.5f,
                    q.y
                ) - size * 0.5f;
                
                if (hexDist <= 0)
                {
                    float edge = 1f - Mathf.Clamp01(-hexDist / 5f);
                    texture.SetPixel(x, y, new Color(1, 1, 1, edge));
                }
            }
        }
    }
}