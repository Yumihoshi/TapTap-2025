// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/13
// @version: 1.0
// @description: 随机瓦片地形生成器，使用柏林噪声生成自然地形
// *****************************************************************************

using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Tilemaps;
using Random = System.Random;

namespace Yumihoshi.Systems.TerrainGeneration
{
    public class RandomTerrainGenerator : MonoBehaviour
    {
        [Header("地形生成配置")] [LabelText("地图宽度")] [Tooltip("生成地图的宽度（瓦片数量）")]
        public int mapWidth = 200;

        [LabelText("地图高度")] [Tooltip("生成地图的高度（瓦片数量）")]
        public int mapHeight = 100;

        [LabelText("基础地面高度")] [Tooltip("地面的基础高度位置")]
        public int baseGroundHeight = 20;

        [LabelText("基础天花板高度")] [Tooltip("天花板的基础高度位置")]
        public int baseCeilingHeight = 80;

        [Header("柏林噪声参数")] [LabelText("地面噪声缩放")] [Tooltip("地面高度变化的噪声缩放，值越小地形越平滑")] [Range(0.01f, 0.5f)]
        public float groundNoiseScale = 0.1f;

        [LabelText("天花板噪声缩放")] [Tooltip("天花板高度变化的噪声缩放")] [Range(0.01f, 0.5f)]
        public float ceilingNoiseScale = 0.08f;

        [LabelText("地面高度变化")] [Tooltip("地面高度的最大变化幅度")] [Range(1, 20)]
        public int groundHeightVariation = 10;

        [LabelText("天花板高度变化")] [Tooltip("天花板高度的最大变化幅度")] [Range(1, 20)]
        public int ceilingHeightVariation = 8;

        [LabelText("随机种子")] [Tooltip("地形生成的随机种子，相同种子生成相同地形")]
        public int seed = 12345;

        [Header("瓦片配置")] [LabelText("地面瓦片")] [Tooltip("用于地面的瓦片")]
        public TileBase groundTile;

        [LabelText("天花板瓦片")] [Tooltip("用于天花板的瓦片")]
        public TileBase ceilingTile;

        [LabelText("可摧毁地面瓦片")] [Tooltip("用于可摧毁地面的瓦片")]
        public TileBase destroyableGroundTile;

        [LabelText("可摧毁天花板瓦片")] [Tooltip("用于可摧毁天花板的瓦片")]
        public TileBase destroyableCeilingTile;

        [Header("瓦片地图引用")] [LabelText("普通地面Tilemap")]
        public Tilemap groundTilemap;

        [LabelText("普通天花板Tilemap")] public Tilemap ceilingTilemap;

        [LabelText("可摧毁地面Tilemap")] public Tilemap destroyableGroundTilemap;

        [LabelText("可摧毁天花板Tilemap")] public Tilemap destroyableCeilingTilemap;

        [Header("生成概率")] [LabelText("可摧毁地面概率")] [Tooltip("地面瓦片生成为可摧毁的概率")] [Range(0f, 1f)]
        public float destroyableGroundProbability = 0.3f;

        [LabelText("可摧毁天花板概率")] [Tooltip("天花板瓦片生成为可摧毁的概率")] [Range(0f, 1f)]
        public float destroyableCeilingProbability = 0.2f;

        [Header("洞穴生成")] [LabelText("启用洞穴生成")] public bool enableCaveGeneration = true;

        [LabelText("洞穴噪声缩放")] [Range(0.05f, 0.3f)]
        public float caveNoiseScale = 0.15f;

        [LabelText("洞穴阈值")] [Tooltip("高于此值的区域将生成洞穴")] [Range(0.3f, 0.8f)]
        public float caveThreshold = 0.6f;

        private Random _random;

        private void Start()
        {
            // 如果没有手动调用生成，则自动生成
            if (groundTilemap != null || ceilingTilemap != null) GenerateTerrain();
        }

