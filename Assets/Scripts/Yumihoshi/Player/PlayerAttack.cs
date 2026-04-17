// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @version: 1.8.3
// @description: 椭圆检测修正版（Boss/敌人用Collider2D.ClosestPoint判定，体验和瓦片一致）
// *****************************************************************************

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using Yumihoshi.Entities.Terrain;
using Yumihoshi.Managers;

namespace Yumihoshi.Player
{
    public class PlayerAttack : MonoBehaviour
    {
        private static readonly int AttackDown = Animator.StringToHash("AttackDown");
        private static readonly int AttackUp = Animator.StringToHash("AttackUp");
        private static readonly int AttackRed = Animator.StringToHash("AttackRed");
        private static readonly int AttackBlue = Animator.StringToHash("AttackBlue");

        [Header("攻击配置")] 
        [LabelText("攻击延迟")] 
        public float attackDelay = 0.1f;
        [LabelText("攻击持续时间")] 
        public float attackDuration = 0.15f;
        [LabelText("攻击伤害")] 
        [SerializeField] 
        private float attackDamage = 10f;

        [Header("椭圆攻击范围设置")]
        [LabelText("水平攻击椭圆长轴")] 
        public float horizontalEllipseMajor = 2.0f;
        [LabelText("水平攻击椭圆短轴")] 
        public float horizontalEllipseMinor = 1.0f;
        [LabelText("垂直攻击椭圆长轴")] 
        public float verticalEllipseMajor = 1.8f;
        [LabelText("垂直攻击椭圆短轴")] 
        public float verticalEllipseMinor = 1.2f;

        [Header("目标层设置")]
        [LabelText("敌人层")] 
        public LayerMask targetLayer;
        [LabelText("可破坏物体层")] 
        public LayerMask destroyableObjectLayer;

        [Header("Boss攻击设置")]
        [LabelText("Boss层")] 
        public LayerMask bossLayer;
        [LabelText("对Boss额外伤害倍数")]
        public float bossDamageMultiplier = 1.5f;

        [Header("攻击检测点")]
        [LabelText("向上攻击检测点")] 
        public Transform upAttackPos;
        [LabelText("向下攻击检测点")] 
        public Transform downAttackPos;
        [LabelText("向左攻击检测点")] 
        public Transform leftAttackPos;
        [LabelText("向右攻击检测点")] 
        public Transform rightAttackPos;

        [Header("攻击连贯性设置")] 
        [LabelText("攻击后摇时间")]
        public float attackRecoveryTime = 0.1f;
        [LabelText("连击缓冲时间")] 
        public float attackBufferTime = 0.15f;

        [Header("调试设置")]
        [LabelText("启用详细调试日志")]
        public bool enableDetailedDebug = false;
        [LabelText("在Scene中显示攻击范围")]
        public bool showAttackRangeInScene = true;

        private float _lastAttackTime;
        private bool _attackBuffered;

        private PlayerMove _playerMove;
        private Animator _animator;
        private bool _useRedPunch = true;
        private Rigidbody2D _rb;
        private cExplosive _explosive;

        public bool IsAttacking { get; private set; }

        public float AttackDamage
        {
            get => attackDamage;
            set => attackDamage = value;
        }

        // --- UNITY ---

        private void Awake()
        {
            _playerMove = GetComponent<PlayerMove>();
            _animator = GetComponent<Animator>();
            _rb = GetComponent<Rigidbody2D>();
            _explosive = GetComponent<cExplosive>();
        }

        private void Update()
        {
            // 在编辑器中绘制实时椭圆范围
            if (showAttackRangeInScene && Application.isPlaying)
            {
                DrawRealTimeEllipseGizmos();
            }
        }

        // --- 攻击主流程 ---

