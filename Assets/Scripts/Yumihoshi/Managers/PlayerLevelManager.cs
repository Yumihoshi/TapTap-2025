// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/12
// @version: 1.1  // 更新版本号
// @description: 玩家等级管理器，负责集成等级系统到玩家角色（新增攻击力成长）
// *****************************************************************************

using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using Yumihoshi.HoshiVerseFramework.Base;
using Yumihoshi.Player;

namespace Yumihoshi.Managers
{
    public class PlayerLevelManager : Singleton<PlayerLevelManager>
    {
        #region 序列化字段

        [Header("等级系统")] [InlineProperty] [HideLabel]
        private readonly PlayerLevel _playerLevel = new();

        [Header("碎片系统")] [LabelText("当前碎片数")] [ReadOnly] [SerializeField]
        private int _currentFragments;

        [LabelText("升级所需碎片数")] [SerializeField]
        private int _fragmentsRequiredPerLevel = 4;

        [Header("基础属性")] 
        [LabelText("基础破坏力")] 
        public int baseDestructionPower = 1;

        [LabelText("基础血量")] 
        public int baseHealth = 3;
        
        [LabelText("基础攻击力")] 
        public float baseAttackDamage = 3f;  // 新增基础攻击力

        [Header("成长属性")] 
        [LabelText("每级攻击力成长")] 
        public float attackDamageGrowth = 2f;  // 每级增加2点攻击力

        [LabelText("每级血量成长")] 
        public int healthGrowth = 1;

        [LabelText("每级破坏力成长")] 
        public int destructionPowerGrowth = 1;

        [Header("升级事件")] 
        [LabelText("升级时触发")] 
        public UnityEvent<int> onLevelUp;
        
        [LabelText("达到最大等级时触发")] 
        public UnityEvent<int> onMaxLevelReached;
        
        [LabelText("收集碎片时触发")] 
        public UnityEvent<int, int> onFragmentCollected;

        #endregion

        #region 私有字段

        private PlayerMove _playerMove;
        private PlayerAttack _playerAttack;
        private PlayerHealth _playerHealth;

        #endregion

        #region 属性

        public int CurrentLevel => _playerLevel.CurrentLevel;
        public bool IsMaxLevel => _playerLevel.IsMaxLevel;
        public bool CanLevelUp => _playerLevel.CanLevelUp;
        public int CurrentFragments => _currentFragments;
        public int FragmentsRequiredPerLevel => _fragmentsRequiredPerLevel;

        public int FragmentsNeededForNextLevel =>
            _fragmentsRequiredPerLevel - _currentFragments;

        // 当前等级的破坏力属性值
        public int CurrentDestructionPower => baseDestructionPower +
                                              destructionPowerGrowth * (CurrentLevel - 1);

        // 当前等级的血量属性值
        public int CurrentHealth => baseHealth + healthGrowth * (CurrentLevel - 1);

        // 当前等级的攻击力属性值（新增）
        public float CurrentAttackDamage => baseAttackDamage + attackDamageGrowth * (CurrentLevel - 1);

        #endregion

        #region Unity生命周期

        protected override void OnSingletonAwake()
        {
            // 查找玩家组件（可能在场景中的任何地方）
            FindPlayerComponents();
        }

        private void Start()
        {
            // 订阅等级事件
            PlayerLevel.OnLevelUp += OnPlayerLevelUp;
            PlayerLevel.OnMaxLevelReached += OnPlayerMaxLevelReached;

            // 初始化属性
            UpdatePlayerStats();
        }

