// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/13
// @version: 1.0
// @description: 重生管理器，处理玩家死亡后的重生逻辑
// *****************************************************************************

using Sirenix.OdinInspector;
using UnityEngine;
using Yumihoshi.Entities;
using Yumihoshi.HoshiVerseFramework.Base;
using Yumihoshi.Player;

namespace Yumihoshi.Managers
{
    public class RespawnManager : Singleton<RespawnManager>
    {
        [Header("重生配置")] [LabelText("自动重生")] [Tooltip("玩家死亡后是否自动重生")]
        public bool autoRespawn = true;

        [LabelText("重生延迟")] [Tooltip("死亡后多少秒开始重生（0表示立即重生）")] [ShowIf("autoRespawn")]
        public float respawnDelay;

        [LabelText("重生无敌时间")] [Tooltip("重生后的无敌时间")]
        public float respawnInvincibilityTime = 2f;

        [LabelText("重生时满血")] [Tooltip("重生时是否恢复满血")]
        public bool respawnWithFullHealth = true;

        private PlayerHealth _playerHealth;
        private bool _isRespawning;

        protected override void OnSingletonAwake()
        {
            // 查找玩家血量组件
            _playerHealth = FindObjectOfType<PlayerHealth>();

            if (_playerHealth == null)
            {
                Debug.LogWarning("RespawnManager: 未找到PlayerHealth组件");
                return;
            }

            // 订阅死亡事件
            _playerHealth.onDeath.AddListener(OnPlayerDeath);
            Debug.Log("RespawnManager: 已订阅玩家死亡事件");
        }

        protected override void OnSingletonDestroy()
        {
            // 取消订阅事件
            if (_playerHealth != null)
                _playerHealth.onDeath.RemoveListener(OnPlayerDeath);
        }

        /// <summary>
        /// 玩家死亡事件处理
        /// </summary>
        private void OnPlayerDeath()
        {
            if (!autoRespawn || _isRespawning)
                return;

            Debug.Log("RespawnManager: 检测到玩家死亡，准备重生");

            if (respawnDelay <= 0)
                RespawnPlayer();
            else
                Invoke(nameof(RespawnPlayer), respawnDelay);
        }

        /// <summary>
        /// 重生玩家
        /// </summary>
        [Button("立即重生玩家")]
        public void RespawnPlayer()
        {
            if (_playerHealth == null || _isRespawning)
                return;

            _isRespawning = true;

            // 检查是否有安全位置
            if (!Hollow.HasSafePosition)
            {
                Debug.LogWarning("RespawnManager: 没有记录安全位置，将在原点重生");
                _playerHealth.transform.position = Vector3.zero;
            }
            else
            {
                // 传送到安全位置
                Vector3 safePosition = Hollow.GetLastSafePosition();
                _playerHealth.transform.position = safePosition;
                Debug.Log($"RespawnManager: 玩家已传送到安全位置: {safePosition}");
            }

            // 复活玩家
            if (respawnWithFullHealth)
                _playerHealth.Revive(); // 满血复活
            else
                _playerHealth.Revive(1); // 1血复活

            // 给予无敌时间
            if (respawnInvincibilityTime > 0)
                _playerHealth.SetInvincible(respawnInvincibilityTime);

            _isRespawning = false;
            Debug.Log("RespawnManager: 玩家重生完成");
        }

        /// <summary>
        /// 手动触发重生（用于特殊情况）
        /// </summary>
        /// <param name="position">指定重生位置，为null则使用安全位置</param>
        public void ForceRespawn(Vector3? position = null)
        {
            if (_playerHealth == null)
                return;

            if (position.HasValue)
                _playerHealth.transform.position = position.Value;

            RespawnPlayer();
        }

        /// <summary>
        /// 设置重生位置（更新安全位置）
        /// </summary>
        /// <param name="position">新的重生位置</param>
        public void SetRespawnPoint(Vector3 position)
        {
            Hollow.RecordSafePosition(position);
            Debug.Log($"RespawnManager: 已设置新的重生点: {position}");
        }

        #region 调试方法

        [Button("测试玩家死亡")]
        [DisableInEditorMode]
        private void TestPlayerDeath()
        {
            if (_playerHealth != null)
                _playerHealth.TakeDamage(_playerHealth.CurrentHealth);
        }

        [Button("测试强制重生")]
        [DisableInEditorMode]
        private void TestForceRespawn()
        {
            ForceRespawn();
        }

        [ShowInInspector]
        [LabelText("当前状态")]
        [DisplayAsString]
        private string CurrentStatus =>
            _playerHealth == null ? "未找到PlayerHealth" :
            _playerHealth.IsDead ? "玩家已死亡" :
            _isRespawning ? "正在重生中" : "玩家存活";

        [ShowInInspector]
        [LabelText("安全位置")]
        [DisplayAsString]
        private string SafePositionInfo =>
            Hollow.HasSafePosition
                ? $"已记录: {Hollow.GetLastSafePosition()}"
                : "未记录";

        #endregion
    }
}
