using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Yumihoshi.Player;
using Boss;
using UnityEngine.Rendering.Universal.Internal;

public class GreenBoss : BossBase
{
    public enum BossState { Follow, BulletAttack, Rest, SlamAttack, PillarSummon, Vulnerable }

    [Header("AI参数")]
    public float moveSpeed = 3f;
    public Vector2 moveBounds = new Vector2(5f, 3f);
    public BoxCollider2D movementBounds;
    public float followAboveOffset = 4.5f;

    [Header("弹幕设置")]
    public float bulletInterval = 0.5f;
    public int wavesPerAttack = 4;
    public int bulletsPerWave = 12;

    [Header("休息设置")]
    public float restDuration = 3f;
    public float descendSpeed = 5f;
    public float ascendSpeed = 3f;

    [Header("弹幕类型权重")]
    [Range(0, 10)] public int circlePatternWeight = 8;
    [Range(0, 10)] public int spiralPatternWeight = 7;
    [Range(0, 10)] public int aimedPatternWeight = 6;
    [Range(0, 10)] public int randomSpreadWeight = 5;
    [Range(0, 10)] public int mixedPatternWeight = 4;

    [Header("冲撞攻击设置")]
    public float slamSpeed = 15f;
    public float slamPrepareHeight = 2f;
    public float slamPauseDuration = 0.8f;
    public int fallingBallCount = 15;
    public GameObject fallingBallPrefab;
    public float ballArcHeight = 3f;
    public float ballFallDuration = 1.5f;
    public UnityEngine.Tilemaps.TileBase obstacleTile;
    [Tooltip("目标Tilemap（推荐使用带DestroyableTilemap组件的Tilemap，这样生成的瓦片可以被破坏）")]
    public UnityEngine.Tilemaps.Tilemap targetTilemap;

    [Header("柱子召唤设置")]
    [Tooltip("柱子使用的瓦片（会生成像紫颂树一样的分叉结构）")]
    public UnityEngine.Tilemaps.TileBase pillarTile;
    [Tooltip("柱子的Tilemap（推荐使用带DestroyableTilemap组件的Tilemap）")]
    public UnityEngine.Tilemaps.Tilemap pillarTilemap;
    public int pillarCount = 4;
    public float pillarSpawnRadius = 6f;
    [Tooltip("柱子主干的高度")]
    public int pillarMainHeight = 8;
    [Tooltip("柱子底部的宽度（会形成粗壮的底座）")]
    public int pillarBaseWidth = 3;
    [Tooltip("分支的数量（每根柱子会随机生成分支）")]
    [Range(2, 6)] public int branchCount = 4;
    [Tooltip("分支的长度范围")]
    public Vector2Int branchLengthRange = new Vector2Int(2, 5);
    [Tooltip("每根柱子需要被破坏多少个瓦片才算摧毁")]
    public int tilesToDestroyPillar = 10;
    [Tooltip("每秒回血量（建议1-3之间）")]
    public float healPerSecond = 2f;
    public float vulnerableDuration = 5f;
    public Color invulnerableColor = new Color(0.5f, 1f, 0.5f, 1f);

    // 状态
    private BossState currentState;
    private float stateTimer = 0f;
    private Vector3 initialPos;
    private bool isAttacking = false;
    private bool isResting = false;
    private bool isSlaming = false;
    private bool isSummoningPillars = false;
    private bool isVulnerable = false;

    // 边界
    private float leftBound, rightBound, topBound, bottomBound;
    private float combatHeight;

    // 弹幕相关
    private int currentWave = 0;
    private float spiralAngle = 0f;

    // 弹幕类型列表
    private List<BulletPoolManager.BulletType> availableBulletTypes;

    // 攻击循环计数
    private int attackCycleCount = 0;

    // 柱子系统 - 追踪每根柱子的瓦片位置和剩余瓦片数
    private class PillarData
    {
        public List<Vector3Int> tilePositions = new List<Vector3Int>(); // 柱子的所有瓦片位置
        public int remainingTiles; // 剩余瓦片数量
        public Vector3 centerPosition; // 柱子中心位置（用于显示）
    }
    private List<PillarData> activePillars = new List<PillarData>();
    private bool isInvulnerable = false;
    private Color originalColor;

    [SerializeField] private GameObject Final;

    protected override void Awake()
    {
        base.Awake();
        initialPos = transform.position;
        combatHeight = initialPos.y;
        InitBounds();
        
        // 初始化可用的子弹类型
        availableBulletTypes = new List<BulletPoolManager.BulletType>
        {
            BulletPoolManager.BulletType.Orange,
            BulletPoolManager.BulletType.Green,
            BulletPoolManager.BulletType.Gray
        };
        
        if (player == null) 
            player = GameObject.FindGameObjectWithTag("Player")?.transform;

        // 保存原始颜色
        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }

