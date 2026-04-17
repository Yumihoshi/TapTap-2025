// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/23 17:55
// @version: 1.0
// @description: Boss房间触发器 - 处理进入/离开Boss房间时的BGM切换和Boss战斗激活
// *****************************************************************************

using System;
using UnityEngine;
using Yumihoshi.Managers;
using Yumihoshi.Dialogue;

namespace Yumihoshi.Entities
{
    public enum BossType
    {
        Orange,
        Blue,
        Green
    }
    
    /// <summary>
    /// Boss房间触发器 - 管理Boss战BGM的切换和Boss战斗激活
    /// </summary>
    public class ColliderBoss : MonoBehaviour
    {
        [Header("Boss配置")]
        [Tooltip("Boss类型")]
        public BossType bossType;
        
        [Tooltip("关联的Boss对象")]
        public BossBase boss;
        
        [Header("空气墙配置")]
        [Tooltip("Boss房间的空气墙管理器")]
        public BossRoomBarrier roomBarrier;
        
        [Header("剧情配置")]
        [Tooltip("是否播放入场剧情")]
        public bool playEntranceDialogue = true;
        
        [Tooltip("入场剧情节点名称")]
        public string entranceDialogueNode = "";
        
        [Tooltip("是否播放战胜剧情")]
        public bool playDefeatDialogue = true;
        
        [Tooltip("战胜剧情节点名称")]
        public string defeatDialogueNode = "";
        
        [Header("音乐配置")]
        [Tooltip("离开房间后恢复的BGM")]
        public string normalBgm = AudioManager.BGM_METAL;
        
        [Header("战斗设置")]
        [Tooltip("是否在进入房间后立即开始战斗")]
        public bool startBattleImmediately = true;
        
        [Tooltip("开始战斗前的延迟时间（秒）")]
        public float battleStartDelay = 0.5f;
        
        private bool _isPlayerInside = false;
        private bool _battleStarted = false;
        private bool _entranceDialoguePlayed = false; // 是否已播放入场剧情

        private void Awake()
        {
            // 如果剧情节点名称为空，根据Boss类型设置默认值
            SetDefaultDialogueNodes();
            
            // 确保Boss不会在游戏开始时自动启动战斗
            if (boss != null)
            {
                boss.startBattleOnAwake = false;
                
                // 订阅Boss死亡事件
                boss.OnBossDeath += OnBossDefeated;
                
                Debug.Log($"[ColliderBoss] 已禁用 {bossType} Boss的自动启动战斗");
            }
            else
            {
                Debug.LogWarning($"[ColliderBoss] {bossType} Boss未关联！请在Inspector中设置Boss引用");
            }
        }
        
        /// <summary>
        /// 根据Boss类型设置默认剧情节点名称
        /// </summary>
        private void SetDefaultDialogueNodes()
        {
            if (string.IsNullOrEmpty(entranceDialogueNode))
            {
                switch (bossType)
                {
                    case BossType.Orange:
                        entranceDialogueNode = "入场奈浓";
                        break;
                    case BossType.Blue:
                        entranceDialogueNode = "入场断网菇";
                        break;
                    case BossType.Green:
                        entranceDialogueNode = "入场散柳霖";
                        break;
                }
            }
            
            if (string.IsNullOrEmpty(defeatDialogueNode))
            {
                switch (bossType)
                {
                    case BossType.Orange:
                        defeatDialogueNode = "战胜奈浓";
                        break;
                    case BossType.Blue:
                        defeatDialogueNode = "战胜断网菇";
                        break;
                    case BossType.Green:
                        defeatDialogueNode = "战胜散柳霖";
                        break;
                }
            }
        }
        
        private void OnDestroy()
        {
            // 取消订阅Boss死亡事件
            if (boss != null)
            {
                boss.OnBossDeath -= OnBossDefeated;
            }
        }
        
        /// <summary>
        /// Boss被击败时调用
        /// </summary>
        private void OnBossDefeated()
        {
            Debug.Log($"[ColliderBoss] {bossType} Boss已被击败！");
            
            // 记录Boss击败状态
            if (BossDefeatTracker.Instance != null)
            {
                BossDefeatTracker.Instance.MarkBossDefeated(bossType);
            }
            
            // 禁用空气墙，允许玩家离开房间
            if (roomBarrier != null)
            {
                roomBarrier.DisableBarrier();
            }
            
            // 播放战胜剧情
            if (playDefeatDialogue && !string.IsNullOrEmpty(defeatDialogueNode))
            {
                if (DialogueManager.Instance != null)
                {
                    Debug.Log($"[ColliderBoss] 播放战胜剧情: {defeatDialogueNode}");
                    DialogueManager.Instance.PlayBossDefeatDialogue(defeatDialogueNode);
                }
            }
            
            // 恢复普通BGM（延迟一下，让战胜剧情先播放）
            StartCoroutine(RestoreBGMAfterDelay(1f));
        }
        
