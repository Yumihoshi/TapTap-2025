// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/14
// @version: 1.2
// @description: 基于TileType的地面/天花板检测器 - 支持椭圆形状检测
// *****************************************************************************

using Sirenix.OdinInspector;
using UnityEngine;
using Yumihoshi.Entities.Terrain;

namespace Yumihoshi.Player
{
    /// <summary>
    /// 地面检测器 - 通过检测瓦片地图的TileType来判断是否在地面/天花板上
    /// </summary>
    public class GroundDetector : MonoBehaviour
    {
        [Header("检测设置")]
        [Tooltip("地面检测点（玩家脚下）- 由PlayerMove提供")]
        public Transform groundCheckPoint;

        [Tooltip("天花板检测点（玩家头顶）- 由ReverseGravity提供")]
        public Transform ceilingCheckPoint;

        [Header("检测形状")]
        [Tooltip("使用椭圆检测")]
        public bool useEllipseDetection = true;

        [ShowIf("useEllipseDetection")]
        [Tooltip("椭圆X轴半径")]
        public float ellipseRadiusX = 0.8f;

        [ShowIf("useEllipseDetection")]
        [Tooltip("椭圆Y轴半径")]
        public float ellipseRadiusY = 0.1f;

        [HideIf("useEllipseDetection")]
        [Tooltip("圆形检测半径")]
        public float circleCheckRadius = 0.2f;

        [Tooltip("检测点数量（椭圆检测时使用）")]
        [Range(4, 24)]
        public int detectionPointCount = 12;

        [Header("调试")]
        [Tooltip("是否显示调试信息")]
        public bool showDebugInfo;

        private ReverseGravity _reverseGravity;

        private void Awake()
        {
            _reverseGravity = GetComponent<ReverseGravity>();
        }