        /// <summary>
        /// 生成随机地形
        /// </summary>
        [Button("生成地形")]
        [PropertySpace(SpaceBefore = 10)]
        public void GenerateTerrain()
        {
            _random = new Random(seed);

            Debug.Log($"开始生成地形... 种子: {seed}");

            // 清除现有地形
            ClearAllTilemaps();

            // 生成地形数据
            int[,] groundHeights = GenerateGroundHeights();
            int[,] ceilingHeights = GenerateCeilingHeights();
            bool[,] caveMap = enableCaveGeneration ? GenerateCaveMap() : null;

            // 放置瓦片
            PlaceGroundTiles(groundHeights, caveMap);
            PlaceCeilingTiles(ceilingHeights, caveMap);

            Debug.Log("地形生成完成！");
        }

        /// <summary>
        /// 清除所有瓦片地图
        /// </summary>
        private void ClearAllTilemaps()
        {
            if (groundTilemap != null)
                groundTilemap.SetTilesBlock(new BoundsInt(-mapWidth / 2, -mapHeight / 2, 0, mapWidth, mapHeight, 1),
                    new TileBase[mapWidth * mapHeight]);

            if (ceilingTilemap != null)
                ceilingTilemap.SetTilesBlock(new BoundsInt(-mapWidth / 2, -mapHeight / 2, 0, mapWidth, mapHeight, 1),
                    new TileBase[mapWidth * mapHeight]);

            if (destroyableGroundTilemap != null)
                destroyableGroundTilemap.SetTilesBlock(
                    new BoundsInt(-mapWidth / 2, -mapHeight / 2, 0, mapWidth, mapHeight, 1),
                    new TileBase[mapWidth * mapHeight]);

            if (destroyableCeilingTilemap != null)
                destroyableCeilingTilemap.SetTilesBlock(
                    new BoundsInt(-mapWidth / 2, -mapHeight / 2, 0, mapWidth, mapHeight, 1),
                    new TileBase[mapWidth * mapHeight]);
        }

        /// <summary>
        /// 生成地面高度数据
        /// </summary>
        private int[,] GenerateGroundHeights()
        {
            int[,] heights = new int[mapWidth, 1];

            for (int x = 0; x < mapWidth; x++)
            {
                // 使用柏林噪声生成高度
                float noiseValue = Mathf.PerlinNoise((x + seed) * groundNoiseScale, seed * 0.01f);
                int height = baseGroundHeight + Mathf.RoundToInt((noiseValue - 0.5f) * 2f * groundHeightVariation);
                heights[x, 0] = Mathf.Clamp(height, 5, mapHeight - 10);
            }

            return heights;
        }

        /// <summary>
        /// 生成天花板高度数据
        /// </summary>
        private int[,] GenerateCeilingHeights()
        {
            int[,] heights = new int[mapWidth, 1];

            for (int x = 0; x < mapWidth; x++)
            {
                // 使用不同的噪声偏移生成天花板
                float noiseValue = Mathf.PerlinNoise((x + seed + 1000) * ceilingNoiseScale, (seed + 1000) * 0.01f);
                int height = baseCeilingHeight + Mathf.RoundToInt((noiseValue - 0.5f) * 2f * ceilingHeightVariation);
                heights[x, 0] = Mathf.Clamp(height, 15, mapHeight - 5);
            }

            return heights;
        }

        /// <summary>
        /// 生成洞穴地图
        /// </summary>
        private bool[,] GenerateCaveMap()
        {
            bool[,] caveMap = new bool[mapWidth, mapHeight];

            for (int x = 0; x < mapWidth; x++)
            for (int y = 0; y < mapHeight; y++)
            {
                float noiseValue =
                    Mathf.PerlinNoise((x + seed + 2000) * caveNoiseScale, (y + seed + 2000) * caveNoiseScale);
                caveMap[x, y] = noiseValue > caveThreshold;
            }

            return caveMap;
        }

        /// <summary>
        /// 放置地面瓦片
        /// </summary>
        private void PlaceGroundTiles(int[,] groundHeights, bool[,] caveMap)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                int groundHeight = groundHeights[x, 0];

