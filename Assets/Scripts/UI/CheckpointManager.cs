using SlimePuzzle.Audio;
using SlimePuzzle.Element;
using SlimePuzzle.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlimePuzzle.Checkpoint
{
    public class CheckpointManager : MonoBehaviour
    {
        public static CheckpointManager Instance { get; private set; }

        private const string SavedSceneKey = "SavedScene";
        private const string PosXKey = "PosX";
        private const string PosYKey = "PosY";

        private Checkpoint candidateCheckpoint;
        private Checkpoint activeCheckpoint;
        public bool IsLoadingFromSave { get; set; } = false;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        public void SetCandidate(Checkpoint cp) => candidateCheckpoint = cp;
        public void ClearCandidate(Checkpoint cp) { if (candidateCheckpoint == cp) candidateCheckpoint = null; }

        public void SaveCurrentCheckpoint()
        {
            if (candidateCheckpoint == null) return;
            if (candidateCheckpoint.IsActivated) return;

            // 获取玩家和元素状态
            SlimeController player = FindObjectOfType<SlimeController>();
            if (player != null)
            {
                ElementState es = player.GetComponent<ElementState>();

                // 🌟 核心判断：如果身上带着元素，存档失败！
                if (es != null && es.CurrentElement != ElementType.Normal)
                {
                    // 1. 播放失败音效
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySaveFail();
                    }

                    // 2. 打印普通提示（不用红字，不吓人）
                    Debug.Log("⚠️ 存档被拒绝：必须处于无元素（黑白）状态才能存档！");

                    // 3. 直接结束，不存了
                    return;
                }
            }

            // --- 如果代码走到了这里，说明是无元素状态 ---

            // 1. 播放成功音效
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySaveSuccess();
            }

            // 2. 点亮新存档点，熄灭旧存档点
            if (activeCheckpoint != null) activeCheckpoint.SetActiveState(false);
            activeCheckpoint = candidateCheckpoint;
            activeCheckpoint.SetActiveState(true);

            // 3. 存入数据
            PlayerPrefs.SetInt(SavedSceneKey, SceneManager.GetActiveScene().buildIndex);
            PlayerPrefs.SetFloat(PosXKey, activeCheckpoint.transform.position.x);
            PlayerPrefs.SetFloat(PosYKey, activeCheckpoint.transform.position.y);
            PlayerPrefs.Save();

            Debug.Log("✅ 存档成功！坐标已保存。");
        }

        public bool HasCheckpoint() => PlayerPrefs.HasKey(SavedSceneKey);

        public void ClearCheckpoint()
        {
            PlayerPrefs.DeleteKey(SavedSceneKey);
            PlayerPrefs.DeleteKey(PosXKey);
            PlayerPrefs.DeleteKey(PosYKey);
            PlayerPrefs.Save();
            IsLoadingFromSave = false;
        }

        public void RespawnAtCheckpoint()
        {
            if (!HasCheckpoint()) return;
            Time.timeScale = 1f;
            int targetScene = PlayerPrefs.GetInt(SavedSceneKey, 1);
            StartCoroutine(LoadAndRestoreRoutine(targetScene));
        }

        private System.Collections.IEnumerator LoadAndRestoreRoutine(int sceneIndex)
        {
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneIndex);
            while (!asyncLoad.isDone) yield return null;

            yield return null;

            float savedX = PlayerPrefs.GetFloat(PosXKey, 0f);
            float savedY = PlayerPrefs.GetFloat(PosYKey, 0f);
            Vector3 savedPos = new Vector3(savedX, savedY, 0f);

            // 恢复存档点视觉
            Checkpoint[] allCheckpoints = FindObjectsOfType<Checkpoint>();
            activeCheckpoint = null;
            foreach (Checkpoint cp in allCheckpoints)
            {
                if (Vector3.Distance(cp.transform.position, savedPos) < 0.5f)
                {
                    cp.SetActiveState(true);
                    activeCheckpoint = cp;
                }
                else
                {
                    cp.SetActiveState(false);
                }
            }

            // 传送玩家
            SlimeController player = FindObjectOfType<SlimeController>();
            if (player != null)
            {
                // 1. 强制重置为无元素（保险起见）
                ElementState es = player.GetComponent<ElementState>();
                if (es != null)
                {
                    es.SetElement(ElementType.Normal);
                    es.UpdateColor();
                }

                // 2. 解冻并传送
                player.UnfreezeAtPosition(savedPos);
                Debug.Log("✅ 回档成功，已重置为无元素！");
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.buildIndex == 0) return;

            if (IsLoadingFromSave)
            {
                IsLoadingFromSave = false;
                StartCoroutine(DelayRestore());
            }
        }

        private System.Collections.IEnumerator DelayRestore()
        {
            yield return null;
            float savedX = PlayerPrefs.GetFloat(PosXKey, 0f);
            float savedY = PlayerPrefs.GetFloat(PosYKey, 0f);
            Vector3 savedPos = new Vector3(savedX, savedY, 0f);

            SlimeController player = FindObjectOfType<SlimeController>();
            if (player != null)
            {
                ElementState es = player.GetComponent<ElementState>();
                if (es != null)
                {
                    es.SetElement(ElementType.Normal);
                    es.UpdateColor();
                }
                player.UnfreezeAtPosition(savedPos);
            }
        }
    }
}
//using UnityEngine;
//using UnityEngine.SceneManagement;
//using SlimePuzzle.Player;
//using SlimePuzzle.Element;

