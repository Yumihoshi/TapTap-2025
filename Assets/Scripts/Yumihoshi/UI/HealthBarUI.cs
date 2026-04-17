// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/13
// @version: 1.0
// @description: 血条UI管理器，管理血条面板和血图标的显示
// *****************************************************************************

using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;
using Yumihoshi.Player;

namespace Yumihoshi.UI
{
    public class HealthBarUI : MonoBehaviour
    {
        [Header("血条UI组件")] [LabelText("血条面板")] [Tooltip("包含所有血图标的父面板")]
        public GameObject healthBarPanel;

        [LabelText("血图标列表")] [Tooltip("按顺序排列的7个血图标GameObject")]
        public List<GameObject> healthIcons = new();

        [Header("血图标状态配置")] [LabelText("满血图标")] [Tooltip("血满时显示的图标精灵")]
        public Sprite fullHealthSprite;

        [LabelText("空血图标")] [Tooltip("血空时显示的图标精灵")]
        public Sprite emptyHealthSprite;

        [Header("动画配置")] [LabelText("启用血量变化动画")]
        public bool enableHealthAnimation = true;

        [LabelText("受伤闪烁时间")] [Tooltip("受伤时图标闪烁的持续时间")]
        public float damageFlashDuration = 0.5f;

        [LabelText("受伤闪烁颜色")] public Color damageFlashColor = Color.red;

        [LabelText("恢复闪烁时间")] [Tooltip("恢复血量时图标闪烁的持续时间")]
        public float healFlashDuration = 0.3f;

        [LabelText("恢复闪烁颜色")] public Color healFlashColor = Color.green;

        [Header("显示配置")] [LabelText("自动隐藏面板")] [Tooltip("满血时是否自动隐藏血条面板")]
        public bool autoHideWhenFull;

        [LabelText("自动隐藏延迟")] [ShowIf("autoHideWhenFull")]
        public float autoHideDelay = 2f;

        private PlayerHealth _playerHealth;
        private readonly List<Image> _healthIconImages = new();
        private int _currentDisplayedHealth = -1;
        private int _maxDisplayedHealth = -1;
        private Coroutine _autoHideCoroutine;

        private void Awake()
        {
            // 初始化血图标Image组件列表
            InitializeHealthIcons();
        }

