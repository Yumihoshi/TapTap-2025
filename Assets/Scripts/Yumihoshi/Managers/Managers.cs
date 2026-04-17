// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/11 19:10
// @version: 1.0
// @description:
// *****************************************************************************

using Yumihoshi.HoshiVerseFramework.Base;

namespace Yumihoshi.Managers
{
    public class Managers : Singleton<Managers>
    {
        protected override void Awake()
        {
            base.Awake();
            DontDestroyOnLoad(gameObject);
        }
    }
}
