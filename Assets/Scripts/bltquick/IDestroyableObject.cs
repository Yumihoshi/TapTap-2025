using UnityEngine;

namespace Yumihoshi.Player
{
    /// <summary>
    /// 可破坏GameObject接口
    /// </summary>
    public interface IDestroyableObject
    {
        /// <summary>
        /// 尝试破坏这个对象
        /// </summary>
        /// <param name="destructionPower">破坏力</param>
        /// <returns>是否成功破坏</returns>
        bool TryDestroy(int destructionPower);
        
        /// <summary>
        /// 需要的破坏力
        /// </summary>
        int RequiredDestructionPower { get; }
        
        /// <summary>
        /// 破坏时的特效类型
        /// </summary>
        DestructionEffectType EffectType { get; }
    }

    /// <summary>
    /// 破坏特效类型
    /// </summary>
    public enum DestructionEffectType
    {
        Orange,  // 对应破坏力1
        Green,   // 对应破坏力2  
        Metal,   // 对应破坏力3
        Cant,
    }
}