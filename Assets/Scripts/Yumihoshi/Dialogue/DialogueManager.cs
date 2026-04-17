// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/22 18:03
// @version: 1.0
// @description:
// *****************************************************************************

using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Yarn.Unity;
using Yumihoshi.HoshiVerseFramework.Base;
using Yumihoshi.Managers;
using Yumihoshi.Player;

namespace Yumihoshi.Dialogue
{
    public class DialogueManager : Singleton<DialogueManager>
    {
        private DialogueRunner _dialogueRunner;
        private PlayerMove _playerMove;
        private PlayerAttack _playerAttack;
        
        // 当前正在播放剧情的Boss
        private BossBase _currentDialogueBoss;
        
        private void Start()
        {
            _dialogueRunner = GameObject.FindWithTag("Dialogue").GetComponent<DialogueRunner>();
            
            // 查找玩家组件
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                _playerMove = player.GetComponent<PlayerMove>();
                _playerAttack = player.GetComponent<PlayerAttack>();
            }
            
            // 订阅对话系统事件
            if (_dialogueRunner != null)
            {
                _dialogueRunner.onDialogueStart.AddListener(OnDialogueStart);
                _dialogueRunner.onDialogueComplete.AddListener(OnDialogueComplete);
            }
        }

        private void OnDestroy()
        {
            // 取消订阅
            if (_dialogueRunner != null)
            {
                _dialogueRunner.onDialogueStart.RemoveListener(OnDialogueStart);
                _dialogueRunner.onDialogueComplete.RemoveListener(OnDialogueComplete);
            }
        }

        /// <summary>
        /// 对话开始时调用
        /// </summary>
        private void OnDialogueStart()
        {
            Debug.Log("[DialogueManager] 剧情开始，禁用玩家控制");
            
            // 获取玩家的Rigidbody2D组件并清零速度
            GameManager.Instance.PausePlayerActions();
            
            // 如果有关联的Boss，暂停Boss行为
            if (_currentDialogueBoss != null)
            {
                _currentDialogueBoss.PauseBattle();
                Debug.Log($"[DialogueManager] 暂停Boss: {_currentDialogueBoss.bossName}");
            }
        }

        /// <summary>
        /// 对话结束时调用
        /// </summary>
        private void OnDialogueComplete()
        {
            Debug.Log("[DialogueManager] 剧情结束，恢复玩家控制");

            GameManager.Instance.ResetPlayerControls();
            
            // 如果有关联的Boss，恢复Boss行为
            if (_currentDialogueBoss != null)
            {
                _currentDialogueBoss.ResumeBattle();
                Debug.Log($"[DialogueManager] 恢复Boss: {_currentDialogueBoss.bossName}");
                _currentDialogueBoss = null;
            }
        }

        /// <summary>
        /// 播放Boss入场剧情
        /// </summary>
        /// <param name="nodeName">Yarn节点名称</param>
        /// <param name="boss">关联的Boss对象</param>
        public void PlayBossEntranceDialogue(string nodeName, BossBase boss)
        {
            _currentDialogueBoss = boss;
            _dialogueRunner.StartDialogue(nodeName);
        }

        /// <summary>
        /// 播放Boss战胜剧情
        /// </summary>
        /// <param name="nodeName">Yarn节点名称</param>
        public void PlayBossDefeatDialogue(string nodeName)
        {
            _currentDialogueBoss = null; // 战胜剧情不需要暂停Boss
            _dialogueRunner.StartDialogue(nodeName);
        }

        #region 剧情播放方法

        /// <summary>
        /// 播放引导剧情
        /// </summary>
        [Button("播放引导剧情", ButtonSizes.Large)]
        [FoldoutGroup("剧情测试")]
        public void PlayLead()
        {
            _dialogueRunner.StartDialogue("开始节点");
        }

        #endregion

        #region Boss入场剧情

        /// <summary>
        /// 播放橘色boss入场剧情
        /// </summary>
        [Button("奈浓入场")]
        [FoldoutGroup("剧情测试/Boss入场")]
        public void PlayBossOrangeStart()
        {
            _dialogueRunner.StartDialogue("入场奈浓");
        }

        /// <summary>
        /// 播放蓝色boss入场剧情
        /// </summary>
        [Button("断网菇入场")]
        [FoldoutGroup("剧情测试/Boss入场")]
        public void PlayBossBlueStart()
        {
            _dialogueRunner.StartDialogue("入场断网菇");
        }

        /// <summary>
        /// 播放绿色boss入场剧情
        /// </summary>
        [Button("散柳霖入场")]
        [FoldoutGroup("剧情测试/Boss入场")]
        public void PlayBossGreenStart()
        {
            _dialogueRunner.StartDialogue("入场散柳霖");
        }

        #endregion

        #region Boss战胜剧情

        /// <summary>
        /// 播放橘色boss战胜剧情
        /// </summary>
        [Button("战胜奈浓")]
        [FoldoutGroup("剧情测试/Boss战胜")]
        public void PlayBossOrangeEnd()
        {
            _dialogueRunner.StartDialogue("战胜奈浓");
        }

        /// <summary>
        /// 播放蓝色boss战胜剧情
        /// </summary>
        [Button("战胜断网菇")]
        [FoldoutGroup("剧情测试/Boss战胜")]
        public void PlayBossBlueEnd()
        {
            _dialogueRunner.StartDialogue("战胜断网菇");
        }

        /// <summary>
        /// 播放绿色boss战胜剧情
        /// </summary>
        [Button("战胜散柳霖")]
        [FoldoutGroup("剧情测试/Boss战胜")]
        public void PlayBossGreenEnd()
        {
            _dialogueRunner.StartDialogue("战胜散柳霖");
        }

        #endregion
    }
}
