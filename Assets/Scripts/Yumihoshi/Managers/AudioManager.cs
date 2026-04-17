// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/23 17:30
// @version: 1.0
// @description:
// *****************************************************************************

using System;
using QFramework;
using UnityEngine;

namespace Yumihoshi.Managers
{
    public class AudioManager : HoshiVerseFramework.Base.Singleton<AudioManager>
    {
        // 背景音乐
        public const string BGM_NORMAL = "resources://Audios/Bgm/Normal";
        public const string BGM_METAL = "resources://Audios/Bgm/Metal";
        
        // Boss战背景音乐
        public const string BGM_BOSS_A = "resources://Audios/BgmBoss/BossA";
        
        // 破坏音效
        public const string SFX_DESTROY_LEVEL1 = "resources://Audios/Destroy/1Level";
        public const string SFX_DESTROY_LEVEL2 = "resources://Audios/Destroy/2Level";
        public const string SFX_DESTROY_LEVEL3 = "resources://Audios/Destroy/3Level";
        
        // 其他音效
        public const string SFX_JUMP = "resources://Audios/Others/Jump";
        public const string SFX_GAIN_COIN = "resources://Audios/Others/GainCoin";
        public const string SFX_SAVE_ARCHIVE = "resources://Audios/Others/SaveArchive";
        public const string SFX_SUCCESS = "resources://Audios/Others/Success";
        
        private void Start()
        {
            PlayBgmMetal();
        }
        
        #region 背景音乐播放方法
        
        /// <summary>
        /// 播放普通背景音乐
        /// </summary>
        public void PlayBgmNormal()
        {
            AudioKit.PlayMusic(BGM_NORMAL);
        }
        
        /// <summary>
        /// 播放金属风格背景音乐
        /// </summary>
        public void PlayBgmMetal()
        {
            AudioKit.PlayMusic(BGM_METAL);
        }
        
        /// <summary>
        /// 播放Boss战背景音乐
        /// </summary>
        public void PlayBgmBoss()
        {
            AudioKit.PlayMusic(BGM_BOSS_A);
        }
        
        /// <summary>
        /// 停止背景音乐
        /// </summary>
        public void StopBgm()
        {
            AudioKit.StopMusic();
        }
        
        #endregion
        
        #region 破坏音效播放方法
        
        /// <summary>
        /// 播放1级破坏音效
        /// </summary>
        public void PlayDestroyLevel1()
        {
            AudioKit.PlaySound(SFX_DESTROY_LEVEL1);
        }
        
        /// <summary>
        /// 播放2级破坏音效
        /// </summary>
        public void PlayDestroyLevel2()
        {
            AudioKit.PlaySound(SFX_DESTROY_LEVEL2);
        }
        
        /// <summary>
        /// 播放3级破坏音效
        /// </summary>
        public void PlayDestroyLevel3()
        {
            AudioKit.PlaySound(SFX_DESTROY_LEVEL3);
        }
        
        /// <summary>
        /// 根据破坏等级播放对应音效
        /// </summary>
        /// <param name="level">破坏等级 (1-3)</param>
        public void PlayDestroyByLevel(int level)
        {
            switch (level)
            {
                case 1:
                    PlayDestroyLevel1();
                    break;
                case 2:
                    PlayDestroyLevel2();
                    break;
                case 3:
                    PlayDestroyLevel3();
                    break;
                default:
                    Debug.LogWarning($"未知的破坏等级: {level}");
                    break;
            }
        }
        
        #endregion
        
        #region 其他音效播放方法
        
        /// <summary>
        /// 播放跳跃音效
        /// </summary>
        public void PlayJump()
        {
            AudioKit.PlaySound(SFX_JUMP);
        }
        
        /// <summary>
        /// 播放获得金币音效
        /// </summary>
        public void PlayGainCoin()
        {
            AudioKit.PlaySound(SFX_GAIN_COIN);
        }
        
        /// <summary>
        /// 播放保存存档音效
        /// </summary>
        public void PlaySaveArchive()
        {
            AudioKit.PlaySound(SFX_SAVE_ARCHIVE);
        }
        
        /// <summary>
        /// 播放成功音效
        /// </summary>
        public void PlaySuccess()
        {
            AudioKit.PlaySound(SFX_SUCCESS);
        }
        
        #endregion
    }
}