//namespace SlimePuzzle.Checkpoint
//{
//    public class CheckpointManager : MonoBehaviour
//    {
//        public static CheckpointManager Instance { get; private set; }

//        private const string SavedSceneKey = "SavedScene";
//        private const string PosXKey = "PosX";
//        private const string PosYKey = "PosY";
//        private const string SavedElementKey = "SavedElement";

//        private Checkpoint candidateCheckpoint;
//        private Checkpoint activeCheckpoint;
//        public bool IsLoadingFromSave { get; set; } = false;

//        private void Awake()
//        {
//            if (Instance != null && Instance != this)
//            {
//                Destroy(gameObject);
//                return;
//            }
//            Instance = this;
//            DontDestroyOnLoad(gameObject);

//            // 主菜单进入关卡时，还是走一次事件恢复
//            SceneManager.sceneLoaded += OnSceneLoaded;
//        }

//        private void OnDestroy()
//        {
//            if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
//        }

//        public void SetCandidate(Checkpoint cp) => candidateCheckpoint = cp;
//        public void ClearCandidate(Checkpoint cp) { if (candidateCheckpoint == cp) candidateCheckpoint = null; }

//        public void SaveCurrentCheckpoint()
//        {
//            if (candidateCheckpoint == null || candidateCheckpoint.IsActivated) return;

//            if (activeCheckpoint != null) activeCheckpoint.SetActiveState(false);
//            activeCheckpoint = candidateCheckpoint;
//            activeCheckpoint.SetActiveState(true);

//            PlayerPrefs.SetInt(SavedSceneKey, SceneManager.GetActiveScene().buildIndex);
//            PlayerPrefs.SetFloat(PosXKey, activeCheckpoint.transform.position.x);
//            PlayerPrefs.SetFloat(PosYKey, activeCheckpoint.transform.position.y);

//            SlimeController player = FindObjectOfType<SlimeController>();
//            if (player != null)
//            {
//                ElementState es = player.GetComponent<ElementState>();
//                if (es != null) PlayerPrefs.SetInt(SavedElementKey, (int)es.CurrentElement);
//            }

//            PlayerPrefs.Save();
//            Debug.Log("存档成功！坐标和元素已保存。");
//        }

//        public bool HasCheckpoint() => PlayerPrefs.HasKey(SavedSceneKey);

//        public void ClearCheckpoint()
//        {
//            PlayerPrefs.DeleteKey(SavedSceneKey);
//            PlayerPrefs.DeleteKey(PosXKey);
//            PlayerPrefs.DeleteKey(PosYKey);
//            PlayerPrefs.DeleteKey(SavedElementKey);
//            PlayerPrefs.Save();
//            IsLoadingFromSave = false;
//        }

//        // 🌟 核心大改：用协程强制加载并等待！
//        public void RespawnAtCheckpoint()
//        {
//            if (!HasCheckpoint()) return;