    protected override void StartCombatBehavior()
    {
        currentState = BossState.Follow;
        stateTimer = 0f;
        isAttacking = false;
        isResting = false;
        Debug.Log("绿色Boss开始战斗行为");
    }

    protected override void UpdateCombatBehavior()
    {
        if (IsDead || player == null) 
            return;

        switch (currentState)
        {
            case BossState.Follow:
                FollowAbovePlayer();
                stateTimer += Time.deltaTime;
                if (stateTimer >= 3f) 
                {
                    stateTimer = 0f;
                    // 使用攻击循环来决定下一个状态
                    currentState = DecideNextAttack();
                    Debug.Log($"绿色Boss从Follow切换到{currentState}状态 (循环计数: {attackCycleCount})");
                }
                break;

            case BossState.BulletAttack:
                if (!isAttacking) 
                {
                    Debug.Log("绿色Boss开始弹幕攻击");
                    StartCoroutine(BulletAttackRoutine());
                }
                break;

            case BossState.SlamAttack:
                if (!isSlaming)
                {
                    Debug.Log("绿色Boss开始冲撞攻击");
                    StartCoroutine(SlamAttackRoutine());
                }
                break;

            case BossState.PillarSummon:
                if (!isSummoningPillars)
                {
                    Debug.Log("绿色Boss召唤柱子");
                    StartCoroutine(PillarSummonRoutine());
                }
                break;

            case BossState.Vulnerable:
                if (!isVulnerable)
                {
                    Debug.Log("绿色Boss进入虚弱状态");
                    StartCoroutine(VulnerableRoutine());
                }
                break;

            case BossState.Rest:
                if (!isResting)
                {
                    Debug.Log("绿色Boss开始休息");
                    StartCoroutine(RestRoutine());
                }
                break;
        }
    }

    // 决定下一个攻击模式，确保有节奏感
    private BossState DecideNextAttack()
    {
        attackCycleCount++;

        // 每3次攻击循环后，必定进入柱子召唤阶段
        if (attackCycleCount % 3 == 0)
        {
            return BossState.PillarSummon;
        }
        // 每2次攻击中有1次冲撞
        else if (attackCycleCount % 2 == 0)
        {
            return BossState.SlamAttack;
        }
        // 其他时候是弹幕攻击
        else
        {
            return BossState.BulletAttack;
        }
    }

    private void FollowAbovePlayer()
    {
        // 1. 计算目标位置
        float floatX = Mathf.Sin(Time.time * 2f) * 1.5f;
        Vector3 target = new Vector3(
            player.position.x + floatX, 
            combatHeight, 
            transform.position.z
        );
        
        // 2. 应用边界限制
        target = GetBoundedPosition(target);
        
        // 3. 移动并确保位置在边界内
        transform.position = Vector3.MoveTowards(
            transform.position, 
            target, 
            moveSpeed * Time.deltaTime
        );
        
        // 4. 额外保险：确保当前位置在边界内
        transform.position = GetBoundedPosition(transform.position);
    }

    private IEnumerator BulletAttackRoutine()
    {
        isAttacking = true;
        currentWave = 0;

        // 攻击期间稍微升高位置
        Vector3 attackPos = new Vector3(transform.position.x, combatHeight + 1f, transform.position.z);
        yield return StartCoroutine(MoveToPosition(attackPos, 1f));

        // 发射多波弹幕
        for (int wave = 0; wave < wavesPerAttack; wave++)
        {
            ShootRandomPattern();
            currentWave++;
            yield return new WaitForSeconds(bulletInterval * 2f);
        }

        isAttacking = false;
        currentState = BossState.Rest;
        Debug.Log("绿色Boss弹幕攻击结束，切换到Rest状态");
    }

    private IEnumerator RestRoutine()
    {
        isResting = true;

        // 1. 下降到碰撞体底部（关键修复）
        Vector3 restPosition = new Vector3(transform.position.x, bottomBound, transform.position.z);
        yield return StartCoroutine(MoveToPosition(restPosition, descendSpeed));

        // 2. 休息一段时间
        yield return new WaitForSeconds(restDuration);

        // 3. 重新升空
        Vector3 combatPosition = new Vector3(transform.position.x, combatHeight, transform.position.z);
        yield return StartCoroutine(MoveToPosition(combatPosition, ascendSpeed));

        isResting = false;
        currentState = BossState.Follow;
        stateTimer = 0f;
        Debug.Log("绿色Boss休息结束，回到Follow状态");
    }