        /// <summary>
        /// 检测指定位置是否有地面（包括Ground和Floating类型的瓦片）
        /// 对于Floating类型，只有在正常重力下才算作地面
        /// </summary>
        public bool IsOnGround(Vector3 position)
        {
            var tilemaps = FindObjectsOfType<DestroyableTilemap>();
            bool isReversed = _reverseGravity != null && _reverseGravity.IsReversed;

            Vector3 checkPosition = isReversed && ceilingCheckPoint != null
                ? ceilingCheckPoint.position
                : position;

            foreach (var tilemap in tilemaps)
            {
                bool isGroundType = tilemap.tileType == TileType.Ground;
                bool isFloatingInNormalGravity = tilemap.tileType == TileType.Floating && !isReversed;

                if (isGroundType || isFloatingInNormalGravity)
                {
                    bool hasTile = useEllipseDetection
                        ? CheckEllipseArea(tilemap, checkPosition, ellipseRadiusX, ellipseRadiusY, detectionPointCount)
                        : CheckCircleArea(tilemap, checkPosition, circleCheckRadius);

                    if (hasTile)
                    {
                        if (showDebugInfo)
                            Debug.Log($"检测到地面: {tilemap.tileType} (反重力:{isReversed}) at {checkPosition}");
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// 检测指定位置是否有天花板（包括Ceiling和Floating类型的瓦片）
        /// 对于Floating类型，只有在反重力状态下才算作天花板
        /// </summary>
        public bool IsOnCeiling(Vector3 position)
        {
            var tilemaps = FindObjectsOfType<DestroyableTilemap>();
            bool isReversed = _reverseGravity != null && _reverseGravity.IsReversed;

            Vector3 checkPosition = isReversed && ceilingCheckPoint != null
                ? ceilingCheckPoint.position
                : position;

            foreach (var tilemap in tilemaps)
            {
                bool isCeilingType = tilemap.tileType == TileType.Ceiling;
                bool isFloatingInReverseGravity = tilemap.tileType == TileType.Floating && isReversed;

                if (isCeilingType || isFloatingInReverseGravity)
                {
                    bool hasTile = useEllipseDetection
                        ? CheckEllipseArea(tilemap, checkPosition, ellipseRadiusX, ellipseRadiusY, detectionPointCount)
                        : CheckCircleArea(tilemap, checkPosition, circleCheckRadius);

                    if (hasTile)
                    {
                        if (showDebugInfo)
                            Debug.Log($"检测到天花板: {tilemap.tileType} (反重力:{isReversed}) at {checkPosition}");
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// 使用椭圆形状进行天花板检测（兼容ReverseGravity调用）
        /// </summary>
        public bool IsOnCeilingEllipse(Vector2 position, float radiusX, float radiusY, int pointCount = 12)
        {
            var tilemaps = FindObjectsOfType<DestroyableTilemap>();
            bool isReversed = _reverseGravity != null && _reverseGravity.IsReversed;

            foreach (var tilemap in tilemaps)
            {
                bool isCeilingType = tilemap.tileType == TileType.Ceiling;
                bool isFloatingInReverseGravity = tilemap.tileType == TileType.Floating && isReversed;

                if (isCeilingType || isFloatingInReverseGravity)
                {
                    if (CheckEllipseArea(tilemap, position, radiusX, radiusY, pointCount))
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 检测圆形区域内是否有瓦片
        /// </summary>
        private bool CheckCircleArea(DestroyableTilemap tilemap, Vector3 center, float radius)
        {
            // 检测中心点
            if (tilemap.HasTileAt(center))
                return true;

            // 检测圆周上的点
            int sampleCount = 8;
            float angleStep = 360f / sampleCount;

            for (int i = 0; i < sampleCount; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius,
                    0
                );
                Vector3 checkPos = center + offset;

                if (tilemap.HasTileAt(checkPos))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 检测椭圆区域内是否有瓦片
        /// </summary>
        private bool CheckEllipseArea(DestroyableTilemap tilemap, Vector3 center, float radiusX, float radiusY, int pointCount)
        {
            // 检测中心点
            if (tilemap.HasTileAt(center))
                return true;

            // 检测椭圆周边的点
            for (int i = 0; i < pointCount; i++)
            {
                float angle = i * (360f / pointCount) * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(
                    Mathf.Cos(angle) * radiusX,
                    Mathf.Sin(angle) * radiusY,
                    0
                );
                Vector3 checkPos = center + offset;

                if (tilemap.HasTileAt(checkPos))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 获取椭圆检测点（用于调试显示）
        /// </summary>
        public Vector2[] GetEllipsePoints(Vector2 position, float radiusX, float radiusY, int pointCount = 24)
        {
            Vector2[] points = new Vector2[pointCount];
            for (int i = 0; i < pointCount; i++)
            {
                float angle = i * (360f / pointCount) * Mathf.Deg2Rad;
                points[i] = position + new Vector2(
                    Mathf.Cos(angle) * radiusX,
                    Mathf.Sin(angle) * radiusY
                );
            }
            return points;
        }

        /// <summary>
        /// 获取指定位置的瓦片类型信息（用于调试）
        /// </summary>
        public string GetTileTypeInfo(Vector3 position)
        {
            var tilemaps = FindObjectsOfType<DestroyableTilemap>();
            string info = "瓦片检测信息:\n";
            bool isReversed = _reverseGravity != null && _reverseGravity.IsReversed;
            info += $"重力状态: {(isReversed ? "反重力" : "正常")}\n";
            info += $"检测形状: {(useEllipseDetection ? $"椭圆({ellipseRadiusX}x{ellipseRadiusY})" : $"圆形({circleCheckRadius})")}\n";

            foreach (var tilemap in tilemaps)
                if (tilemap.HasTileAt(position))
                {
                    info += $"- {tilemap.gameObject.name}: {tilemap.tileType}\n";

                    if (tilemap.tileType == TileType.Floating)
                        info += $"  作为: {(isReversed ? "天花板" : "地面")}\n";
                }

            return info;
        }

        #region Odin Inspector 调试按钮

        [Button("测试地面检测", ButtonSizes.Medium)]
        [PropertySpace(SpaceBefore = 10)]
        [InfoBox("点击按钮测试当前位置的地面检测")]
        private void TestGroundDetection()
        {
            if (groundCheckPoint == null && ceilingCheckPoint == null)
            {
                Debug.LogError("未设置检测点！");
                return;
            }

            bool isReversed = _reverseGravity != null && _reverseGravity.IsReversed;
            Transform activeCheckPoint = isReversed ? ceilingCheckPoint : groundCheckPoint;

            if (activeCheckPoint == null)
            {
                Debug.LogError($"未设置{(isReversed ? "天花板" : "地面")}检测点！");
                return;
            }

            bool onGround = IsOnGround(activeCheckPoint.position);
            bool onCeiling = IsOnCeiling(activeCheckPoint.position);

            Debug.Log("===== 地面检测结果 =====");
            Debug.Log($"当前使用检测点: {activeCheckPoint.name}");
            Debug.Log($"检测位置: {activeCheckPoint.position}");
            Debug.Log($"检测形状: {(useEllipseDetection ? $"椭圆({ellipseRadiusX}x{ellipseRadiusY})" : $"圆形({circleCheckRadius})")}");
            Debug.Log($"在地面上: {onGround}");
            Debug.Log($"在天花板上: {onCeiling}");
            Debug.Log($"重力状态: {(isReversed ? "反重力" : "正常")}");
            Debug.Log(GetTileTypeInfo(activeCheckPoint.position));
        }

        [ShowInInspector]
        [LabelText("当前配置状态")]
        [DisplayAsString]
        [PropertySpace(SpaceBefore = 5)]
        private string ConfigStatus
        {
            get
            {
                if (groundCheckPoint == null && ceilingCheckPoint == null)
                    return "❌ 未配置检测点";

                bool isReversed = _reverseGravity != null && _reverseGravity.IsReversed;
                string gravityState = isReversed ? "反重力" : "正常";
                string activePoint = isReversed ? "天花板检测点" : "地面检测点";
                string shapeInfo = useEllipseDetection ? 
                    $"椭圆({ellipseRadiusX}x{ellipseRadiusY})" : 
                    $"圆形({circleCheckRadius})";

                return $"✅ 已配置 | 使用: {activePoint} | 形状: {shapeInfo} | 重力: {gravityState}";
            }
        }

        #endregion

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            bool isReversed = _reverseGravity != null && _reverseGravity.IsReversed;

            // 根据重力状态选择激活的检测点
            Transform activeCheckPoint = isReversed ? ceilingCheckPoint : groundCheckPoint;
            Transform inactiveCheckPoint = isReversed ? groundCheckPoint : ceilingCheckPoint;

            // 绘制激活的检测点
            if (activeCheckPoint != null)
            {
                Color gizmoColor = isReversed ? new Color(0f, 1f, 1f, 0.3f) : new Color(0f, 1f, 0f, 0.3f);
                Color wireColor = isReversed ? Color.cyan : Color.green;

                Gizmos.color = gizmoColor;

                if (useEllipseDetection)
                {
                    // 绘制椭圆区域
                    Vector2[] ellipsePoints = GetEllipsePoints(activeCheckPoint.position, ellipseRadiusX, ellipseRadiusY, 24);
                    for (int i = 0; i < ellipsePoints.Length; i++)
                    {
                        Vector2 nextPoint = ellipsePoints[(i + 1) % ellipsePoints.Length];
                        Gizmos.DrawLine(ellipsePoints[i], nextPoint);
                    }

                    // 绘制检测点
                    Gizmos.color = wireColor;
                    Vector2[] detectionPoints = GetEllipsePoints(activeCheckPoint.position, ellipseRadiusX, ellipseRadiusY, detectionPointCount);
                    foreach (Vector2 point in detectionPoints)
                    {
                        Gizmos.DrawWireSphere(point, 0.01f);
                    }
                }
                else
                {
                    // 绘制圆形区域
                    Gizmos.DrawSphere(activeCheckPoint.position, circleCheckRadius);
                    Gizmos.color = wireColor;
                    Gizmos.DrawWireSphere(activeCheckPoint.position, circleCheckRadius);
                }
            }

            // 绘制非激活的检测点（半透明灰色）
            if (inactiveCheckPoint != null)
            {
                Gizmos.color = new Color(0.5f, 0.5f, 0.5f, 0.2f);
                if (useEllipseDetection)
                {
                    Vector2[] ellipsePoints = GetEllipsePoints(inactiveCheckPoint.position, ellipseRadiusX, ellipseRadiusY, 24);
                    for (int i = 0; i < ellipsePoints.Length; i++)
                    {
                        Vector2 nextPoint = ellipsePoints[(i + 1) % ellipsePoints.Length];
                        Gizmos.DrawLine(ellipsePoints[i], nextPoint);
                    }
                }
                else
                {
                    Gizmos.DrawWireSphere(inactiveCheckPoint.position, circleCheckRadius);
                }
            }
        }
#endif
    }
}