using UnityEngine;
using Yumihoshi.Managers;

namespace Yumihoshi.Entities
{
    /// <summary>
    /// Boss掉落的单个碎片
    /// </summary>
    public class BossFragment : MonoBehaviour
    {
        [Header("碎片配置")]
        public string fragmentName = "Boss碎片";
        public int fragmentValue = 5; // 碎片价值（比普通碎片多）
        
        [Header("视觉效果")]
        public GameObject collectEffect;
        public float flashInterval = 0.5f; // 闪烁间隔
        
        private bool canCollect = false;
        private bool isCollected = false;
        private SpriteRenderer spriteRenderer;
        private float flashTimer = 0f;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            // 1秒后可以收集
            Invoke(nameof(EnableCollection), 1f);
        }

        private void Update()
        {
            // 闪烁效果提示可以收集
            if (canCollect && !isCollected)
            {
                flashTimer += Time.deltaTime;
                if (flashTimer >= flashInterval)
                {
                    flashTimer = 0f;
                    // 简单的闪烁效果
                    spriteRenderer.color = spriteRenderer.color == Color.white ? Color.yellow : Color.white;
                }
            }
        }

        private void EnableCollection()
        {
            canCollect = true;
            spriteRenderer.color = Color.white;
            Debug.Log("Boss碎片现在可以收集了");
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!canCollect || isCollected) return;
            
            if (other.CompareTag("Player"))
            {
                CollectFragment();
            }
        }

        /// <summary>
        /// 收集碎片
        /// </summary>
        public void CollectFragment()
        {
            if (isCollected) return;
            
            isCollected = true;

            // 收集碎片
            if (PlayerLevelManager.Instance != null)
            {
                bool leveledUp = false;
                
                for (int i = 0; i < fragmentValue; i++)
                {
                    leveledUp = PlayerLevelManager.Instance.CollectFragment();
                    if (leveledUp) break;
                }

                string message = $"收集Boss碎片: {fragmentName} x{fragmentValue}";
                if (leveledUp) message += " - 升级了！";
                
                Debug.Log(message);
            }
            else
            {
                Debug.LogWarning("PlayerLevelManager 未初始化！");
            }

            // 播放收集特效
            PlayCollectEffect();

            // 销毁物体
            Destroy(gameObject);
        }

        private void PlayCollectEffect()
        {
            if (collectEffect != null)
            {
                Instantiate(collectEffect, transform.position, Quaternion.identity);
            }
            
            // TODO: 播放特殊的Boss碎片收集音效
            // AudioManager.Instance.Play("BossFragmentCollect");
        }

        // 在Scene视图中显示碎片
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawIcon(transform.position + Vector3.up * 0.7f, "FragmentIcon", true);
        }
    }
}