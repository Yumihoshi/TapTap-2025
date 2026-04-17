using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using System.Collections;
using Yumihoshi.Managers;

namespace Yumihoshi.UI
{
    public class CoinUIController : MonoBehaviour
    {
        [Header("UI组件")]
        [LabelText("金币数量文本")] [SerializeField]
        private TextMeshProUGUI coinText;

        [LabelText("金币图标")] [SerializeField]
        private GameObject coinIcon;

        [Header("显示设置")]
        [LabelText("显示格式")] [SerializeField]
        private string displayFormat = "{0}";

        [LabelText("使用千位分隔符")] [SerializeField]
        private bool useThousandsSeparator = false;

        [Header("动画效果")]
        [LabelText("启用数字滚动动画")] [SerializeField]
        private bool useCountAnimation = true;

        [LabelText("数字滚动速度")] [ShowIf("useCountAnimation")] [SerializeField]
        private float countSpeed = 100f;

        [LabelText("获得金币时缩放效果")] [SerializeField]
        private bool useScaleEffect = true;

        // 私有字段
        private int _currentDisplayCoins = 0;
        private bool _isCounting = false;
        private Vector3 _originalCoinIconScale;

        #region Unity生命周期

        private void Awake()
        {
            // 保存原始缩放
            if (coinIcon != null)
                _originalCoinIconScale = coinIcon.transform.localScale;
        }

        private void Start()
        {
            // 订阅金币变化事件
            if (CoinManager.Instance != null)
            {
                CoinManager.Instance.OnCoinsChanged += OnCoinsChanged;
                // 初始化显示
                UpdateCoinDisplay(CoinManager.Instance.GetCurrentCoins(), true);
            }
            else
            {
                Debug.LogError("CoinManager 未找到！");
            }
        }

        private void OnDestroy()
        {
            // 取消订阅
            if (CoinManager.Instance != null)
            {
                CoinManager.Instance.OnCoinsChanged -= OnCoinsChanged;
            }
        }

        private void Update()
        {
            // 处理数字滚动动画
            if (_isCounting)
            {
                HandleCoinCounting();
            }
        }

        #endregion

        #region 事件处理

        /// <summary>
        /// 当金币数量发生变化时调用
        /// </summary>
        private void OnCoinsChanged(int newCoinAmount)
        {
            UpdateCoinDisplay(newCoinAmount, false);
        }

        #endregion

        #region 金币显示更新

        /// <summary>
        /// 更新金币显示
        /// </summary>
        private void UpdateCoinDisplay(int targetCoins, bool immediate)
        {
            if (immediate || !useCountAnimation)
            {
                _currentDisplayCoins = targetCoins;
                _isCounting = false;
                UpdateCoinText();
            }
            else
            {
                _isCounting = true;
            }

            // 播放效果
            if (useScaleEffect && coinIcon != null && !immediate)
            {
                PlayCoinGetEffect();
            }
        }

        /// <summary>
        /// 处理金币数字滚动动画
        /// </summary>
        private void HandleCoinCounting()
        {
            int targetCoins = CoinManager.Instance.GetCurrentCoins();
            
            if (_currentDisplayCoins == targetCoins)
            {
                _isCounting = false;
                return;
            }

            int difference = targetCoins - _currentDisplayCoins;
            int step = Mathf.CeilToInt(Mathf.Abs(difference) * countSpeed * Time.deltaTime);

            if (step < 1) step = 1;

            if (difference > 0)
            {
                _currentDisplayCoins += step;
                if (_currentDisplayCoins > targetCoins)
                    _currentDisplayCoins = targetCoins;
            }
            else
            {
                _currentDisplayCoins -= step;
                if (_currentDisplayCoins < targetCoins)
                    _currentDisplayCoins = targetCoins;
            }

            UpdateCoinText();
        }

        /// <summary>
        /// 更新金币文本显示
        /// </summary>
        private void UpdateCoinText()
        {
            if (coinText == null) return;

            string formattedCoins = useThousandsSeparator 
                ? FormatWithCommas(_currentDisplayCoins) 
                : _currentDisplayCoins.ToString();

            coinText.text = string.Format(displayFormat, formattedCoins);
        }

        /// <summary>
        /// 格式化数字，添加千位分隔符
        /// </summary>
        private string FormatWithCommas(int number)
        {
            return number.ToString("N0");
        }

        #endregion

        #region 动画效果

        /// <summary>
        /// 播放获得金币的效果
        /// </summary>
        private void PlayCoinGetEffect()
        {
            StartCoroutine(CoinScaleRoutine());
        }

        private IEnumerator CoinScaleRoutine()
        {
            float duration = 0.3f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;

                // 先放大再缩回
                float scale = 1f;
                if (progress < 0.5f)
                {
                    scale = Mathf.Lerp(1f, 1.3f, progress * 2f);
                }
                else
                {
                    scale = Mathf.Lerp(1.3f, 1f, (progress - 0.5f) * 2f);
                }

                coinIcon.transform.localScale = _originalCoinIconScale * scale;
                yield return null;
            }

            coinIcon.transform.localScale = _originalCoinIconScale;
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 获取当前金币数量
        /// </summary>
        public int GetCurrentCoins()
        {
            return CoinManager.Instance?.GetCurrentCoins() ?? 0;
        }

        /// <summary>
        /// 立即更新金币显示（跳过动画）
        /// </summary>
        public void UpdateImmediately()
        {
            if (CoinManager.Instance != null)
            {
                _currentDisplayCoins = CoinManager.Instance.GetCurrentCoins();
                _isCounting = false;
                UpdateCoinText();
            }
        }

        /// <summary>
        /// 设置显示格式
        /// </summary>
        public void SetDisplayFormat(string format)
        {
            displayFormat = format;
            UpdateCoinText();
        }

        #endregion

        #region 编辑器方法

        [Button("测试添加金币")]
        private void TestAddCoins()
        {
            CoinManager.Instance?.AddCoins(50);
        }

        [Button("重置金币计数")]
        private void ResetCoinCount()
        {
            CoinManager.Instance?.SetCoins(0);
            UpdateImmediately();
        }

        [Button("立即更新显示")]
        private void EditorUpdateImmediately()
        {
            UpdateImmediately();
        }

        #endregion

#if UNITY_EDITOR
        private void OnValidate()
        {
            // 在编辑器中预览格式
            if (coinText != null && Application.isPlaying == false)
            {
                coinText.text = string.Format(displayFormat, useThousandsSeparator ? "999" : "999");
            }
        }
#endif
    }
}