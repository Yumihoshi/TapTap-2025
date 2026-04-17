// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/11 19:11
// @version: 1.2
// @description: 修复移动和攻击协调问题
// *****************************************************************************

using System;
using QFramework;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Yumihoshi.Player
{
    public class PlayerMove : MonoBehaviour
    {
        #region 序列化字段

        public bool CanMove = true;

        [Header("移动参数")] [LabelText("移动速度")] [SerializeField]
        private float _moveSpeed = 5f;

        [LabelText("跳跃力度")] [SerializeField] private float _jumpForce = 8f;

        [Header("重力调整参数")] [LabelText("下落重力倍数")] [SerializeField]
        private float _fallGravityMultiplier = 2.5f;

        [LabelText("低跳重力倍数")] [SerializeField] private float _lowJumpMultiplier = 2f;

        [LabelText("最大下落速度")] [SerializeField] private float _maxFallSpeed = 15f;

        [Header("地面检测参数")] [LabelText("地面检测点")]
        public Transform groundCheck;

        [LabelText("检测半径")] public float groundCheckRadius = 0.1f;

        [Header("地面检测器")] [LabelText("使用TileType检测")] [Tooltip("启用后将使用TileType检测而不是Layer检测")] [SerializeField]
        private bool useTileTypeDetection = true;

        [ShowIf("useTileTypeDetection")] [LabelText("地面检测器")] [SerializeField]
        private GroundDetector groundDetector;

        [HideIf("useTileTypeDetection")] [LabelText("地面图层")]
        public LayerMask groundLayer;

        [Header("动画参数")] [LabelText("YSpeed阈值")] [Tooltip("过滤微小的Y轴速度变化，避免瓦片地图上移动时动画异常")] [SerializeField]
        private float ySpeedThreshold = 0.5f;

        #endregion

        #region 属性

        public Direction CurDirection { get; set; } = Direction.Right;
        public bool IsGrounded { get; private set; }

        public float MoveSpeed
        {
            get => _moveSpeed;
            set => _moveSpeed = value;
        }

        public float JumpForce
        {
            get => _jumpForce;
            set => _jumpForce = value;
        }

        #endregion

        #region 私有字段

        private Rigidbody2D _rb;
        private SpriteRenderer _spriteRenderer;
        private Animator _animator;
        private Vector2 _moveInput;
        private ReverseGravity _reverseGravity;

        // 新增：获取player下的粒子特效
        private ParticleSystem _moveParticle;

        // 用于判断移动状态
        private bool _wasMoving;
        private bool _wasJumping;

        #endregion

        #region Unity生命周期

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _animator = GetComponent<Animator>();
            _reverseGravity = GetComponent<ReverseGravity>();

            // 如果启用TileType检测但没有设置GroundDetector，尝试获取
            if (useTileTypeDetection && groundDetector == null)
            {
                groundDetector = GetComponent<GroundDetector>();

                // 如果仍然没有，自动添加一个
                if (groundDetector == null)
                {
                    groundDetector = gameObject.AddComponent<GroundDetector>();
                    Debug.Log("自动添加了GroundDetector组件");
                }

                // 配置检测点：使用PlayerMove的地面检测点和ReverseGravity的天花板检测点
                groundDetector.groundCheckPoint = groundCheck;
                groundDetector.circleCheckRadius = groundCheckRadius;
                groundDetector.groundCheckPoint = groundCheck;

                // 同步天花板检测点（从ReverseGravity获取）
                if (_reverseGravity != null && _reverseGravity.ceilingCheck != null)
                    groundDetector.ceilingCheckPoint = _reverseGravity.ceilingCheck;
            }

            // 新增：查找player下的粒子特效（假设命名为"MoveParticle"，可自行调整）
            _moveParticle = GetComponentInChildren<ParticleSystem>();
        }

        private void Start()
        {
            //AudioKit.PlayMusic();
        }

        private void FixedUpdate()
        {
            // 地面检测 - 使用TileType或Layer检测
            if (_reverseGravity != null && _reverseGravity.IsReversed)
            {
                // 反重力状态下检测天花板
                if (useTileTypeDetection && groundDetector != null)
                    IsGrounded = groundDetector.IsOnCeiling(groundCheck.position);
                else
                    IsGrounded = _reverseGravity.IsCeilingGrounded;
            }
            else
            {
                // 正常状态下检测地面
                if (useTileTypeDetection && groundDetector != null)
                    IsGrounded = groundDetector.IsOnGround(groundCheck.position);
                else
                    IsGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
            }

            // 检查攻击状态
            //bool isAttacking = IsAttacking();

            if (CanMove)
            {
                // 正常移动
                Vector2 velocity = _rb.velocity;
                velocity.x = _moveInput.x * _moveSpeed;
                _rb.velocity = velocity;
            }
            // 攻击期间移动由攻击逻辑控制，不响应新的输入

            // 重力调整
            HandleGravity();

            // 修复墙壁摩擦问题：确保垂直速度不受水平碰撞影响
            PreventWallSticking();

            // 根据移动方向翻转精灵
            HandleSpriteFlip();

            // 新增：处理移动粒子特效
            HandleMoveParticle();
        }

        #endregion

        #region PlayerInput事件回调

        private void OnMove(InputValue value)
        {
            _moveInput = value.Get<Vector2>();
            // 移动输入时尝试播放粒子
            // HandleMoveParticle() 已在 FixedUpdate 统一处理
        }

        private void OnJump(InputValue value)
        {
            // 允许攻击期间跳跃
            var playerAttack = GetComponent<PlayerAttack>();
            bool isAttacking = playerAttack != null && playerAttack.IsAttacking;

            if (value.isPressed && (CanMove || isAttacking))
            {
                bool canJump = false;
                Vector2 jumpDirection = Vector2.up;

                if (_reverseGravity != null && _reverseGravity.IsReversed)
                {
                    canJump = _reverseGravity.IsCeilingGrounded;
                    jumpDirection = Vector2.down;
                }
                else
                {
                    canJump = IsGrounded;
                    jumpDirection = Vector2.up;
                }

                if (canJump)
                {
                    _rb.AddForce(jumpDirection * _jumpForce, ForceMode2D.Impulse);

                    // 跳跃时播放粒子特效
                    if (_moveParticle != null)
                        _moveParticle.Play();
                    
                    // 播放跳跃音效
                    Managers.AudioManager.Instance.PlayJump();
                    
                    _wasJumping = true;
                }
            }
        }

        #endregion

        #region EditorScene绘制

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!groundCheck) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
#endif

        #endregion

        #region 私有方法

        private void HandleGravity()
        {
            if (_reverseGravity != null && _reverseGravity.IsReversed) return;

            if (_rb.velocity.y < 0)
            {
                _rb.gravityScale = _fallGravityMultiplier;
                if (_rb.velocity.y < -_maxFallSpeed)
                {
                    Vector2 velocity = _rb.velocity;
                    velocity.y = -_maxFallSpeed;
                    _rb.velocity = velocity;
                }
            }
            else if (_rb.velocity.y > 0 && !Input.GetButton("Jump"))
            {
                _rb.gravityScale = _lowJumpMultiplier;
            }
            else
            {
                _rb.gravityScale = 1f;
            }
        }

        private void HandleSpriteFlip()
        {
            bool isMoving = Mathf.Abs(_moveInput.x) > 0.1f;

            if (_animator != null)
            {
                _animator.SetBool("Moving", isMoving);

                float rawYSpeed = _rb.velocity.y;
                if (_reverseGravity != null && _reverseGravity.IsReversed)
                    rawYSpeed = -_rb.velocity.y;

                float filteredYSpeed = rawYSpeed;
                if (IsGrounded && Mathf.Abs(rawYSpeed) < ySpeedThreshold)
                    filteredYSpeed = 0f;

                _animator.SetFloat("YSpeed", filteredYSpeed);
                _animator.SetBool("OnGround", IsGrounded);
            }

            if (_moveInput.x > 0)
            {
                _spriteRenderer.flipX = false;
                CurDirection = Direction.Right;
            }
            else if (_moveInput.x < 0)
            {
                _spriteRenderer.flipX = true;
                CurDirection = Direction.Left;
            }
        }

        private bool IsAttacking()
        {
            var playerAttack = GetComponent<PlayerAttack>();
            return playerAttack != null && playerAttack.IsAttacking;
        }

        /// <summary>
        /// 防止玩家贴墙时下落速度变慢（墙壁摩擦问题）
        /// </summary>
        private void PreventWallSticking()
        {
            // 只在空中时处理墙壁摩擦
            if (IsGrounded)
                return;

            // 如果玩家正在输入移动指令，不处理（让玩家自由控制）
            if (Mathf.Abs(_moveInput.x) > 0.1f)
                return;

            // 检测玩家左右两侧是否有墙壁
            Vector2 rayOrigin = transform.position;
            float rayDistance = 0.55f; // 检测距离

            bool hitWallLeft = Physics2D.Raycast(rayOrigin, Vector2.left, rayDistance, groundLayer);
            bool hitWallRight = Physics2D.Raycast(rayOrigin, Vector2.right, rayDistance, groundLayer);

            // 如果玩家贴着墙壁且下落速度异常慢
            if (hitWallLeft || hitWallRight)
            {
                Vector2 velocity = _rb.velocity;

                // 检查垂直速度是否异常慢（表示被墙壁摩擦影响）
                bool isFallingTooSlow = false;

                if (_reverseGravity != null && _reverseGravity.IsReversed)
                    // 反重力时应该向上下落
                    isFallingTooSlow = velocity.y > -0.5f && velocity.y < 0.5f;
                else
                    // 正常重力时应该向下下落
                    isFallingTooSlow = velocity.y < 0.5f && velocity.y > -0.5f;

                // 只有在下落速度异常慢时才干预
                if (isFallingTooSlow)
                {
                    if (_reverseGravity != null && _reverseGravity.IsReversed)
                        // 反重力时向上施加一个小的推力
                        velocity.y = Mathf.Min(velocity.y - 0.2f, -0.3f);
                    else
                        // 正常重力时向下施加一个小的推力
                        velocity.y = Mathf.Max(velocity.y - 0.2f, -0.3f);

                    _rb.velocity = velocity;
                }
            }
        }

        /// <summary>
        /// 控制移动粒子特效播放与停止
        /// </summary>
        private void HandleMoveParticle()
        {
            if (_moveParticle == null)
                return;

            bool isMoving = Mathf.Abs(_moveInput.x) > 0.1f && IsGrounded;
            bool isJumping = !_IsGrounded() && Mathf.Abs(_rb.velocity.y) > 0.1f;

            // 移动时播放
            if (isMoving && !_wasMoving)
            {
                _moveParticle.Play();
                _wasMoving = true;
            }
            // 停止移动时停止
            else if (!isMoving && _wasMoving)
            {
                _moveParticle.Stop();
                _wasMoving = false;
            }

            // 跳跃时播放（已在OnJump处理）
            // 落地时停止
            if (!isJumping && _wasJumping)
            {
                _moveParticle.Stop();
                _wasJumping = false;
            }
        }

        // 判断是否在地面（兼容反重力）
        private bool _IsGrounded()
        {
            if (_reverseGravity != null && _reverseGravity.IsReversed)
                return _reverseGravity.IsCeilingGrounded;
            return IsGrounded;
        }

        #endregion
    }
}
