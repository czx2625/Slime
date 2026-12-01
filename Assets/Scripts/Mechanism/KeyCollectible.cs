using UnityEngine;
using SlimePuzzle.Player;
using SlimePuzzle.UI;

namespace SlimePuzzle.Mechanism
{
    [RequireComponent(typeof(Collider2D))]
    public class KeyCollectible : MonoBehaviour
    {
        [Header("拾取音效 (可选)")]
        [SerializeField] private AudioClip pickKeyClip;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<SlimeController>() != null)
            {
                // 1. 通知 UI 点亮钥匙图标
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.CollectKey();
                }

                // 2. 播放拾取音效
                if (pickKeyClip != null)
                {
                    AudioSource.PlayClipAtPoint(pickKeyClip, Camera.main.transform.position);
                }

                // 3. 隐藏钥匙实体
                gameObject.SetActive(false);
            }
        }
    }
}