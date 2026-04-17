// CoinManager.cs
using UnityEngine;
using System;

namespace Yumihoshi.Managers
{
    public class CoinManager : MonoBehaviour
    {
        public static CoinManager Instance { get; private set; }
        
        [SerializeField] private int currentCoins = 0;
        
        public event Action<int> OnCoinsChanged;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        public void AddCoins(int amount)
        {
            currentCoins += amount;
            OnCoinsChanged?.Invoke(currentCoins);
            Debug.Log($"获得金币: +{amount}, 总计: {currentCoins}");
        }
        
        public int GetCurrentCoins()
        {
            return currentCoins;
        }
        
        public void SetCoins(int amount)
        {
            currentCoins = amount;
            OnCoinsChanged?.Invoke(currentCoins);
        }
        
        public bool SpendCoins(int amount)
        {
            if (currentCoins >= amount)
            {
                currentCoins -= amount;
                OnCoinsChanged?.Invoke(currentCoins);
                return true;
            }
            return false;
        }
    }
}