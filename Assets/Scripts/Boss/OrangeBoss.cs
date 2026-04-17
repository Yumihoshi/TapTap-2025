using System.Collections;
using UnityEngine;
using Yumihoshi.Player;

public class OrangeBoss : BossBase
{
    public enum BossState { Follow, SmashAttack, BulletAttack }

    [Header("AI参数")]
    public float moveSpeed = 3f;
    public Vector2 moveBounds = new Vector2(5f, 3f); // x: 左右, y: 上下
    public BoxCollider2D movementBounds;
    public float followAboveOffset = 4.5f;

    [Header("阶段时长")]
    public float followDuration = 5f;

    [Header("弹幕设置")]
    public float bulletInterval = 0.5f;
    public int bulletsPerWave = 8;

    [Header("砸地设置")]
    public int smashCount = 3;
    public float smashSpeed = 10f;
    public float smashPause = 0.5f;
    public float smashHeight = 4f;
    public float groundY = -2f;

    // 状态
    private BossState currentState;
    private float stateTimer = 0f;
    private Vector3 initialPos;
    private bool isSmashing = false;
    private bool isShooting = false;

    // 边界
    private float leftBound, rightBound, topBound, bottomBound;

    protected override void Awake()
    {
        base.Awake(); // 初始化基类
        initialPos = transform.position;
        InitBounds();
        if (player == null) player = GameObject.FindGameObjectWithTag("Player")?.transform;
    }

    protected override void StartCombatBehavior()
    {
        currentState = BossState.Follow;
        stateTimer = 0f;
    }

    protected override void UpdateCombatBehavior()
    {
        if (IsDead || player == null) return;

        switch (currentState)
        {
            case BossState.Follow:
                FollowAbovePlayer();
                stateTimer += Time.deltaTime;
                if (stateTimer >= followDuration)
                {
                    stateTimer = 0f;
                    currentState = (Random.value < 0.5f) ? BossState.SmashAttack : BossState.BulletAttack;
                }
                break;
            case BossState.SmashAttack:
                if (!isSmashing) StartCoroutine(SmashAttackRoutine());
                break;
            case BossState.BulletAttack:
                if (!isShooting) StartCoroutine(BulletAttackRoutine());
                break;
        }
    }

    private void FollowAbovePlayer()
    {
        float floatX = Mathf.Sin(Time.time * 2f) * 2f;
        Vector3 target = new Vector3(player.position.x + floatX, player.position.y + followAboveOffset, transform.position.z);
        transform.position = Vector3.MoveTowards(transform.position, GetBoundedPosition(target), moveSpeed * Time.deltaTime);
    }

    private IEnumerator SmashAttackRoutine()
    {
        isSmashing = true;
        // 先水平方向移动到玩家正上方
        Vector3 start = transform.position;
        Vector3 smashStart = GetBoundedPosition(new Vector3(
            player.position.x, transform.position.y, transform.position.z));
        float horizDist = Mathf.Abs(start.x - smashStart.x);
        float horizDuration = horizDist / Mathf.Max(0.01f, moveSpeed);
        float timer = 0f;
        while (timer < horizDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / horizDuration);
            float nextX = Mathf.Lerp(start.x, smashStart.x, t);
            transform.position = new Vector3(nextX, start.y, start.z);
            yield return null;
        }
        transform.position = smashStart;

        // 上升到玩家正上方的高处
        yield return MoveToY(player.position.y + smashHeight * 0.5f, smashSpeed);

        for (int i = 0; i < smashCount; i++)
        {
            // 上升到顶
            yield return MoveToY(topBound, smashSpeed);
            yield return new WaitForSeconds(smashPause);

            // 砸地
            yield return MoveToY(bottomBound, smashSpeed * 1.5f);
            yield return new WaitForSeconds(smashPause);

            // 回到中间
            yield return MoveToY((topBound + bottomBound) * 0.5f, smashSpeed);
        }

        isSmashing = false;
        currentState = BossState.Follow;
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
        int waves = 3;
        for (int w = 0; w < waves; w++)
        {
            ShootBulletWave();
            yield return new WaitForSeconds(bulletInterval * bulletsPerWave);
        }
        isShooting = false;
        currentState = BossState.Follow;
    }

    private void ShootBulletWave()
    {
        for (int i = 0; i < bulletsPerWave; i++)
        {
            float angle = (360f / bulletsPerWave) * i;
            Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var bullet = BulletPoolManager.Instance.GetOrangeBullet(transform.position, direction);
        }
    }

    public void InitBounds()
    {
        if (movementBounds != null)
        {
            Bounds b = movementBounds.bounds;
            leftBound = b.min.x; rightBound = b.max.x;
            bottomBound = b.min.y; topBound = b.max.y;
        }
        else
        {
            leftBound = initialPos.x - moveBounds.x;
            rightBound = initialPos.x + moveBounds.x;
            bottomBound = initialPos.y - moveBounds.y;
            topBound = initialPos.y + moveBounds.y;
        }
    }

    private Vector3 GetBoundedPosition(Vector3 pos)
    {
        float bx = Mathf.Clamp(pos.x, leftBound, rightBound);
        float by = Mathf.Clamp(pos.y, bottomBound, topBound);
        return new Vector3(bx, by, pos.z);
    }

    // 闪烁状态标志
    private bool isFlashing = false;
    private Coroutine flashCoroutine;

    // 血量/受伤/死亡 直接用基类
    public override void TakeDamage(int amt)
    {
        if (IsDead || !IsInCombat) return;
        
        // 如果正在闪烁，先停止之前的协程
        if (isFlashing && flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        
        flashCoroutine = StartCoroutine(Flash());
        base.TakeDamage(amt);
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

    protected override void OnPlayerCollision(GameObject playerObj)
    {
        var playerHealth = playerObj.GetComponent<PlayerHealth>();
        if (playerHealth) playerHealth.TakeDamage(damage);
    }

    // 触发器转为碰撞
    private void OnCollisionEnter2D(Collision2D collision)
    {
        base.OnCollisionEnter2D(collision);
    }

    // 可视化范围
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = Application.isPlaying ? (initialPos == Vector3.zero ? transform.position : initialPos) : transform.position;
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
        Gizmos.color = Color.green;
        float gy = Application.isPlaying ? groundY : center.y - moveBounds.y;
        Gizmos.DrawLine(new Vector3(center.x - moveBounds.x, gy, center.z),
                        new Vector3(center.x + moveBounds.x, gy, center.z));
    }
}