        public async UniTaskVoid Attack()
        {
            if (IsAttacking)
            {
                if (Time.time - _lastAttackTime > attackDuration - attackBufferTime) _attackBuffered = true;
                return;
            }
            await ExecuteAttack(_playerMove.CurDirection);
            if (_attackBuffered)
            {
                _attackBuffered = false;
                await UniTask.Delay(TimeSpan.FromSeconds(attackRecoveryTime * 0.3f));
                Attack().Forget();
            }
        }
        public async UniTaskVoid UpAttack()
        {
            if (!IsAttacking) await ExecuteAttack(Direction.Up);
        }
        public async UniTaskVoid DownAttack()
        {
            if (!IsAttacking) await ExecuteAttack(Direction.Down);
        }

        private async UniTask ExecuteAttack(Direction direction)
        {
            IsAttacking = true;
            _lastAttackTime = Time.time;
            if (enableDetailedDebug)
                Debug.Log($"🎯 开始攻击! 方向: {direction}, 时间: {Time.time}");
            TriggerAttackAnimation(direction);
            await UniTask.Delay(TimeSpan.FromSeconds(attackDelay));
            UnifiedAttackHitbox(direction);
            await UniTask.Delay(TimeSpan.FromSeconds(attackDuration));
            await UniTask.Delay(TimeSpan.FromSeconds(attackRecoveryTime));
            IsAttacking = false;
        }

        private void TriggerAttackAnimation(Direction direction)
        {
            if (_animator == null) return;
            var reverseGravity = GetComponent<ReverseGravity>();
            bool isReversed = reverseGravity != null && reverseGravity.IsReversed;
            switch (direction)
            {
                case Direction.Up:
                    _animator.SetTrigger(isReversed ? AttackDown : AttackUp);
                    break;
                case Direction.Down:
                    _animator.SetTrigger(isReversed ? AttackUp : AttackDown);
                    break;
                case Direction.Left:
                case Direction.Right:
                    _animator.SetTrigger(_useRedPunch ? AttackRed : AttackBlue);
                    _useRedPunch = !_useRedPunch;
                    break;
            }
        }

        private void UnifiedAttackHitbox(Direction direction)
        {
            Vector2 attackCenter = GetAttackPosition(direction);
            GetEllipseParameters(direction, out float majorAxis, out float minorAxis, out float angle);

            int playerDestructionPower = PlayerLevelManager.IsInitialized
                ? PlayerLevelManager.Instance.CurrentDestructionPower
                : 1;

            // 记录破坏信息
            var destructionInfo = new DestructionInfo();
            
            int tilesDestroyed = CheckAndDestroyTiles(attackCenter, direction, playerDestructionPower, majorAxis, minorAxis, angle, destructionInfo);
            int objectsDestroyed = CheckAndDestroyObjects(attackCenter, direction, playerDestructionPower, majorAxis, minorAxis, angle, destructionInfo);
            int bossesDamaged = CheckDamageOnTargets(attackCenter, majorAxis, minorAxis, angle, direction);
            
            // 统一播放音效（每次攻击只播放一次）
            if (destructionInfo.HasDestruction)
            {
                PlayDestructionAudio(destructionInfo.HighestDestructionLevel);
            }
            
            HandleDownAttackBounce(direction, tilesDestroyed + objectsDestroyed + bossesDamaged);
        }
        
        // 破坏信息记录类
        private class DestructionInfo
        {
            public bool HasDestruction => HighestDestructionLevel > 0;
            public int HighestDestructionLevel { get; private set; }
            
            public void RecordDestruction(int level)
            {
                if (level > HighestDestructionLevel)
                {
                    HighestDestructionLevel = level;
                }
            }
        }

        private void GetEllipseParameters(Direction direction, out float majorAxis, out float minorAxis, out float angle)
        {
            switch (direction)
            {
                case Direction.Left:
                case Direction.Right:
                    majorAxis = horizontalEllipseMajor;
                    minorAxis = horizontalEllipseMinor;
                    angle = (direction == Direction.Left) ? 180f : 0f;
                    break;
                case Direction.Up:
                case Direction.Down:
                    majorAxis = verticalEllipseMajor;
                    minorAxis = verticalEllipseMinor;
                    angle = (direction == Direction.Up) ? 90f : -90f;
                    break;
                default:
                    majorAxis = horizontalEllipseMajor;
                    minorAxis = horizontalEllipseMinor;
                    angle = 0f;
                    break;
            }
        }