        /// <summary>
        /// 延迟后恢复BGM
        /// </summary>
        private System.Collections.IEnumerator RestoreBGMAfterDelay(float delay)
        {
            yield return new UnityEngine.WaitForSeconds(delay);
            OnPlayerExitBossRoom();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player") && !_isPlayerInside)
            {
                _isPlayerInside = true;
                OnPlayerEnterBossRoom();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player") && _isPlayerInside)
            {
                _isPlayerInside = false;
                OnPlayerExitBossRoom();
            }
        }

        /// <summary>
        /// 玩家进入Boss房间
        /// </summary>
        private void OnPlayerEnterBossRoom()
        {
            Debug.Log($"[ColliderBoss] 玩家进入 {bossType} Boss房间");
            
            // 切换BGM
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayBgmBoss();
                Debug.Log($"[ColliderBoss] 开始播放Boss战BGM");
            }
            else
            {
                Debug.LogWarning("[ColliderBoss] AudioManager未初始化！");
            }
            
            // 播放入场剧情（只播放一次）
            if (playEntranceDialogue && !_entranceDialoguePlayed && !string.IsNullOrEmpty(entranceDialogueNode))
            {
                _entranceDialoguePlayed = true;
                
                if (DialogueManager.Instance != null && boss != null)
                {
                    Debug.Log($"[ColliderBoss] 播放入场剧情: {entranceDialogueNode}");
                    DialogueManager.Instance.PlayBossEntranceDialogue(entranceDialogueNode, boss);
                    
                    // 订阅对话结束事件，剧情结束后再启动Boss战斗
                    StartCoroutine(WaitForDialogueAndStartBattle());
                    return; // 如果播放剧情，就不在这里启动战斗
                }
            }
            
            // 如果没有剧情或剧情已播放过，直接启动Boss战斗
            TryStartBossBattle();
        }
        
        /// <summary>
        /// 等待剧情结束后启动Boss战斗
        /// </summary>
        private System.Collections.IEnumerator WaitForDialogueAndStartBattle()
        {
            // 等待剧情播放完成（通过检查DialogueRunner的状态）
            var dialogueRunner = GameObject.FindWithTag("Dialogue")?.GetComponent<Yarn.Unity.DialogueRunner>();
            if (dialogueRunner != null)
            {
                // 等待对话系统启动
                yield return new UnityEngine.WaitForSeconds(0.5f);
                
                // 等待对话结束
                while (dialogueRunner.IsDialogueRunning)
                {
                    yield return null;
                }
                
                Debug.Log("[ColliderBoss] 入场剧情播放完成，准备启动Boss战斗");
            }
            
            // 剧情结束后，延迟一下再启动战斗
            if (battleStartDelay > 0)
            {
                yield return new UnityEngine.WaitForSeconds(battleStartDelay);
            }
            
            // 启动Boss战斗
            StartBossBattle();
        }
        
        /// <summary>
        /// 尝试启动Boss战斗（没有剧情时使用）
        /// </summary>
        private void TryStartBossBattle()
        {
            if (boss != null && !_battleStarted)
            {
                if (startBattleImmediately)
                {
                    if (battleStartDelay > 0)
                    {
                        StartCoroutine(StartBattleAfterDelay(battleStartDelay));
                    }
                    else
                    {
                        StartBossBattle();
                    }
                }
                else
                {
                    Debug.Log($"[ColliderBoss] Boss战斗需要手动触发");
                }
            }
            else if (boss == null)
            {
                Debug.LogError($"[ColliderBoss] {bossType} Boss未关联！请在Inspector中设置Boss引用");
            }
            else if (_battleStarted)
            {
                Debug.Log($"[ColliderBoss] Boss战斗已经开始过了");
            }
        }
        
        /// <summary>
        /// 延迟后开始Boss战斗
        /// </summary>
        private System.Collections.IEnumerator StartBattleAfterDelay(float delay)
        {
            Debug.Log($"[ColliderBoss] 等待 {delay} 秒后开始战斗...");
            yield return new UnityEngine.WaitForSeconds(delay);
            StartBossBattle();
        }
        
        /// <summary>
        /// 开始Boss战斗
        /// </summary>
        private void StartBossBattle()
        {
            if (boss != null && !_battleStarted)
            {
                Debug.Log($"[ColliderBoss] 启动 {bossType} Boss战斗！");
                boss.StartBattle();
                _battleStarted = true;
                
                // 启用空气墙
                if (roomBarrier != null)
                {
                    roomBarrier.EnableBarrier();
                }
            }
        }
        
        /// <summary>
        /// 重置战斗状态（供外部调用，用于重新挑战Boss）
        /// </summary>
        public void ResetBattle()
        {
            _battleStarted = false;
            _entranceDialoguePlayed = false; // 重置剧情播放标志
            
            // 禁用空气墙
            if (roomBarrier != null)
            {
                roomBarrier.DisableBarrier();
            }
            
            Debug.Log($"[ColliderBoss] {bossType} Boss战斗状态已重置");
        }

        /// <summary>
        /// 玩家离开Boss房间
        /// </summary>
        private void OnPlayerExitBossRoom()
        {
            Debug.Log($"[ColliderBoss] 玩家离开 {bossType} Boss房间");
            
            if (AudioManager.Instance != null)
            {
                // 恢复普通BGM
                if (normalBgm == AudioManager.BGM_METAL)
                {
                    AudioManager.Instance.PlayBgmMetal();
                }
                else if (normalBgm == AudioManager.BGM_NORMAL)
                {
                    AudioManager.Instance.PlayBgmNormal();
                }
                else
                {
                    // 默认播放Metal BGM
                    AudioManager.Instance.PlayBgmMetal();
                }
                
                Debug.Log($"[ColliderBoss] 恢复普通BGM: {normalBgm}");
            }
            else
            {
                Debug.LogWarning("[ColliderBoss] AudioManager未初始化！");
            }
        }

        private void OnDrawGizmosSelected()
        {
            // 在Scene视图中显示Boss房间范围
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                Gizmos.color = _isPlayerInside ? Color.red : Color.yellow;
                Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
                
                // 如果Boss未设置，显示警告
                if (boss == null)
                {
                    Gizmos.color = Color.magenta;
                    Gizmos.DrawWireSphere(col.bounds.center, 1f);
                }
            }
        }
    }
}
