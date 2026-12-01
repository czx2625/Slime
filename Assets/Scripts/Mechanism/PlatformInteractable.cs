using UnityEngine;

namespace SlimePuzzle.Mechanism
{
    public class PlatformInteractable : MonoBehaviour
    {
        // 绑定到按钮的 OnPressed 事件
        public void HidePlatform()
        {
            gameObject.SetActive(false);
        }

        // 绑定到按钮的 OnReleased 事件
        public void ShowPlatform()
        {
            gameObject.SetActive(true);
        }

        public void HideWater()
        {
           
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            Collider2D col = GetComponent<Collider2D>();

            if (sr != null) sr.enabled = false;
            if (col != null) col.enabled = false;
        }

        public void ShowWater()
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            Collider2D col = GetComponent<Collider2D>();

            if (sr != null) sr.enabled = true;
            if (col != null) col.enabled = true;
        }
    }
}