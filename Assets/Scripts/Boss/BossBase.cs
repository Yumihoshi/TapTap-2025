using UnityEngine;
using System.Collections;
using Yumihoshi.Player;

public abstract class BossBase : MonoBehaviour, IDamageable
{
    // 该脚本功能包含Boss的基础属性和行为管理，包括战斗开始、暂停、继续和结束，血量管理，相机控制等功能。
    [Header("Boss基本属性")]
    public string bossName = "Boss";
    public int maxHealth = 100;
    public int damage = 20;
    public Color bossColor = Color.white;
    public Collider2D roomCollider;
    public bool CanDrop = true;
    
    [Header("战斗设置")]
    public bool startBattleOnAwake = false;
    public float cameraTransitionDuration = 1.5f;

    protected int currentHealth;
    protected SpriteRenderer spriteRenderer;
    protected Camera mainCamera;
    protected Transform player;
    protected Vector3 originalCameraPosition;
    
    // 战斗状态
    protected bool isInCombat = false;
    protected bool isPaused = false;
    public bool isDead = false;

    // 存储初始状态用于重置
    protected Vector3 initialPosition;
    protected Quaternion initialRotation;
    protected Vector3 initialScale;
    protected bool wasActive;

    // 事件委托
    public System.Action OnBattleStart;
    public System.Action OnBattleEnd;
    public System.Action OnBossDeath;
    
    [Header("碎片掉落设置")]
    public GameObject fragmentPrefab; // 碎片预制体
    public Vector2 dropOffset = new Vector2(0f, 1f); // 掉落位置偏移

    protected virtual void Awake()
    {
        // 保存初始状态用于重置
        initialPosition = transform.position;
        initialRotation = transform.rotation;
        initialScale = transform.localScale;
        wasActive = gameObject.activeSelf;

        currentHealth = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            spriteRenderer.color = bossColor;

        mainCamera = Camera.main;
        player = GameObject.FindGameObjectWithTag("Player")?.transform;

        if (startBattleOnAwake)
        {
            StartBattle();
        }
    }

    protected virtual void Update()
    {
        // 基础更新逻辑
        if (isInCombat && !isPaused && !isDead)
        {
            UpdateCombatBehavior();
        }
    }

    /// <summary>
    /// 重置Boss到初始状态
    /// </summary>
    /// <param name="immediate">是否立即重置，false则延迟一帧重置</param>
    public virtual void ResetBoss(bool immediate = true)// 重置Boss到初始状态
    {
        if (immediate)
        {
            PerformReset();
        }
        else
        {
            StartCoroutine(ResetBossNextFrame());
        }
    }

    /// <summary>
    /// 在下一帧执行重置（避免在同一帧内处理多个对象时的冲突）
    /// </summary>
    protected virtual IEnumerator ResetBossNextFrame()
    {
        yield return null;
        PerformReset();
    }

    /// <summary>
    /// 执行实际的重置操作
    /// </summary>
    protected virtual void PerformReset()
    {
        // 停止所有协程
        StopAllCoroutines();

        // 重置状态
        isInCombat = false;
        isPaused = false;
        isDead = false;

        // 重置血量
        currentHealth = maxHealth;

        // 重置位置、旋转和缩放
        transform.position = initialPosition;
        transform.rotation = initialRotation;
        transform.localScale = initialScale;

        // 重新激活对象（如果之前是激活状态）
        if (!gameObject.activeSelf && wasActive)
        {
            gameObject.SetActive(true);
        }

        // 重置外观
        if (spriteRenderer != null)
        {
            spriteRenderer.color = bossColor;
            spriteRenderer.enabled = true;
        }

        // 重置碰撞器
        Collider2D collider = GetComponent<Collider2D>();
        if (collider != null)
        {
            collider.enabled = true;
        }

        // 移除血条UI
        if (BossHealthBarManager.Instance != null)
        {
            BossHealthBarManager.Instance.RemoveHealthBarFromBoss(this);
        }

        // 归还相机控制权给玩家
        if (mainCamera != null && player != null)
        {
            mainCamera.transform.position = new Vector3(
                player.position.x, 
                player.position.y, 
                mainCamera.transform.position.z
            );
        }

        // 调用重置行为（供派生类重写）
        OnBossReset();

        Debug.Log($"Boss {bossName} 已重置到初始状态");
    }

    // 开始战斗
    public virtual void StartBattle()
    {
        if (isInCombat || isDead) return;

        isInCombat = true;
        isPaused = false;
        
        // 通过血条管理器创建血条
        if (BossHealthBarManager.Instance != null)
        {
            BossHealthBarManager.Instance.CreateHealthBarForBoss(this, bossName, maxHealth);
        }

        OnBattleStart?.Invoke();
        
        // 开始Boss特定战斗行为
        StartCombatBehavior();
    }

    // 吸引相机到Boss位置（用于对话）
    public virtual void AttractCamera()
    {
        if (mainCamera == null) return;

        originalCameraPosition = mainCamera.transform.position;
        StartCoroutine(MoveCameraToBoss());
    }

