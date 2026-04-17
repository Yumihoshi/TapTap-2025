using UnityEngine;

public abstract class BulletBase : MonoBehaviour
{
    [Header("弹幕基础属性")]
    public float speed = 10f;
    public float lifeTime = 5f;
    public int damage = 1;
    
    protected Vector3 direction;
    protected float currentLifeTime;
    
    public virtual void Initialize(Vector3 spawnPosition, Vector3 shootDirection)
    {
        transform.position = spawnPosition;
        direction = shootDirection.normalized;
        currentLifeTime = 0f;
        
        Debug.Log($"[BulletBase] 初始化子弹 {gameObject.name} - 位置:{spawnPosition}, 方向:{direction}, 速度:{speed}");
        
        // 设置弹幕朝向（2D游戏使用Z轴旋转）
        if (direction != Vector3.zero)
        {
            // 计算2D角度（从X轴开始，逆时针为正）
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }
        
        gameObject.SetActive(true);
    }
    
    protected virtual void Update()
    {
        // 移动弹幕
        transform.position += direction * speed * Time.deltaTime;
        
        // 生命周期管理
        currentLifeTime += Time.deltaTime;
        if (currentLifeTime >= lifeTime)
        {
            Debug.Log($"[BulletBase] 子弹 {gameObject.name} 生命周期结束，回收");
            Recycle();
        }
    }
    
    public abstract void Recycle();
    
  
    
    
    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        // 防止刚生成就触发回收（给0.1秒的保护时间）
        if (currentLifeTime < 0.1f)
        {
            Debug.Log($"[BulletBase] 子弹 {gameObject.name} 刚生成，忽略触发: {other.gameObject.name}");
            return;
        }
        
        Debug.Log($"[BulletBase] 子弹 {gameObject.name} 触发碰撞: {other.gameObject.name}, 标签: {other.gameObject.tag}");
        
        // 只在触发到玩家或地面时回收
        if (other.gameObject.CompareTag("Player") || other.gameObject.CompareTag("Ground"))
        {
            Debug.Log($"[BulletBase] 子弹 {gameObject.name} 命中目标，回收");
            Recycle();
        }
    }
    
}
