using UnityEngine;
using SlimePuzzle.Player;

namespace SlimePuzzle.Checkpoint
{
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [Header("状态颜色设置")]
        [Tooltip("未激活时的颜色（灰暗）")]
        [SerializeField] private Color inactiveColor = new Color(0.4f, 0.4f, 0.4f, 1f);

        [Tooltip("激活时的颜色（默认白色，可在面板调成其他颜色）")]
        [SerializeField] private Color activeColor = Color.white;

        private SpriteRenderer sr;
        private Animator animator;
        private bool isActivated = false;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();

            // 强制设为触发器
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void Start()
        {
            // 游戏一开始，先把所有存档点变成灰色
            SetActiveState(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<SlimeController>() != null)
            {
                CheckpointManager.Instance.SetCandidate(this);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<SlimeController>() != null)
            {
                CheckpointManager.Instance.ClearCandidate(this);
            }
        }

        // 供 Manager 调用，改变外观
        public void SetActiveState(bool active)
        {
            isActivated = active;

            // 1. 变色逻辑：不论有没有动画，代码都会染上颜色
            if (sr != null)
            {
                sr.color = active ? activeColor : inactiveColor;
            }

            // 2. 动画逻辑：只有挂载了 Animator，才会触发这句代码
            if (animator != null)
            {
                animator.SetBool("IsActive", active);
            }
        }

        public bool IsActivated => isActivated;
    }
}