                // 从底部到地面高度生成瓦片
                for (int y = 0; y <= groundHeight; y++)
                {
                    // 检查是否是洞穴
                    if (caveMap != null && caveMap[x, y])
                        continue;

                    Vector3Int position = new Vector3Int(x - mapWidth / 2, y - mapHeight / 2, 0);

                    // 决定使用普通瓦片还是可摧毁瓦片
                    if (_random.NextDouble() < destroyableGroundProbability && destroyableGroundTilemap != null &&
                        destroyableGroundTile != null)
                        destroyableGroundTilemap.SetTile(position, destroyableGroundTile);
                    else if (groundTilemap != null && groundTile != null) groundTilemap.SetTile(position, groundTile);
                }
            }
        }

        /// <summary>
        /// 放置天花板瓦片
        /// </summary>
        private void PlaceCeilingTiles(int[,] ceilingHeights, bool[,] caveMap)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                int ceilingHeight = ceilingHeights[x, 0];

                // 从天花板高度到顶部生成瓦片
                for (int y = ceilingHeight; y < mapHeight; y++)
                {
                    // 检查是否是洞穴
                    if (caveMap != null && caveMap[x, y])
                        continue;

                    Vector3Int position = new Vector3Int(x - mapWidth / 2, y - mapHeight / 2, 0);

                    // 决定使用普通瓦片还是可摧毁瓦片
                    if (_random.NextDouble() < destroyableCeilingProbability && destroyableCeilingTilemap != null &&
                        destroyableCeilingTile != null)
                        destroyableCeilingTilemap.SetTile(position, destroyableCeilingTile);
                    else if (ceilingTilemap != null && ceilingTile != null)
                        ceilingTilemap.SetTile(position, ceilingTile);
                }
            }
        }

        /// <summary>
        /// 生成新的随机种子
        /// </summary>
        [Button("生成随机种子")]
        public void GenerateRandomSeed()
        {
            seed = UnityEngine.Random.Range(0, 999999);
            Debug.Log($"新的随机种子: {seed}");
        }

        /// <summary>
        /// 清除地形
        /// </summary>
        [Button("清除地形")]
        public void ClearTerrain()
        {
            ClearAllTilemaps();
            Debug.Log("地形已清除");
        }

        #region 调试信息

        [ShowInInspector]
        [LabelText("地形统计")]
        [DisplayAsString]
        [PropertySpace(SpaceBefore = 10)]
        private string TerrainStats =>
            $"地图大小: {mapWidth} x {mapHeight}\n" +
            $"地面范围: {baseGroundHeight - groundHeightVariation} - {baseGroundHeight + groundHeightVariation}\n" +
            $"天花板范围: {baseCeilingHeight - ceilingHeightVariation} - {baseCeilingHeight + ceilingHeightVariation}\n" +
            $"可摧毁概率: 地面{destroyableGroundProbability:P}, 天花板{destroyableCeilingProbability:P}";

        [ShowInInspector]
        [LabelText("组件状态")]
        [DisplayAsString]
        private string ComponentStatus =>
            $"地面Tilemap: {(groundTilemap != null ? "✓" : "✗")}\n" +
            $"天花板Tilemap: {(ceilingTilemap != null ? "✓" : "✗")}\n" +
            $"可摧毁地面Tilemap: {(destroyableGroundTilemap != null ? "✓" : "✗")}\n" +
            $"可摧毁天花板Tilemap: {(destroyableCeilingTilemap != null ? "✓" : "✗")}";

        #endregion

        #region Gizmos绘制

        private void OnDrawGizmosSelected()
        {
            // 绘制地图边界
            Vector3 center = new Vector3(0, (mapHeight - baseGroundHeight - baseCeilingHeight) / 4f, 0);
            Vector3 size = new Vector3(mapWidth, mapHeight, 1);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(center, size);

            // 绘制基础地面线
            Gizmos.color = Color.green;
            Vector3 groundStart = new Vector3(-mapWidth / 2f, baseGroundHeight - mapHeight / 2f, 0);
            Vector3 groundEnd = new Vector3(mapWidth / 2f, baseGroundHeight - mapHeight / 2f, 0);
            Gizmos.DrawLine(groundStart, groundEnd);

            // 绘制基础天花板线
            Gizmos.color = Color.blue;
            Vector3 ceilingStart = new Vector3(-mapWidth / 2f, baseCeilingHeight - mapHeight / 2f, 0);
            Vector3 ceilingEnd = new Vector3(mapWidth / 2f, baseCeilingHeight - mapHeight / 2f, 0);
            Gizmos.DrawLine(ceilingStart, ceilingEnd);
        }

        #endregion
    }
}
