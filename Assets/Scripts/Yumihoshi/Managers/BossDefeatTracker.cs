// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/23
// @version: 1.0
// @description: Boss击败追踪器 - 追踪所有Boss的击败状态，全部击败后播放胜利BGM
// *****************************************************************************

using UnityEngine;
using Yumihoshi.Entities;

namespace Yumihoshi.Managers
{
    /// <summary>
    /// Boss击败追踪器 - 单例模式，追踪所有Boss击败状态
    /// </summary>
    public class BossDefeatTracker : HoshiVerseFramework.Base.Singleton<BossDefeatTracker>
    {
        [Header("Boss击败状态")]
        public bool orangeBossDefeated = false;
        public bool blueBossDefeated = false;
        public bool greenBossDefeated = false;
        
        [Header("胜利音乐")]
        public string victoryBgm = AudioManager.SFX_SUCCESS; // 暂时使用成功音效，可以换成专门的胜利BGM
        
        private bool _victoryTriggered = false;

        /// <summary>
        /// 记录Boss被击败
        /// </summary>
        /// <param name="bossType">Boss类型</param>
        public void MarkBossDefeated(BossType bossType)
        {
            switch (bossType)
            {
                case BossType.Orange:
                    if (!orangeBossDefeated)
                    {
                        orangeBossDefeated = true;
                        Debug.Log("[BossDefeatTracker] 橘色Boss已击败");
                    }
                    break;
                case BossType.Blue:
                    if (!blueBossDefeated)
                    {
                        blueBossDefeated = true;
                        Debug.Log("[BossDefeatTracker] 蓝色Boss已击败");
                    }
                    break;
                case BossType.Green:
                    if (!greenBossDefeated)
                    {
                        greenBossDefeated = true;
                        Debug.Log("[BossDefeatTracker] 绿色Boss已击败");
                    }
                    break;
            }
            
            // 检查是否所有Boss都被击败
            CheckAllBossesDefeated();
        }

        /// <summary>
        /// 检查是否所有Boss都被击败
        /// </summary>
        private void CheckAllBossesDefeated()
        {
            if (!_victoryTriggered && orangeBossDefeated && blueBossDefeated && greenBossDefeated)
            {
                _victoryTriggered = true;
                OnAllBossesDefeated();
            }
        }

        /// <summary>
        /// 所有Boss都被击败时调用
        /// </summary>
        private void OnAllBossesDefeated()
        {
            Debug.Log("[BossDefeatTracker] 所有Boss都已击败！播放胜利音乐！");
            
            // 播放胜利音效/BGM
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySuccess();
                // 如果有专门的胜利BGM，可以在这里播放
                // AudioManager.Instance.PlayVictoryBgm();
            }
        }

        /// <summary>
        /// 重置所有Boss击败状态（用于重新开始游戏）
        /// </summary>
        public void ResetAllBosses()
        {
            orangeBossDefeated = false;
            blueBossDefeated = false;
            greenBossDefeated = false;
            _victoryTriggered = false;
            Debug.Log("[BossDefeatTracker] 所有Boss击败状态已重置");
        }

        /// <summary>
        /// 获取已击败的Boss数量
        /// </summary>
        public int GetDefeatedBossCount()
        {
            int count = 0;
            if (orangeBossDefeated) count++;
            if (blueBossDefeated) count++;
            if (greenBossDefeated) count++;
            return count;
        }

        /// <summary>
        /// 是否所有Boss都已击败
        /// </summary>
        public bool AreAllBossesDefeated()
        {
            return orangeBossDefeated && blueBossDefeated && greenBossDefeated;
        }
    }
}

