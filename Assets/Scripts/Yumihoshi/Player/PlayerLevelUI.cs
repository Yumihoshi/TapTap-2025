// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/12
// @version: 1.0
// @description: 玩家等级UI显示，显示当前等级和属性信息
// *****************************************************************************

using System.Collections;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using Yumihoshi.Managers;

namespace Yumihoshi.Player
{
    public class PlayerLevelUI : MonoBehaviour
    {
        #region 序列化字段

        [Header("UI组件")] [LabelText("等级文本")] public TextMeshProUGUI levelText;
        [LabelText("属性文本")] public TextMeshProUGUI statsText;
        [LabelText("升级提示")] public GameObject levelUpNotification;
        [LabelText("最大等级提示")] public GameObject maxLevelNotification;

        [Header("动画配置")] [LabelText("升级动画时长")] public float levelUpAnimDuration = 1f;

        [LabelText("提示显示时长")] public float notificationDuration = 2f;

        #endregion

        #region 私有字段

        private PlayerLevelManager _playerLevelManager;
        private Canvas _canvas;

        #endregion

        #region Unity生命周期

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>();
        }

        private void Start()
        {
            // 使用单例PlayerLevelManager
            if (PlayerLevelManager.IsInitialized)
            {
                // 订阅等级事件
                PlayerLevel.OnLevelUp += OnLevelUp;
                PlayerLevel.OnMaxLevelReached += OnMaxLevelReached;

                // 初始化UI
                UpdateUI();
            }
            else
            {
                Debug.LogWarning("PlayerLevelManager单例未初始化，UI将无法正常工作");
            }

            // 初始化时隐藏提示
            if (levelUpNotification != null)
                levelUpNotification.SetActive(false);
            if (maxLevelNotification != null)
                maxLevelNotification.SetActive(false);
        }

        private void OnDestroy()
        {
            // 取消订阅事件
            PlayerLevel.OnLevelUp -= OnLevelUp;
            PlayerLevel.OnMaxLevelReached -= OnMaxLevelReached;
        }

        #endregion

        #region 私有方法

        private void UpdateUI()
        {
            if (!PlayerLevelManager.IsInitialized) return;

            // 更新等级文本
            if (levelText != null)
                levelText.text = PlayerLevelManager.Instance.GetLevelInfo();

            // 更新属性文本
            if (statsText != null)
                statsText.text = PlayerLevelManager.Instance.GetStatsInfo();
        }

        private void OnLevelUp(int newLevel)
        {
            UpdateUI();
            ShowLevelUpNotification();
        }

        private void OnMaxLevelReached(int maxLevel)
        {
            ShowMaxLevelNotification();
        }

        private void ShowLevelUpNotification()
        {
            if (levelUpNotification != null)
            {
                levelUpNotification.SetActive(true);

                // 自动隐藏提示
                Invoke(nameof(HideLevelUpNotification), notificationDuration);

                // 可以在这里添加升级动画效果
                PlayLevelUpAnimation();
            }
        }

        private void ShowMaxLevelNotification()
        {
            if (maxLevelNotification != null)
            {
                maxLevelNotification.SetActive(true);

                // 自动隐藏提示
                Invoke(nameof(HideMaxLevelNotification), notificationDuration);
            }
        }

        private void HideLevelUpNotification()
        {
            if (levelUpNotification != null)
                levelUpNotification.SetActive(false);
        }

        private void HideMaxLevelNotification()
        {
            if (maxLevelNotification != null)
                maxLevelNotification.SetActive(false);
        }

        private void PlayLevelUpAnimation()
        {
            // 简单的缩放动画效果
            if (levelText != null)
                StartCoroutine(ScaleAnimation(levelText.transform));
        }

        private IEnumerator ScaleAnimation(Transform target)
        {
            Vector3 originalScale = target.localScale;
            Vector3 targetScale = originalScale * 1.2f;

            float elapsed = 0f;

            // 放大
            while (elapsed < levelUpAnimDuration * 0.5f)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / (levelUpAnimDuration * 0.5f);
                target.localScale =
                    Vector3.Lerp(originalScale, targetScale, progress);
                yield return null;
            }

            elapsed = 0f;

            // 缩回
            while (elapsed < levelUpAnimDuration * 0.5f)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / (levelUpAnimDuration * 0.5f);
                target.localScale =
                    Vector3.Lerp(targetScale, originalScale, progress);
                yield return null;
            }

            target.localScale = originalScale;
        }

        #endregion

        #region 调试方法

        [Button("刷新UI")]
        [PropertySpace(SpaceBefore = 10)]
        private void RefreshUI()
        {
            UpdateUI();
        }

        #endregion
    }
}
