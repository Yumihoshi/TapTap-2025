// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/23
// @version: 1.0
// @description: Boss房间空气墙管理 - 控制Boss战斗时的空气墙启用/禁用
// *****************************************************************************

using UnityEngine;
using UnityEngine.Tilemaps;

namespace Yumihoshi.Entities
{
    /// <summary>
    /// Boss房间空气墙管理器 - 在Boss战斗时启用空气墙，战斗结束时禁用
    /// </summary>
    public class BossRoomBarrier : MonoBehaviour
    {
        [Header("空气墙配置")]
        [Tooltip("空气墙的Tilemap组件")]
        public Tilemap barrierTilemap;
        
        [Tooltip("空气墙的碰撞器组件")]
        public TilemapCollider2D barrierCollider;
        
        [Header("调试")]
        [Tooltip("显示调试日志")]
        public bool showDebugLog = true;

        private void Awake()
        {
            // 自动获取组件
            if (barrierTilemap == null)
            {
                barrierTilemap = GetComponent<Tilemap>();
            }
            
            if (barrierCollider == null)
            {
                barrierCollider = GetComponent<TilemapCollider2D>();
            }
            
            // 游戏开始时禁用空气墙
            DisableBarrier();
        }

        /// <summary>
        /// 启用空气墙
        /// </summary>
        public void EnableBarrier()
        {
            if (barrierCollider != null)
            {
                barrierCollider.enabled = true;
                if (showDebugLog)
                    Debug.Log("[BossRoomBarrier] 空气墙已启用");
            }
            else
            {
                Debug.LogError("[BossRoomBarrier] 找不到TilemapCollider2D组件！");
            }
        }

        /// <summary>
        /// 禁用空气墙
        /// </summary>
        public void DisableBarrier()
        {
            if (barrierCollider != null)
            {
                barrierCollider.enabled = false;
                if (showDebugLog)
                    Debug.Log("[BossRoomBarrier] 空气墙已禁用");
            }
            else
            {
                Debug.LogError("[BossRoomBarrier] 找不到TilemapCollider2D组件！");
            }
        }

        /// <summary>
        /// 切换空气墙状态
        /// </summary>
        public void ToggleBarrier()
        {
            if (barrierCollider != null)
            {
                barrierCollider.enabled = !barrierCollider.enabled;
                if (showDebugLog)
                    Debug.Log($"[BossRoomBarrier] 空气墙状态切换为: {(barrierCollider.enabled ? "启用" : "禁用")}");
            }
        }

        /// <summary>
        /// 获取空气墙当前状态
        /// </summary>
        public bool IsBarrierEnabled()
        {
            return barrierCollider != null && barrierCollider.enabled;
        }
    }
}

