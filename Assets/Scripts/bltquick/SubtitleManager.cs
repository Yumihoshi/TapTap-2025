using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;
using DG.Tweening;

public class SubtitleManager : MonoBehaviour
{
    [System.Serializable]
    public class SubtitleType
    {
        public string typeName;
        public TMP_Text textPrefab;
        public Color textColor = Color.white;
        public float displayDuration = 2f;
        public Vector2 targetPosition = new Vector2(0, 100f);
    }

    [Header("字幕设置")]
    [SerializeField] private SubtitleType fistSubtitle;
    [SerializeField] private SubtitleType bedrockSubtitle;
    
    [Header("动画设置")]
    [SerializeField] private float fadeInDuration = 0.5f;
    [SerializeField] private float fadeOutDuration = 0.5f;
    [SerializeField] private float moveUpAmount = 50f;

    private Dictionary<string, ObjectPool<TMP_Text>> _subtitlePools;
    private Canvas _canvas;

    private void Awake()
    {
        _canvas = GetComponent<Canvas>();
        InitializePools();
    }

    private void InitializePools()
    {
        _subtitlePools = new Dictionary<string, ObjectPool<TMP_Text>>();

        // 创建拳头不够硬字幕的对象池
        _subtitlePools.Add("Fist", new ObjectPool<TMP_Text>(
            createFunc: () => CreateSubtitle(fistSubtitle),
            actionOnGet: (text) => text.gameObject.SetActive(true),
            actionOnRelease: (text) => text.gameObject.SetActive(false),
            actionOnDestroy: (text) => Destroy(text.gameObject),
            collectionCheck: false,
            defaultCapacity: 5,
            maxSize: 10
        ));

        // 创建打到基岩了字幕的对象池
        _subtitlePools.Add("Bedrock", new ObjectPool<TMP_Text>(
            createFunc: () => CreateSubtitle(bedrockSubtitle),
            actionOnGet: (text) => text.gameObject.SetActive(true),
            actionOnRelease: (text) => text.gameObject.SetActive(false),
            actionOnDestroy: (text) => Destroy(text.gameObject),
            collectionCheck: false,
            defaultCapacity: 5,
            maxSize: 10
        ));
    }

    private TMP_Text CreateSubtitle(SubtitleType subtitleType)
    {
        TMP_Text textInstance = Instantiate(subtitleType.textPrefab, transform);
        textInstance.color = new Color(subtitleType.textColor.r, subtitleType.textColor.g, subtitleType.textColor.b, 0);
        return textInstance;
    }

    /// <summary>
    /// 显示"你的拳头不够硬"字幕
    /// </summary>
    public void ShowFistSubtitle()
    {
        ShowSubtitle("Fist", fistSubtitle, "你的拳头不够硬");
    }

    /// <summary>
    /// 显示"你打到基岩了"字幕
    /// </summary>
    public void ShowBedrockSubtitle()
    {
        ShowSubtitle("Bedrock", bedrockSubtitle, "你打到基岩了");
    }

    private void ShowSubtitle(string poolKey, SubtitleType subtitleType, string content)
    {
        if (!_subtitlePools.ContainsKey(poolKey))
        {
            Debug.LogError($"未找到字幕池: {poolKey}");
            return;
        }

        TMP_Text subtitleText = _subtitlePools[poolKey].Get();
        SetupSubtitleAnimation(subtitleText, subtitleType, content);
    }

    private void SetupSubtitleAnimation(TMP_Text subtitleText, SubtitleType subtitleType, string content)
    {
        // 设置文本内容
        subtitleText.text = content;
        subtitleText.color = new Color(subtitleType.textColor.r, subtitleType.textColor.g, subtitleType.textColor.b, 0);

        // 获取初始位置（屏幕下方）
        RectTransform rectTransform = subtitleText.rectTransform;
        Vector2 startPosition = new Vector2(subtitleType.targetPosition.x, -200f);
        rectTransform.anchoredPosition = startPosition;

        // 创建动画序列
        Sequence sequence = DOTween.Sequence();

        // 淡入 + 移动到目标位置
        sequence.Append(subtitleText.DOFade(1f, fadeInDuration));
        sequence.Join(rectTransform.DOAnchorPos(subtitleType.targetPosition, fadeInDuration).SetEase(Ease.OutBack));

        // 停留
        sequence.AppendInterval(subtitleType.displayDuration);

        // 淡出 + 向上移动
        sequence.Append(subtitleText.DOFade(0f, fadeOutDuration));
        sequence.Join(rectTransform.DOAnchorPos(subtitleType.targetPosition + Vector2.up * moveUpAmount, fadeOutDuration).SetEase(Ease.InCubic));

        // 动画完成后回收对象
        sequence.OnComplete(() => ReleaseSubtitle(poolKey: GetPoolKeyFromType(subtitleType), subtitleText));

        sequence.Play();
    }

    private string GetPoolKeyFromType(SubtitleType subtitleType)
    {
        if (subtitleType == fistSubtitle) return "Fist";
        if (subtitleType == bedrockSubtitle) return "Bedrock";
        return string.Empty;
    }

    private void ReleaseSubtitle(string poolKey, TMP_Text subtitleText)
    {
        if (_subtitlePools.ContainsKey(poolKey))
        {
            _subtitlePools[poolKey].Release(subtitleText);
        }
        else
        {
            Destroy(subtitleText.gameObject);
        }
    }

    /// <summary>
    /// 清理所有字幕
    /// </summary>
    public void ClearAllSubtitles()
    {
        foreach (var pool in _subtitlePools.Values)
        {
            pool.Clear();
        }
    }

    private void OnDestroy()
    {
        ClearAllSubtitles();
    }

    #region 调试方法

    [ContextMenu("测试拳头字幕")]
    private void TestFistSubtitle()
    {
        ShowFistSubtitle();
    }

    [ContextMenu("测试基岩字幕")]
    private void TestBedrockSubtitle()
    {
        ShowBedrockSubtitle();
    }

    #endregion
}