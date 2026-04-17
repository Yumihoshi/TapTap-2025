// *****************************************************************************
// @author: [你的名字]
// @email: [你的邮箱]
// @creationDate: 2025/10/12
// @version: 1.0
// @description: 游戏管理器，负责游戏状态管理、角色控制等
// *****************************************************************************

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Yumihoshi.Player;
using Yumihoshi.Entities;

namespace Yumihoshi.Managers
{
    public class GameManager : MonoBehaviour
    {
        #region 单例模式

        public static GameManager Instance { get; private set; }

        #endregion

        #region 序列化字段

        [Header("玩家引用")]
        [SerializeField] private GameObject playerObject;
        [SerializeField] private bool autoFindPlayer = true;

        [Header("出生点设置")]
        [SerializeField] private SpawnPoint[] spawnPoints;
        [SerializeField] private bool autoFindSpawnPoints = true;

        [Header("游戏状态")]
        [SerializeField] private bool isGamePaused = false;

        #endregion

        #region 私有字段

        private PlayerMove _playerMove;
        private PlayerAttack _playerAttack;
        private PlayerHealth _playerHealth;
        private Rigidbody2D _playerRb;
        private Vector2 _savedVelocity;
        private bool _savedGravityStatus;

        #endregion

        #region 属性

        public bool IsGamePaused => isGamePaused;
        public SpawnPoint[] SpawnPoints => spawnPoints;

        #endregion

        #region Unity生命周期

        private void Awake()
        {
            // 确保单例唯一性
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeGame();

            PausePlayerActions();
        }

        private void Update()
        {
            // 可以在这里添加全局游戏逻辑
        }

        #endregion

        #region 初始化

        private void InitializeGame()
        {
            FindPlayer();
            FindSpawnPoints();
        }

        private void FindPlayer()
        {
            if (autoFindPlayer && playerObject == null)
            {
                playerObject = GameObject.FindGameObjectWithTag("Player");
                if (playerObject == null)
                {
                    playerObject = GameObject.Find("Player");
                }
            }

            if (playerObject != null)
            {
                _playerMove = playerObject.GetComponent<PlayerMove>();
                _playerAttack = playerObject.GetComponent<PlayerAttack>();
                _playerHealth = playerObject.GetComponent<PlayerHealth>();
                _playerRb = playerObject.GetComponent<Rigidbody2D>();
            }
            else
            {
                Debug.LogWarning("GameManager: 未找到玩家对象！");
            }
        }

        private void FindSpawnPoints()
        {
            if (autoFindSpawnPoints)
            {
                spawnPoints = FindObjectsOfType<SpawnPoint>();
            }
        }

        #endregion

        #region 出生点管理

        /// <summary>
        /// 切换到下一个出生点
        /// </summary>
        public void SwitchToNextSpawnPoint()
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogWarning("没有可用的出生点！");
                return;
            }

            // 获取当前活跃的出生点
            SpawnPoint currentSpawnPoint = SpawnPoint.CurrentActiveSpawnPoint;
            int currentIndex = -1;