    // 冲撞攻击协程
    private IEnumerator SlamAttackRoutine()
    {
        isSlaming = true;

        // 1. 移动到区域中心
        Vector3 centerPos = new Vector3((leftBound + rightBound) / 2f, transform.position.y, transform.position.z);
        yield return StartCoroutine(MoveToPosition(centerPos, moveSpeed));

        // 2. 向上准备动作
        Vector3 preparePos = new Vector3(centerPos.x, combatHeight + slamPrepareHeight, centerPos.z);
        yield return StartCoroutine(MoveToPosition(preparePos, moveSpeed * 0.5f));

        // 3. 短暂停顿
        yield return new WaitForSeconds(slamPauseDuration);

        // 4. 快速冲撞到地面
        Vector3 groundPos = new Vector3(centerPos.x, bottomBound, centerPos.z);
        yield return StartCoroutine(MoveToPosition(groundPos, slamSpeed));

        // 5. 生成下落的球（弧线轨迹）
        SpawnFallingBalls();

        // 6. 停顿一下
        yield return new WaitForSeconds(slamPauseDuration);

        // 7. 回到战斗高度
        Vector3 combatPos = new Vector3(centerPos.x, combatHeight, centerPos.z);
        yield return StartCoroutine(MoveToPosition(combatPos, ascendSpeed));

        isSlaming = false;
        currentState = BossState.Follow;
        stateTimer = 0f;
        Debug.Log("绿色Boss冲撞攻击结束，回到Follow状态");
    }

    // 生成下落的球
    private void SpawnFallingBalls()
    {
        if (fallingBallPrefab == null)
        {
            Debug.LogWarning("fallingBallPrefab未设置！");
            return;
        }

        for (int i = 0; i < fallingBallCount; i++)
        {
            // 随机生成位置（在Boss周围）
            float randomX = Random.Range(leftBound + 1f, rightBound - 1f);
            Vector3 startPos = new Vector3(randomX, transform.position.y + 1f, transform.position.z);

            // 实例化球
            GameObject ball = Instantiate(fallingBallPrefab, startPos, Quaternion.identity);
            
            // 启动球的下落协程
            StartCoroutine(FallingBallRoutine(ball, startPos, randomX));
        }

        Debug.Log($"生成了{fallingBallCount}个下落的球");
    }

    // 单个球的下落轨迹协程
    private IEnumerator FallingBallRoutine(GameObject ball, Vector3 startPos, float targetX)
    {
        float timer = 0f;
        Vector3 targetPos = new Vector3(targetX, bottomBound, startPos.z);

        while (timer < ballFallDuration)
        {
            timer += Time.deltaTime;
            float t = timer / ballFallDuration;

            // 计算抛物线轨迹
            float x = Mathf.Lerp(startPos.x, targetPos.x, t);
            float y = Mathf.Lerp(startPos.y, targetPos.y, t);
            
            // 添加弧线效果（抛物线）
            float arc = ballArcHeight * Mathf.Sin(t * Mathf.PI);
            y += arc;

            ball.transform.position = new Vector3(x, y, startPos.z);
            yield return null;
        }

        // 球落地后生成不规则的障碍物瓦片团
        if (targetTilemap != null && obstacleTile != null)
        {
            SpawnObstacleCluster(targetPos);
        }

        // 销毁球
        Destroy(ball);
    }

