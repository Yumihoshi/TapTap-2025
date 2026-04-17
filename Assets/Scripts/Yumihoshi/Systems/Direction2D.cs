// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/16
// @version: 1.0
// @description: 2D方向枚举（用于房间连接）
// *****************************************************************************

using System;

namespace Yumihoshi.Systems
{
    /// <summary>
    /// 2D方向枚举（用于房间连接点）
    /// </summary>
    [Flags]
    public enum Direction2D
    {
        None = 0,
        Up = 1 << 0, // 上
        Down = 1 << 1, // 下
        Left = 1 << 2, // 左
        Right = 1 << 3 // 右
    }
}
