// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/12
// @version: 1.1
// @description: 碎片瓦片地图 - 处理碎片的拾取逻辑
// *****************************************************************************

using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Tilemaps;
using Yumihoshi.Managers;

namespace Yumihoshi.Entities
{
    /// <summary>
    /// 碎片瓦片地图 - 管理升级碎片瓦片的拾取
    /// </summary>
    public class FragmentTilemap : MonoBehaviour
    {
        [Header("碎片配置")] [LabelText("碎片名称")] public string fragmentName = "升级碎片";

        [LabelText("每个瓦片的碎片数量")] [Tooltip("拾取一个碎片瓦片获得的碎片数量，默认为1")]
        public int fragmentsPerTile = 1;

        private Tilemap _tilemap;

        private void Awake()
        {
            _tilemap = GetComponent<Tilemap>();

            if (_tilemap == null)
                Debug.LogError($"FragmentTilemap: {gameObject.name} 上没有找到Tilemap组件！");

            // 确保有 TilemapCollider2D 组件
            TilemapCollider2D tilemapCollider = GetComponent<TilemapCollider2D>();
            if (tilemapCollider == null)
                Debug.LogWarning($"FragmentTilemap: {gameObject.name} 上没有找到TilemapCollider2D组件！建议添加。");
            else if (!tilemapCollider.isTrigger)
                Debug.LogWarning($"FragmentTilemap: {gameObject.name} 的TilemapCollider2D应该设置为Trigger！");
        }

        /// <summary>
        /// 玩家碰撞到碎片瓦片时触发
        /// </summary>
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) TryCollectFragmentsInArea(other);
        }

        /// <summary>
        /// 玩家持续接触碎片瓦片时触发
        /// </summary>
        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.CompareTag("Player")) TryCollectFragmentsInArea(other);
        }

        /// <summary>
        /// 尝试拾取玩家碰撞器范围内的所有碎片
        /// </summary>
        private void TryCollectFragmentsInArea(Collider2D playerCollider)
        {
            // 获取玩家碰撞器的边界
            Bounds bounds = playerCollider.bounds;

            // 检测点：中心、四角、四边中点
            Vector3[] checkPoints =
            {
                bounds.center,
                new(bounds.min.x, bounds.min.y, 0),
                new(bounds.max.x, bounds.min.y, 0),
                new(bounds.min.x, bounds.max.y, 0),
                new(bounds.max.x, bounds.max.y, 0),
                new(bounds.center.x, bounds.min.y, 0),
                new(bounds.center.x, bounds.max.y, 0),
                new(bounds.min.x, bounds.center.y, 0),
                new(bounds.max.x, bounds.center.y, 0)
            };

            // 用HashSet避免重复拾取同一个瓦片
            HashSet<Vector3Int> checkedPositions =
                new HashSet<Vector3Int>();

            foreach (Vector3 point in checkPoints)
            {
                Vector3Int tilePosition = _tilemap.WorldToCell(point);

                if (checkedPositions.Add(tilePosition))
                {
                    TileBase tile = _tilemap.GetTile(tilePosition);
                    if (tile != null)
                    {
                        Vector3 tileCenterWorld = _tilemap.GetCellCenterWorld(tilePosition);
                        PickupFragment(tilePosition, tileCenterWorld);
                    }
                }
            }
        }

        /// <summary>
        /// 拾取指定位置的碎片
        /// </summary>
        private void PickupFragment(Vector3Int tilePosition, Vector3 worldPosition)
        {
            // 移除瓦片
            _tilemap.SetTile(tilePosition, null);

            // 收集碎片
            if (PlayerLevelManager.Instance != null)
            {
                for (int i = 0; i < fragmentsPerTile; i++)
                {
                    bool leveledUp = PlayerLevelManager.Instance.CollectFragment();

                    if (leveledUp)
                    {
                        Debug.Log($"玩家拾取了碎片：{fragmentName}，并且升级了！");
                        // TODO: 播放升级特效
                        break; // 升级后就不需要继续收集了
                    }
                }

                Debug.Log($"拾取碎片 {fragmentName} @ {tilePosition}");
            }
            else
            {
                Debug.LogWarning("PlayerLevelManager 未初始化！");
            }

            // TODO: 播放拾取特效
            // TODO: 播放拾取音效
        }

        /// <summary>
        /// 手动拾取指定世界坐标的碎片（供外部调用）
        /// </summary>
        public bool TryPickupFragmentAt(Vector3 worldPosition)
        {
            if (_tilemap == null)
                return false;

            Vector3Int tilePosition = _tilemap.WorldToCell(worldPosition);
            TileBase tile = _tilemap.GetTile(tilePosition);

            if (tile != null)
            {
                Vector3 tileCenterWorld = _tilemap.GetCellCenterWorld(tilePosition);
                PickupFragment(tilePosition, tileCenterWorld);
                return true;
            }

            return false;
        }

        /// <summary>
        /// 检查指定位置是否有碎片
        /// </summary>
        public bool HasFragmentAt(Vector3 worldPosition)
        {
            if (_tilemap == null)
                return false;

            Vector3Int tilePosition = _tilemap.WorldToCell(worldPosition);
            return _tilemap.GetTile(tilePosition) != null;
        }

        #region 调试方法

        [Button("测试拾取玩家位置的碎片")]
        [PropertySpace(SpaceBefore = 10)]
        private void TestPickupAtPlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                TryPickupFragmentAt(player.transform.position);
            else
                Debug.LogWarning("找不到玩家对象！");
        }

        [ShowInInspector]
        [LabelText("瓦片地图状态")]
        [DisplayAsString]
        private string TilemapStatus =>
            _tilemap == null ? "未找到Tilemap" : $"碎片瓦片地图: {_tilemap.name}";

        [ShowInInspector]
        [LabelText("拾取配置")]
        [DisplayAsString]
        private string PickupConfig => $"碎片名称: {fragmentName} | 每块瓦片碎片数: {fragmentsPerTile}";

        #endregion
    }
}
