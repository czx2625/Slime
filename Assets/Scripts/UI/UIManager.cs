using SlimePuzzle.Audio;
using SlimePuzzle.Checkpoint;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


namespace SlimePuzzle.UI
{
    public class UIManager : MonoBehaviour
    {

        public bool IsPanelOpen => pausePanel.activeSelf || gameOverPanel.activeSelf || victoryPanel.activeSelf;
        public static UIManager Instance { get; private set; }

        [Header("关卡配置 Level Settings")]
        public int totalLevels = 5;
        private int currentLevelIndex;
        private const string SavedLevelKey = "SavedLevel";

        // ================== UI Panels ==================
        [Header("UI Panels 面板")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject victoryPanel;

        // ================== 主菜单按钮 ==================
        [Header("Main Menu Buttons 主菜单按钮")]
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueGameButton;
        [SerializeField] private Button mainMenuSettingsButton;
        [SerializeField] private Button quitGameButton;

        // ================== 设置按钮 ==================
        [Header("Settings Buttons 设置按钮")]
        [SerializeField] private Button settingsBackButton;

        // ================== 暂停按钮 ==================
        [Header("Pause Buttons 暂停按钮")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseSettingsButton;
        [SerializeField] private Button pauseRollbackButton;
        [SerializeField] private Button pauseMainMenuButton;
        [SerializeField] private Button pausePanCameraButton; // 环视按钮

        // ================== 失败按钮 ==================
        [Header("Game Over Buttons 失败按钮")]
        [SerializeField] private Button gameOverRestartButton;
        [SerializeField] private Button gameOverRollbackButton;
        [SerializeField] private Button gameOverMainMenuButton;

        // ================== 胜利按钮 ==================
        [Header("Victory Buttons 胜利按钮")]
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button victoryRestartButton;
        [SerializeField] private Button victoryMainMenuButton;

        // ================== UI 文本 ==================
        [Header("UI Text 文本")]
        [SerializeField] private TMP_Text victoryTitleText;
        [SerializeField] private TMP_Text victoryMessageText;
        [SerializeField] private Animator titleAnimator;
        [SerializeField] private string titleAnimationTrigger = "Show";

        // ================== 星星 UI ==================
        [Header("HUD Stars 游戏内星星 (从左到右)")]
        [SerializeField] private Image[] hudStarImages;

        [Header("Victory Stars 结算星星 (从左到右)")]
        [SerializeField] private Image[] victoryStarImages;

        [Header("Star Colors 星星颜色")]
        [SerializeField] private Color greyColor = new Color(0.25f, 0.25f, 0.25f);
        [SerializeField] private Color goldColor = new Color(1f, 0.84f, 0f);
        private int collectedCount;

        // ================== 音频 ==================
        [Header("BGM Background Music 背景音乐")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioClip bgmClip;

        [Header("SFX Sound Effects 音效")]
        [SerializeField] private AudioSource[] sfxSources;
        [Range(0f, 1f)][SerializeField] private float masterVolume = 1f;

        private const string BGMVolumeKey = "BGMVolume";
        private const string SFXVolumeKey = "SFXVolume";
        private float bgmVolume = 1f;
        private float sfxVolume = 1f;

        [Header("Key UI 钥匙界面")]
        [SerializeField] private GameObject keyImage; // 左上角的钥匙图标
        private bool hasKey = false;

        // 供 GoalDoor 查询是否有钥匙
        public bool HasKey()
        {
            return hasKey;
        }

        // ================== 设置滑块 ==================
        [Header("Settings Sliders 音量滑块")]
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private Slider sfxSlider;

        // ================== 内部状态 ==================
        private bool isPaused;
        private bool settingsOpenedFromPause;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            InitializeAudio();
        }

        private void Start()
        {
            InitializeSettings();
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        private void Update()
        {
            if (CameraFollow.Instance != null && CameraFollow.Instance.IsPanning)
            {
                //新增：环视时按 C 键退出环视并恢复暂停面板
                if (Input.GetKeyDown(KeyCode.C))
                {
                    CameraFollow.Instance.StopPanning();
                    Time.timeScale = 1f; // 恢复游戏
                    isPaused = false;
                    if (pausePanel != null) pausePanel.SetActive(false);
                    return;
                }
            }

            bool menuPressed = Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.Escape);

            if (menuPressed)
            {
                // 1. 如果摄像机正在环视，按 X 或 ESC 退出环视并恢复暂停面板
                if (CameraFollow.Instance != null && CameraFollow.Instance.IsPanning)
                {
                    CameraFollow.Instance.StopPanning();
                    if (pausePanel != null) pausePanel.SetActive(true);
                    return;
                }

                // 2. 如果设置面板开着，优先关闭设置
                if (settingsPanel != null && settingsPanel.activeSelf)
                {
                    CloseSettings();
                    return;
                }

                // 3. 主菜单不响应
                if (SceneManager.GetActiveScene().buildIndex == 0) return;

                // 4. 结算界面开着时不响应
                if (gameOverPanel != null && gameOverPanel.activeSelf) return;
                if (victoryPanel != null && victoryPanel.activeSelf) return;

                if (isPaused) ResumeGame();
                else PauseGame();
            }
        }

      
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            currentLevelIndex = scene.buildIndex;
            Time.timeScale = 1f;
            isPaused = false;

            if (scene.buildIndex == 0)
            {
                ShowMainMenu();
            }
            else
            {
                HideAllPanels();
                // 记录进度
                if (scene.buildIndex <= totalLevels)
                {
                    PlayerPrefs.SetInt(SavedLevelKey, scene.buildIndex);
                    PlayerPrefs.Save();
                }

                ResetStars();
                ResetKey();

                // 恢复场景中的星星收集物
                StarCollectible[] stars = FindObjectsOfType<StarCollectible>(true);
                foreach (StarCollectible star in stars)
                {
                    if (star != null) star.RestoreStar();
                }

                // 显示 HUD 星星
                foreach (var star in hudStarImages)
                {
                    if (star != null) star.gameObject.SetActive(true);
                }


            }
        }

        private void HideAllPanels()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
        }

