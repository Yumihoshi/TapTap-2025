// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/13 17:23
// @version: 1.0
// @description:
// *****************************************************************************

using System.Collections;
using System.Reflection;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Tilemaps;
using Yumihoshi.Player;

namespace Yumihoshi.Entities
{
    public class Hollow : MonoBehaviour
    {
        [Header("虚空配置")] [LabelText("掉入虚空扣除的血量")] [Tooltip("掉入虚空扣除的血量")]
        public int damage = 1;

        [LabelText("传送后的无敌时间（秒）")] [Tooltip("传送后的无敌时间（秒）")]
        public float respawnInvincibilityTime = 2f;

        private static Vector3 _lastSafePosition = Vector3.zero;
        private Tilemap _tilemap;

        private void Awake()
        {
            // 检查是否是瓦片地图
            _tilemap = GetComponent<Tilemap>();

            if (_tilemap != null)
            {
                // 确保瓦片地图有 TilemapCollider2D 组件
                TilemapCollider2D tilemapCollider = GetComponent<TilemapCollider2D>();
                if (tilemapCollider == null)
                    Debug.LogWarning($"Hollow: {gameObject.name} 上没有找到TilemapCollider2D组件！建议添加。");
                else if (!tilemapCollider.isTrigger)
                    Debug.LogWarning($"Hollow: {gameObject.name} 的TilemapCollider2D应该设置为Trigger！");
            }
            else
            {
                // 不是瓦片地图，检查是否有普通碰撞体
                Collider2D col = GetComponent<Collider2D>();
                if (col == null)
                    Debug.LogWarning($"Hollow: {gameObject.name} 上没有找到任何Collider2D组件！");
                else if (!col.isTrigger) Debug.LogWarning($"Hollow: {gameObject.name} 的Collider2D应该设置为Trigger！");
            }
        }

        /// <summary>
        /// 记录玩家的安全位置
        /// </summary>
        /// <param name="position">安全位置</param>
        public static void RecordSafePosition(Vector3 position)
        {
            _lastSafePosition = position;
            HasSafePosition = true;
        }

        /// <summary>
        /// 获取最后的安全位置
        /// </summary>
        /// <returns>安全位置，如果没有记录则返回Vector3.zero</returns>
        public static Vector3 GetLastSafePosition()
        {
            return HasSafePosition ? _lastSafePosition : Vector3.zero;
        }

        /// <summary>
        /// 是否有安全位置记录
        /// </summary>
        public static bool HasSafePosition { get; private set; }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // 检查是否是玩家
            if (other.CompareTag("Player"))
                HandlePlayerFallIntoVoid(other.gameObject);
        }

        private void HandlePlayerFallIntoVoid(GameObject player)
        {
            Debug.Log("玩家掉入虚空！");

            // 获取玩家血量组件并扣血
            PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage);
                Debug.Log($"玩家因掉入虚空失去了 {damage} 点血量");

                // 检查玩家是否死亡，如果死亡则立即复活
                if (playerHealth.IsDead)
                {
                    Debug.Log("玩家死亡，立即在安全位置复活！");
                    playerHealth.Revive(); // 满血复活
                }
            }

            // 传送玩家回到安全位置
            if (HasSafePosition)
            {
                player.transform.position = _lastSafePosition;
                Debug.Log($"玩家已传送回安全位置: {_lastSafePosition}");

                // 给予额外的无敌时间
                if (playerHealth != null && respawnInvincibilityTime > 0)
                    // 通过反射或其他方式延长无敌时间
                    ExtendInvincibility(playerHealth, respawnInvincibilityTime);
            }
            else
            {
                Debug.LogWarning("没有记录安全位置，无法传送玩家！建议在玩家生成点添加SafeZone组件");
                // 如果没有安全位置，将玩家传送到(0,0,0)
                player.transform.position = Vector3.zero;
            }
        }

        /// <summary>
        /// 延长玩家的无敌时间
        /// </summary>
        private void ExtendInvincibility(PlayerHealth playerHealth,
            float additionalTime)
        {
            // 使用协程来手动设置无敌状态
            StartCoroutine(
                ExtendInvincibilityCoroutine(playerHealth, additionalTime));
        }

        private IEnumerator ExtendInvincibilityCoroutine(
            PlayerHealth playerHealth, float time)
        {
            // 等待一帧确保当前的无敌逻辑处理完成
            yield return null;

            // 通过反射访问私有字段来延长无敌时间
            var invincibilityTimerField = typeof(PlayerHealth).GetField(
                "_invincibilityTimer",
                BindingFlags.NonPublic | BindingFlags.Instance);
            var isInvincibleProperty =
                typeof(PlayerHealth).GetProperty("IsInvincible");

            if (invincibilityTimerField != null && isInvincibleProperty != null)
            {
                // 设置无敌状态
                isInvincibleProperty.SetValue(playerHealth, true);
                // 设置无敌时间
                invincibilityTimerField.SetValue(playerHealth, time);

                Debug.Log($"为玩家延长了 {time} 秒的无敌时间");
            }
        }

        #region Odin Inspector 调试

        [ShowInInspector]
        [LabelText("虚空类型")]
        [DisplayAsString]
        [PropertySpace(SpaceBefore = 5)]
        private string HollowType
        {
            get
            {
                if (_tilemap != null)
                    return "瓦片地图虚空";
                if (GetComponent<Collider2D>() != null)
                    return "碰撞体虚空";
                return "未配置碰撞体";
            }
        }

        [ShowInInspector]
        [LabelText("安全位置状态")]
        [DisplayAsString]
        private string SafePositionStatus => HasSafePosition
            ? $"✅ 已记录: {_lastSafePosition}"
            : "❌ 未记录安全位置";

        #endregion
    }
}
