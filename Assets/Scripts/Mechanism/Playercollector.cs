using UnityEngine;

namespace SlimePuzzle.Player
{
    public class PlayerCollector : MonoBehaviour
    {
        // 记录吃了多少个星星
        private int starCount = 0;

        // 提供给星星调用的接口（当玩家碰到星星时，星星会调用这个方法）
        public void CollectStar()
        {
            starCount++;
            Debug.Log($"<color=yellow>吃到星星！当前星星数量: {starCount}</color>");


        }

        // 获取当前星星数量
        public int GetStarCount()
        {
            return starCount;
        }
    }
}