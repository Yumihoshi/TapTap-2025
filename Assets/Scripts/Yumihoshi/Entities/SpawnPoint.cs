// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/12 16:56
// @version: 1.0
// @description:
// *****************************************************************************

using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;
using Yumihoshi.Player;

namespace Yumihoshi.Entities
{
    public class SpawnPoint : MonoBehaviour
    {
        #region 序列化字段

        [Header("出生点配置")] [LabelText("出生点名称")] [SerializeField]
        private string spawnPointName = "默认出生点";

        [LabelText("是否为当前活跃出生点")] [SerializeField] [ReadOnly]
        private bool isActive;
        
        [LabelText("出生点优先级")] 
        [Tooltip("优先级越高，越不容易被覆盖。相同优先级时，后激活的会覆盖先激活的")]
        [SerializeField] 
        [Range(0, 10)]
        private int priority = 0;
        
        [LabelText("游戏开始时激活此出生点")]
        [Tooltip("勾选后，这个出生点会在游戏开始时成为活跃出生点（优先级最高的会被选中）")]
        [SerializeField]
        private bool setActiveOnStart = false;

        [LabelText("重生延迟时间")] [SerializeField] [Range(0f, 5f)]
        private float respawnDelay = 1f;
        
        [Header("触发器设置")]
        [LabelText("启用触发器激活")]
        [Tooltip("玩家接触触发器时自动设置为活跃出生点")]
        [SerializeField]
        private bool enableTriggerActivation = true;
        
        [LabelText("显示触发范围")]
        [SerializeField]
        private bool showTriggerGizmos = true;

        [Header("玩家引用")] [LabelText("玩家对象")] [SerializeField]
        private GameObject playerObject;

        [LabelText("自动查找玩家")] [SerializeField] private bool autoFindPlayer = true;

        #endregion

        #region 私有字段

        private PlayerHealth _playerHealth;
        private PlayerMove _playerMove;

        #endregion

        #region 属性

        public string SpawnPointName => spawnPointName;
        public bool IsActive => isActive;
        public Vector3 SpawnPosition => transform.position;
        public int Priority => priority;

        /// <summary>
        /// 当前活跃的出生点
        /// </summary>
        public static SpawnPoint CurrentActiveSpawnPoint { get; private set; }
        
        /// <summary>
        /// 当前活跃出生点的优先级
        /// </summary>
        private static int CurrentActivePriority { get; set; } = -1;

        #endregion

        #region Unity生命周期

        private void Awake()
        {
            // 不在Awake中设置活跃出生点，避免执行顺序导致的混乱
        }

        private void Start()
        {
            // 如果标记为开始时激活，则尝试设置为活跃出生点
            if (setActiveOnStart)
            {
                TrySetAsActiveSpawnPoint();
            }
            
            InitializePlayer();
        }

        private void OnDestroy()
        {
            // 如果当前出生点被销毁且是活跃出生点，清除引用
            if (CurrentActiveSpawnPoint == this) 
            {
                CurrentActiveSpawnPoint = null;
                CurrentActivePriority = -1;
            }

            // 取消订阅玩家死亡事件
            if (_playerHealth != null)
                _playerHealth.onDeath.RemoveListener(OnPlayerDeath);
        }
        
