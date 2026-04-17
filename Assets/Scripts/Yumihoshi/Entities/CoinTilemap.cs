// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/14 16:35
// @version: 1.1
// @description: 金币瓦片地图 - 处理金币的拾取逻辑（改进版）
// *****************************************************************************

using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Tilemaps;
using Yumihoshi.Managers;

namespace Yumihoshi.Entities
{
    /// <summary>
    /// 金币瓦片地图 - 管理金币瓦片的拾取
    /// </summary>
    public class CoinTilemap : MonoBehaviour
    {
        [Header("金币配置")] 
        [LabelText("每个金币的价值")] 
        [Tooltip("拾取一个金币瓦片获得的金币数量")]
        public int coinValue = 1;

        [Header("检测设置")]
        [LabelText("检测精度")] 
        [Tooltip("更高的值意味着更密集的检测点，但性能开销更大")]
        [Range(1, 5)]
        public int detectionPrecision = 2;

        [LabelText("使用网格检测")] 
        [Tooltip("在玩家碰撞器内创建检测网格，确保覆盖所有金币")]
        public bool useGridDetection = true;

        private Tilemap _tilemap;
        private HashSet<Vector3Int> _collectedThisFrame = new HashSet<Vector3Int>();

        private void Awake()
        {
            _tilemap = GetComponent<Tilemap>();

            if (_tilemap == null) 
                Debug.LogError($"CoinTilemap: {gameObject.name} 上没有找到Tilemap组件！");

            // 确保有 TilemapCollider2D 组件
            TilemapCollider2D tilemapCollider = GetComponent<TilemapCollider2D>();
            if (tilemapCollider == null)
                Debug.LogWarning($"CoinTilemap: {gameObject.name} 上没有找到TilemapCollider2D组件！建议添加。");
            else if (!tilemapCollider.isTrigger)
                Debug.LogWarning($"CoinTilemap: {gameObject.name} 的TilemapCollider2D应该设置为Trigger！");
        }

        private void LateUpdate()
        {
            // 每帧清空已收集记录
            _collectedThisFrame.Clear();
        }

