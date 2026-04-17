using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Yumihoshi.Player;

public class BlueBoss : BossBase
{
    [Header("阶段切换")]
    public float phase2Threshold = 0.5f; // 半血阈值

    [Header("Phase 2 召唤设置")]
    public GameObject greenBossPrefab;   // 绿色Boss预设（小怪版）
    public GameObject orangeBossPrefab;  // 橙色Boss预设（小怪版）

    [Header("移动边界")]
    public Vector2 moveBounds = new Vector2(5f, 3f);
    public BoxCollider2D movementBounds;

    private enum Phase
    {
        Phase1,
        Phase2,
        Phase3
    }

    private Phase currentPhase = Phase.Phase1;
    private bool hasEnteredPhase2 = false;

    // 引用两个召唤出的Boss实例
    private BossBase summonedGreenBoss;
    private BossBase summonedOrangeBoss;

    // 橙色Boss行为相关
    private OrangeBoss.BossState orangeState = OrangeBoss.BossState.Follow;
    private float orangeTimer = 0f;
    private bool isSmashing = false;
    private bool isShooting = false;

    // 绿色Boss行为相关
    private GreenBoss.BossState greenState = GreenBoss.BossState.Follow;
    private float greenTimer = 0f;
    private bool isAttacking = false;
    private bool isResting = false;
    private Vector3 initialPos;

    // 边界
    private float leftBound, rightBound, topBound, bottomBound;
    private float combatHeight;

    protected override void Awake()
    {
        base.Awake();
        initialPos = transform.position;
        combatHeight = initialPos.y;
        InitBounds();
    }

    protected override void StartCombatBehavior()
    {
        currentPhase = Phase.Phase1;
        orangeState = OrangeBoss.BossState.Follow;
        orangeTimer = 0f;
        Debug.Log("BlueBoss 开始战斗，进入 Phase 1");
    }

    protected override void UpdateCombatBehavior()
    {
        if (IsDead || player == null) return;

        switch (currentPhase)
        {
            case Phase.Phase1:
                UpdatePhase1Behavior();
                break;
            case Phase.Phase2:
                // 不做任何事情，等待召唤Boss死亡
                break;
            case Phase.Phase3:
                UpdatePhase3Behavior();
                break;
        }
    }

    #region Phase 1 Logic (Orange Boss Style)

    private void UpdatePhase1Behavior()
    {
        if (orangeState == OrangeBoss.BossState.Follow)
        {
            FollowAbovePlayer();
            orangeTimer += Time.deltaTime;
            if (orangeTimer >= 5f)
            {
                orangeTimer = 0f;
                orangeState = (Random.value < 0.5f) ? OrangeBoss.BossState.SmashAttack : OrangeBoss.BossState.BulletAttack;
            }
        }
        else if (orangeState == OrangeBoss.BossState.SmashAttack)
        {
            if (!isSmashing)
                StartCoroutine(SmashAttackRoutine());
        }
        else if (orangeState == OrangeBoss.BossState.BulletAttack)
        {
            if (!isShooting)
                StartCoroutine(BulletAttackRoutine());
        }
    }

    private void FollowAbovePlayer()
    {
        float floatX = Mathf.Sin(Time.time * 2f) * 2f;
        Vector3 target = new Vector3(player.position.x + floatX, player.position.y + 4.5f, transform.position.z);
        transform.position = Vector3.MoveTowards(transform.position, GetBoundedPosition(target), 3f * Time.deltaTime);
    }

    private IEnumerator SmashAttackRoutine()
    {
        isSmashing = true;
        Vector3 start = transform.position;
        Vector3 smashStart = GetBoundedPosition(new Vector3(player.position.x, transform.position.y, transform.position.z));
        float horizDist = Mathf.Abs(start.x - smashStart.x);
        float horizDuration = horizDist / Mathf.Max(0.01f, 3f);
        float timer = 0f;
        while (timer < horizDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / horizDuration);
            float nextX = Mathf.Lerp(start.x, smashStart.x, t);
            transform.position = new Vector3(nextX, start.y, start.z);
            yield return null;
        }

        yield return MoveToY(combatHeight + 4f, 10f);
        yield return MoveToY(bottomBound, 15f);
        yield return MoveToY((topBound + bottomBound) * 0.5f, 10f);

