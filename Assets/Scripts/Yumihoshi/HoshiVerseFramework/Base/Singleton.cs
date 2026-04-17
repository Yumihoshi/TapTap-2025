// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/12
// @version: 1.0
// @description: HoshiVerseFramework单例基类
// *****************************************************************************

using UnityEngine;

namespace Yumihoshi.HoshiVerseFramework.Base
{
    /// <summary>
    /// MonoBehaviour单例基类
    /// </summary>
    /// <typeparam name="T">继承此类的具体类型</typeparam>
    public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
    {
        #region 私有字段

        private static T _instance;
        private static readonly object _lock = new();

        #endregion

        #region 属性

        /// <summary>
        /// 单例实例
        /// </summary>
        public static T Instance
        {
            get
            {
                if (_instance == null)
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = FindObjectOfType<T>();

                            if (_instance == null)
                            {
                                GameObject singletonObj =
                                    new GameObject(typeof(T).Name);
                                _instance = singletonObj.AddComponent<T>();
                                DontDestroyOnLoad(singletonObj);
                                Debug.Log(
                                    $"[Singleton] 创建了新的单例实例: {typeof(T).Name}");
                            }
                            else
                            {
                                Debug.Log(
                                    $"[Singleton] 找到了现有的单例实例: {typeof(T).Name}");
                            }
                        }
                    }

                return _instance;
            }
        }

        /// <summary>
        /// 单例是否已初始化
        /// </summary>
        public static bool IsInitialized => _instance != null;

        #endregion

        #region Unity生命周期

        protected virtual void Awake()
        {
            if (_instance == null)
            {
                _instance = (T)this;
                // DontDestroyOnLoad(gameObject);
                OnSingletonAwake();
            }
            else if (_instance != this)
            {
                Debug.LogWarning($"[Singleton] 发现重复的单例实例，销毁: {typeof(T).Name}");
                Destroy(gameObject);
            }
        }

        protected virtual void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                OnSingletonDestroy();
            }
        }

        #endregion

        #region 虚方法

        /// <summary>
        /// 单例Awake时调用，可在子类中重写
        /// </summary>
        protected virtual void OnSingletonAwake()
        {
        }

        /// <summary>
        /// 单例销毁时调用，可在子类中重写
        /// </summary>
        protected virtual void OnSingletonDestroy()
        {
        }

        #endregion
    }
}