        /// <summary>
        /// 玩家碰撞到金币瓦片时触发
        /// </summary>
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                Debug.Log($"[CoinTilemap] 检测到玩家进入: {other.gameObject.name}");
                TryCollectCoinsInArea(other);
            }
        }

        /// <summary>
        /// 玩家持续接触金币瓦片时触发
        /// </summary>
        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                TryCollectCoinsInArea(other);
            }
        }

        /// <summary>
        /// 尝试拾取玩家碰撞器范围内的所有金币
        /// </summary>
        private void TryCollectCoinsInArea(Collider2D playerCollider)
        {
            if (useGridDetection)
            {
                // 使用网格检测 - 更全面但性能开销稍大
                TryCollectWithGrid(playerCollider);
            }
            else
            {
                // 使用改进的多点检测
                TryCollectWithMultiplePoints(playerCollider);
            }
        }

        /// <summary>
        /// 方法1：使用网格检测（推荐用于密集金币）
        /// </summary>
        private void TryCollectWithGrid(Collider2D playerCollider)
        {
            Bounds bounds = playerCollider.bounds;
            
            // 根据精度计算网格大小
            int gridSize = 2 + detectionPrecision; // 2-7个检测点
            int totalPoints = gridSize * gridSize;
            
            for (int x = 0; x < gridSize; x++)
            {
                for (int y = 0; y < gridSize; y++)
                {
                    // 计算网格点位置
                    float xPos = bounds.min.x + (bounds.size.x * x / (gridSize - 1));
                    float yPos = bounds.min.y + (bounds.size.y * y / (gridSize - 1));
                    Vector3 checkPoint = new Vector3(xPos, yPos, bounds.center.z);
                    
                    CheckAndCollectTile(checkPoint);
                }
            }
            
            Debug.Log($"[CoinTilemap] 网格检测完成，使用了 {totalPoints} 个检测点");
        }

        /// <summary>
        /// 方法2：使用改进的多点检测
        /// </summary>
        private void TryCollectWithMultiplePoints(Collider2D playerCollider)
        {
            Bounds bounds = playerCollider.bounds;
            
            // 基础检测点
            List<Vector3> checkPoints = new List<Vector3>
            {
                bounds.center, // 中心
                new Vector3(bounds.min.x, bounds.min.y, 0), // 左下
                new Vector3(bounds.max.x, bounds.min.y, 0), // 右下
                new Vector3(bounds.min.x, bounds.max.y, 0), // 左上
                new Vector3(bounds.max.x, bounds.max.y, 0), // 右上
                new Vector3(bounds.center.x, bounds.min.y, 0), // 下中
                new Vector3(bounds.center.x, bounds.max.y, 0), // 上中
                new Vector3(bounds.min.x, bounds.center.y, 0), // 左中
                new Vector3(bounds.max.x, bounds.center.y, 0) // 右中
            };

            // 根据精度添加更多点
            if (detectionPrecision > 1)
            {
                // 添加四分之一点
                checkPoints.Add(new Vector3(bounds.min.x + bounds.size.x * 0.25f, bounds.min.y + bounds.size.y * 0.25f, 0));
                checkPoints.Add(new Vector3(bounds.max.x - bounds.size.x * 0.25f, bounds.min.y + bounds.size.y * 0.25f, 0));
                checkPoints.Add(new Vector3(bounds.min.x + bounds.size.x * 0.25f, bounds.max.y - bounds.size.y * 0.25f, 0));
                checkPoints.Add(new Vector3(bounds.max.x - bounds.size.x * 0.25f, bounds.max.y - bounds.size.y * 0.25f, 0));
            }

            if (detectionPrecision > 2)
            {
                // 添加更多中间点
                checkPoints.Add(new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * 0.25f, 0));
                checkPoints.Add(new Vector3(bounds.center.x, bounds.max.y - bounds.size.y * 0.25f, 0));
                checkPoints.Add(new Vector3(bounds.min.x + bounds.size.x * 0.25f, bounds.center.y, 0));
                checkPoints.Add(new Vector3(bounds.max.x - bounds.size.x * 0.25f, bounds.center.y, 0));
            }

            int collectedCount = 0;
            foreach (Vector3 point in checkPoints)
            {
                if (CheckAndCollectTile(point))
                {
                    collectedCount++;
                }
            }
            
            Debug.Log($"[CoinTilemap] 多点检测完成，使用了 {checkPoints.Count} 个检测点，收集了 {collectedCount} 个金币");
        }

        /// <summary>
        /// 检查并收集指定位置的瓦片
        /// </summary>
        private bool CheckAndCollectTile(Vector3 worldPosition)
        {
            Vector3Int tilePosition = _tilemap.WorldToCell(worldPosition);
            
            // 检查是否已经在这一帧收集过这个瓦片
            if (_collectedThisFrame.Contains(tilePosition))
                return false;

            TileBase tile = _tilemap.GetTile(tilePosition);
            if (tile != null)
            {
                Vector3 tileCenterWorld = _tilemap.GetCellCenterWorld(tilePosition);
                PickupCoin(tilePosition, tileCenterWorld);
                _collectedThisFrame.Add(tilePosition);
                return true;
            }
            
            return false;
        }

        /// <summary>
        /// 拾取指定位置的金币
        /// </summary>
        private void PickupCoin(Vector3Int tilePosition, Vector3 worldPosition)
        {
            // 移除瓦片
            _tilemap.SetTile(tilePosition, null);

            // 添加金币到玩家账户
            if (CoinManager.Instance != null)
                CoinManager.Instance.AddCoins(coinValue);
            else
                Debug.LogWarning("CoinManager 未初始化！");

            // 播放金币拾取音效
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayGainCoin();

            Debug.Log($"拾取金币：{tilePosition} (价值: {coinValue})");
            
            // 可以在这里添加拾取特效
            PlayPickupEffect(worldPosition);
        }

        /// <summary>
        /// 播放拾取特效（可选）
        /// </summary>
        private void PlayPickupEffect(Vector3 position)
        {
            // 这里可以添加粒子效果、声音等
            // 例如：
            // ParticleSystem effect = Instantiate(pickupEffectPrefab, position, Quaternion.identity);
            // effect.Play();
            // Destroy(effect.gameObject, 2f);
            
            // 或者播放声音：
            // AudioSource.PlayClipAtPoint(coinSound, position);
        }

        /// <summary>
        /// 手动拾取指定世界坐标的金币（供外部调用）
        /// </summary>
        public bool TryPickupCoinAt(Vector3 worldPosition)
        {
            if (_tilemap == null)
                return false;

            Vector3Int tilePosition = _tilemap.WorldToCell(worldPosition);
            TileBase tile = _tilemap.GetTile(tilePosition);

            if (tile != null)
            {
                Vector3 tileCenterWorld = _tilemap.GetCellCenterWorld(tilePosition);
                PickupCoin(tilePosition, tileCenterWorld);
                return true;
            }

            return false;
        }

        /// <summary>
        /// 检查指定位置是否有金币
        /// </summary>
        public bool HasCoinAt(Vector3 worldPosition)
        {
            if (_tilemap == null)
                return false;

            Vector3Int tilePosition = _tilemap.WorldToCell(worldPosition);
            return _tilemap.GetTile(tilePosition) != null;
        }

        /// <summary>
        /// 获取剩余金币数量
        /// </summary>
        public int GetRemainingCoinCount()
        {
            if (_tilemap == null) return 0;
            
            int count = 0;
            var bounds = _tilemap.cellBounds;
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                for (int y = bounds.yMin; y < bounds.yMax; y++)
                {
                    Vector3Int pos = new Vector3Int(x, y, 0);
                    if (_tilemap.GetTile(pos) != null)
                        count++;
                }
            }
            return count;
        }

        #region 调试方法

        [Button("测试拾取玩家位置的金币")]
        [PropertySpace(SpaceBefore = 10)]
        private void TestPickupAtPlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                Collider2D playerCollider = player.GetComponent<Collider2D>();
                if (playerCollider != null)
                    TryCollectCoinsInArea(playerCollider);
                else
                    Debug.LogWarning("玩家对象没有Collider2D组件！");
            }
            else
            {
                Debug.LogWarning("找不到玩家对象！");
            }
        }

        [Button("切换检测模式")]
        private void ToggleDetectionMode()
        {
            useGridDetection = !useGridDetection;
            Debug.Log($"检测模式切换为: {(useGridDetection ? "网格检测" : "多点检测")}");
        }

        [ShowInInspector]
        [LabelText("瓦片地图状态")]
        [DisplayAsString]
        private string TilemapStatus =>
            _tilemap == null ? "未找到Tilemap" : $"金币瓦片地图: {_tilemap.name}";

        [ShowInInspector]
        [LabelText("剩余金币数量")]
        [DisplayAsString]
        private string RemainingCoins => 
            _tilemap == null ? "N/A" : $"{GetRemainingCoinCount()} 个";

        [ShowInInspector]
        [LabelText("当前设置")]
        [DisplayAsString]
        private string CurrentSettings => 
            $"模式: {(useGridDetection ? "网格" : "多点")}, 精度: {detectionPrecision}, 价值: {coinValue}";

        #endregion

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // 绘制瓦片地图边界
            if (_tilemap != null)
            {
                Gizmos.color = new Color(1f, 0.84f, 0f, 0.3f); // 金色半透明
                Bounds bounds = _tilemap.localBounds;
                Gizmos.DrawWireCube(transform.position + bounds.center, bounds.size);
            }
        }
#endif
    }
}
