// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/16
// @version: 1.0
// @description: 地牢生成器 - 随机连接房间生成地牢
// *****************************************************************************

using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Yumihoshi.Systems
{
    /// <summary>
    /// 地牢生成器 - 使用随机连接算法生成地牢
    /// </summary>
    public class DungeonGenerator : MonoBehaviour
    {
        [Header("房间预制体配置")] [LabelText("出生点房间")] [Required] [Tooltip("玩家出生的起始房间")]
        public GameObject spawnRoomPrefab;

        [LabelText("普通房间列表")] [Tooltip("用于随机的36个普通房间预制体")]
        public List<GameObject> normalRoomPrefabs = new();

        [LabelText("Boss房间列表")] [Tooltip("4个Boss房间预制体，会随机选2个作为终点")]
        public List<GameObject> bossRoomPrefabs = new();

        [Header("生成配置")] [LabelText("普通房间数量")] [Range(5, 50)] [Tooltip("生成多少个普通房间")]
        public int normalRoomCount = 20;

        [LabelText("Boss房间数量")] [Range(1, 4)] [Tooltip("从Boss房间列表中随机选择多少个")]
        public int bossRoomCount = 2;

        [LabelText("房间间距")] [Tooltip("房间之间的间距（Unity单位）")]
        public float roomSpacing = 20f;

        [LabelText("最大生成尝试次数")] [Tooltip("防止死循环")]
        public int maxGenerationAttempts = 1000;

        [Header("调试选项")] [LabelText("显示调试信息")] public bool showDebugInfo = true;

        [LabelText("生成后自动连接路径")] [Tooltip("生成后自动创建通道连接")]
        public bool autoConnectPaths = true;

        // 私有字段
        private readonly Dictionary<Vector2Int, GameObject> _grid = new();
        private readonly List<GameObject> _generatedRooms = new();
        private GameObject _dungeonContainer;

        #region 公共方法

        /// <summary>
        /// 生成地牢
        /// </summary>
        [Button("生成地牢", ButtonSizes.Large)]
        [PropertySpace(SpaceBefore = 10, SpaceAfter = 10)]
        public void GenerateDungeon()
        {
            // 清理之前生成的地牢
            ClearDungeon();

            // 验证配置
            if (!ValidateConfiguration())
            {
                Debug.LogError("[DungeonGenerator] 配置验证失败！");
                return;
            }

            Debug.Log("[DungeonGenerator] 开始生成地牢...");

            // 创建容器
            _dungeonContainer = new GameObject("Generated Dungeon");
            _dungeonContainer.transform.SetParent(transform);

            // 1. 生成出生点房间
            GameObject spawnRoom = GenerateSpawnRoom();
            if (spawnRoom == null)
            {
                Debug.LogError("[DungeonGenerator] 生成出生点失败！");
                return;
            }

            // 2. 生成普通房间
            List<GameObject> normalRooms = GenerateNormalRooms();
            Debug.Log($"[DungeonGenerator] 成功生成 {normalRooms.Count} 个普通房间");

            // 3. 生成Boss房间
            List<GameObject> bossRooms = GenerateBossRooms();
            Debug.Log($"[DungeonGenerator] 成功生成 {bossRooms.Count} 个Boss房间");

            // 4. 连接所有房间
            if (autoConnectPaths) ConnectRooms();

            Debug.Log($"[DungeonGenerator] 地牢生成完成！总计 {_generatedRooms.Count} 个房间");
        }

        /// <summary>
        /// 清��生成的地牢
        /// </summary>
        [Button("清理地牢", ButtonSizes.Medium)]
        public void ClearDungeon()
        {
            _grid.Clear();
            _generatedRooms.Clear();

            if (_dungeonContainer != null)
            {
                if (Application.isPlaying)
                    Destroy(_dungeonContainer);
                else
                    DestroyImmediate(_dungeonContainer);
            }

            Debug.Log("[DungeonGenerator] 地牢已清理");
        }

        #endregion

        #region 私有生成方法

        /// <summary>
        /// 验证配置
        /// </summary>
        private bool ValidateConfiguration()
        {
            if (spawnRoomPrefab == null)
            {
                Debug.LogError("[DungeonGenerator] 未设置出生点房间预制体！");
                return false;
            }

            if (normalRoomPrefabs.Count == 0)
            {
                Debug.LogError("[DungeonGenerator] 普通房间列表为空！");
                return false;
            }

            if (bossRoomPrefabs.Count == 0)
            {
                Debug.LogError("[DungeonGenerator] Boss房间列表为空！");
                return false;
            }

            if (bossRoomCount > bossRoomPrefabs.Count)
            {
                Debug.LogWarning(
                    $"[DungeonGenerator] Boss房间数量 ({bossRoomCount}) 超过可用Boss房间 ({bossRoomPrefabs.Count})，已调整");
                bossRoomCount = bossRoomPrefabs.Count;
            }

            return true;
        }

        /// <summary>
        /// 生成出生点房间
        /// </summary>
        private GameObject GenerateSpawnRoom()
        {
            Vector2Int spawnPos = Vector2Int.zero;
            Vector3 worldPos = GridToWorld(spawnPos);

            GameObject room = InstantiateRoom(spawnRoomPrefab, worldPos, spawnPos);

            if (room != null) Debug.Log($"[DungeonGenerator] 出生点房间生成于 {spawnPos}");

            return room;
        }

        /// <summary>
        /// 生成普通房间
        /// </summary>
        private List<GameObject> GenerateNormalRooms()
        {
            List<GameObject> rooms = new List<GameObject>();
            int attempts = 0;

            while (rooms.Count < normalRoomCount && attempts < maxGenerationAttempts)
            {
                attempts++;

                // 随机选择一个已存在的房间作为连接点
                GameObject parentRoom = GetRandomExistingRoom();
                if (parentRoom == null)
                {
                    Debug.LogError("[DungeonGenerator] 找不到已存在的房间！这不应该发生。");
                    continue;
                }

                RoomData parentData = parentRoom.GetComponent<RoomData>();
                if (parentData == null)
                {
                    Debug.LogError($"[DungeonGenerator] 房间 {parentRoom.name} 没有RoomData组件！");
                    continue;
                }

                // 调试：输出父房间信息
                if (attempts <= 10 || attempts % 100 == 0)
                    Debug.Log(
                        $"[DungeonGenerator] 尝试 {attempts}: 选择父房间 {parentRoom.name}，可连接方向: {parentData.availableConnections}，已连接方向: {parentData.ConnectedDirections}");

                // 获取所有可用的方向（未被占用的）
                Vector2Int parentGridPos = WorldToGrid(parentRoom.transform.position);
                Direction2D[] allDirections = { Direction2D.Up, Direction2D.Down, Direction2D.Left, Direction2D.Right };
                List<Direction2D> validDirections = new List<Direction2D>();

                foreach (Direction2D dir in allDirections)
                {
                    // 检查父房间是否支持这个方向
                    if (!parentData.CanConnectTo(dir))
                        continue;

                    // 计算新位置
                    Vector2Int testPos = parentGridPos + RoomData.GetDirectionOffset(dir);

                    // 检查位置是否已被占用
                    if (_grid.ContainsKey(testPos))
                        continue;

                    validDirections.Add(dir);
                }

                if (validDirections.Count == 0)
                {
                    if (attempts <= 10) Debug.Log($"[DungeonGenerator] 房间 {parentRoom.name} 没有可用的连接方向");
                    continue;
                }

                // 随机选择一个有效方向
                Direction2D direction = validDirections[Random.Range(0, validDirections.Count)];
                Vector2Int newGridPos = parentGridPos + RoomData.GetDirectionOffset(direction);

                // 随机选择一个普通房间预制体
                GameObject roomPrefab = normalRoomPrefabs[Random.Range(0, normalRoomPrefabs.Count)];

                // 注释掉预制体连接方向检查 - 我们会在实例化后强制设置
                /*
                RoomData prefabRoomData = roomPrefab.GetComponent<RoomData>();
                Direction2D oppositeDir = RoomData.GetOppositeDirection(direction);
                if (prefabRoomData != null && !prefabRoomData.CanConnectTo(oppositeDir))
                {
                    if (showDebugInfo && attempts <= 20)
                        Debug.Log($"[DungeonGenerator] 预制体 {roomPrefab.name} 不支持从 {oppositeDir} 方向连接，跳过");
                    continue;
                }
                */

                // 生成房间
                Vector3 worldPos = GridToWorld(newGridPos);
                GameObject newRoom = InstantiateRoom(roomPrefab, worldPos, newGridPos);

                if (newRoom != null)
                {
                    Direction2D oppositeDir = RoomData.GetOppositeDirection(direction);

                    // 标记连接
                    parentData.MarkAsConnected(direction);
                    RoomData newRoomData = newRoom.GetComponent<RoomData>();
                    if (newRoomData != null)
                    {
                        // 强制设置新房间支持所有方向（覆盖预制体的设置）
                        newRoomData.availableConnections =
                            Direction2D.Up | Direction2D.Down | Direction2D.Left | Direction2D.Right;
                        newRoomData.MarkAsConnected(oppositeDir);
                    }

                    rooms.Add(newRoom);

                    if (showDebugInfo)
                        Debug.Log(
                            $"[DungeonGenerator] 普通房间 {rooms.Count}/{normalRoomCount} 生成于 {newGridPos}，连接到 {parentGridPos} 的 {direction} 方向");
                }
            }

            if (attempts >= maxGenerationAttempts)
                Debug.LogWarning(
                    $"[DungeonGenerator] 达到最大尝试次数 ({maxGenerationAttempts})，仅生成了 {rooms.Count}/{normalRoomCount} 个普通房间");

            return rooms;
        }

        /// <summary>
        /// 生成Boss房间
        /// </summary>
        private List<GameObject> GenerateBossRooms()
        {
            List<GameObject> rooms = new List<GameObject>();

            // 从Boss房间列表中随机选择
            List<GameObject> selectedBossPrefabs = bossRoomPrefabs
                .OrderBy(_ => Random.value) // 修复：使用 _ 代替未使用的参数
                .Take(bossRoomCount)
                .ToList();

            foreach (GameObject bossPrefab in selectedBossPrefabs)
            {
                bool placed = false;
                int prefabAttempts = 0;

                while (!placed && prefabAttempts < 100)
                {
                    prefabAttempts++;

                    // 随机选择一个已存在的房间作为连接点
                    GameObject parentRoom = GetRandomExistingRoom();
                    if (parentRoom == null) continue;

                    RoomData parentData = parentRoom.GetComponent<RoomData>();
                    if (parentData == null) continue;

                    // 获取父房间的网格位置
                    Vector2Int parentGridPos = WorldToGrid(parentRoom.transform.position);

                    // 尝试所有可能的方向
                    Direction2D[] allDirections =
                        { Direction2D.Up, Direction2D.Down, Direction2D.Left, Direction2D.Right };
                    List<Direction2D> validDirections = new List<Direction2D>();

                    foreach (Direction2D dir in allDirections)
                    {
                        if (!parentData.CanConnectTo(dir))
                            continue;

                        Vector2Int testGridPos = parentGridPos + RoomData.GetDirectionOffset(dir); // 修复：重命名变量

                        if (_grid.ContainsKey(testGridPos))
                            continue;

                        validDirections.Add(dir);
                    }

                    if (validDirections.Count == 0) continue;

                    // 随机选择一个有效方向
                    Direction2D direction = validDirections[Random.Range(0, validDirections.Count)];
                    Vector2Int newGridPos = parentGridPos + RoomData.GetDirectionOffset(direction); // 修复：只声明一次

                    RoomData bossPrefabData = bossPrefab.GetComponent<RoomData>();
                    Direction2D oppositeDir = RoomData.GetOppositeDirection(direction);
                    if (bossPrefabData != null && !bossPrefabData.CanConnectTo(oppositeDir))
                        continue;

                    // 生成Boss房间
                    Vector3 worldPos = GridToWorld(newGridPos);
                    GameObject newRoom = InstantiateRoom(bossPrefab, worldPos, newGridPos);

                    if (newRoom != null)
                    {
                        // 标记连接
                        parentData.MarkAsConnected(direction);
                        RoomData newRoomData = newRoom.GetComponent<RoomData>();
                        if (newRoomData != null)
                        {
                            // 强制设置Boss房间支持所有方向
                            newRoomData.availableConnections = Direction2D.Up | Direction2D.Down | Direction2D.Left |
                                                               Direction2D.Right;
                            newRoomData.MarkAsConnected(oppositeDir);
                        }

                        rooms.Add(newRoom);
                        placed = true;

                        if (showDebugInfo)
                            Debug.Log($"[DungeonGenerator] Boss房间 {rooms.Count}/{bossRoomCount} 生成于 {newGridPos}");
                    }
                }

                if (!placed)
                    Debug.LogWarning($"[DungeonGenerator] 无法放置Boss房间 {bossPrefab.name}，已尝试 {prefabAttempts} 次");
            }

            return rooms;
        }

        /// <summary>
        /// 实例化房间
        /// </summary>
        private GameObject InstantiateRoom(GameObject prefab, Vector3 worldPos, Vector2Int gridPos)
        {
            GameObject room = Instantiate(prefab, worldPos, Quaternion.identity, _dungeonContainer.transform);
            room.name = $"{prefab.name}_{gridPos.x}_{gridPos.y}";

            _grid[gridPos] = room;
            _generatedRooms.Add(room);

            return room;
        }

        /// <summary>
        /// 获取随机已存在的房间
        /// </summary>
        private GameObject GetRandomExistingRoom()
        {
            if (_generatedRooms.Count == 0) return null;
            return _generatedRooms[Random.Range(0, _generatedRooms.Count)];
        }

        /// <summary>
        /// 获取房间的随机可用连接方向
        /// </summary>
        private Direction2D GetRandomAvailableDirection(RoomData roomData)
        {
            List<Direction2D> availableDirections = new List<Direction2D>();

            Direction2D[] allDirections = { Direction2D.Up, Direction2D.Down, Direction2D.Left, Direction2D.Right };

            foreach (Direction2D dir in allDirections)
                if (roomData.CanConnectTo(dir) && !roomData.IsConnectedTo(dir))
                    availableDirections.Add(dir);

            if (availableDirections.Count == 0)
                return Direction2D.None;

            return availableDirections[Random.Range(0, availableDirections.Count)];
        }

        /// <summary>
        /// 连接房间（创建通道）
        /// </summary>
        private void ConnectRooms()
        {
            // TODO: 在这里实现通道创建逻辑
            // 可以根据房间的ConnectedDirections创建走廊或门
            Debug.Log("[DungeonGenerator] 房间连接完成（通道生成待实现）");
        }

        #endregion

        #region 坐标转换

        /// <summary>
        /// 网格坐标转世界坐标
        /// </summary>
        private Vector3 GridToWorld(Vector2Int gridPos)
        {
            return new Vector3(gridPos.x * roomSpacing, gridPos.y * roomSpacing, 0);
        }

        /// <summary>
        /// 世界坐标转网格坐标
        /// </summary>
        private Vector2Int WorldToGrid(Vector3 worldPos)
        {
            return new Vector2Int(
                Mathf.RoundToInt(worldPos.x / roomSpacing),
                Mathf.RoundToInt(worldPos.y / roomSpacing)
            );
        }

        #endregion

        #region 调试方法

        [ShowInInspector]
        [LabelText("生成统计")]
        [DisplayAsString]
        [PropertySpace(SpaceBefore = 10)]
        private string GenerationStats =>
            $"已生成房间: {_generatedRooms.Count} | 网格占用: {_grid.Count}";

        #endregion

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!showDebugInfo || _grid.Count == 0) return;

            // 绘制网格
            Gizmos.color = new Color(0.5f, 0.5f, 0.5f, 0.3f);
            foreach (var kvp in _grid)
            {
                Vector3 worldPos = GridToWorld(kvp.Key);
                Gizmos.DrawWireCube(worldPos, Vector3.one * roomSpacing * 0.9f);
            }

            // 绘制连接线
            Gizmos.color = Color.green;
            foreach (var room in _generatedRooms)
            {
                RoomData roomData = room.GetComponent<RoomData>();
                if (roomData == null) continue;

                Vector2Int gridPos = WorldToGrid(room.transform.position);

                Direction2D[] directions = { Direction2D.Up, Direction2D.Down, Direction2D.Left, Direction2D.Right };
                foreach (Direction2D dir in directions)
                    if (roomData.IsConnectedTo(dir))
                    {
                        Vector2Int neighborPos = gridPos + RoomData.GetDirectionOffset(dir);
                        if (_grid.ContainsKey(neighborPos))
                        {
                            Vector3 start = GridToWorld(gridPos);
                            Vector3 end = GridToWorld(neighborPos);
                            Gizmos.DrawLine(start, end);
                        }
                    }
            }
        }
#endif
    }
}