        private Vector2 GetAttackPosition(Direction direction)
        {
            Vector2 position = direction switch
            {
                Direction.Left => leftAttackPos.position,
                Direction.Right => rightAttackPos.position,
                Direction.Up => upAttackPos.position,
                Direction.Down => downAttackPos.position,
                _ => rightAttackPos.position
            };
            if (enableDetailedDebug)
                Debug.Log($"🎯 攻击方向: {direction}, 攻击点位置: {position}");
            return position;
        }
        // 在 PlayerAttack 脚本中，确保攻击伤害使用等级系统的值
        private float GetCurrentAttackDamage()
        {
            if (PlayerLevelManager.IsInitialized)
            {
                return PlayerLevelManager.Instance.CurrentAttackDamage;
            }
            return attackDamage; // 回退到本地配置的攻击力
        }

        /// <summary>
        /// 检查并伤害敌人和Boss（用Collider2D.ClosestPoint判定，只要碰撞体边缘进椭圆就判定命中）
        /// </summary>
        private int CheckDamageOnTargets(Vector2 attackCenter, float majorAxis, float minorAxis, float angle, Direction direction)
        {
            int damagedCount = 0;
            Bounds ellipseBounds = GetEllipseBounds(attackCenter, majorAxis, minorAxis, angle);

            // 敌人层
            Collider2D[] enemyHits = Physics2D.OverlapAreaAll(ellipseBounds.min, ellipseBounds.max, targetLayer);
            foreach (var hit in enemyHits)
            {
                if (ColliderClosestPointInEllipse(hit, attackCenter, majorAxis, minorAxis, angle))
                {
                    var damageable = hit.GetComponent<IDamageable>();
                    if (damageable != null)
                    {
                        damageable.TakeDamage(AttackDamage);
                        damagedCount++;
                        if (enableDetailedDebug) Debug.Log($"对敌人 {hit.gameObject.name} 造成伤害: {AttackDamage}");
                    }
                }
            }

            // Boss层
            Collider2D[] bossHits = Physics2D.OverlapAreaAll(ellipseBounds.min, ellipseBounds.max, bossLayer);
            foreach (var hit in bossHits)
            {
                if (ColliderClosestPointInEllipse(hit, attackCenter, majorAxis, minorAxis, angle))
                {
                    var boss = hit.GetComponent<BossBase>();
                    if (boss != null && !boss.IsDead && boss.IsInCombat)
                    {
                        int damage = Mathf.RoundToInt(AttackDamage * bossDamageMultiplier);
                        boss.TakeDamage(GetCurrentAttackDamage());
                        PlayBossHitEffect(hit.transform.position);
                        damagedCount++;
                        if (enableDetailedDebug) Debug.Log($"对Boss {boss.BossName} 造成 {damage} 点伤害！");
                    }
                }
            }
            return damagedCount;
        }

        /// <summary>
        /// 判定一个Collider2D的ClosestPoint是否与椭圆有交集
        /// </summary>
        private bool ColliderClosestPointInEllipse(Collider2D collider, Vector2 ellipseCenter, float majorAxis, float minorAxis, float angle)
        {
            Vector2 closest = collider.ClosestPoint(ellipseCenter);
            return IsPointInEllipse(closest, ellipseCenter, majorAxis, minorAxis, angle);
        }

