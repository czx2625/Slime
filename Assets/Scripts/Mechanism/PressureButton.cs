using UnityEngine;
using UnityEngine.Events;

namespace SlimePuzzle.Mechanism
{
    [RequireComponent(typeof(Collider2D))]
    public class PressureButton : MonoBehaviour
    {
        [Header("触发所需质量")]
        [SerializeField] private float requiredMass = 1.5f;

        [Header("是否自动恢复 (弹起)")]
        [SerializeField] private bool autoReset = true;

        [Header("按钮视觉")]
        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite pressedSprite;
        private SpriteRenderer sr;

        [Header("事件")]
        public UnityEvent onPressed;
        public UnityEvent onReleased;

        private float currentMass = 0f;
        private bool isPressed = false;
        private int objectsOnButton = 0;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            GetComponent<Collider2D>().isTrigger = true;
            if (normalSprite != null) sr.sprite = normalSprite;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Rigidbody2D rb = other.attachedRigidbody;
            if (rb != null)
            {
                currentMass += rb.mass;
                objectsOnButton++;
                CheckState();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            Rigidbody2D rb = other.attachedRigidbody;
            if (rb != null)
            {
                currentMass -= rb.mass;
                objectsOnButton--;
                if (objectsOnButton < 0) objectsOnButton = 0;
                if (objectsOnButton == 0) currentMass = 0;
                CheckState();
            }
        }

        private void CheckState()
        {
            bool shouldPress = currentMass >= requiredMass;

            if (shouldPress && !isPressed)
            {
                isPressed = true;
                if (sr != null && pressedSprite != null) sr.sprite = pressedSprite;
                onPressed?.Invoke();
            }
            else if (!shouldPress && isPressed && autoReset)
            {
                isPressed = false;
                if (sr != null && normalSprite != null) sr.sprite = normalSprite;
                onReleased?.Invoke();
            }
        }
    }
}