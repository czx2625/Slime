using UnityEngine;

namespace SlimePuzzle.Mechanism
{
    public class DoorInteractable : MonoBehaviour
    {
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;

        private SpriteRenderer sr;
        private Collider2D col;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            col = GetComponent<Collider2D>();
            if (closedSprite != null) sr.sprite = closedSprite;
        }

        // 绑定到按钮的 OnPressed 事件
        public void OpenDoor()
        {
            if (col != null) col.enabled = false;
            if (openSprite != null) sr.sprite = openSprite;
        }

        // 绑定到按钮的 OnReleased 事件
        public void CloseDoor()
        {
            if (col != null) col.enabled = true;
            if (closedSprite != null) sr.sprite = closedSprite;
        }
    }
}