    // 生成不规则的障碍物瓦片团
    private void SpawnObstacleCluster(Vector3 centerWorldPos)
    {
        if (targetTilemap == null || obstacleTile == null)
            return;

        Vector3Int centerTilePos = targetTilemap.WorldToCell(centerWorldPos);

        // 定义不规则的形状模式（相对于中心的偏移）
        // 这些模式创建一个不规则的3-5个瓦片的团块
        List<Vector2Int> clusterPatterns = new List<Vector2Int>
        {
            // 随机选择一种形状模式
            new Vector2Int(0, 0),   // 中心
        };

        // 随机添加周围的瓦片，创建不规则形状（扩展到更远的位置）
        List<Vector2Int> possibleOffsets = new List<Vector2Int>
        {
            // 相邻的8个方向
            new Vector2Int(1, 0),   // 右
            new Vector2Int(-1, 0),  // 左
            new Vector2Int(0, 1),   // 上
            new Vector2Int(0, -1),  // 下
            new Vector2Int(1, 1),   // 右上
            new Vector2Int(-1, 1),  // 左上
            new Vector2Int(1, -1),  // 右下
            new Vector2Int(-1, -1), // 左下
            
            // 更远的位置（距离2格）
            new Vector2Int(2, 0),   // 右2
            new Vector2Int(-2, 0),  // 左2
            new Vector2Int(0, 2),   // 上2
            new Vector2Int(0, -2),  // 下2
            new Vector2Int(2, 1),   // 右上远
            new Vector2Int(-2, 1),  // 左上远
            new Vector2Int(2, -1),  // 右下远
            new Vector2Int(-2, -1), // 左下远
            new Vector2Int(1, 2),   // 上右远
            new Vector2Int(-1, 2),  // 上左远
            new Vector2Int(1, -2),  // 下右远
            new Vector2Int(-1, -2), // 下左远
            new Vector2Int(2, 2),   // 右上对角远
            new Vector2Int(-2, 2),  // 左上对角远
            new Vector2Int(2, -2),  // 右下对角远
            new Vector2Int(-2, -2), // 左下对角远
            
            // 更远的位置（距离3格）
            new Vector2Int(3, 0),   // 右3
            new Vector2Int(-3, 0),  // 左3
            new Vector2Int(0, 3),   // 上3
            new Vector2Int(0, -3),  // 下3
            new Vector2Int(3, 1),   // 右3上1
            new Vector2Int(-3, 1),  // 左3上1
            new Vector2Int(3, -1),  // 右3下1
            new Vector2Int(-3, -1), // 左3下1
            new Vector2Int(1, 3),   // 上3右1
            new Vector2Int(-1, 3),  // 上3左1
            new Vector2Int(1, -3),  // 下3右1
            new Vector2Int(-1, -3), // 下3左1
            new Vector2Int(2, 3),   // 上3右2
            new Vector2Int(-2, 3),  // 上3左2
            new Vector2Int(2, -3),  // 下3右2
            new Vector2Int(-2, -3), // 下3左2
            new Vector2Int(3, 2),   // 右3上2
            new Vector2Int(-3, 2),  // 左3上2
            new Vector2Int(3, -2),  // 右3下2
            new Vector2Int(-3, -2), // 左3下2
            
            // 最远的位置（距离4格）增加覆盖面积
            new Vector2Int(4, 0),   // 右4
            new Vector2Int(-4, 0),  // 左4
            new Vector2Int(0, 4),   // 上4
            new Vector2Int(0, -4),  // 下4
            new Vector2Int(4, 1),
            new Vector2Int(-4, 1),
            new Vector2Int(4, -1),
            new Vector2Int(-4, -1),
            new Vector2Int(1, 4),
            new Vector2Int(-1, 4),
            new Vector2Int(1, -4),
            new Vector2Int(-1, -4),
            new Vector2Int(3, 3),
            new Vector2Int(-3, 3),
            new Vector2Int(3, -3),
            new Vector2Int(-3, -3),
            new Vector2Int(4, 2),
            new Vector2Int(-4, 2),
            new Vector2Int(4, -2),
            new Vector2Int(-4, -2),
            new Vector2Int(2, 4),
            new Vector2Int(-2, 4),
            new Vector2Int(2, -4),
            new Vector2Int(-2, -4),
        };

        // 随机选择30-50个位置（超大型团块）
        int tileCount = Random.Range(30, 51);
        
        // 洗牌算法随机排序
        for (int i = 0; i < possibleOffsets.Count; i++)
        {
            Vector2Int temp = possibleOffsets[i];
            int randomIndex = Random.Range(i, possibleOffsets.Count);
            possibleOffsets[i] = possibleOffsets[randomIndex];
            possibleOffsets[randomIndex] = temp;
        }

        // 添加随机选择的偏移
        for (int i = 0; i < Mathf.Min(tileCount, possibleOffsets.Count); i++)
        {
            clusterPatterns.Add(possibleOffsets[i]);
        }

        // 生成瓦片团
        int tilesPlaced = 0;
        foreach (Vector2Int offset in clusterPatterns)
        {
            Vector3Int tilePos = centerTilePos + new Vector3Int(offset.x, offset.y, 0);
            
            // 检查该位置是否已经有瓦片，如果没有则放置
            if (targetTilemap.GetTile(tilePos) == null)
            {
                targetTilemap.SetTile(tilePos, obstacleTile);
                tilesPlaced++;
            }
        }

        Debug.Log($"在位置{centerTilePos}周围生成了{tilesPlaced}个不规则障碍物瓦片");
    }