        protected override void OnSingletonDestroy()
        {
            // 取消订阅事件
            PlayerLevel.OnLevelUp -= OnPlayerLevelUp;
            PlayerLevel.OnMaxLevelReached -= OnPlayerMaxLevelReached;
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 收集碎片
        /// </summary>
        /// <returns>是否成功收集并触发升级</returns>
        public bool CollectFragment()
        {
            if (IsMaxLevel)
            {
                Debug.Log("已达到最大等级，无法收集更多碎片");
                return false;
            }

            _currentFragments++;
            Debug.Log(
                $"收集了1个碎片！当前碎片: {_currentFragments}/{_fragmentsRequiredPerLevel}");

            // 触发碎片收集事件
            onFragmentCollected?.Invoke(_currentFragments,
                _fragmentsRequiredPerLevel);

            // 检查是否可以升级
            if (_currentFragments >= _fragmentsRequiredPerLevel)
            {
                bool success = _playerLevel.TryLevelUp();
                if (success)
                {
                    _currentFragments = 0; // 重置碎片计数
                    UpdatePlayerStats();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 尝试升级（保留原有接口，但现在基于碎片数量）
        /// </summary>
        public bool TryLevelUp()
        {
            // 直接给予足够的碎片来升级（用于测试或特殊情况）
            while (_currentFragments < _fragmentsRequiredPerLevel &&
                   !IsMaxLevel) _currentFragments++;
            return CollectFragment();
        }

        /// <summary>
        /// 获取等级信息文本
        /// </summary>
        public string GetLevelInfo()
        {
            return $"等级: {CurrentLevel}/{PlayerLevel.MAX_LEVEL}";
        }

        /// <summary>
        /// 获取属性信息文本
        /// </summary>
        public string GetStatsInfo()
        {
            return $"攻击力: {CurrentAttackDamage:F1}\n破坏力: {CurrentDestructionPower}\n血量: {CurrentHealth}";
        }

        /// <summary>
        /// 获取碎片信息文本
        /// </summary>
        public string GetFragmentInfo()
        {
            if (IsMaxLevel)
                return "已达到最大等级";
            return $"碎片: {_currentFragments}/{_fragmentsRequiredPerLevel}";
        }

        /// <summary>
        /// 手动设置玩家组件引用（如果自动查找失败）
        /// </summary>
        public void SetPlayerComponents(PlayerMove playerMove,
            PlayerAttack playerAttack)
        {
            _playerMove = playerMove;
            _playerAttack = playerAttack;
            Debug.Log("手动设置了玩家组件引用");
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 查找玩家组件
        /// </summary>
        private void FindPlayerComponents()
        {
            _playerMove = FindObjectOfType<PlayerMove>();
            _playerAttack = FindObjectOfType<PlayerAttack>();
            _playerHealth = FindObjectOfType<PlayerHealth>();

            if (_playerMove == null)
                Debug.LogWarning("未找到PlayerMove组件");
            if (_playerAttack == null)
                Debug.LogWarning("未找到PlayerAttack组件");
            if (_playerHealth == null)
                Debug.LogWarning("未找到PlayerHealth组件");
        }

        /// <summary>
        /// 更新玩家属性
        /// </summary>
        private void UpdatePlayerStats()
        {
            // 更新玩家攻击力
            if (_playerAttack != null)
            {
                _playerAttack.AttackDamage = CurrentAttackDamage;
            }

            // 更新玩家血量上限
            if (_playerHealth != null)
                _playerHealth.OnLevelUp(); // 明确指定参数名，直接加满血量

            Debug.Log(
                $"等级已升级到 {CurrentLevel} 级 - 攻击力: {CurrentAttackDamage:F1}, 破坏力: {CurrentDestructionPower}, 血量上限: {CurrentHealth}");
        }

        /// <summary>
        /// 等级提升事件处理
        /// </summary>
        private void OnPlayerLevelUp(int newLevel)
        {
            onLevelUp?.Invoke(newLevel);
            Debug.Log($"玩家等级提升到 {newLevel} 级！攻击力增加至 {CurrentAttackDamage:F1}");
        }

        /// <summary>
        /// 达到最大等级事件处理
        /// </summary>
        private void OnPlayerMaxLevelReached(int maxLevel)
        {
            onMaxLevelReached?.Invoke(maxLevel);
            Debug.Log($"玩家已达到最大等级 {maxLevel} 级！最终攻击力: {CurrentAttackDamage:F1}");
        }

        #endregion

        #region 调试方法

        [Button("收集1个碎片")]
        [PropertySpace(SpaceBefore = 10)]
        private void TestCollectFragment()
        {
            CollectFragment();
        }

        [Button("测试升级")]
        private void TestLevelUp()
        {
            TryLevelUp();
        }

        [Button("重置等级")]
        private void ResetLevel()
        {
            _playerLevel.ResetLevel();
            _currentFragments = 0;
            UpdatePlayerStats();
        }

        [Button("重新查找玩家组件")]
        private void RefreshPlayerComponents()
        {
            FindPlayerComponents();
        }

        [ShowInInspector]
        [LabelText("当前等级信息")]
        [DisplayAsString]
        private string CurrentLevelInfo => GetLevelInfo();

        [ShowInInspector]
        [LabelText("当前属性")]
        [DisplayAsString]
        [MultiLineProperty]
        private string CurrentStatsInfo => GetStatsInfo();

        [ShowInInspector]
        [LabelText("组件状态")]
        [DisplayAsString]
        private string ComponentsStatus =>
            $"PlayerMove: {(_playerMove != null ? "已连接" : "未找到")}\nPlayerAttack: {(_playerAttack != null ? "已连接" : "未找到")}\nPlayerHealth: {(_playerHealth != null ? "已连接" : "未找到")}";

        #endregion
    }
}