        private void OnTriggerEnter2D(Collider2D other)
        {
            // 检查是否启用触发器激活
            if (!enableTriggerActivation) return;
            
            // 检查是否是玩家
            if (!other.CompareTag("Player")) return;
            
            // 尝试设置为活跃出生点（会自动检查优先级）
            TrySetAsActiveSpawnPoint();
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 尝试设置为活跃出生点（会检查优先级）
        /// </summary>
        /// <returns>是否成功设置为活跃出生点</returns>
        public bool TrySetAsActiveSpawnPoint()
        {
            // 如果已经是活跃出生点，直接返回成功
            if (isActive) return true;

            // 检查优先级：只有当前出生点优先级 >= 当前活跃出生点的优先级时才能设置
            if (CurrentActiveSpawnPoint != null && priority < CurrentActivePriority)
            {
                Debug.Log($"出生点 '{spawnPointName}' (优先级: {priority}) 无法覆盖当前活跃出生点 '{CurrentActiveSpawnPoint.spawnPointName}' (优先级: {CurrentActivePriority})");
                return false;
            }

            // 取消之前活跃出生点的状态
            if (CurrentActiveSpawnPoint != null)
            {
                CurrentActiveSpawnPoint.isActive = false;
                Debug.Log($"出生点 '{CurrentActiveSpawnPoint.spawnPointName}' 已被取消激活");
            }

            // 设置当前出生点为活跃
            CurrentActiveSpawnPoint = this;
            CurrentActivePriority = priority;
            isActive = true;

            // 播放存档音效
            if (Managers.AudioManager.Instance != null)
            {
                Managers.AudioManager.Instance.PlaySaveArchive();
            }

            Debug.Log($"出生点 '{spawnPointName}' (优先级: {priority}) 已设置为活跃出生点");
            return true;
        }

        /// <summary>
        /// 强制设置为活跃出生点（忽略优先级检查）
        /// </summary>
        public void SetAsActiveSpawnPoint()
        {
            // 如果已经是活跃出生点，直接返回
            if (isActive) return;

            // 取消之前活跃出生点的状态
            if (CurrentActiveSpawnPoint != null)
            {
                CurrentActiveSpawnPoint.isActive = false;
            }

            // 设置当前出生点为活跃
            CurrentActiveSpawnPoint = this;
            CurrentActivePriority = priority;
            isActive = true;

            Debug.Log($"出生点 '{spawnPointName}' (优先级: {priority}) 已强制设置为活跃出生点");
        }

        /// <summary>
        /// 设置为非活跃出生点
        /// </summary>
        public void SetAsInactiveSpawnPoint()
        {
            // 如果已经是非活跃状态，直接返回
            if (!isActive) return;

            // 如果当前是活跃出生点，清除全局引用
            if (CurrentActiveSpawnPoint == this)
            {
                CurrentActiveSpawnPoint = null;
                CurrentActivePriority = -1;
            }

            // 设置为非活跃状态
            isActive = false;

            Debug.Log($"出生点 '{spawnPointName}' 已设置为非活跃状态");
        }

        /// <summary>
        /// 立即重生玩家到此出生点
        /// </summary>
        public void RespawnPlayerImmediate()
        {
            if (playerObject == null)
            {
                Debug.LogError("未找到玩家对象，无法重生！");
                return;
            }

            // 移动玩家到出生点
            playerObject.transform.position = SpawnPosition;

            // 重置玩家状态
            ResetPlayerState();
            
            // 重置所有Boss
            ResetAllBosses();

            Debug.Log($"玩家已重生到出生点: {spawnPointName}");
        }

        /// <summary>
        /// 延迟重生玩家
        /// </summary>
        public async void RespawnPlayerDelayed()
        {
            await RespawnAsync();
        }

        /// <summary>
        /// 重置玩家状态
        /// </summary>
        public void ResetPlayerState()
        {
            if (_playerHealth != null)
                // 复活玩家并恢复满血
                _playerHealth.Revive();

            if (_playerMove != null)
            {
                // 重置移动状态（如果PlayerMove有相关方法的话）
                // 这里可以根据实际PlayerMove类的实现来调整
                var rb2D = _playerMove.GetComponent<Rigidbody2D>();
                if (rb2D != null) rb2D.velocity = Vector2.zero;
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 初始化玩家引用
        /// </summary>
        private void InitializePlayer()
        {
            // 自动查找玩家
            if (autoFindPlayer && playerObject == null)
            {
                GameObject foundPlayer =
                    GameObject.FindGameObjectWithTag("Player");
                if (foundPlayer != null)
                {
                    playerObject = foundPlayer;
                }
                else
                {
                    // 尝试通过名称查找
                    foundPlayer = GameObject.Find("Player");
                    if (foundPlayer != null) playerObject = foundPlayer;
                }
            }

            if (playerObject != null)
            {
                // 获取玩家组件引用
                _playerHealth = playerObject.GetComponent<PlayerHealth>();
                _playerMove = playerObject.GetComponent<PlayerMove>();

                // 订阅玩家死亡事件
                if (_playerHealth != null)
                    _playerHealth.onDeath.AddListener(OnPlayerDeath);
                else
                    Debug.LogWarning(
                        $"出生点 '{spawnPointName}' 未找到PlayerHealth组件！");
            }
            else
            {
                Debug.LogWarning($"出生点 '{spawnPointName}' 未找到玩家对象！");
            }
        }

        /// <summary>
        /// 玩家死亡事件处理
        /// </summary>
        private void OnPlayerDeath()
        {
            // 只有活跃出生点才处理玩家死亡
            if (!isActive) return;

            Debug.Log($"玩家死亡，准备在出生点 '{spawnPointName}' 重生...");

            // 延迟重生
            RespawnPlayerDelayed();
        }

        /// <summary>
        /// 异步重生方法
        /// </summary>
        private async UniTask RespawnAsync()
        {
            // 等待重生延迟
            await UniTask.Delay((int)(respawnDelay * 1000));

            // 执行重生
            RespawnPlayerImmediate();
        }
        
        /// <summary>
        /// 重置场景中所有的Boss
        /// </summary>
        private void ResetAllBosses()
        {
            // 查找场景中所有的Boss
            BossBase[] allBosses = Object.FindObjectsOfType<BossBase>();
            
            if (allBosses.Length == 0)
            {
                Debug.Log("场景中没有找到Boss");
                return;
            }
            
            Debug.Log($"找到 {allBosses.Length} 个Boss，准备重置...");
            
            // 重置每个Boss
            foreach (var boss in allBosses)
            {
                if (boss != null)
                {
                    boss.ResetBoss(true);
                    Debug.Log($"已重置Boss: {boss.bossName}");
                }
            }
            
            // 重置所有ColliderBoss的战斗状态
            ColliderBoss[] allColliderBosses = Object.FindObjectsOfType<ColliderBoss>();
            foreach (var colliderBoss in allColliderBosses)
            {
                if (colliderBoss != null)
                {
                    colliderBoss.ResetBattle();
                }
            }
            
            Debug.Log("所有Boss和ColliderBoss已重置完成");
        }

        #endregion

        #region 静态方法

        /// <summary>
        /// 获取指定名称的出生点
        /// </summary>
        /// <param name="name">出生点名称</param>
        /// <returns>找到的出生点，如果没找到返回null</returns>
        public static SpawnPoint GetSpawnPointByName(string name)
        {
            SpawnPoint[] allSpawnPoints = FindObjectsOfType<SpawnPoint>();
            foreach (var spawnPoint in allSpawnPoints)
                if (spawnPoint.spawnPointName == name)
                    return spawnPoint;

            return null;
        }

        /// <summary>
        /// 获取所有出生点
        /// </summary>
        /// <returns>所有出生点数组</returns>
        public static SpawnPoint[] GetAllSpawnPoints()
        {
            return FindObjectsOfType<SpawnPoint>();
        }

        #endregion

        #region 调试方法

        [Button("设置为活跃出生点")]
        [DisableInEditorMode]
        private void DebugSetActive()
        {
            SetAsActiveSpawnPoint();
        }

        [Button("设置为非活跃出生点")]
        [DisableInEditorMode]
        private void DebugSetInactive()
        {
            SetAsInactiveSpawnPoint();
        }

        [Button("立即重生玩家")]
        [DisableInEditorMode]
        private void DebugRespawn()
        {
            RespawnPlayerImmediate();
        }

        [Button("测试玩家死亡")]
        [DisableInEditorMode]
        private void DebugTestDeath()
        {
            if (_playerHealth != null)
                _playerHealth.TakeDamage(_playerHealth.CurrentHealth);
        }

        #endregion
    }
}