        // =========================================================
        // 主菜单逻辑
        // =========================================================
        public void ShowMainMenu()
        {
            HideAllPanels();
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);

            if (continueGameButton != null)
                continueGameButton.interactable = PlayerPrefs.HasKey(SavedLevelKey);

            if (titleAnimator != null && !string.IsNullOrEmpty(titleAnimationTrigger))
                titleAnimator.SetTrigger(titleAnimationTrigger);
        }

        //新增：从主菜单开始新游戏，清除存档点数据

        public void StartNewGame()
        {
            // 改成 ClearCheckpoint()
            if (CheckpointManager.Instance != null) CheckpointManager.Instance.ClearCheckpoint();
            Time.timeScale = 1f;
            SceneManager.LoadScene(1);
        }

        public void ContinueGame()
        {
            // 改成 HasCheckpoint()
            if (!CheckpointManager.Instance.HasCheckpoint()) return;

            CheckpointManager.Instance.IsLoadingFromSave = true;
            Time.timeScale = 1f;
            int savedScene = PlayerPrefs.GetInt("SavedScene", 1);
            SceneManager.LoadScene(savedScene);
        }

        // =========================================================
        // 设置面板逻辑
        // =========================================================
        public void OpenSettings()
        {
            settingsOpenedFromPause = isPaused || (pausePanel != null && pausePanel.activeSelf);
            HideAllPanels();
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void CloseSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);

