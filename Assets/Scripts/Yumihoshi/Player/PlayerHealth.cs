﻿// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/12
// @version: 1.0
// @description: 玩家血量管理系统
// *****************************************************************************

using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using Yumihoshi.Managers;

namespace Yumihoshi.Player
{
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        #region 序列化字段

        [Header("血量配置")] [LabelText("使用等级管理器血量")] [Tooltip("如果启用，将从PlayerLevelManager获取血量上限")] [SerializeField]
        private bool useLevelManagerHealth = true;

        [LabelText("固定最大血量")] [Tooltip("仅在不使用等级管理器时生效")] [SerializeField] [ShowIf("@!useLevelManagerHealth")]
        private int fixedMaxHealth = 3;

        [LabelText("当前血量")] [SerializeField] [ReadOnly]
        private int currentHealth; // 改为int

        [LabelText("无敌时间")] [Tooltip("受到伤害后的无敌时间（秒）")] [SerializeField]
        private float invincibilityDuration = 1.0f;

        [Header("视觉效果")] [LabelText("闪烁频率")] [Tooltip("每秒闪烁次数")] [SerializeField]
        private float blinkFrequency = 8f;

        #endregion

        #region 私有字段

        private SpriteRenderer _spriteRenderer;
        private float _invincibilityTimer;

        #endregion

        #region 事件

        [Header("事件")] [LabelText("死亡事件")] public UnityEvent onDeath;

        [LabelText("受伤事件")] [Tooltip("参数：当前血量")]
        public UnityEvent<int> onTakeDamage; // 改为int参数

        [LabelText("血量变化事件")] [Tooltip("参数：当前血量, 最大血量")]
        public UnityEvent<int, int> onHealthChanged; // 改为int参数

        #endregion

        #region 属性

        // 公共属性 - 动态获取最大血量
        public int CurrentHealth => currentHealth;

        public int MaxHealth =>
            useLevelManagerHealth && PlayerLevelManager.IsInitialized
                ? PlayerLevelManager.Instance.CurrentHealth
                : fixedMaxHealth;

        public bool IsDead { get; private set; }

        /// <summary>
        /// 是否处于无敌状态
        /// </summary>
        public bool IsInvincible { get; private set; }

        // 血量百分比
        public float HealthPercentage =>
            MaxHealth > 0 ? (float)currentHealth / MaxHealth : 0;

        #endregion

        #region Unity生命周期

        private void Awake()
        {
            // 初始化血量将在Start中进行，确保PlayerLevelManager已初始化
            IsDead = false;
            IsInvincible = false;

            // 获取SpriteRenderer组件
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            // 初始化血量为满血
            InitializeHealth();
        }

