// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/14
// @version: 1.0
// @description: 统一的可摧毁瓦片地图（支持地面、天花板、浮空瓦片）
// *****************************************************************************

using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Tilemaps;
using Yumihoshi.Managers;

namespace Yumihoshi.Entities.Terrain
{
    /// <summary>
    /// 瓦片类型枚举
    /// </summary>
    public enum TileType
    {
        [LabelText("地面")] Ground,
        [LabelText("天花板")] Ceiling,
        [LabelText("浮空瓦片（既是地面又是天花板）")] Floating
    }

    public class DestroyableTilemap : MonoBehaviour
    {
        [Header("瓦片类型")] [LabelText("瓦片类型")] [Tooltip("Ground=地面, Ceiling=天花板, Floating=浮空瓦片（既可以作为地面又可以作为天花板）")]
        public TileType tileType = TileType.Ground;

        [Header("破坏配置")] [LabelText("需要的破坏力")] [Tooltip("玩家需要多少破坏力才能破坏这个瓦片")]
        public int requiredDestructionPower = 1;

        private Tilemap _tilemap;

        private void Awake()
        {
            _tilemap = GetComponent<Tilemap>();

            if (_tilemap == null)
                Debug.LogError(
                    $"DestroyableTilemap: {gameObject.name} 上没有找到Tilemap组件！");
        }

        /// <summary>
        /// 尝试破坏指定位置的瓦片
        /// </summary>
        /// <param name="worldPosition">世界坐标位置</param>
        /// <param name="playerDestructionPower">玩家的破坏力</param>
        /// <returns>是否成功破坏</returns>
        public bool TryDestroyTile(Vector3 worldPosition, int playerDestructionPower)
        {
            if (_tilemap == null)
                return false;

            // 检查破坏力是否足够
            if (playerDestructionPower < requiredDestructionPower)
            {
                Debug.Log(
                    $"破坏力不足！需要 {requiredDestructionPower}，当前 {playerDestructionPower}");
                cExplosive explosive = FindObjectOfType<cExplosive>();
                if (requiredDestructionPower < 5)
                {
                           
                    explosive.OnPlayerAttackWeak();
                    Debug.Log("玩家的破坏力不足以破坏该物体！");
                }
                else
                {
                    explosive.OnPlayerHitBedrock();
                    Debug.Log("玩家打到了基岩！");
                }
                return false;
            }

            // 将世界坐标转换为瓦片坐标
            Vector3Int tilePosition = _tilemap.WorldToCell(worldPosition);

            // 检查该位置是否有瓦片
            TileBase tile = _tilemap.GetTile(tilePosition);
            if (tile == null)
            {
                Debug.Log($"位置 {tilePosition} 没有瓦片可破坏");
                return false;
            }

            // 破坏瓦片
            DestroyTileAt(tilePosition, worldPosition);
            return true;
        }

        /// <summary>
        /// 破坏指定瓦片坐标的瓦片
        /// </summary>
        /// <param name="tilePosition">瓦片坐标</param>
        /// <param name="worldPosition">世界坐标（用于特效位置）</param>
        private void DestroyTileAt(Vector3Int tilePosition, Vector3 worldPosition)
        {
            // 删除瓦片
            _tilemap.SetTile(tilePosition, null);

            // TODO: 在这里添加破坏特效
            // 示例: Instantiate(destroyEffect, worldPosition, Quaternion.identity);

            Debug.Log($"已破坏{GetTileTypeName()}瓦片：{tilePosition}");
        }

        /// <summary>
        /// 检查指定世界坐标位置是否有可破坏的瓦片
        /// </summary>
        /// <param name="worldPosition">世界坐标位置</param>
        /// <returns>是否有瓦片</returns>
        public bool HasTileAt(Vector3 worldPosition)
        {
            if (_tilemap == null)
                return false;

            Vector3Int tilePosition = _tilemap.WorldToCell(worldPosition);
            return _tilemap.GetTile(tilePosition) != null;
        }

        /// <summary>
        /// 获取指定位置瓦片需要的破坏力
        /// </summary>
        /// <param name="worldPosition">世界坐标位置</param>
        /// <returns>需要的破坏力，如果没有瓦片返回-1</returns>
        public int GetRequiredDestructionPower(Vector3 worldPosition)
        {
            return HasTileAt(worldPosition) ? requiredDestructionPower : -1;
        }

        /// <summary>
        /// 获取瓦片类型名称
        /// </summary>
        private string GetTileTypeName()
        {
            return tileType switch
            {
                TileType.Ground => "地面",
                TileType.Ceiling => "天花板",
                TileType.Floating => "浮空",
                _ => "未知"
            };
        }

        #region 调试方法

        [Button("测试破坏瓦片")]
        [PropertySpace(SpaceBefore = 10)]
        private void TestDestroyTile()
        {
            if (_tilemap == null)
            {
                Debug.LogError("没有Tilemap组件！");
                return;
            }

            // 获取玩家当前破坏力
            int playerPower = PlayerLevelManager.IsInitialized
                ? PlayerLevelManager.Instance.CurrentDestructionPower
                : 1;

            // 在玩家位置尝试破坏瓦片
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                TryDestroyTile(player.transform.position, playerPower);
            else
                Debug.LogWarning("找不到玩家对象！");
        }

        [ShowInInspector]
        [LabelText("瓦片地图状态")]
        [DisplayAsString]
        private string TilemapStatus =>
            _tilemap == null ? "未找到Tilemap" : $"{GetTileTypeName()}瓦片地图: {_tilemap.name}";

        [ShowInInspector]
        [LabelText("破坏配置")]
        [DisplayAsString]
        private string DestructionConfig =>
            $"类型: {GetTileTypeName()} | 需要破坏力: {requiredDestructionPower}";

        #endregion
    }
}
