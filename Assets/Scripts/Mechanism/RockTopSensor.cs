using UnityEngine;
using SlimePuzzle.Player;

namespace SlimePuzzle.Mechanism
{
    public class RockTopSensor : MonoBehaviour
    {
        private PushableRock parentRock;

        private void Start()
        {
            // 获取父物体身上的石头脚本
            parentRock = GetComponentInParent<PushableRock>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // 如果玩家踩到了这个感应区
            if (other.GetComponentInParent<SlimeController>() != null)
            {
                if (parentRock != null)
                {
                    parentRock.SetPlayerOnTop(true);
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            // 如果玩家离开了这个感应区
            if (other.GetComponentInParent<SlimeController>() != null)
            {
                if (parentRock != null)
                {
                    parentRock.SetPlayerOnTop(false);
                }
            }
        }
    }
}