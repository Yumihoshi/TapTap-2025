// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/12 20:12
// @version: 1.1
// @description: 反重力系统 - 让玩家能够"站在天花板上"，支持椭圆形状检测
// *****************************************************************************

using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Yumihoshi.Player
{
    public class ReverseGravity : MonoBehaviour
    {
        #region 序列化字段

        [Header("反重力设置")] 
        [LabelText("反重力强度")] 
        [SerializeField]
        private float reverseGravityScale = -1f;

        [Header("天花板检测")] 
        [LabelText("天花板检测点")]
        public Transform ceilingCheck;

        [Header("检测形状设置")]
        [LabelText("使用椭圆检测")] 
        [SerializeField]
        private bool useEllipseDetection = true;

        [ShowIf("useEllipseDetection")]
        [LabelText("椭圆X轴半径")] 
        [SerializeField]
        private float ellipseRadiusX = 0.2f;

        [ShowIf("useEllipseDetection")]
        [LabelText("椭圆Y轴半径")] 
        [SerializeField]
        private float ellipseRadiusY = 0.1f;

        [HideIf("useEllipseDetection")]
        [LabelText("圆形检测半径")] 
        [SerializeField]
        private float circleCheckRadius = 0.1f;

        [Header("检测方式选择")] 
        [LabelText("使用TileType检测")] 
        [Tooltip("启用后将使用TileType检测而不是Layer检测")] 
        [SerializeField]
        private bool useTileTypeDetection = true;

        [ShowIf("useTileTypeDetection")] 
        [LabelText("地面检测器")] 
        [SerializeField]
        private GroundDetector groundDetector;

        [HideIf("useTileTypeDetection")] 
        [LabelText("天花板图层")] 
        [SerializeField]
        private LayerMask ceilingLayer;

        #endregion

        #region 私有字段

        private Rigidbody2D _rb;
        private SpriteRenderer _spriteRenderer;
        private Animator _animator;
        private PlayerMove _playerMove;
        private float _originalGravityScale;

        #endregion

        #region 属性

        public bool IsReversed { get; private set; }
        public bool IsCeilingGrounded { get; private set; }

        #endregion

        #region Unity生命周期

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _animator = GetComponent<Animator>();
            _playerMove = GetComponent<PlayerMove>();

            // 记录原始重力
            _originalGravityScale = _rb.gravityScale;

            // 如果没有设置天花板检测点，创建一个
            if (ceilingCheck == null)
            {
                GameObject ceilingCheckObj = new GameObject("CeilingCheck");
                ceilingCheckObj.transform.SetParent(transform);
                ceilingCheckObj.transform.localPosition = new Vector3(0, 0.5f, 0);
                ceilingCheck = ceilingCheckObj.transform;
            }

            // 如果启用TileType检测但没有设置GroundDetector，尝试获取
            if (useTileTypeDetection && groundDetector == null)
            {
                groundDetector = GetComponent<GroundDetector>();

                // 如果仍然没有，自动添加一个
                if (groundDetector == null)
                {
                    groundDetector = gameObject.AddComponent<GroundDetector>();
                    groundDetector.groundCheckPoint = ceilingCheck;
                    groundDetector.useEllipseDetection = useEllipseDetection;
                    groundDetector.ellipseRadiusX = ellipseRadiusX;
                    groundDetector.ellipseRadiusY = ellipseRadiusY;
                    groundDetector.circleCheckRadius = circleCheckRadius;
                    groundDetector.ceilingCheckPoint = ceilingCheck;
                    Debug.Log("ReverseGravity: 自动添加了GroundDetector组件");
                }
            }
        }

        private void FixedUpdate()
        {
            // 天花板检测（仅在反重力状态下检测）
            if (IsReversed)
            {
                // 使用TileType或Layer检测
                if (useTileTypeDetection && groundDetector != null)
                {
                    // 如果使用TileType检测，传递椭圆参数
                    if (useEllipseDetection)
                        IsCeilingGrounded = groundDetector.IsOnCeilingEllipse(ceilingCheck.position, ellipseRadiusX, ellipseRadiusY);
                    else
                        IsCeilingGrounded = groundDetector.IsOnCeiling(ceilingCheck.position);
                }
                else
                {
                    // 使用Layer检测
                    if (useEllipseDetection)
                        IsCeilingGrounded = CheckEllipseCeiling(ceilingCheck.position, ellipseRadiusX, ellipseRadiusY, ceilingLayer);
                    else
                        IsCeilingGrounded = Physics2D.OverlapCircle(ceilingCheck.position, circleCheckRadius, ceilingLayer);
                }
            }
        }

        #endregion

        #region 椭圆检测方法

        /// <summary>
        /// 使用椭圆形状进行天花板检测
        /// </summary>
        /// <param name="position">检测中心位置</param>
        /// <param name="radiusX">椭圆X轴半径</param>
        /// <param name="radiusY">椭圆Y轴半径</param>
        /// <param name="layerMask">检测图层</param>
        /// <param name="pointCount">检测点数量（越多越精确）</param>
        /// <returns>是否检测到天花板</returns>
        private bool CheckEllipseCeiling(Vector2 position, float radiusX, float radiusY, LayerMask layerMask, int pointCount = 12)
        {
            // 在椭圆周边生成多个检测点
            for (int i = 0; i < pointCount; i++)
            {
                float angle = i * (360f / pointCount) * Mathf.Deg2Rad;
                Vector2 point = position + new Vector2(
                    Mathf.Cos(angle) * radiusX,
                    Mathf.Sin(angle) * radiusY
                );

                // 检测每个点
                if (Physics2D.OverlapPoint(point, layerMask))
                    return true;
            }

            // 额外检测中心点
            if (Physics2D.OverlapPoint(position, layerMask))
                return true;

            return false;
        }

        /// <summary>
        /// 获取椭圆检测点（用于调试显示）
        /// </summary>
        /// <param name="position">中心位置</param>
        /// <param name="radiusX">X轴半径</param>
        /// <param name="radiusY">Y轴半径</param>
        /// <param name="pointCount">点数量</param>
        /// <returns>椭圆上的点数组</returns>
        private Vector2[] GetEllipsePoints(Vector2 position, float radiusX, float radiusY, int pointCount = 24)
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

        #endregion

        #region 输入事件

        private void OnReverseG(InputValue value)
        {
            if (value.isPressed) ToggleGravity();
        }

        #endregion

        #region 公共方法

        public void ToggleGravity()
        {
            IsReversed = !IsReversed;

            if (IsReversed)
            {
                // 开启反重力
                _rb.gravityScale = reverseGravityScale;

                // 翻转角色图片（上下翻转）
                _spriteRenderer.flipY = true;

                // 调整跳跃输入（在反重力状态下，跳跃变成向下）
                if (_playerMove != null)
                {
                    // 可以在这里通知PlayerMove组件当前处于反重力状态
                }
            }
            else
            {
                // 恢复正常重力
                _rb.gravityScale = _originalGravityScale;

                // 恢复角色图片
                _spriteRenderer.flipY = false;
            }

            Debug.Log($"重力切换: {(IsReversed ? "反重力" : "正常重力")}");
        }

        public bool CanJump()
        {
            // 根据重力状态返回能否跳跃
            return IsReversed
                ? IsCeilingGrounded
                : _playerMove != null && _playerMove.GetComponent<PlayerMove>();
        }

        #endregion

        #region Editor绘制

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (ceilingCheck != null)
            {
                // 绘制检测范围
                Gizmos.color = IsReversed ? Color.cyan : Color.gray;
                
                if (useEllipseDetection)
                {
                    // 绘制椭圆检测范围
                    Vector2[] ellipsePoints = GetEllipsePoints(ceilingCheck.position, ellipseRadiusX, ellipseRadiusY);
                    for (int i = 0; i < ellipsePoints.Length; i++)
                    {
                        Vector2 nextPoint = ellipsePoints[(i + 1) % ellipsePoints.Length];
                        Gizmos.DrawLine(ellipsePoints[i], nextPoint);
                    }

                    // 绘制检测点
                    Gizmos.color = Color.yellow;
                    foreach (Vector2 point in ellipsePoints)
                    {
                        Gizmos.DrawWireSphere(point, 0.01f);
                    }
                }
                else
                {
                    // 绘制圆形检测范围
                    Gizmos.DrawWireSphere(ceilingCheck.position, circleCheckRadius);
                }

                // 显示当前重力状态
                var style = new GUIStyle();
                style.normal.textColor = IsReversed ? Color.cyan : Color.white;
                Handles.Label(transform.position + Vector3.up * 2,
                    IsReversed ? "反重力模式" : "正常重力", style);
            }
        }
#endif

        #endregion
    }
}