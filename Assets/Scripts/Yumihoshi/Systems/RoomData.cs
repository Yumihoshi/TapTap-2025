// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/16
// @version: 1.0
// @description: 房间数据 - 定义房间的基本信息和连接点
// *****************************************************************************

using Sirenix.OdinInspector;
using UnityEngine;

namespace Yumihoshi.Systems
{
    /// <summary>
    /// 房间数据组件 - 挂载到房间预制体上
    /// </summary>
    public class RoomData : MonoBehaviour
    {
        [Header("房间配置")] [LabelText("房间类型")] public RoomType roomType = RoomType.Normal;

        [LabelText("房间ID")] [Tooltip("用于调试识别房间")]
        public string roomId = "";

        [Header("连接点配置")] [LabelText("可连接方向")] [EnumToggleButtons] [Tooltip("房间有哪些方向可以连接其他房间")]
        public Direction2D availableConnections =
            Direction2D.Up | Direction2D.Down | Direction2D.Left | Direction2D.Right;

        [Header("房间尺寸")] [LabelText("房间宽度（格子数）")] [Tooltip("房间占用多少格子宽度")]
        public int roomWidth = 1;

        [LabelText("房间高度（格子数）")] [Tooltip("房间占用多少格子高度")]
        public int roomHeight = 1;

        [Header("调试信息")] [ShowInInspector] [ReadOnly] [LabelText("已连接方向")]
        private Direction2D _connectedDirections = Direction2D.None;

        /// <summary>
        /// 已连接的方向
        /// </summary>
        public Direction2D ConnectedDirections
        {
            get => _connectedDirections;
            set => _connectedDirections = value;
        }

        /// <summary>
        /// 检查某个方向是否可以连接
        /// </summary>
        public bool CanConnectTo(Direction2D direction)
        {
            return (availableConnections & direction) == direction;
        }

        /// <summary>
        /// 检查某个方向是否已经连接
        /// </summary>
        public bool IsConnectedTo(Direction2D direction)
        {
            return (_connectedDirections & direction) == direction;
        }

        /// <summary>
        /// 标记某个方向已连接
        /// </summary>
        public void MarkAsConnected(Direction2D direction)
        {
            _connectedDirections |= direction;
        }

        /// <summary>
        /// 获取方向对应的世界位置偏移
        /// </summary>
        public static Vector2Int GetDirectionOffset(Direction2D direction)
        {
            return direction switch
            {
                Direction2D.Up => new Vector2Int(0, 1),
                Direction2D.Down => new Vector2Int(0, -1),
                Direction2D.Left => new Vector2Int(-1, 0),
                Direction2D.Right => new Vector2Int(1, 0),
                _ => Vector2Int.zero
            };
        }

        /// <summary>
        /// 获取相反方向
        /// </summary>
        public static Direction2D GetOppositeDirection(Direction2D direction)
        {
            return direction switch
            {
                Direction2D.Up => Direction2D.Down,
                Direction2D.Down => Direction2D.Up,
                Direction2D.Left => Direction2D.Right,
                Direction2D.Right => Direction2D.Left,
                _ => Direction2D.None
            };
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // 绘制房间边界
            Gizmos.color = roomType switch
            {
                RoomType.Spawn => Color.green,
                RoomType.Boss => Color.red,
                _ => Color.cyan
            };

            Vector3 size = new Vector3(roomWidth, roomHeight, 0);
            Gizmos.DrawWireCube(transform.position, size);

            // 绘制可连接方向
            Gizmos.color = Color.yellow;
            float arrowLength = 0.5f;

            if (CanConnectTo(Direction2D.Up))
                DrawArrow(transform.position, Vector3.up * arrowLength);
            if (CanConnectTo(Direction2D.Down))
                DrawArrow(transform.position, Vector3.down * arrowLength);
            if (CanConnectTo(Direction2D.Left))
                DrawArrow(transform.position, Vector3.left * arrowLength);
            if (CanConnectTo(Direction2D.Right))
                DrawArrow(transform.position, Vector3.right * arrowLength);
        }

        private void DrawArrow(Vector3 from, Vector3 direction)
        {
            Gizmos.DrawRay(from, direction);
            // 绘制箭头头部
            Vector3 arrowHead = from + direction;
            Vector3 right = Quaternion.Euler(0, 0, 45) * direction * 0.3f;
            Vector3 left = Quaternion.Euler(0, 0, -45) * direction * 0.3f;
            Gizmos.DrawRay(arrowHead, -right);
            Gizmos.DrawRay(arrowHead, -left);
        }
#endif
    }
}