//            Time.timeScale = 1f;
//            int targetScene = PlayerPrefs.GetInt(SavedSceneKey, 1);
//            Debug.Log($"🚀 启动协程加载场景，BuildIndex = {targetScene}");

//            // 直接启动协程去加载
//            StartCoroutine(LoadAndRestoreRoutine(targetScene));
//        }

//        private System.Collections.IEnumerator LoadAndRestoreRoutine(int sceneIndex)
//        {
//            // 异步加载场景
//            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneIndex);

//            // 等待场景彻底加载完毕
//            while (!asyncLoad.isDone)
//            {
//                yield return null;
//            }

//            Debug.Log("🔥 协程检测到场景加载完毕！开始恢复...");

//            // 等一帧，确保新场景里的物体都执行完了 Start()
//            yield return null;

//            float savedX = PlayerPrefs.GetFloat(PosXKey, 0f);
//            float savedY = PlayerPrefs.GetFloat(PosYKey, 0f);
//            Vector3 savedPos = new Vector3(savedX, savedY, 0f);

//            // 1. 恢复存档点视觉
//            Checkpoint[] allCheckpoints = FindObjectsOfType<Checkpoint>();
//            activeCheckpoint = null;
//            foreach (Checkpoint cp in allCheckpoints)
//            {
//                if (Vector3.Distance(cp.transform.position, savedPos) < 0.5f)
//                {
//                    cp.SetActiveState(true);
//                    activeCheckpoint = cp;
//                }
//                else
//                {
//                    cp.SetActiveState(false);
//                }
//            }

//            // 2. 传送玩家并恢复颜色
//            SlimeController player = FindObjectOfType<SlimeController>();
//            if (player != null)
//            {
//                // 1. 先传送
//                player.UnfreezeAtPosition(savedPos);
//                Debug.Log($"✅ 玩家已传送至 {savedPos}");

//                // 2. 恢复元素
//                if (PlayerPrefs.HasKey(SavedElementKey))
//                {
//                    int savedElementInt = PlayerPrefs.GetInt(SavedElementKey, 0);
//                    ElementType savedElement = (ElementType)savedElementInt;

//                    ElementState es = player.GetComponent<ElementState>();
//                    if (es != null)
//                    {
//                        // 🌟 核心修复：强行赋值，并调用 UpdateColor
//                        es.SetElement(savedElement);
//                        es.UpdateColor(); // 强制刷新图像颜色
//                        Debug.Log($"🎨 尝试恢复颜色为：{savedElement}");

//                        // 🌟 终极杀招：如果它还是被覆盖，我们等 0.1 秒再强制设一次
//                        StartCoroutine(ForceElementNextFrame(player, savedElement));
//                    }
//                }
//            }
//            else
//            {
//                Debug.LogError("❌ 没找到 SlimeController！");
//            }
//        }

//        private System.Collections.IEnumerator ForceElementNextFrame(SlimeController player, ElementType element)
//        {
//            // 等 0.05 秒，确保场景里所有的 Start 都跑完了
//            yield return new WaitForSeconds(0.05f);

//            if (player != null)
//            {
//                ElementState es = player.GetComponent<ElementState>();
//                if (es != null && es.CurrentElement != element)
//                {
//                    es.SetElement(element);
//                    es.UpdateColor();
//                    Debug.Log($"🔥 补刀成功，强制恢复颜色为：{element}");
//                }
//            }
//        }

//        // 这个事件只用于主菜单点“继续游戏”时的初始化，回档不再用它
//        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
//        {
//            if (scene.buildIndex == 0) return;

//            if (IsLoadingFromSave)
//            {
//                IsLoadingFromSave = false;
//                // 如果是从主菜单进来的，等一帧后走恢复逻辑
//                StartCoroutine(DelayRestore());
//            }
//        }

//        private System.Collections.IEnumerator DelayRestore()
//        {
//            yield return null;
//            float savedX = PlayerPrefs.GetFloat(PosXKey, 0f);
//            float savedY = PlayerPrefs.GetFloat(PosYKey, 0f);
//            Vector3 savedPos = new Vector3(savedX, savedY, 0f);

//            SlimeController player = FindObjectOfType<SlimeController>();
//            if (player != null) player.UnfreezeAtPosition(savedPos);
//        }
//    }
//}