        private void Update()
        {
            // 更新无敌时间
            if (IsInvincible)
            {
                _invincibilityTimer -= Time.deltaTime;
                if (_invincibilityTimer <= 0)
                {
                    IsInvincible = false;
                    // 恢复正常显示
                    RestoreNormalAppearance();
                }
                else
                {
                    // 更新闪烁效果
                    UpdateBlinkEffect();
                }
            }
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 初始化血量
        /// </summary>
        public void InitializeHealth()
        {
            currentHealth = MaxHealth;
            onHealthChanged?.Invoke(currentHealth, MaxHealth);
            Debug.Log($"血量已初始化为: {currentHealth}/{MaxHealth}");
        }

        /// <summary>
        /// 受到伤害
        /// </summary>
        /// <param name="damage">伤害值</param>
        public void TakeDamage(float damage)
        {
            // 如果已经死亡或处于无敌状态，不受伤害
            if (IsDead || IsInvincible) return;

            // 将float伤害转换为int，至少造成1点伤害
            int intDamage = Mathf.Max(1, Mathf.RoundToInt(damage));

            currentHealth -= intDamage;
            currentHealth = Mathf.Max(0, currentHealth);

            Debug.Log(
                $"玩家受到 {intDamage} 点伤害，剩余血量: {currentHealth}/{MaxHealth}");

            // 触发受伤事件
            onTakeDamage?.Invoke(currentHealth);
            onHealthChanged?.Invoke(currentHealth, MaxHealth);

            // 启动无敌时间
            if (currentHealth > 0 && invincibilityDuration > 0)
            {
                IsInvincible = true;
                _invincibilityTimer = invincibilityDuration;
            }

            // 检查是否死亡
            if (currentHealth <= 0) Die();
        }

        /// <summary>
        /// 受到伤害（int版本）
        /// </summary>
        /// <param name="damage">伤害值</param>
        public void TakeDamage(int damage)
        {
            // 如果已经死亡或处于无敌状态，不受伤害
            if (IsDead || IsInvincible) return;

            currentHealth -= damage;
            currentHealth = Mathf.Max(0, currentHealth);

            Debug.Log($"玩家受到 {damage} 点伤害，剩余血量: {currentHealth}/{MaxHealth}");

            // 触发受伤事件
            onTakeDamage?.Invoke(currentHealth);
            onHealthChanged?.Invoke(currentHealth, MaxHealth);

            // 启动无敌时间
            if (currentHealth > 0 && invincibilityDuration > 0)
            {
                IsInvincible = true;
                _invincibilityTimer = invincibilityDuration;
            }

            // 检查是否死亡
            if (currentHealth <= 0) Die();
        }

        /// <summary>
        /// 恢复血量
        /// </summary>
        /// <param name="amount">恢复量</param>
        public void Heal(int amount)
        {
            if (IsDead) return;

            currentHealth += amount;
            currentHealth = Mathf.Min(currentHealth, MaxHealth);

            Debug.Log($"玩家恢复 {amount} 点血量，当前血量: {currentHealth}/{MaxHealth}");

            onHealthChanged?.Invoke(currentHealth, MaxHealth);
        }

        /// <summary>
        /// 设置最大血量（仅在不使用等级管理器时有效）
        /// </summary>
        /// <param name="newMaxHealth">新的最大血量</param>
        /// <param name="healToFull">是否同时将当前血量恢复到满</param>
        public void SetMaxHealth(int newMaxHealth, bool healToFull = false)
        {
            if (useLevelManagerHealth)
            {
                Debug.LogWarning("当前使用等级管理器血量，无法手动设置最大血量");
                return;
            }

            fixedMaxHealth = newMaxHealth;

            if (healToFull)
                currentHealth = MaxHealth;
            else
                currentHealth = Mathf.Min(currentHealth, MaxHealth);

            onHealthChanged?.Invoke(currentHealth, MaxHealth);
        }

        /// <summary>
        /// 升级后更新血量上限（保持当前血量比例或加满）
        /// </summary>
        /// <param name="keepPercentage">是否保持当前血量比例，false则直接加满</param>
        public void OnLevelUp(bool keepPercentage = false)
        {
            if (!useLevelManagerHealth) return;

            int newMaxHealth = MaxHealth;

            if (keepPercentage)
            {
                // 保持当前血量比例
                float currentPercentage = HealthPercentage;
                currentHealth =
                    Mathf.RoundToInt(newMaxHealth * currentPercentage);
            }
            else
            {
                // 直接加满血量
                currentHealth = newMaxHealth;
            }

            onHealthChanged?.Invoke(currentHealth, MaxHealth);
            Debug.Log($"等级提升后血量更新: {currentHealth}/{MaxHealth}");
        }

        /// <summary>
        /// 复活玩家
        /// </summary>
        /// <param name="healthAmount">复活后的血量，默认满血</param>
        public void Revive(int healthAmount = -1)
        {
            IsDead = false;
            currentHealth = healthAmount < 0
                ? MaxHealth
                : Mathf.Min(healthAmount, MaxHealth);
            IsInvincible = false;
            
            // 重置alpha通道，确保玩家完全不透明
            RestoreNormalAppearance();

            Debug.Log($"玩家复活！当前血量: {currentHealth}/{MaxHealth}");

            onHealthChanged?.Invoke(currentHealth, MaxHealth);
        }

        /// <summary>
        /// 设置无敌状态
        /// </summary>
        /// <param name="duration">无敌持续时间，0表示取消无敌</param>
        public void SetInvincible(float duration)
        {
            if (duration <= 0)
            {
                IsInvincible = false;
                _invincibilityTimer = 0;
            }
            else
            {
                IsInvincible = true;
                _invincibilityTimer = duration;
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 玩家死亡
        /// </summary>
        private void Die()
        {
            if (IsDead) return;

            IsDead = true;
            Debug.Log("玩家死亡！");

            // 触发死亡事件
            onDeath?.Invoke();
        }

        /// <summary>
        /// 更新闪烁效果
        /// </summary>
        private void UpdateBlinkEffect()
        {
            if (_spriteRenderer == null) return;

            // 计算闪烁的alpha值
            float blinkAlpha = Mathf.Abs(Mathf.Sin(Time.time * blinkFrequency));

            // 设置SpriteRenderer的颜色
            Color color = _spriteRenderer.color;
            color.a = blinkAlpha;
            _spriteRenderer.color = color;
        }

        /// <summary>
        /// 恢复正常外观
        /// </summary>
        private void RestoreNormalAppearance()
        {
            if (_spriteRenderer == null) return;

            // 恢复SpriteRenderer的颜色为完全不透明
            Color color = _spriteRenderer.color;
            color.a = 1f;
            _spriteRenderer.color = color;
        }

        #endregion

        #region 调试方法

        // 在编辑器中显示调试信息
        [Button("测试受伤 (1点)")]
        [DisableInEditorMode]
        private void TestTakeDamage()
        {
            TakeDamage(1);
        }

        [Button("测试恢复 (1点)")]
        [DisableInEditorMode]
        private void TestHeal()
        {
            Heal(1);
        }

        [Button("测试死亡")]
        [DisableInEditorMode]
        private void TestDeath()
        {
            TakeDamage(currentHealth);
        }

        [Button("测试复活")]
        [DisableInEditorMode]
        private void TestRevive()
        {
            Revive(MaxHealth);
        }

        #endregion
    }
}