        isSmashing = false;
        orangeState = OrangeBoss.BossState.Follow;
    }

    private IEnumerator MoveToY(float targetY, float speed)
    {
        float startY = transform.position.y;
        float endY = Mathf.Clamp(targetY, bottomBound, topBound);
        float dist = Mathf.Abs(startY - endY);
        float duration = dist / Mathf.Max(0.01f, speed);
        float timer = 0f;
        Vector3 pos = transform.position;
        while (timer < duration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / duration);
            float nextY = Mathf.Lerp(startY, endY, t);
            transform.position = new Vector3(pos.x, nextY, pos.z);
            yield return null;
        }
        transform.position = new Vector3(pos.x, endY, pos.z);
    }

    private IEnumerator BulletAttackRoutine()
    {
        isShooting = true;
        for (int w = 0; w < 3; w++)
        {
            ShootBulletWave();
            yield return new WaitForSeconds(0.5f * 8);
        }
        isShooting = false;
        orangeState = OrangeBoss.BossState.Follow;
    }

    private void ShootBulletWave()
    {
        for (int i = 0; i < 8; i++)
        {
            float angle = (360f / 8) * i;
            Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            BulletPoolManager.Instance.GetOrangeBullet(transform.position, direction);
        }
    }

    #endregion

    #region Phase Transition Logic

    // 闪烁状态标志
    private bool isFlashing = false;
    private Coroutine flashCoroutine;

    public override void TakeDamage(int amount)
    {
        if (IsDead || !IsInCombat) return;
        
        // 如果正在闪烁，先停止之前的协程
        if (isFlashing && flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        
        flashCoroutine = StartCoroutine(Flash());
        base.TakeDamage(amount);

        if (!hasEnteredPhase2 && HealthPercentage <= phase2Threshold)
        {
            EnterPhase2();
        }
    }

    private IEnumerator Flash()
    {
        if (spriteRenderer == null) yield break;
        
        isFlashing = true;
        Color originalColor = bossColor; // 使用基类的bossColor
        
        // 闪烁效果：闪烁一次红色
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.2f);
        spriteRenderer.color = originalColor;
        
        isFlashing = false;
    }

    private void EnterPhase2()
    {
        hasEnteredPhase2 = true;
        currentPhase = Phase.Phase2;

        // 使用协程来处理隐藏和召唤，避免SetActive(false)导致的问题
        StartCoroutine(Phase2Coroutine());
    }

  private IEnumerator Phase2Coroutine()
{
    // 先隐藏视觉效果
    if (spriteRenderer != null)
        spriteRenderer.enabled = false;
    
    Collider2D collider = GetComponent<Collider2D>();
    if (collider != null)
        collider.enabled = false;

    // 等一帧确保隐藏完成
    yield return null;

    // 召唤两个Boss
    Vector3 spawnPos = transform.position;

    GameObject greenGO = Instantiate(greenBossPrefab, spawnPos, Quaternion.identity);
    GameObject orangeGO = Instantiate(orangeBossPrefab, spawnPos, Quaternion.identity);

    summonedGreenBoss = greenGO.GetComponent<BossBase>();
    summonedOrangeBoss = orangeGO.GetComponent<BossBase>();

    // 设置不掉落碎片并配置边界
    if (summonedGreenBoss != null)
    {
        summonedGreenBoss.CanDrop = false;
        var greenBoss = summonedGreenBoss as GreenBoss;
        if (greenBoss != null)
        {
            // 重置Boss状态确保血量正确
            greenBoss.ResetBoss(true);
            
            // 设置相同的移动边界
            greenBoss.movementBounds = this.movementBounds;
            greenBoss.moveBounds = this.moveBounds;
            // 重新初始化边界
            greenBoss.InitBounds();
            
            // 确保战斗状态正确
            greenBoss.isDead = false;
        }
    }
    
    if (summonedOrangeBoss != null)
    {
        summonedOrangeBoss.CanDrop = false;
        var orangeBoss = summonedOrangeBoss as OrangeBoss;
        if (orangeBoss != null)
        {
            // 重置Boss状态确保血量正确
            orangeBoss.ResetBoss(true);
            
            // 设置相同的移动边界
            orangeBoss.movementBounds = this.movementBounds;
            orangeBoss.moveBounds = this.moveBounds;
            // 重新初始化边界
            orangeBoss.InitBounds();
            
            // 确保战斗状态正确
            orangeBoss.isDead = false;
        }
    }

    // 开始战斗
    if (summonedGreenBoss != null) 
    {
        summonedGreenBoss.StartBattle();
        Debug.Log($"召唤绿色Boss，初始血量: {summonedGreenBoss.CurrentHealth}/{summonedGreenBoss.maxHealth}");
    }
    
    if (summonedOrangeBoss != null) 
    {
        summonedOrangeBoss.StartBattle();
        Debug.Log($"召唤橙色Boss，初始血量: {summonedOrangeBoss.CurrentHealth}/{summonedOrangeBoss.maxHealth}");
    }

    // 等待两个Boss都死亡
    while ((summonedGreenBoss != null && !summonedGreenBoss.IsDead) ||
           (summonedOrangeBoss != null && !summonedOrangeBoss.IsDead))
    {
        yield return null;
    }

    // 恢复自己并进入Phase3
    yield return new WaitForSeconds(1f);
    
    // 恢复显示
    if (spriteRenderer != null)
        spriteRenderer.enabled = true;
    
    if (collider != null)
        collider.enabled = true;

    currentPhase = Phase.Phase3;
    greenState = GreenBoss.BossState.Follow;
    Debug.Log("BlueBoss 恢复，进入 Phase 3");
}


    #endregion

    #region Phase 3 Logic (Green Boss Style)

    private void UpdatePhase3Behavior()
    {
        if (greenState == GreenBoss.BossState.Follow)
        {
            FollowAbovePlayerGreen();
            greenTimer += Time.deltaTime;
            if (greenTimer >= 3f)
            {
                greenTimer = 0f;
                greenState = GreenBoss.BossState.BulletAttack;
            }
        }
        else if (greenState == GreenBoss.BossState.BulletAttack)
        {
            if (!isAttacking)
                StartCoroutine(BulletAttackRoutineGreen());
        }
        else if (greenState == GreenBoss.BossState.Rest)
        {
            if (!isResting)
                StartCoroutine(RestRoutineGreen());
        }
    }

    private void FollowAbovePlayerGreen()
    {
        float floatX = Mathf.Sin(Time.time * 2f) * 1.5f;
        Vector3 target = new Vector3(player.position.x + floatX, combatHeight, transform.position.z);
        target = GetBoundedPosition(target);
        transform.position = Vector3.MoveTowards(transform.position, target, 3f * Time.deltaTime);
        transform.position = GetBoundedPosition(transform.position);
    }

    private IEnumerator BulletAttackRoutineGreen()
    {
        isAttacking = true;
        yield return StartCoroutine(MoveToPosition(new Vector3(transform.position.x, combatHeight + 1f, transform.position.z), 1f));
        for (int wave = 0; wave < 4; wave++)
        {
            ShootRandomPattern();
            yield return new WaitForSeconds(1f);
        }
        isAttacking = false;
        greenState = GreenBoss.BossState.Rest;
    }

    private IEnumerator RestRoutineGreen()
    {
        isResting = true;
        Vector3 restPosition = new Vector3(transform.position.x, bottomBound, transform.position.z);
        yield return StartCoroutine(MoveToPosition(restPosition, 5f));
        yield return new WaitForSeconds(3f);
        Vector3 combatPosition = new Vector3(transform.position.x, combatHeight, transform.position.z);
        yield return StartCoroutine(MoveToPosition(combatPosition, 3f));
        isResting = false;
        greenState = GreenBoss.BossState.Follow;
        greenTimer = 0f;
    }

    private void ShootRandomPattern()
    {
        for (int i = 0; i < 12; i++)
        {
            float angle = (360f / 12) * i;
            Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            BulletPoolManager.Instance.GetGreenBullet(transform.position, direction);
        }
    }

    private IEnumerator MoveToPosition(Vector3 targetPosition, float speed)
    {
        Vector3 startPosition = transform.position;
        float distance = Vector3.Distance(startPosition, targetPosition);
        float duration = distance / Mathf.Max(0.01f, speed);
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / duration);
            Vector3 currentPos = Vector3.Lerp(startPosition, targetPosition, t);
            currentPos = GetBoundedPosition(currentPos);
            transform.position = currentPos;
            yield return null;
        }

        transform.position = GetBoundedPosition(targetPosition);
    }

    #endregion

    #region Bounds and Helper

    private void InitBounds()
    {
        if (movementBounds != null)
        {
            Bounds b = movementBounds.bounds;
            leftBound = b.min.x;
            rightBound = b.max.x;
            bottomBound = b.min.y;
            topBound = b.max.y;
        }
        else
        {
            leftBound = initialPos.x - moveBounds.x;
            rightBound = initialPos.x + moveBounds.x;
            bottomBound = initialPos.y - moveBounds.y;
            topBound = initialPos.y + moveBounds.y;
        }
        
        combatHeight = Mathf.Clamp(combatHeight, bottomBound, topBound);
    }

    private Vector3 GetBoundedPosition(Vector3 pos)
    {
        float bx = Mathf.Clamp(pos.x, leftBound, rightBound);
        float by = Mathf.Clamp(pos.y, bottomBound, topBound);
        return new Vector3(bx, by, pos.z);
    }

    #endregion
}
