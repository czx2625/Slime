using UnityEngine;
using UnityEngine.SceneManagement; // 必须有这句！

public class GameManager : MonoBehaviour
{
    public void RestartScene()
    {
        Debug.Log("执行重开：加载当前场景！"); 

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}