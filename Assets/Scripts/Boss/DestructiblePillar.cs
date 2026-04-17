using UnityEngine;

namespace Boss
{
    /// <summary>
    /// 可破坏的柱子，用于绿色Boss的柱子召唤攻击
    /// </summary>
    public class DestructiblePillar : MonoBehaviour
{
    [Header("柱子属性")]
    public int maxHealth = 30;
    public int currentHealth;

    [Header("视觉效果")]
    public SpriteRenderer spriteRenderer;
    public Color damageColor = Color.red;
    public float flashDuration = 0.1f;

    private Color originalColor;

    private void Awake()
    {
        currentHealth = maxHealth;
        
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }

    public void TakeDamage(int amount)
    {
        currentHealth -= amount;
        Debug.Log($"柱子受到{amount}点伤害，剩余血量: {currentHealth}/{maxHealth}");

        StartCoroutine(FlashEffect());

        if (currentHealth <= 0)
        {
            DestroyPillar();
        }
    }

    private void DestroyPillar()
    {
        Debug.Log("柱子被摧毁");
        // 可以在这里添加销毁特效
        Destroy(gameObject);
    }

    private System.Collections.IEnumerator FlashEffect()
    {
        if (spriteRenderer == null) yield break;

        spriteRenderer.color = damageColor;
        yield return new WaitForSeconds(flashDuration);
        spriteRenderer.color = originalColor;
    }

    // 当玩家攻击柱子时调用
    private void OnTriggerEnter2D(Collider2D collision)
    {
        // 检查是否是玩家的攻击
        if (collision.CompareTag("Player"))
        {
            var playerAttack = collision.GetComponent<Yumihoshi.Player.PlayerAttack>();
            if (playerAttack != null && playerAttack.IsAttacking)
            {
                // 玩家攻击时造成伤害
                int damage = Mathf.CeilToInt(playerAttack.AttackDamage);
                TakeDamage(damage);
            }
        }
    }
    }
}

