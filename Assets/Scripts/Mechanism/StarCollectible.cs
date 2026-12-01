using UnityEngine;
using SlimePuzzle.Player;

namespace SlimePuzzle.UI
{
    [RequireComponent(typeof(Collider2D))]
    public class StarCollectible : MonoBehaviour
    {
        [Header("可选：收集音效")]
        [SerializeField] private AudioClip collectClip;
        [SerializeField] private AudioSource audioSource;

        private bool isCollected;

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnEnable()
        {
            isCollected = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isCollected) return;

            SlimeController player = other.GetComponent<SlimeController>();
            if (player == null) return;

            isCollected = true;

            // 通知 UIManager 点亮星星
            if (UIManager.Instance != null)
            {
                UIManager.Instance.CollectStar();
            }

            if (audioSource != null && collectClip != null)
            {
                audioSource.PlayOneShot(collectClip);
            }

            gameObject.SetActive(false);
        }

        public void RestoreStar()
        {
            isCollected = false;
            gameObject.SetActive(true);
        }
    }
}