            // 找到当前出生点的索引
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i] == currentSpawnPoint)
                {
                    currentIndex = i;
                    break;
                }
            }

            // 计算下一个出生点的索引
            int nextIndex = (currentIndex + 1) % spawnPoints.Length;
            SpawnPoint nextSpawnPoint = spawnPoints[nextIndex];

            // 设置新的出生点为活跃
            if (currentSpawnPoint != null)
            {
                currentSpawnPoint.SetAsInactiveSpawnPoint();
            }
            
            nextSpawnPoint.SetAsActiveSpawnPoint();

            Debug.Log($"切换到下一个出生点: {nextSpawnPoint.SpawnPointName}");
        }

        /// <summary>
        /// 切换到指定索引的出生点
        /// </summary>
        /// <param name="index">出生点索引</param>
        public void SwitchToSpawnPoint(int index)
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogWarning("没有可用的出生点！");
                return;
            }

            if (index < 0 || index >= spawnPoints.Length)
            {
                Debug.LogWarning($"出生点索引超出范围！有效范围: 0-{spawnPoints.Length - 1}");
                return;
            }

            // 获取当前活跃的出生点
            SpawnPoint currentSpawnPoint = SpawnPoint.CurrentActiveSpawnPoint;

            // 取消当前出生点的活跃状态
            if (currentSpawnPoint != null)
            {
                currentSpawnPoint.SetAsInactiveSpawnPoint();
            }

            // 设置新的出生点为活跃
            SpawnPoint targetSpawnPoint = spawnPoints[index];
            targetSpawnPoint.SetAsActiveSpawnPoint();

            Debug.Log($"切换到出生点: {targetSpawnPoint.SpawnPointName}");
        }

        /// <summary>
        /// 切换到指定名称的出生点
        /// </summary>
        /// <param name="spawnPointName">出生点名称</param>
        public void SwitchToSpawnPoint(string spawnPointName)
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogWarning("没有可用的出生点！");
                return;
            }

            SpawnPoint targetSpawnPoint = null;
            foreach (var spawnPoint in spawnPoints)
            {
                if (spawnPoint.SpawnPointName == spawnPointName)
                {
                    targetSpawnPoint = spawnPoint;
                    break;
                }
            }

            if (targetSpawnPoint == null)
            {
                Debug.LogWarning($"未找到名称为 '{spawnPointName}' 的出生点！");
                return;
            }

            // 获取当前活跃的出生点
            SpawnPoint currentSpawnPoint = SpawnPoint.CurrentActiveSpawnPoint;

            // 取消当前出生点的活跃状态
            if (currentSpawnPoint != null)
            {
                currentSpawnPoint.SetAsInactiveSpawnPoint();
            }

            // 设置新的出生点为活跃
            targetSpawnPoint.SetAsActiveSpawnPoint();

            Debug.Log($"切换到出生点: {targetSpawnPoint.SpawnPointName}");
        }

        /// <summary>
        /// 获取当前活跃的出生点
        /// </summary>
        /// <returns>当前活跃的出生点</returns>
        public SpawnPoint GetCurrentSpawnPoint()
        {
            return SpawnPoint.CurrentActiveSpawnPoint;
        }

        /// <summary>
        /// 获取下一个出生点
        /// </summary>
        /// <returns>下一个出生点</returns>
        public SpawnPoint GetNextSpawnPoint()
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
                return null;

            SpawnPoint currentSpawnPoint = SpawnPoint.CurrentActiveSpawnPoint;
            int currentIndex = -1;

            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i] == currentSpawnPoint)
                {
                    currentIndex = i;
                    break;
                }
            }

            int nextIndex = (currentIndex + 1) % spawnPoints.Length;
            return spawnPoints[nextIndex];
        }

        #endregion

        #region 玩家控制管理

        /// <summary>
        /// 暂停玩家所有行动
        /// </summary>
        public void PausePlayerActions()
        {
            if (isGamePaused)
            {
                Debug.LogWarning("游戏已经暂停！");
                return;
            }

            if (playerObject == null)
            {
                Debug.LogWarning("无法暂停玩家行动：未找到玩家对象！");
                return;
            }

            isGamePaused = true;

            // 暂停移动
            if (_playerMove != null)
            {
                _playerMove.CanMove = false;
            }

            // 保存物理状态
            if (_playerRb != null)
            {
                _savedVelocity = _playerRb.velocity;
                _savedGravityStatus = _playerRb.gravityScale > 0;
                _playerRb.velocity = Vector2.zero;
                _playerRb.gravityScale = 0;
            }

            // 禁用攻击
            var playerInput = playerObject.GetComponent<PlayerInput>();
            if (playerInput != null)
            {
                playerInput.enabled = false;
            }

            Debug.Log("玩家行动已暂停");
        }

        /// <summary>
        /// 恢复玩家所有行动
        /// </summary>
        public void ResumePlayerActions()
        {
            if (!isGamePaused)
            {
                Debug.LogWarning("游戏未处于暂停状态！");
                return;
            }

            if (playerObject == null)
            {
                Debug.LogWarning("无法恢复玩家行动：未找到玩家对象！");
                return;
            }

            isGamePaused = false;

            // 恢复移动
            if (_playerMove != null)
            {
                _playerMove.CanMove = true;
            }

            // 恢复物理状态
            if (_playerRb != null)
            {
                _playerRb.velocity = _savedVelocity;
                _playerRb.gravityScale = _savedGravityStatus ? 1 : 0;
            }

            // 启用攻击输入
            var playerInput = playerObject.GetComponent<PlayerInput>();
            if (playerInput != null)
            {
                playerInput.enabled = true;
            }

            Debug.Log("玩家行动已恢复");
        }

        /// <summary>
        /// 切换玩家行动状态（暂停/恢复）
        /// </summary>
        public void TogglePlayerActions()
        {
            if (isGamePaused)
            {
                ResumePlayerActions();
            }
            else
            {
                PausePlayerActions();
            }
        }

        /// <summary>
        /// 立即停止玩家所有动作
        /// </summary>
        public void StopPlayerImmediately()
        {
            if (playerObject == null)
            {
                Debug.LogWarning("无法停止玩家：未找到玩家对象！");
                return;
            }

            // 停止移动
            if (_playerMove != null)
            {
                _playerMove.CanMove = false;
            }

            // 停止物理运动
            if (_playerRb != null)
            {
                _playerRb.velocity = Vector2.zero;
                _playerRb.angularVelocity = 0f;
            }

            // 停止攻击
            if (_playerAttack != null)
            {
                // 这里可以根据需要添加停止攻击的逻辑
            }

            Debug.Log("玩家动作已立即停止");
        }

        /// <summary>
        /// 重置玩家控制状态
        /// </summary>
        public void ResetPlayerControls()
        {
            if (playerObject == null)
            {
                Debug.LogWarning("无法重置玩家控制：未找到玩家对象！");
                return;
            }

            // 重置移动控制
            if (_playerMove != null)
            {
                _playerMove.CanMove = true;
            }

            // 重置物理状态
            if (_playerRb != null)
            {
                _playerRb.gravityScale = 1;
            }

            // 重置输入控制
            var playerInput = playerObject.GetComponent<PlayerInput>();
            if (playerInput != null)
            {
                playerInput.enabled = true;
            }

            isGamePaused = false;

            Debug.Log("玩家控制已重置");
        }

        #endregion

        #region 玩家传送方法

        

        #endregion

        #region 调试方法

        [ContextMenu("切换到下一个出生点")]
        public void DebugSwitchToNextSpawnPoint()
        {
            SwitchToNextSpawnPoint();
        }

        [ContextMenu("暂停玩家行动")]
        public void DebugPausePlayerActions()
        {
            PausePlayerActions();
        }

        [ContextMenu("恢复玩家行动")]
        public void DebugResumePlayerActions()
        {
            ResumePlayerActions();
        }

        [ContextMenu("切换玩家行动状态")]
        public void DebugTogglePlayerActions()
        {
            TogglePlayerActions();
        }

        [ContextMenu("停止玩家动作")]
        public void DebugStopPlayerImmediately()
        {
            StopPlayerImmediately();
        }

        [ContextMenu("重置玩家控制")]
        public void DebugResetPlayerControls()
        {
            ResetPlayerControls();
        }


        #endregion
    }
}