    // 停止吸引相机（归还给玩家）
    public virtual void ReleaseCamera()
    {
        if (mainCamera == null) return;

        StartCoroutine(MoveCameraToPlayer());
    }

    protected virtual IEnumerator MoveCameraToBoss()
    {
        Vector3 startPos = mainCamera.transform.position;
        Vector3 targetPos = transform.position;
        targetPos.z = startPos.z; // 保持z轴不变

        float elapsedTime = 0f;

        while (elapsedTime < cameraTransitionDuration)
        {
            mainCamera.transform.position = Vector3.Lerp(startPos, targetPos, elapsedTime / cameraTransitionDuration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        mainCamera.transform.position = targetPos;
    }

    protected virtual IEnumerator MoveCameraToPlayer()
    {
        if (player == null) yield break;

        Vector3 startPos = mainCamera.transform.position;
        Vector3 targetPos = player.position;
        targetPos.z = startPos.z;

        float elapsedTime = 0f;

        while (elapsedTime < cameraTransitionDuration)
        {
            mainCamera.transform.position = Vector3.Lerp(startPos, targetPos, elapsedTime / cameraTransitionDuration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        mainCamera.transform.position = targetPos;
    }

    // 暂停战斗（Boss不动）
    public virtual void PauseBattle()
    {
        isPaused = true;
        OnBattlePaused();
    }

    // 继续战斗（Boss恢复行动）
    public virtual void ResumeBattle()
    {
        if (!isInCombat || isDead) return;

        isPaused = false;
        OnBattleResumed();
    }

    // 停止战斗（完全结束）
    public virtual void StopBattle()
    {
        isInCombat = false;
        isPaused = false;
        
        // 通过血条管理器移除血条
        if (BossHealthBarManager.Instance != null)
        {
            BossHealthBarManager.Instance.RemoveHealthBarFromBoss(this);
        }

        OnBattleEnd?.Invoke();
        StopCombatBehavior();
    }

    // 碰撞检测
    protected virtual void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            OnPlayerCollision(collision.gameObject);
        }
    }

    public virtual void TakeDamage(int amount)
    {
        if (isDead || !isInCombat) return;

        currentHealth -= amount;
        currentHealth = Mathf.Max(0, currentHealth);

        // 通过血条管理器更新血条
        if (BossHealthBarManager.Instance != null)
        {
            BossHealthBarManager.Instance.UpdateHealthBarForBoss(this, currentHealth);
        }

        OnDamageTaken(amount);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // 在Die方法中调用碎片掉落
    protected virtual void Die()
    {
        isDead = true;
        isInCombat = false;

        // 通过血条管理器移除血条
        if (BossHealthBarManager.Instance != null)
        {
            BossHealthBarManager.Instance.RemoveHealthBarFromBoss(this);
        }

        OnBossDeath?.Invoke();
        OnDeath();

        // 掉落单个碎片
        if(CanDrop)
        DropFragment();

        // 可选：延迟销毁
        Destroy(gameObject, 0.5f);
    }
    
    /// <summary>
    /// 掉落单个碎片
    /// </summary>
    protected virtual void DropFragment()
    {
        if (fragmentPrefab == null)
        {
            Debug.LogWarning("未设置碎片预制体，无法掉落碎片");
            return;
        }

        // 计算掉落位置（Boss位置 + 偏移）
        Vector3 dropPosition = transform.position + new Vector3(dropOffset.x, dropOffset.y, 0f);
    
        // 生成碎片
        GameObject fragment = Instantiate(fragmentPrefab, dropPosition, Quaternion.identity);
    
        // 可选：添加一些物理效果
        Rigidbody2D rb = fragment.GetComponent<Rigidbody2D>();

        Debug.Log($"Boss {bossName} 掉落了一个碎片");
    }

    // 以下方法供派生类重写
    protected virtual void StartCombatBehavior() { }// 开始Boss特定战斗行为
    protected virtual void StopCombatBehavior() { }// 停止Boss特定战斗行为
    protected virtual void UpdateCombatBehavior() { }// 更新Boss特定战斗行为
    protected virtual void OnBattlePaused() { }// 战斗暂停时调用
    protected virtual void OnBattleResumed() { }// 战斗恢复时调用
    protected virtual void OnDamageTaken(int amount) { }// 受到伤害时调用
    protected virtual void OnDeath() { }// 死亡时调用
    protected virtual void OnPlayerCollision(GameObject player) { }// 与玩家碰撞时调用
    protected virtual void OnBossReset() { }// Boss重置时调用（供派生类添加特定重置逻辑）

    // 属性访问器
    public bool IsInCombat => isInCombat;// 是否处于战斗状态
    public bool IsPaused => isPaused;// 是否处于暂停状态
    public bool IsDead => isDead;// 是否已死亡
    public int CurrentHealth => currentHealth;// 当前血量
    public float HealthPercentage => (float)currentHealth / maxHealth;// 血量百分比
    public string BossName => bossName;// Boss名称
    
    public void TakeDamage(float damage)
    {
        TakeDamage(Mathf.RoundToInt(damage));
    }
}