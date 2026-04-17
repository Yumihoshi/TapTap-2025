// *****************************************************************************
// @author: Yumihoshi
// @email: xiaoyuesun915@gmail.com
// @creationDate: 2025/10/13
// @version: 1.0
// @description: 安全区域组件，用于记录玩家的安全位置
// *****************************************************************************

using Sirenix.OdinInspector;
using UnityEngine;

namespace Yumihoshi.Entities
{
    public class SafeZone : MonoBehaviour
    {
        [Header("安全区域配置")] [LabelText("自动记录位置")] [Tooltip("玩家进入时是否自动记录为安全位置")]
        public bool autoRecord = true;

        [LabelText("记录频率")] [Tooltip("玩家在安全区域内时，多少秒记录一次位置（0表示只在进入时记录一次）")] [ShowIf("autoRecord")]
        public float recordInterval;

        [LabelText("使用触发点位置")] [Tooltip("是否使用触发点的位置作为安全位置，而不是玩家当前位置")]
        public bool useZonePosition;

        private float _recordTimer;
        private bool _playerInZone;

        private void Start()
        {
            // 如果使用触发点位置且是第一个安全区域，立即记录
            if (useZonePosition && !Hollow.HasSafePosition)
                RecordCurrentPosition();
        }

        private void Update()
        {
            // 如果玩家在区域内且设置了记录间隔
            if (_playerInZone && autoRecord && recordInterval > 0)
            {
                _recordTimer += Time.deltaTime;
                if (_recordTimer >= recordInterval)
                {
                    RecordPlayerPosition();
                    _recordTimer = 0f;
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _playerInZone = true;
                _recordTimer = 0f;

                if (autoRecord)
                {
                    if (useZonePosition)
                        RecordCurrentPosition();
                    else
                        RecordPlayerPosition(other.transform);
                }

                Debug.Log($"玩家进入安全区域: {gameObject.name}");
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _playerInZone = false;
                Debug.Log($"玩家离开安全区域: {gameObject.name}");
            }
        }

        /// <summary>
        /// 记录当前触发点的位置为安全位置
        /// </summary>
        [Button("记录当前位置为安全点")]
        public void RecordCurrentPosition()
        {
            Vector3 safePos = transform.position;
            Hollow.RecordSafePosition(safePos);
            Debug.Log($"已记录安全位置: {safePos} (来自SafeZone: {gameObject.name})");
        }

        /// <summary>
        /// 记录玩家当前位置为安全位置
        /// </summary>
        private void RecordPlayerPosition(Transform playerTransform = null)
        {
            if (playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    playerTransform = player.transform;
            }

            if (playerTransform != null)
            {
                Vector3 safePos = playerTransform.position;
                Hollow.RecordSafePosition(safePos);
                Debug.Log($"已记录玩家安全位置: {safePos}");
            }
        }

        /// <summary>
        /// 手动记录指定位置为安全位置
        /// </summary>
        /// <param name="position">要记录的位置</param>
        public void RecordSafePosition(Vector3 position)
        {
            Hollow.RecordSafePosition(position);
            Debug.Log($"已手动记录安全位置: {position}");
        }

        private void OnDrawGizmos()
        {
            // 在Scene视图中绘制安全区域标识
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(transform.position, transform.localScale);

            // 如果有Collider2D组件，绘制其边界
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                Gizmos.color = new Color(0, 1, 0, 0.3f); // 半透明绿色
                Gizmos.DrawCube(col.bounds.center, col.bounds.size);
            }
        }

        private void OnDrawGizmosSelected()
        {
            // 选中时显示更明显的标识
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position,
                transform.localScale * 1.1f);

            // 显示当前记录的安全位置
            if (Hollow.HasSafePosition)
            {
                Vector3 safePos = Hollow.GetLastSafePosition();
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(safePos, 0.5f);
                Gizmos.DrawLine(transform.position, safePos);
            }
        }
    }
}
