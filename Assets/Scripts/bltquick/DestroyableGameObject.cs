using UnityEngine;
using Sirenix.OdinInspector;

namespace Yumihoshi.Player
{
    /// <summary>
    /// 基础可破坏GameObject组件
    /// </summary>
    public class DestroyableGameObject : MonoBehaviour, IDestroyableObject
    {
        [Header("破坏配置")]
        [LabelText("需要的破坏力")]
        [Tooltip("玩家需要多少破坏力才能破坏这个对象")]
        public int requiredDestructionPower = 1;
        
        [LabelText("破坏特效类型")]
        [Tooltip("根据需要的破坏力选择对应的特效类型")]
        public DestructionEffectType effectType = DestructionEffectType.Orange;
        
        [Header("破坏效果")]
        [LabelText("破坏后隐藏对象")]
        public bool hideOnDestroy = true;
        
        [LabelText("破坏后销毁对象")]
        public bool destroyOnDestroy = false;
        
        [LabelText("破坏特效偏移")]
        public Vector3 effectOffset = Vector3.zero;
        
        [Header("音效")]
        [LabelText("破坏音效")]
        public AudioClip destroySound;
        
        public int RequiredDestructionPower => requiredDestructionPower;
        public DestructionEffectType EffectType => effectType;
        
        private bool _isDestroyed = false;
        
        /// <summary>
        /// 尝试破坏这个对象
        /// </summary>
        public bool TryDestroy(int destructionPower)
        {
            if (_isDestroyed) return false;
            
            // 检查破坏力是否足够
            if (destructionPower < requiredDestructionPower)
            {
                Debug.Log($"破坏力不足！需要 {requiredDestructionPower}，当前 {destructionPower}");
                return false;
            }
            
            // 标记为已破坏
            _isDestroyed = true;
            
            // 播放破坏效果
            PlayDestroyEffects();
            
            // 处理对象状态
            if (hideOnDestroy)
            {
                gameObject.SetActive(false);
            }
            
            if (destroyOnDestroy)
            {
                Destroy(gameObject);
            }
            
            Debug.Log($"已破坏GameObject：{gameObject.name}");
            return true;
        }
        
        /// <summary>
        /// 播放破坏效果
        /// </summary>
        private void PlayDestroyEffects()
        {
            Vector3 effectPosition = transform.position + effectOffset;
            
            // 播放音效
            if (destroySound != null)
            {
                // 这里可以使用你的音效系统
                // AudioManager.Instance.PlaySound(destroySound);
            }
            
            // 特效在PlayerAttack中统一播放
        }
        
        #region 调试方法
        
        [Button("测试破坏")]
        private void TestDestroy()
        {
            TryDestroy(requiredDestructionPower);
        }
        
        [ShowInInspector]
        [LabelText("破坏状态")]
        private string DestructionStatus => _isDestroyed ? "已破坏" : "完好";
        
        #endregion
    }
}