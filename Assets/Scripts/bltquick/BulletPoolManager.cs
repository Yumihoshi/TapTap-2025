using System.Collections.Generic;
using UnityEngine;

public class BulletPoolManager : MonoBehaviour
{
    public static BulletPoolManager Instance { get; private set; }
    
    [Header("弹幕预制体")]
    public GameObject bedrockBulletPrefab;
    public GameObject spearBulletPrefab;
    public GameObject orangeBulletPrefab;
    public GameObject greenBulletPrefab;
    public GameObject grayBulletPrefab;
    
    [Header("池子大小")]
    public int initialPoolSize = 20;
    
    // 对象池字典
    private Dictionary<BulletType, Queue<BulletBase>> bulletPools;
    private Dictionary<BulletType, GameObject> bulletPrefabs;
    
    public enum BulletType
    {
        Bedrock,
        Spear,
        Orange,
        Green,
        Gray
    }
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializePools();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void InitializePools()
    {
        bulletPools = new Dictionary<BulletType, Queue<BulletBase>>();
        bulletPrefabs = new Dictionary<BulletType, GameObject>();
    
        // 初始化预制体映射
        bulletPrefabs[BulletType.Bedrock] = bedrockBulletPrefab;
        bulletPrefabs[BulletType.Spear] = spearBulletPrefab;
        bulletPrefabs[BulletType.Orange] = orangeBulletPrefab;
        bulletPrefabs[BulletType.Green] = greenBulletPrefab;
        bulletPrefabs[BulletType.Gray] = grayBulletPrefab;
    
        // 检查所有预制体是否已赋值
        foreach (BulletType type in System.Enum.GetValues(typeof(BulletType)))
        {
            if (bulletPrefabs[type] == null)
            {
                Debug.LogError($"BulletPrefab for {type} is not assigned in the BulletPoolManager!");
            }
            else
            {
                CreatePool(type);
            }
        }
    }
    
    private void CreatePool(BulletType bulletType)
    {
        if (!bulletPrefabs.ContainsKey(bulletType) || bulletPrefabs[bulletType] == null)
        {
            Debug.LogError($"未设置 {bulletType} 类型的弹幕预制体！");
            return;
        }
        
        var pool = new Queue<BulletBase>();
        
        for (int i = 0; i < initialPoolSize; i++)
        {
            var bullet = CreateNewBullet(bulletType);
            pool.Enqueue(bullet);
        }
        
        bulletPools[bulletType] = pool;
    }
    
    private BulletBase CreateNewBullet(BulletType bulletType)
    {
        if (!bulletPrefabs.ContainsKey(bulletType) || bulletPrefabs[bulletType] == null)
        {
            Debug.LogError($"[BulletPoolManager] Bullet prefab for {bulletType} is null.");
            return null;
        }

        GameObject bulletObj = Instantiate(bulletPrefabs[bulletType]);
        Debug.Log($"[BulletPoolManager] Instantiate {bulletType} at {bulletObj.transform.position}"); // ★加这行！

        bulletObj.transform.SetParent(transform);
        bulletObj.SetActive(false);

        var bullet = GetBulletComponent(bulletType, bulletObj);
        if (bullet == null)
        {
            Debug.LogError($"[BulletPoolManager] {bulletType} prefab未挂脚本，或脚本类型不对！");
        }
        return bullet;
    }
    
    private BulletBase GetBulletComponent(BulletType bulletType, GameObject bulletObj)
    {
        return bulletType switch
        {
            BulletType.Bedrock => bulletObj.GetComponent<BedrockBullet>(),
            BulletType.Spear => bulletObj.GetComponent<SpearBullet>(),
            BulletType.Orange => bulletObj.GetComponent<OrangeBullet>(),
            BulletType.Green => bulletObj.GetComponent<GreenBullet>(),
            BulletType.Gray => bulletObj.GetComponent<GrayBullet>(),
            _ => bulletObj.GetComponent<BulletBase>()
        };
    }
    
    #region 获取弹幕方法
    
    public BulletBase GetBullet(BulletType bulletType, Vector3 spawnPosition, Vector3 direction)
    {
        if (!bulletPools.ContainsKey(bulletType) || bulletPools[bulletType].Count == 0)
        {
            // 如果池子为空，创建新的弹幕
            var newBullet = CreateNewBullet(bulletType);
            Debug.Log("11111WOCHAUNGJIANLEYIGEZIDAN并准备初始化");
            newBullet.Initialize(spawnPosition, direction);
            return newBullet;
        }
        
        var bullet = bulletPools[bulletType].Dequeue();
        bullet.Initialize(spawnPosition, direction);
        return bullet;
    }
    
    public BedrockBullet GetBedrockBullet(Vector3 spawnPosition, Vector3 direction)
    {
        return (BedrockBullet)GetBullet(BulletType.Bedrock, spawnPosition, direction);
    }
    
    public SpearBullet GetSpearBullet(Vector3 spawnPosition, Vector3 direction)
    {
        return (SpearBullet)GetBullet(BulletType.Spear, spawnPosition, direction);
    }
    
    public OrangeBullet GetOrangeBullet(Vector3 spawnPosition, Vector3 direction)
    {
        return (OrangeBullet)GetBullet(BulletType.Orange, spawnPosition, direction);
    }
    
    public GreenBullet GetGreenBullet(Vector3 spawnPosition, Vector3 direction)
    {
        return (GreenBullet)GetBullet(BulletType.Green, spawnPosition, direction);
    }
    
    public GrayBullet GetGrayBullet(Vector3 spawnPosition, Vector3 direction)
    {
        return (GrayBullet)GetBullet(BulletType.Gray, spawnPosition, direction);
    }
    
    #endregion
    
    #region 回收弹幕方法
    
    public void ReturnBullet(BulletType bulletType, BulletBase bullet)
    {
        if (bullet == null) return;
        
        bullet.gameObject.SetActive(false);
        
        if (bulletPools.ContainsKey(bulletType))
        {
            bulletPools[bulletType].Enqueue(bullet);
        }
    }
    
    public void ReturnBedrockBullet(BedrockBullet bullet)
    {
        ReturnBullet(BulletType.Bedrock, bullet);
    }
    
    public void ReturnSpearBullet(SpearBullet bullet)
    {
        ReturnBullet(BulletType.Spear, bullet);
    }
    
    public void ReturnOrangeBullet(OrangeBullet bullet)
    {
        ReturnBullet(BulletType.Orange, bullet);
    }
    
    public void ReturnGreenBullet(GreenBullet bullet)
    {
        ReturnBullet(BulletType.Green, bullet);
    }
    
    public void ReturnGrayBullet(GrayBullet bullet)
    {
        ReturnBullet(BulletType.Gray, bullet);
    }
    
    #endregion
    
    // 清空所有对象池（用于场景切换时）
    public void ClearAllPools()
    {
        foreach (var pool in bulletPools.Values)
        {
            while (pool.Count > 0)
            {
                var bullet = pool.Dequeue();
                if (bullet != null)
                    Destroy(bullet.gameObject);
            }
        }
        bulletPools.Clear();
        
        // 重新初始化池子
        InitializePools();
    }
}