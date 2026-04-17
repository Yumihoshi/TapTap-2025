// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/12
// @version: 1.0
// @description: 玩家等级系统，处理等级管理和属性成长
// *****************************************************************************

using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Yumihoshi.Player
{
    [Serializable]
    public class PlayerLevel
    {
        #region 常量定义

        public const int MIN_LEVEL = 1;
        public const int MAX_LEVEL = 5;

        #endregion

        #region 序列化字段

        [SerializeField] [LabelText("当前等级")] [ReadOnly]
        private int currentLevel = MIN_LEVEL;

        [Header("等级成长配置")] [LabelText("破坏力成长")]
        public int destructionPowerGrowth = 1;

        [LabelText("血量成长")] public int healthGrowth = 1;

        #endregion

        #region 事件

        public static event Action<int> OnLevelUp;
        public static event Action<int> OnMaxLevelReached;

        #endregion

        #region 属性

        public int CurrentLevel => currentLevel;
        public bool IsMaxLevel => currentLevel >= MAX_LEVEL;
        public bool CanLevelUp => !IsMaxLevel;

        #endregion

        #region 公共方法

        /// <summary>
        /// 尝试升级
        /// </summary>
        /// <returns>是否升级成功</returns>
        public bool TryLevelUp()
        {
            if (!CanLevelUp)
            {
                Debug.Log($"已达到最大等级 {MAX_LEVEL}，无法继续升级");
                return false;
            }

            int oldLevel = currentLevel;
            currentLevel++;

            Debug.Log($"等级提升！{oldLevel} → {currentLevel}");

            // 触发升级事件
            OnLevelUp?.Invoke(currentLevel);

            // 检查是否达到最大等级
            if (IsMaxLevel)
            {
                Debug.Log("已达到最大等级！");
                OnMaxLevelReached?.Invoke(currentLevel);
            }

            return true;
        }

        /// <summary>
        /// 获取基于等级的属性加成
        /// </summary>
        public float GetLevelMultiplier(float baseValue, float growthValue)
        {
            return baseValue + growthValue * (currentLevel - 1);
        }

        /// <summary>
        /// 重置等级到初始状态
        /// </summary>
        [Button("重置等级")]
        public void ResetLevel()
        {
            currentLevel = MIN_LEVEL;
            Debug.Log("等级已重置到初始状态");
        }

        #endregion
    }
}
