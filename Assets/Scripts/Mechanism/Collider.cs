using UnityEngine;
using UnityEngine.SceneManagement; // 如果需要切换场景

public class PortalController : MonoBehaviour
{
    [Header("状态设置")]
    public bool isActivated = false; // 门是否已开启

    [Header("传送目标设置")]
    public Transform targetPosition; // 如果是同一场景内传送，设置目标点
    public string nextSceneName;     // 如果要切换场景，填入场景名（二选一）
    public bool useSceneTransition = false; // 勾选则切场景，不勾选则原地传送

    [Header("视觉表现")]
    public GameObject portalVisualEffect; // 未开启时的特效/或者门本体，可选

    private void Start()
    {
        // 游戏开始时，如果门未开启，隐藏或关闭特效
        if (!isActivated && portalVisualEffect != null)
        {
            portalVisualEffect.SetActive(false);
        }
    }

    // 供钥匙调用的开启方法
    public void ActivatePortal()
    {
        if (isActivated) return; // 已经开了就不重复执行

        isActivated = true;
        Debug.Log("传送门已开启！");

        if (portalVisualEffect != null)
        {
            portalVisualEffect.SetActive(true); // 显示开启特效
        }
        // 这里可以加上开启的音效：AudioManager.Instance.Play("PortalOpen");
    }

    // 玩家进入触发区域
    private void OnTriggerEnter(Collider other)
    {
        // 如果门没开，玩家碰到也没用
        if (!isActivated)
        {
            Debug.Log("传送门未开启，无法进入。");
            return;
        }

        // 判断是否为玩家 (请确保玩家物体的 Tag 设置为 "Player")
        if (other.CompareTag("Player"))
        {
            Debug.Log("玩家进入传送门，开始传送...");
            ExecuteTeleport(other.gameObject);
        }
    }

    private void ExecuteTeleport(GameObject player)
    {
        if (useSceneTransition)
        {
            // 方案A：切换到下一个场景
            if (!string.IsNullOrEmpty(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                Debug.LogError("未设置目标场景名！");
            }
        }
        else
        {
            // 方案B：在同一场景内瞬移
            if (targetPosition != null)
            {
                // 注意：如果玩家使用的是 CharacterController，直接改 position 会失效，需要先禁用再启用
                CharacterController cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;

                player.transform.position = targetPosition.position;

                if (cc != null) cc.enabled = true;
            }
            else
            {
                Debug.LogError("未设置传送目标点 targetPosition！");
            }
        }
    }
}