        /// <summary>
        /// 检查点是否在椭圆内
        /// </summary>
        private bool IsPointInEllipse(Vector2 point, Vector2 center, float majorAxis, float minorAxis, float angle)
        {
            Vector2 localPoint = point - center;
            float cos = Mathf.Cos(-angle * Mathf.Deg2Rad);
            float sin = Mathf.Sin(-angle * Mathf.Deg2Rad);

            Vector2 rotatedPoint = new Vector2(
                localPoint.x * cos - localPoint.y * sin,
                localPoint.x * sin + localPoint.y * cos
            );

            float a = majorAxis * 0.5f;
            float b = minorAxis * 0.5f;

            float value = (rotatedPoint.x * rotatedPoint.x) / (a * a) + (rotatedPoint.y * rotatedPoint.y) / (b * b);
            return value <= 1f;
        }

        /// <summary>
        /// 获取椭圆外接矩形
        /// </summary>
        private Bounds GetEllipseBounds(Vector2 center, float majorAxis, float minorAxis, float angle)
        {
            float a = majorAxis * 0.5f;
            float b = minorAxis * 0.5f;
            float cos = Mathf.Abs(Mathf.Cos(angle * Mathf.Deg2Rad));
            float sin = Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad));
            float width = 2f * (a * cos + b * sin);
            float height = 2f * (a * sin + b * cos);
            return new Bounds(center, new Vector3(width, height, 0));
        }

        private int CheckAndDestroyTiles(Vector2 attackCenter, Direction direction, int playerDestructionPower, float majorAxis, float minorAxis, float angle, DestructionInfo destructionInfo)
        {
            var destroyableTilemaps = FindObjectsOfType<DestroyableTilemap>();
            int totalDestroyed = 0;
            Bounds ellipseBounds = GetEllipseBounds(attackCenter, majorAxis, minorAxis, angle);

            foreach (var tilemap in destroyableTilemaps)
            {
                int destroyed = DestroyTilesInEllipse(tilemap, attackCenter, majorAxis, minorAxis, angle,
                    ellipseBounds, playerDestructionPower, direction, destructionInfo);
                totalDestroyed += destroyed;
            }
            if (totalDestroyed > 0 && enableDetailedDebug)
                Debug.Log($"成功破坏 {totalDestroyed} 个瓦片！攻击方向: {direction}");
            return totalDestroyed;
        }
        private int CheckAndDestroyObjects(Vector2 attackCenter, Direction direction, int playerDestructionPower, float majorAxis, float minorAxis, float angle, DestructionInfo destructionInfo)
        {
            Bounds ellipseBounds = GetEllipseBounds(attackCenter, majorAxis, minorAxis, angle);
            Collider2D[] objectHits = Physics2D.OverlapAreaAll(ellipseBounds.min, ellipseBounds.max, destroyableObjectLayer);

            int destroyedCount = 0;
            foreach (var hit in objectHits)
            {
                if (IsPointInEllipse(hit.transform.position, attackCenter, majorAxis, minorAxis, angle))
                {
                    var destroyable = hit.GetComponent<IDestroyableObject>();
                    if (destroyable != null && playerDestructionPower >= destroyable.RequiredDestructionPower)
                    {
                        if (destroyable.TryDestroy(playerDestructionPower))
                        {
                            destroyedCount++;
                            destructionInfo.RecordDestruction(destroyable.RequiredDestructionPower);
                            PlayDestructionEffects(hit.transform.position, direction, destroyable.RequiredDestructionPower);
                        }
                    }
                }
            }
            if (destroyedCount > 0 && enableDetailedDebug)
                Debug.Log($"成功破坏 {destroyedCount} 个GameObject！攻击方向: {direction}");
            return destroyedCount;
        }
        private int DestroyTilesInEllipse(DestroyableTilemap tilemap, Vector2 center, float majorAxis, float minorAxis,
            float angle, Bounds bounds, int playerDestructionPower, Direction direction, DestructionInfo destructionInfo)
        {
            Tilemap tilemapComponent = tilemap.GetComponent<Tilemap>();
            Vector3Int minTile = tilemapComponent.WorldToCell(bounds.min);
            Vector3Int maxTile = tilemapComponent.WorldToCell(bounds.max);
            int destroyedCount = 0;
            for (int x = minTile.x; x <= maxTile.x; x++)
            for (int y = minTile.y; y <= maxTile.y; y++)
            {
                Vector3Int tilePos = new Vector3Int(x, y, 0);
                Vector3 tileCenterWorld = tilemapComponent.GetCellCenterWorld(tilePos);
                if (IsPointInEllipse(tileCenterWorld, center, majorAxis, minorAxis, angle))
                {
                    if (tilemap.HasTileAt(tileCenterWorld))
                    {
                        bool destroyed = tilemap.TryDestroyTile(tileCenterWorld, playerDestructionPower);
                        if (destroyed)
                        {
                            destroyedCount++;
                            destructionInfo.RecordDestruction(tilemap.requiredDestructionPower);
                            PlayDestructionEffects(tileCenterWorld, direction, tilemap.requiredDestructionPower);
                        }
                    }
                }
            }
            return destroyedCount;
        }

        private void PlayDestructionEffects(Vector3 position, Direction direction, int requiredDestructionPower)
        {
            EffectController.Instance.PlayShockwave(position);
            float xRotation = GetEffectRotationByDirection(direction);
            
            // 只播放特效，音效统一在攻击结束后播放
            if (requiredDestructionPower == 1)
            {
                EffectController.Instance.PlayOrangeExplosion(position, xRotation);
            }
            else if (requiredDestructionPower == 2)
            {
                EffectController.Instance.PlayGreenExplosion(position, xRotation);
            }
            else if (requiredDestructionPower == 3)
            {
                EffectController.Instance.PlayMetalExplosion(position, xRotation);
            }
        }
        
        /// <summary>
        /// 播放破坏音效（每次攻击只调用一次）
        /// </summary>
        private void PlayDestructionAudio(int destructionLevel)
        {
            if (destructionLevel == 1)
            {
                AudioManager.Instance.PlayDestroyLevel1();
            }
            else if (destructionLevel == 2)
            {
                AudioManager.Instance.PlayDestroyLevel2();
            }
            else if (destructionLevel == 3)
            {
                AudioManager.Instance.PlayDestroyLevel3();
            }
        }
        private void PlayBossHitEffect(Vector3 position)
        {
            EffectController.Instance.PlayShockwave(position);
        }
        private void HandleDownAttackBounce(Direction direction, int totalDestroyedCount)
        {
            if (totalDestroyedCount > 0 && direction == Direction.Down)
            {
                float bounceForce = 8f;
                if (_rb != null)
                {
                    var reverseGravity = GetComponent<ReverseGravity>();
                    if (reverseGravity != null && reverseGravity.IsReversed)
                        _rb.velocity = new Vector2(_rb.velocity.x, -bounceForce);
                    else
                        _rb.velocity = new Vector2(_rb.velocity.x, bounceForce);
                }
            }
        }
        private float GetEffectRotationByDirection(Direction direction)
        {
            return direction switch
            {
                Direction.Right => 0f,
                Direction.Left => 180f,
                Direction.Up => 90f,
                Direction.Down => -90f,
                _ => 0f
            };
        }

        private void DrawRealTimeEllipseGizmos()
        {
            if (_playerMove == null) return;
            Direction currentDir = _playerMove.CurDirection;
            Vector2 attackCenter = GetAttackPosition(currentDir);
            GetEllipseParameters(currentDir, out float majorAxis, out float minorAxis, out float angle);
            DrawDebugEllipse(attackCenter, majorAxis, minorAxis, angle, IsAttacking ? Color.red : Color.yellow);
        }
        private void DrawDebugEllipse(Vector2 center, float major, float minor, float angle, Color color)
        {
            int segments = 36;
            float angleInRad = angle * Mathf.Deg2Rad;
            Vector2 prevPoint = Vector2.zero;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments * Mathf.PI * 2f;
                float x = Mathf.Cos(t) * major * 0.5f;
                float y = Mathf.Sin(t) * minor * 0.5f;
                Vector2 point = new Vector2(
                    x * Mathf.Cos(angleInRad) - y * Mathf.Sin(angleInRad),
                    x * Mathf.Sin(angleInRad) + y * Mathf.Cos(angleInRad)
                ) + center;
                if (i > 0)
                {
                    Debug.DrawLine(prevPoint, point, color, Time.deltaTime);
                }
                prevPoint = point;
            }
        }

        #region PlayerInput事件回调
        private void OnAttack(InputValue value)
        {
            if (!value.isPressed) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
                if (keyboard.wKey.isPressed || keyboard.sKey.isPressed)
                    return;
            Attack().Forget();
        }
        public void OnUpAttack(InputValue value)
        {
            if (value.isPressed) UpAttack().Forget();
        }
        public void OnDownAttack(InputValue value)
        {
            if (value.isPressed) DownAttack().Forget();
        }
        #endregion

        #region EditorScene绘制
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!enabled) return;
            DrawEllipticalAttackGizmos();
            if (_playerMove != null || Application.isPlaying)
            {
                Gizmos.color = Color.yellow;
                Direction currentDir = _playerMove != null
                    ? _playerMove.CurDirection
                    : Direction.Right;
                DrawCurrentDirectionEllipse(currentDir);
            }
        }
        private void DrawEllipticalAttackGizmos()
        {
            DrawEllipseGizmo(leftAttackPos.position, horizontalEllipseMajor, horizontalEllipseMinor, 180f, Color.red, "左");
            DrawEllipseGizmo(rightAttackPos.position, horizontalEllipseMajor, horizontalEllipseMinor, 0f, Color.red, "右");
            DrawEllipseGizmo(upAttackPos.position, verticalEllipseMajor, verticalEllipseMinor, 90f, Color.red, "上");
            DrawEllipseGizmo(downAttackPos.position, verticalEllipseMajor, verticalEllipseMinor, -90f, Color.red, "下");
        }
        private void DrawEllipseGizmo(Vector2 center, float major, float minor, float angle, Color color, string label)
        {
            if (center == Vector2.zero) return;
            Gizmos.color = color;
            Handles.color = color;
            DrawEllipse(center, major, minor, angle);
            Gizmos.color = color * 0.7f;
            Gizmos.DrawLine(transform.position, center);
            Handles.Label(center + Vector2.up * minor * 0.3f, label);
        }
        private void DrawEllipse(Vector2 center, float major, float minor, float angle)
        {
            int segments = 36;
            float angleInRad = angle * Mathf.Deg2Rad;
            Vector2 prevPoint = Vector2.zero;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments * Mathf.PI * 2f;
                float x = Mathf.Cos(t) * major * 0.5f;
                float y = Mathf.Sin(t) * minor * 0.5f;
                Vector2 point = new Vector2(
                    x * Mathf.Cos(angleInRad) - y * Mathf.Sin(angleInRad),
                    x * Mathf.Sin(angleInRad) + y * Mathf.Cos(angleInRad)
                ) + center;
                if (i > 0)
                {
                    Gizmos.DrawLine(prevPoint, point);
                }
                prevPoint = point;
            }
        }
        private void DrawCurrentDirectionEllipse(Direction direction)
        {
            Vector2 center = GetAttackPosition(direction);
            GetEllipseParameters(direction, out float major, out float minor, out float angle);
            Color highlightColor = new Color(1f, 1f, 0f, 0.3f);
            Gizmos.color = highlightColor;
            DrawFilledEllipse(center, major, minor, angle);
            Gizmos.color = Color.yellow;
            DrawEllipse(center, major, minor, angle);
            Gizmos.DrawLine(transform.position, center);
        }
        private void DrawFilledEllipse(Vector2 center, float major, float minor, float angle)
        {
            for (float scale = 0.1f; scale <= 1f; scale += 0.2f)
            {
                DrawEllipse(center, major * scale, minor * scale, angle);
            }
        }
#endif
        #endregion
    }
}
