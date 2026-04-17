using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class BossHealthBarManager : MonoBehaviour
{
    public static BossHealthBarManager Instance { get; private set; }
    
    [Header("血条设置")]
    public Transform healthBarParent;
    public GameObject healthBarPrefab;
    public float healthBarSpacing = 10f;
    public float healthBarYOffset = -30f; // 新增，控制Y偏移，让血条整体更靠下

    private Dictionary<BossBase, BossHealthBar> activeBossHealthBars = new Dictionary<BossBase, BossHealthBar>();
    private List<BossHealthBar> availableHealthBars = new List<BossHealthBar>();
    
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
    
    public void CreateHealthBarForBoss(BossBase boss, string bossName, int maxHealth)
    {
        // 如果已经存在血条，先移除
        if (activeBossHealthBars.ContainsKey(boss))
        {
            RemoveHealthBarFromBoss(boss);
        }
        
        BossHealthBar healthBar = GetAvailableHealthBar();
        
        // 设置血条位置（从底部向上排列）
        int index = activeBossHealthBars.Count;
        RectTransform rectTransform = healthBar.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = new Vector2(0, healthBarYOffset + index * healthBarSpacing);
        }
        
        healthBar.Initialize(maxHealth, bossName);
        healthBar.gameObject.SetActive(true);
        healthBar.UpdateHealth(boss.CurrentHealth);
        
        activeBossHealthBars[boss] = healthBar;
    }
    
    public void UpdateHealthBarForBoss(BossBase boss, int currentHealth)
    {
        if (activeBossHealthBars.ContainsKey(boss))
        {
            activeBossHealthBars[boss].UpdateHealth(currentHealth);
        }
    }
    
    public void RemoveHealthBarFromBoss(BossBase boss)
    {
        if (activeBossHealthBars.ContainsKey(boss))
        {
            BossHealthBar healthBar = activeBossHealthBars[boss];
            healthBar.gameObject.SetActive(false);
            availableHealthBars.Add(healthBar);
            activeBossHealthBars.Remove(boss);
            
            // 重新排列剩余血条
            RearrangeHealthBars();
        }
    }
    
    private void RearrangeHealthBars()
    {
        int index = 0;
        foreach (var kvp in activeBossHealthBars)
        {
            RectTransform rectTransform = kvp.Value.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = new Vector2(0, healthBarYOffset + index * healthBarSpacing);
            }
            index++;
        }
    }
    
    private BossHealthBar GetAvailableHealthBar()
    {
        // 从可用血条池中获取
        if (availableHealthBars.Count > 0)
        {
            BossHealthBar healthBar = availableHealthBars[0];
            availableHealthBars.RemoveAt(0);
            return healthBar;
        }
        
        // 如果没有可用血条，创建新的
        GameObject healthBarObj = Instantiate(healthBarPrefab, healthBarParent);
        return healthBarObj.GetComponent<BossHealthBar>();
    }
    
    public bool HasActiveHealthBar(BossBase boss)
    {
        return activeBossHealthBars.ContainsKey(boss);
    }
}