            if (settingsOpenedFromPause)
            {
                if (pausePanel != null) pausePanel.SetActive(true);
            }
            else
            {
                if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
            }
        }

        // =========================================================
        // 暂停与环视逻辑
        // =========================================================
        public void PauseGame()
        {
            if (SceneManager.GetActiveScene().buildIndex == 0) return;
            if (gameOverPanel != null && gameOverPanel.activeSelf) return;
            if (victoryPanel != null && victoryPanel.activeSelf) return;

            isPaused = true;
            Time.timeScale = 0f;
            HideAllPanels();

            // 检查是否有存档点，决定回档按钮是否显示
            if (pauseRollbackButton != null && CheckpointManager.Instance != null)
            {
                pauseRollbackButton.gameObject.SetActive(CheckpointManager.Instance.HasCheckpoint());
            }

            if (pausePanel != null) pausePanel.SetActive(true);
        }

        public void ResumeGame()
        {
            isPaused = false;
            Time.timeScale = 1f;
            HideAllPanels();
            if (CameraFollow.Instance != null && CameraFollow.Instance.IsPanning)
            {
                CameraFollow.Instance.StopPanning();
            }
        }

        public void StartPanCamera()
        {
            if (pausePanel != null) pausePanel.SetActive(false); // 隐藏面板避免挡视线
            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.StartPanning();
            }
        }

        // =========================================================
        // 回档与重开
        // =========================================================
        //public void ReturnToCheckpoint()
        //{
        //    Time.timeScale = 1f;
        //    isPaused = false;
        //    HideAllPanels(); 

        //    if (CheckpointManager.Instance != null)
        //        CheckpointManager.Instance.RespawnAtCheckpoint();
        //    else
        //        RestartGame();
        //}
        public void ReturnToCheckpoint()
        {
            Debug.Log("👉 按钮被点击了！准备回档。");

            if (CheckpointManager.Instance == null)
            {
                Debug.LogError("❌ 严重错误：场景里找不到 CheckpointManager！");
                return;
            }

            if (!CheckpointManager.Instance.HasCheckpoint())
            {
                Debug.LogError("❌ 回档失败：PlayerPrefs 里没有存档数据！");
                return;
            }

            Debug.Log("🚀 一切正常，开始执行回档加载！");

            Time.timeScale = 1f;
            isPaused = false;
            HideAllPanels();

            // 这里才是真正呼叫管理器干活的地方
            CheckpointManager.Instance.RespawnAtCheckpoint();
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            isPaused = false;
            if (CheckpointManager.Instance != null) CheckpointManager.Instance.ClearCheckpoint();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void QuitToMainMenu()
        {
            Time.timeScale = 1f;
            isPaused = false;
            SceneManager.LoadScene(0);
        }

        public void QuitGame()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

       

        // =========================================================
        // 胜利结算与炫酷动画
        // =========================================================
        public void ShowVictoryPanel()
        {
            isPaused = true;
            Time.timeScale = 0f;
            HideAllPanels();
            if (victoryPanel != null) victoryPanel.SetActive(true);

            int currentIndex = SceneManager.GetActiveScene().buildIndex;
            bool isFinalLevel = currentIndex >= totalLevels;

            if (isFinalLevel)
            {
                if (victoryTitleText != null) victoryTitleText.text = "游戏通关！";
                if (victoryMessageText != null) victoryMessageText.text = "恭喜完成了全部关卡！";
            }
            else
            {
                if (victoryTitleText != null) victoryTitleText.text = "关卡完成！";
                if (victoryMessageText != null) victoryMessageText.text = "准备好挑战下一关了吗？";
            }

            StartCoroutine(VictorySequence(isFinalLevel));
        }

        private IEnumerator VictorySequence(bool isFinalLevel)
        {
            // 1. 初始化：清空胜利星星颜色，隐藏所有按钮
            foreach (var star in victoryStarImages)
            {
                if (star != null)
                {
                    star.color = greyColor;
                    // ⚠️ 注意：这里把之前强行设置 localScale = Vector3.one 的代码删掉，保留你在面板里调好的原始大小
                }
            }

            if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(false);
            if (victoryRestartButton != null) victoryRestartButton.gameObject.SetActive(false);
            if (victoryMainMenuButton != null) victoryMainMenuButton.gameObject.SetActive(false);

            // 2. 依次点亮星星 (间隔 0.5 秒)
            int count = Mathf.Min(collectedCount, victoryStarImages.Length);
            for (int i = 0; i < count; i++)
            {
                if (victoryStarImages[i] != null)
                {
                    StartCoroutine(PopStar(victoryStarImages[i]));
                }
                yield return new WaitForSecondsRealtime(0.5f);
            }

            // 3. 星星全部变化完后，等待 0.2 秒，按钮从小变大
            yield return new WaitForSecondsRealtime(0.2f);

            if (isFinalLevel)
            {
                if (victoryMainMenuButton != null) StartCoroutine(PopButton(victoryMainMenuButton));
            }
            else
            {
                if (nextLevelButton != null) StartCoroutine(PopButton(nextLevelButton));
                if (victoryRestartButton != null) StartCoroutine(PopButton(victoryRestartButton));
            }
        }

        // 星星单次弹出动画：变黄 + 放大 1.2 倍 + 恢复（基于原始大小）
        private IEnumerator PopStar(Image starImage)
        {
            Transform starT = starImage.transform;

            // 🌟 核心修复：先记录你在 Unity 面板里调好的原始大小
            Vector3 originalScale = starT.localScale;

            starImage.color = goldColor;

            // 放大到原始大小的 1.2 倍
            float timer = 0f;
            while (timer < 0.2f)
            {
                timer += Time.unscaledDeltaTime;
                starT.localScale = Vector3.Lerp(originalScale, originalScale * 1.2f, timer / 0.2f);
                yield return null;
            }

            // 恢复到原始大小
            timer = 0f;
            while (timer < 0.3f)
            {
                timer += Time.unscaledDeltaTime;
                starT.localScale = Vector3.Lerp(originalScale * 1.2f, originalScale, timer / 0.3f);
                yield return null;
            }
            starT.localScale = originalScale;
        }

        // 按钮从小变大的动画（基于原始大小）
        private IEnumerator PopButton(Button btn)
        {
            Transform btnT = btn.transform;

            // 🌟 核心修复：先记录按钮的原始大小
            Vector3 originalScale = btnT.localScale;

            btn.gameObject.SetActive(true);
            btnT.localScale = Vector3.zero; // 初始设为 0（看不见）

            float timer = 0f;
            while (timer < 0.3f)
            {
                timer += Time.unscaledDeltaTime;
                // 从 0 放大到原始大小
                btnT.localScale = Vector3.Lerp(Vector3.zero, originalScale, timer / 0.3f);
                yield return null;
            }
            btnT.localScale = originalScale;
        }

        public void NextLevel()
        {
            int currentIndex = SceneManager.GetActiveScene().buildIndex;
            if (currentIndex >= totalLevels) return;

            PlayerPrefs.SetInt(SavedLevelKey, currentIndex + 1);
            PlayerPrefs.Save();
            Time.timeScale = 1f;
            SceneManager.LoadScene(currentIndex + 1);
        }

        // =========================================================
        // 失败界面
        // =========================================================
        public void ShowGameOverPanel()
        {
            isPaused = true;
            Time.timeScale = 0f;
            HideAllPanels();
            if (gameOverPanel != null) gameOverPanel.SetActive(true);

            if (gameOverRollbackButton != null && CheckpointManager.Instance != null)
            {
                gameOverRollbackButton.gameObject.SetActive(CheckpointManager.Instance.HasCheckpoint());
            }
        }

        // =========================================================
        // 星星收集控制
        // =========================================================
        public void ResetStars()
        {
            collectedCount = 0;
            foreach (var star in hudStarImages)
            {
                if (star != null) star.color = greyColor;
            }
        }

        public void CollectStar()
        {
            if (collectedCount >= hudStarImages.Length) return;

            if (hudStarImages[collectedCount] != null)
            {
                hudStarImages[collectedCount].color = goldColor;
            }
            collectedCount++;
        }

        public int GetCollectedCount() { return collectedCount; }

        // =========================================================
        // 音频系统
        // =========================================================
        private void InitializeAudio()
        {
            sfxVolume = PlayerPrefs.GetFloat(SFXVolumeKey, 1f);
            AudioListener.volume = masterVolume;

            // 移除原本 UIManager 里播放 BGM 的代码，全交给 AudioManager 了

            ApplySFXVolume();
        }

        private void InitializeSettings()
        {
            if (bgmSlider != null)
            {
                bgmSlider.minValue = 0f;
                bgmSlider.maxValue = 1f;
                bgmSlider.SetValueWithoutNotify(bgmVolume);
                bgmSlider.onValueChanged.RemoveListener(SetBGMVolume);
                bgmSlider.onValueChanged.AddListener(SetBGMVolume);
            }

            if (sfxSlider != null)
            {
                sfxSlider.minValue = 0f;
                sfxSlider.maxValue = 1f;
                sfxSlider.SetValueWithoutNotify(sfxVolume);
                sfxSlider.onValueChanged.RemoveListener(SetSFXVolume);
                sfxSlider.onValueChanged.AddListener(SetSFXVolume);
            }
        }

        public void SetBGMVolume(float value)
        {
            // UIManager 自己不处理，直接让 AudioManager 去调音量并存档
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetBGMVolume(value);
            }
        }

        public void SetSFXVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            ApplySFXVolume();
            PlayerPrefs.SetFloat(SFXVolumeKey, sfxVolume);
            PlayerPrefs.Save();
        }

        private void ApplySFXVolume()
        {
            if (sfxSources == null) return;
            foreach (AudioSource source in sfxSources)
            {
                if (source != null) source.volume = sfxVolume;
            }
        }
        public void SelectFirstButton(GameObject panel)
        {
            UnityEngine.UI.Button[] buttons = panel.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            if (buttons.Length > 0)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(buttons[0].gameObject);
            }
        }

        private System.Collections.IEnumerator SelectNextFrame(GameObject panel)
        {
            // 等待一帧，确保面板已经 SetActive(true) 激活了，UI 元素才存在
            yield return null;
            SelectFirstButton(panel);
        }

        public void CollectKey()
        {
            hasKey = true;
            if (keyImage != null) keyImage.SetActive(true); // 点亮左上角图标
            Debug.Log("获得钥匙！");
        }

        // 重置钥匙（一定要在 OnSceneLoaded 里调用，防止跨关卡带着钥匙）
        public void ResetKey()
        {
            hasKey = false;
            if (keyImage != null) keyImage.SetActive(false);
        }
    }
}