// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/13
// @version: 1.0
// @description: 可摧毁天花板瓦片地图
// *****************************************************************************

using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Tilemaps;
using Yumihoshi.Managers;

namespace Yumihoshi.Entities.Terrain
{
    public class DestroyableTianHuaBan : MonoBehaviour
    {
        [Header("破坏配置")] [LabelText("需要的破坏力")] [Tooltip("玩家需要多少破坏力才能破坏这个瓦片")]
        public int requiredDestructionPower = 1;

        private Tilemap _tilemap;

        private void Awake()
        {
            _tilemap = GetComponent<Tilemap>();

            if (_tilemap == null)
                Debug.LogError(
                    $"DestroyableTianHuaBan: {gameObject.name} 上没有找到Tilemap组件！");
        }

        /// <summary>
        /// 尝试破坏指定位置的瓦片
        /// </summary>
        /// <param name="worldPosition">世界坐标位置</param>
        /// <param name="playerDestructionPower">玩家的破坏力</param>
        /// <returns>是否成功破坏</returns>
        public bool TryDestroyTile(Vector3 worldPosition,
            int playerDestructionPower)
        {
            if (_tilemap == null)
                return false;

            // 检查破坏力是否足够
            if (playerDestructionPower < requiredDestructionPower)
            {
                Debug.Log(
                    $"破坏天花板力不足！需要 {requiredDestructionPower}，当前 {playerDestructionPower}");
                return false;
            }

            // 将世界坐标转换为瓦片坐标
            Vector3Int tilePosition = _tilemap.WorldToCell(worldPosition);

            // 检查该位置是否有瓦片
            TileBase tile = _tilemap.GetTile(tilePosition);
            if (tile == null)
            {
                Debug.Log($"天花板位置 {tilePosition} 没有瓦片可破坏");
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
        private void DestroyTileAt(Vector3Int tilePosition,
            Vector3 worldPosition)
        {
            // 删除瓦片
            _tilemap.SetTile(tilePosition, null);

            Debug.Log($"已破坏天花板瓦片：{tilePosition}");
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

        #region 调试方法

        [Button("测试破坏天花板瓦片")]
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
            _tilemap == null ? "未找到Tilemap" : $"天花板瓦片地图: {_tilemap.name}";

        [ShowInInspector]
        [LabelText("破坏配置")]
        [DisplayAsString]
        private string DestructionConfig =>
            $"需要破坏力: {requiredDestructionPower}";

        #endregion
    }
}
