using UnityEngine;
using SlimePuzzle.Player;
using SlimePuzzle.Element;
using SlimePuzzle.UI;
using SlimePuzzle.Audio;

namespace SlimePuzzle.Mechanism
{
    [RequireComponent(typeof(Collider2D))]
    public class GoalDoor : MonoBehaviour
    {
        [Header("交互设置")]
        [SerializeField] private KeyCode interactKey = KeyCode.Z;

        [Header("贴图切换设置")]
        [Tooltip("门的 SpriteRenderer 组件")]
        [SerializeField] private SpriteRenderer doorRenderer;
        [Tooltip("未解锁（锁住）时的贴图")]
        [SerializeField] private Sprite lockedSprite;
        [Tooltip("解锁（打开）后的贴图")]
        [SerializeField] private Sprite unlockedSprite;

        private bool isPlayerInRange = false;
        private bool hasOpened = false;     // 防止重复触发胜利界面
        private bool isDoorUnlocked = false; // 记录门是否已经换过贴图

        private void Awake()
        {
            // 如果忘了拖，自动获取
            if (doorRenderer == null) doorRenderer = GetComponent<SpriteRenderer>();

            // 初始设置成锁住的贴图
            if (lockedSprite != null && doorRenderer != null)
            {
                doorRenderer.sprite = lockedSprite;
            }
        }

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<SlimeController>() != null)
            {
                isPlayerInRange = true;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<SlimeController>() != null)
            {
                isPlayerInRange = false;
            }
        }

        private void Update()
        {
            // 1. 检查是否拿到钥匙，如果拿到了，自动换成“打开”的贴图
            if (!isDoorUnlocked && UIManager.Instance != null && UIManager.Instance.HasKey())
            {
                isDoorUnlocked = true;
                if (doorRenderer != null && unlockedSprite != null)
                {
                    doorRenderer.sprite = unlockedSprite; // 🌟 核心：换贴图！
                    Debug.Log("门已解锁，贴图已切换！");
                }
            }

            // 2. 玩家在范围内且未通关时，检测按键
            if (isPlayerInRange && !hasOpened)
            {
                if (Input.GetKeyDown(interactKey))
                {
                    TryOpenDoor();
                }
            }
        }

        private void TryOpenDoor()
        {
            if (UIManager.Instance == null) return;

            // 检查 1：有没有钥匙？
            if (!UIManager.Instance.HasKey())
            {
                PlayFailAndLog("🚪 门锁住了，需要钥匙！");
                return;
            }

            // 检查 2：是不是无元素形态？
            SlimeController player = FindObjectOfType<SlimeController>();
            if (player != null)
            {
                ElementState es = player.GetComponent<ElementState>();
                if (es == null) es = player.GetComponentInParent<ElementState>();

                if (es != null && es.CurrentElement != ElementType.Normal)
                {
                    PlayFailAndLog("🚪 门需要无元素（黑白）形态才能进入！");
                    return;
                }
            }

            // 条件满足，通关！
            hasOpened = true;
            Debug.Log("🎉 通关成功！");
            UIManager.Instance.ShowVictoryPanel();
        }

        private void PlayFailAndLog(string message)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayDoorLocked();
            }
            Debug.Log(message);
        }
    }
}