    private void ShootRandomPattern()
    {
        if (BulletPoolManager.Instance == null) 
        {
            Debug.LogWarning("BulletPoolManager实例未找到！");
            return;
        }

        // 创建带权重的模式列表
        List<System.Action> weightedPatterns = new List<System.Action>();
        
        // 根据权重添加模式
        for (int i = 0; i < circlePatternWeight; i++) 
            weightedPatterns.Add(() => ShootCirclePattern());
        for (int i = 0; i < spiralPatternWeight; i++) 
            weightedPatterns.Add(() => ShootSpiralPattern());
        for (int i = 0; i < aimedPatternWeight; i++) 
            weightedPatterns.Add(() => ShootAimedPattern());
        for (int i = 0; i < randomSpreadWeight; i++) 
            weightedPatterns.Add(() => ShootRandomSpreadPattern());
        for (int i = 0; i < mixedPatternWeight; i++) 
            weightedPatterns.Add(() => ShootMixedPattern());

        if (weightedPatterns.Count == 0) 
            return;

        // 随机选择一个模式
        int randomIndex = Random.Range(0, weightedPatterns.Count);
        weightedPatterns[randomIndex]?.Invoke();
    }

    private BulletPoolManager.BulletType GetRandomBulletType()
    {
        if (availableBulletTypes.Count == 0) 
            return BulletPoolManager.BulletType.Green;
        
        return availableBulletTypes[Random.Range(0, availableBulletTypes.Count)];
    }

    private void ShootBullet(BulletPoolManager.BulletType bulletType, Vector3 position, Vector2 direction)
    {
        if (BulletPoolManager.Instance == null) 
            return;

        switch (bulletType)
        {
            case BulletPoolManager.BulletType.Orange:
                BulletPoolManager.Instance.GetOrangeBullet(position, direction);
                break;
            case BulletPoolManager.BulletType.Green:
                BulletPoolManager.Instance.GetGreenBullet(position, direction);
                break;
            case BulletPoolManager.BulletType.Gray:
                BulletPoolManager.Instance.GetGrayBullet(position, direction);
                break;
        }
    }