        private void Start()
        {
            // 查找玩家血量组件
            _playerHealth = FindObjectOfType<PlayerHealth>();
            if (_playerHealth == null)
            {
                Debug.LogError("HealthBarUI: 未找到PlayerHealth组件！");
                return;
            }

            // 订阅血量变化事件
            _playerHealth.onHealthChanged.AddListener(OnHealthChanged);
            _playerHealth.onTakeDamage.AddListener(OnTakeDamage);

            // 初始化显示
            UpdateHealthDisplay(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
        }

        private void OnDestroy()
        {
            // 取消订阅事件
            if (_playerHealth != null)
            {
                _playerHealth.onHealthChanged.RemoveListener(OnHealthChanged);
                _playerHealth.onTakeDamage.RemoveListener(OnTakeDamage);
            }
        }

        /// <summary>
        /// 初始化血图标Image组件
        /// </summary>
        private void InitializeHealthIcons()
        {
            _healthIconImages.Clear();

            foreach (var iconObj in healthIcons)
                if (iconObj != null)
                {
                    Image iconImage = iconObj.GetComponent<Image>();
                    if (iconImage != null)
                        _healthIconImages.Add(iconImage);
                    else
                        Debug.LogWarning($"HealthBarUI: 血图标 {iconObj.name} 没有Image组件！");
                }

            Debug.Log($"HealthBarUI: 初始化了 {_healthIconImages.Count} 个血图标");
        }

        /// <summary>
        /// 血量变化事件处理
        /// </summary>
        private void OnHealthChanged(int currentHealth, int maxHealth)
        {
            UpdateHealthDisplay(currentHealth, maxHealth);
        }

        /// <summary>
        /// 受伤事件处理
        /// </summary>
        private void OnTakeDamage(int currentHealth)
        {
            if (enableHealthAnimation)
                // 播放受伤动画
                StartCoroutine(PlayDamageAnimation());
        }

        /// <summary>
        /// 更新血量显示
        /// </summary>
        public void UpdateHealthDisplay(int currentHealth, int maxHealth)
        {
            // 检查是否需要更新
            if (currentHealth == _currentDisplayedHealth && maxHealth == _maxDisplayedHealth)
                return;

            _currentDisplayedHealth = currentHealth;
            _maxDisplayedHealth = maxHealth;

            // 确保血图标数量足够
            int iconsNeeded = Mathf.Min(maxHealth, _healthIconImages.Count);

            // 更新每个血图标的状态
            for (int i = 0; i < _healthIconImages.Count; i++)
                if (i < iconsNeeded)
                {
                    // 显示血图标
                    _healthIconImages[i].gameObject.SetActive(true);

                    // 设置图标精灵
                    if (i < currentHealth)
                    {
                        // 满血图标
                        if (fullHealthSprite != null)
                            _healthIconImages[i].sprite = fullHealthSprite;
                        _healthIconImages[i].color = Color.white;
                    }
                    else
                    {
                        // 空血图标
                        if (emptyHealthSprite != null)
                            _healthIconImages[i].sprite = emptyHealthSprite;
                        _healthIconImages[i].color = Color.clear;
                    }
                }
                else
                {
                    // 隐藏多余的血图标
                    _healthIconImages[i].gameObject.SetActive(false);
                }

            // 处理自动隐藏逻辑
            HandleAutoHide(currentHealth, maxHealth);

            Debug.Log($"HealthBarUI: 更新血量显示 {currentHealth}/{maxHealth}");
        }

        /// <summary>
        /// 处理自动隐藏逻辑
        /// </summary>
        private void HandleAutoHide(int currentHealth, int maxHealth)
        {
            if (!autoHideWhenFull || healthBarPanel == null)
                return;

            // 取消之前的自动隐藏协程
            if (_autoHideCoroutine != null)
            {
                StopCoroutine(_autoHideCoroutine);
                _autoHideCoroutine = null;
            }

            if (currentHealth >= maxHealth)
                // 满血时启动自动隐藏
                _autoHideCoroutine = StartCoroutine(AutoHideCoroutine());
            else
                // 非满血时显示面板
                healthBarPanel.SetActive(true);
        }

        /// <summary>
        /// 自动隐藏协程
        /// </summary>
        private IEnumerator AutoHideCoroutine()
        {
            yield return new WaitForSeconds(autoHideDelay);

            if (healthBarPanel != null) healthBarPanel.SetActive(false);

            _autoHideCoroutine = null;
        }

        /// <summary>
        /// 播放受伤动画
        /// </summary>
        private IEnumerator PlayDamageAnimation()
        {
            // 找到刚失去的血图标进行闪烁
            int lostHealthIndex = _currentDisplayedHealth; // 刚失去的血图标索引

            if (lostHealthIndex >= 0 && lostHealthIndex < _healthIconImages.Count)
            {
                Image targetIcon = _healthIconImages[lostHealthIndex];
                Color originalColor = targetIcon.color;

                float elapsedTime = 0f;
                while (elapsedTime < damageFlashDuration)
                {
                    // 在原色和闪烁色之间插值
                    float t = Mathf.PingPong(elapsedTime * 6f, 1f); // 6倍速度闪烁
                    targetIcon.color = Color.Lerp(originalColor, damageFlashColor, t);

                    elapsedTime += Time.deltaTime;
                    yield return null;
                }

                // 恢复原色
                targetIcon.color = originalColor;
            }
        }

        /// <summary>
        /// 播放恢复动画
        /// </summary>
        public void PlayHealAnimation(int healedIconIndex)
        {
            if (!enableHealthAnimation || healedIconIndex < 0 || healedIconIndex >= _healthIconImages.Count)
                return;

            StartCoroutine(PlayHealAnimationCoroutine(healedIconIndex));
        }

        private IEnumerator PlayHealAnimationCoroutine(int iconIndex)
        {
            Image targetIcon = _healthIconImages[iconIndex];
            Color originalColor = targetIcon.color;

            float elapsedTime = 0f;
            while (elapsedTime < healFlashDuration)
            {
                float t = Mathf.PingPong(elapsedTime * 8f, 1f); // 8倍速度闪烁
                targetIcon.color = Color.Lerp(originalColor, healFlashColor, t);

                elapsedTime += Time.deltaTime;
                yield return null;
            }

            targetIcon.color = originalColor;
        }

        /// <summary>
        /// 手动显示血条面板
        /// </summary>
        [Button("显示血条")]
        public void ShowHealthBar()
        {
            if (healthBarPanel != null) healthBarPanel.SetActive(true);
        }

        /// <summary>
        /// 手动隐藏血条面板
        /// </summary>
        [Button("隐藏血条")]
        public void HideHealthBar()
        {
            if (healthBarPanel != null) healthBarPanel.SetActive(false);
        }

        #region 调试方法

        [Button("测试受伤动画")]
        [PropertySpace(SpaceBefore = 10)]
        private void TestDamageAnimation()
        {
            if (enableHealthAnimation) StartCoroutine(PlayDamageAnimation());
        }

        [Button("测试恢复动画")]
        private void TestHealAnimation()
        {
            PlayHealAnimation(0);
        }

        [Button("刷新血量显示")]
        private void RefreshHealthDisplay()
        {
            if (_playerHealth != null) UpdateHealthDisplay(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
        }

        [ShowInInspector]
        [LabelText("当前状态")]
        [DisplayAsString]
        private string CurrentStatus =>
            _playerHealth == null
                ? "未找到PlayerHealth"
                : $"血量: {_currentDisplayedHealth}/{_maxDisplayedHealth}\n" +
                  $"图标数量: {_healthIconImages.Count}\n" +
                  $"面板显示: {(healthBarPanel != null ? healthBarPanel.activeSelf.ToString() : "未设置")}";

        #endregion
    }
}