    private void ShootCirclePattern()
    {
        BulletPoolManager.BulletType bulletType = GetRandomBulletType();
        
        for (int i = 0; i < bulletsPerWave; i++)
        {
            float angle = (360f / bulletsPerWave) * i + (currentWave * 10f);
            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad), 
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );
            ShootBullet(bulletType, transform.position, direction);
        }
        
        Debug.Log($"绿色Boss使用{bulletType}子弹发射圆形弹幕");
    }

    private void ShootSpiralPattern()
    {
        BulletPoolManager.BulletType bulletType = GetRandomBulletType();
        
        spiralAngle += 20f;
        for (int i = 0; i < bulletsPerWave; i++)
        {
            float angle = spiralAngle + (360f / bulletsPerWave) * i;
            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad), 
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );
            ShootBullet(bulletType, transform.position, direction);
        }
        
        Debug.Log($"绿色Boss使用{bulletType}子弹发射螺旋弹幕");
    }

    private void ShootAimedPattern()
    {
        if (player == null) 
            return;

        BulletPoolManager.BulletType bulletType = GetRandomBulletType();
        
        for (int i = 0; i < bulletsPerWave; i++)
        {
            Vector2 direction = (player.position - transform.position).normalized;
            float spreadAngle = Random.Range(-30f, 30f);
            direction = Quaternion.Euler(0, 0, spreadAngle) * direction;
            
            ShootBullet(bulletType, transform.position, direction);
        }
        
        Debug.Log($"绿色Boss使用{bulletType}子弹发射瞄准弹幕");
    }

    private void ShootRandomSpreadPattern()
    {
        BulletPoolManager.BulletType bulletType = GetRandomBulletType();
        
        for (int i = 0; i < bulletsPerWave; i++)
        {
            float angle = Random.Range(0f, 360f);
            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad), 
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );
            ShootBullet(bulletType, transform.position, direction);
        }
        
        Debug.Log($"绿色Boss使用{bulletType}子弹发射随机散射弹幕");
    }

    private void ShootMixedPattern()
    {
        // 混合模式：每个子弹都随机类型
        for (int i = 0; i < bulletsPerWave; i++)
        {
            BulletPoolManager.BulletType bulletType = GetRandomBulletType();
            float angle = Random.Range(0f, 360f);
            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad), 
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );
            ShootBullet(bulletType, transform.position, direction);
        }
        
        Debug.Log("绿色Boss发射混合弹幕（每个子弹类型随机）");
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
            
            // 1. 计算中间位置
            Vector3 currentPos = Vector3.Lerp(startPosition, targetPosition, t);
            
            // 2. 严格检查边界
            currentPos = GetBoundedPosition(currentPos);
            
            transform.position = currentPos;
            yield return null;
        }

        // 3. 最终位置也检查边界
        transform.position = GetBoundedPosition(targetPosition);
    }

    public void InitBounds()
    {
        if (movementBounds != null)
        {
            Bounds b = movementBounds.bounds;
            leftBound = b.min.x; 
            rightBound = b.max.x;
            bottomBound = b.min.y; // 用于休息位置
            topBound = b.max.y;
            
            // 确保combatHeight在边界内
            combatHeight = Mathf.Clamp(combatHeight, bottomBound, topBound);
        }
        else
        {
            leftBound = initialPos.x - moveBounds.x;
            rightBound = initialPos.x + moveBounds.x;
            bottomBound = initialPos.y - moveBounds.y;
            topBound = initialPos.y + moveBounds.y;
        }
        
        // 调试：打印边界值
        Debug.Log($"Boss边界: Left={leftBound}, Right={rightBound}, Bottom={bottomBound}, Top={topBound}");
    }

    private Vector3 GetBoundedPosition(Vector3 pos)
    {
        float bx = Mathf.Clamp(pos.x, leftBound, rightBound);
        float by = Mathf.Clamp(pos.y, bottomBound, topBound);
        return new Vector3(bx, by, pos.z);
    }

    // 柱子召唤协程
    private IEnumerator PillarSummonRoutine()
    {
        isSummoningPillars = true;

        // 1. 移动到中心位置
        Vector3 centerPos = new Vector3((leftBound + rightBound) / 2f, combatHeight, transform.position.z);
        yield return StartCoroutine(MoveToPosition(centerPos, moveSpeed));

        // 2. 生成柱子
        SpawnPillars();

        // 3. 进入无敌状态并开始回血
        isInvulnerable = true;
        if (spriteRenderer != null)
            spriteRenderer.color = invulnerableColor;
        
        Debug.Log($"<color=cyan>绿色Boss进入无敌状态，开始回血！生成了{activePillars.Count}根柱子</color>");

        // 4. 持续回血直到所有柱子被摧毁
        float checkTimer = 0f;
        float healAccumulator = 0f; // 累积的回血量（浮点数）
        float lastHealthLogTime = 0f; // 上次记录血量的时间
        
        Debug.Log($"<color=yellow>开始回血循环，初始血量: {currentHealth}/{maxHealth}</color>");
        
        while (activePillars.Count > 0)
        {
            // 检查每根柱子的状态，移除被充分破坏的柱子
            UpdatePillarStates();

            // 每秒输出一次状态信息
            checkTimer += Time.deltaTime;
            if (checkTimer >= 1f)
            {
                Debug.Log($"<color=cyan>柱子状态检查：剩余 {activePillars.Count} 根柱子，当前血量: {currentHealth}/{maxHealth}</color>");
                checkTimer = 0f;
            }

            // 回血逻辑：累积回血量，每秒回复healPerSecond点
            if (activePillars.Count > 0)
            {
                healAccumulator += healPerSecond * Time.deltaTime;
                
                // 当累积的回血量>=1时，才实际回血
                if (healAccumulator >= 1f)
                {
                    int healAmount = Mathf.FloorToInt(healAccumulator);
                    healAccumulator -= healAmount; // 保留小数部分
                    Heal(healAmount);
                    
                    // 每0.5秒记录一次回血日志
                    if (Time.time - lastHealthLogTime >= 0.5f)
                    {
                        Debug.Log($"<color=green>★ 回血检查点: +{healAmount} HP，当前血量: {currentHealth}/{maxHealth}，累积器: {healAccumulator:F2}</color>");
                        lastHealthLogTime = Time.time;
                    }
                }
            }

            yield return null;
        }

        // 5. 所有柱子被摧毁，解除无敌状态
        isInvulnerable = false;
        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;

        Debug.Log("<color=red>★★★ 所有柱子被摧毁，绿色Boss解除无敌，进入虚弱状态！★★★</color>");

        isSummoningPillars = false;
        currentState = BossState.Vulnerable;
    }

    // 更新柱子状态，移除被充分破坏的柱子
    private void UpdatePillarStates()
    {
        if (pillarTilemap == null)
        {
            Debug.LogWarning("pillarTilemap为空，无法检测柱子状态");
            return;
        }

        for (int i = activePillars.Count - 1; i >= 0; i--)
        {
            PillarData pillar = activePillars[i];
            int currentTileCount = 0;

            // 检查柱子的瓦片还有多少存在
            foreach (Vector3Int tilePos in pillar.tilePositions)
            {
                if (pillarTilemap.GetTile(tilePos) != null)
                {
                    currentTileCount++;
                }
            }

            pillar.remainingTiles = currentTileCount;

            int destroyedTiles = pillar.tilePositions.Count - currentTileCount;
            
            // 如果被破坏的瓦片数量达到阈值，认为柱子被摧毁
            if (destroyedTiles >= tilesToDestroyPillar)
            {
                Debug.Log($"<color=yellow>柱子{i+1}被摧毁！</color> 已破坏: {destroyedTiles}/{pillar.tilePositions.Count} (阈值: {tilesToDestroyPillar})");
                
                // 清除该柱子的所有剩余瓦片
                foreach (Vector3Int tilePos in pillar.tilePositions)
                {
                    pillarTilemap.SetTile(tilePos, null);
                }
                
                activePillars.RemoveAt(i);
                Debug.Log($"<color=green>剩余柱子数量: {activePillars.Count}</color>");
            }
        }
    }

    // 生成柱子（使用瓦片，类似紫颂树的分叉结构）
    private void SpawnPillars()
    {
        if (pillarTilemap == null || pillarTile == null)
        {
            Debug.LogWarning("pillarTilemap或pillarTile未设置！");
            return;
        }

        // 清空之前的柱子列表
        activePillars.Clear();

        // 在Boss周围均匀生成柱子
        for (int i = 0; i < pillarCount; i++)
        {
            float angle = (360f / pillarCount) * i * Mathf.Deg2Rad;
            Vector3 spawnPos = new Vector3(
                transform.position.x + Mathf.Cos(angle) * pillarSpawnRadius,
                bottomBound,
                transform.position.z
            );

            // 确保在边界内
            spawnPos = GetBoundedPosition(spawnPos);

            // 创建柱子数据
            PillarData pillarData = new PillarData();
            pillarData.centerPosition = spawnPos;

            // 将世界坐标转换为瓦片坐标
            Vector3Int baseTilePos = pillarTilemap.WorldToCell(spawnPos);

            // 1. 生成粗壮的底座（类似紫颂树的根部）
            int halfWidth = pillarBaseWidth / 2;
            for (int y = 0; y < 2; y++) // 底座高度2格
            {
                for (int x = -halfWidth; x <= halfWidth; x++)
                {
                    Vector3Int tilePos = baseTilePos + new Vector3Int(x, y, 0);
                    if (pillarTilemap.GetTile(tilePos) == null)
                    {
                        pillarTilemap.SetTile(tilePos, pillarTile);
                        pillarData.tilePositions.Add(tilePos);
                    }
                }
            }

            // 2. 生成主干（垂直向上，逐渐变细）
            int currentWidth = pillarBaseWidth;
            for (int height = 2; height < pillarMainHeight; height++)
            {
                // 每隔几格变细一点
                if (height > 4 && height % 2 == 0 && currentWidth > 1)
                {
                    currentWidth--;
                }
                
                int currentHalfWidth = currentWidth / 2;
                for (int x = -currentHalfWidth; x <= currentHalfWidth; x++)
                {
                    Vector3Int tilePos = baseTilePos + new Vector3Int(x, height, 0);
                    if (pillarTilemap.GetTile(tilePos) == null)
                    {
                        pillarTilemap.SetTile(tilePos, pillarTile);
                        pillarData.tilePositions.Add(tilePos);
                    }
                }
            }

            // 3. 生成分支（类似紫颂树的分叉）
            for (int b = 0; b < branchCount; b++)
            {
                // 随机选择分支起始高度（在主干的中上部）
                int branchStartHeight = Random.Range(pillarMainHeight / 2, pillarMainHeight);
                
                // 随机选择分支方向（左或右）
                int branchDirection = Random.value > 0.5f ? 1 : -1;
                
                // 随机分支长度
                int branchLength = Random.Range(branchLengthRange.x, branchLengthRange.y + 1);
                
                // 生成分支（向外延伸并向上）
                for (int j = 0; j < branchLength; j++)
                {
                    // 分支既向外延伸，也向上生长
                    int xOffset = branchDirection * (j + 1);
                    int yOffset = branchStartHeight + j / 2; // 斜向上生长
                    
                    Vector3Int branchTilePos = baseTilePos + new Vector3Int(xOffset, yOffset, 0);
                    if (pillarTilemap.GetTile(branchTilePos) == null)
                    {
                        pillarTilemap.SetTile(branchTilePos, pillarTile);
                        pillarData.tilePositions.Add(branchTilePos);
                    }
                    
                    // 有时在分支上再生成小分支（更像紫颂树）
                    if (j > 1 && Random.value > 0.6f)
                    {
                        Vector3Int subBranchPos = branchTilePos + new Vector3Int(0, 1, 0);
                        if (pillarTilemap.GetTile(subBranchPos) == null)
                        {
                            pillarTilemap.SetTile(subBranchPos, pillarTile);
                            pillarData.tilePositions.Add(subBranchPos);
                        }
                    }
                }
            }

            pillarData.remainingTiles = pillarData.tilePositions.Count;

            if (pillarData.tilePositions.Count > 0)
            {
                activePillars.Add(pillarData);
                Debug.Log($"生成紫颂树柱子{i+1}：位置{baseTilePos}，共{pillarData.tilePositions.Count}个瓦片（底座+主干+{branchCount}个分支）");
            }
        }

        Debug.Log($"<color=green>★ 成功生成了{activePillars.Count}个紫颂树柱子！</color>");
        Debug.Log($"<color=yellow>设置：主干高度{pillarMainHeight}格，底座宽度{pillarBaseWidth}格，需要破坏{tilesToDestroyPillar}个瓦片才能摧毁</color>");
    }

    // 虚弱状态协程
    private IEnumerator VulnerableRoutine()
    {
        isVulnerable = true;

        // 虚弱状态：静止不动，让玩家攻击
        Debug.Log($"绿色Boss进入虚弱状态，持续{vulnerableDuration}秒");
        
        // 可以添加虚弱状态的视觉效果
        if (spriteRenderer != null)
        {
            Color vulnerableColor = new Color(1f, 0.5f, 0.5f, 1f);
            spriteRenderer.color = vulnerableColor;
        }

        yield return new WaitForSeconds(vulnerableDuration);

        // 恢复正常颜色
        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;

        isVulnerable = false;
        currentState = BossState.Follow;
        stateTimer = 0f;
        Debug.Log("绿色Boss虚弱状态结束，回到Follow状态");
    }


    // 闪烁状态标志
    private bool isFlashing = false;
    private Coroutine flashCoroutine;

    // 受伤闪烁效果
    public override void TakeDamage(int amount)
    {
        if (IsDead || !IsInCombat) 
            return;

        // 无敌状态下不受伤
        if (isInvulnerable)
        {
            Debug.Log("绿色Boss处于无敌状态，无法受到伤害");
            return;
        }

        // 如果正在闪烁，先停止之前的协程
        if (isFlashing && flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        
        flashCoroutine = StartCoroutine(Flash());
        base.TakeDamage(amount);
    }

    private IEnumerator Flash()
    {
        if (spriteRenderer == null) 
            yield break;
        
        isFlashing = true;
        Color originalColor = bossColor; // 使用基类的bossColor
        
        // 闪烁效果：闪烁一次红色
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.2f);
        spriteRenderer.color = originalColor;
        
        isFlashing = false;
    }
    
    /// <summary>
    /// 恢复血量（用于柱子回血阶段）
    /// </summary>
    private void Heal(int amount)
    {
        if (IsDead || amount <= 0) 
            return;

        currentHealth += amount;
        currentHealth = Mathf.Min(currentHealth, maxHealth);

        // 更新血条显示
        if (BossHealthBarManager.Instance != null)
        {
            BossHealthBarManager.Instance.UpdateHealthBarForBoss(this, currentHealth);
        }

        Debug.Log($"<color=green>绿色Boss回血 +{amount}，当前血量: {currentHealth}/{maxHealth}</color>");
    }

    protected override void OnPlayerCollision(GameObject playerObj)
    {
        var playerHealth = playerObj.GetComponent<PlayerHealth>();
        if (playerHealth != null) 
            playerHealth.TakeDamage(damage);
    }

    // 可视化调试
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 center = Application.isPlaying ? initialPos : transform.position;
        Vector3 size = new Vector3(moveBounds.x * 2, moveBounds.y * 2, 0);
        
        if (movementBounds != null)
        {
            Bounds b = movementBounds.bounds;
            Gizmos.DrawWireCube(b.center, b.size);
        }
        else
        {
            Gizmos.DrawWireCube(center, size);
        }

        // 绘制战斗高度线
        Gizmos.color = Color.cyan;
        float combatY = Application.isPlaying ? combatHeight : center.y;
        Gizmos.DrawLine(
            new Vector3(center.x - moveBounds.x, combatY, center.z),
            new Vector3(center.x + moveBounds.x, combatY, center.z)
        );

        // 绘制地面线（碰撞体底部）
        Gizmos.color = Color.red;
        Gizmos.DrawLine(
            new Vector3(center.x - moveBounds.x, bottomBound, center.z),
            new Vector3(center.x + moveBounds.x, bottomBound, center.z)
        );
    }

    protected override void Die()
    {
        base.Die();
        if (Final != null)
        {
            Final.SetActive(false);
        }
    }
}
