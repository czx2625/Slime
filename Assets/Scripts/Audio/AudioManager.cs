using UnityEngine;
using SlimePuzzle.Element;

namespace SlimePuzzle.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        // =====================================================
        // 🌟 新增：BGM 专属控制区
        // =====================================================
        [Header("BGM Background Music 背景音乐")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioClip bgmClip;
        private const string BGMVolumeKey = "BGMVolume";
        private float bgmVolume = 1f;

        // =====================================================
        // 原有元素音效数据
        // =====================================================
        [System.Serializable]
        public class ElementAudioSet
        {
            public ElementType element;
            public AudioClip moveClip;
            public AudioClip jumpClip;
            public AudioClip landClip;
            public AudioClip transformClip;
        }
        [SerializeField] private ElementAudioSet[] audioSets;

        [Header("原有音频播放器")]
        [SerializeField] private AudioSource moveSource; // 负责循环脚步声
        [SerializeField] private AudioSource sfxSource;  // 负责核心需要打断的音效

        [Header("游戏结果音效")]
        [SerializeField] private AudioClip failureClip;
        [SerializeField] private AudioClip victoryClip;

        // =====================================================
        // 🌟 新增：8个自动生成的音效池
        // =====================================================
        private AudioSource[] sfxPool;
        private int poolSize = 8; // 想要多少个就写多少

        private ElementType currentMoveElement;

        private void Awake()
        {
            // 1. 单例与防销毁
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            // 2. 初始化 BGM
            bgmVolume = PlayerPrefs.GetFloat(BGMVolumeKey, 1f);
            if (bgmSource != null)
            {
                bgmSource.loop = true;
                bgmSource.playOnAwake = false;
                if (bgmClip != null) bgmSource.clip = bgmClip;
                bgmSource.volume = bgmVolume;
                if (!bgmSource.isPlaying) bgmSource.Play();
            }

            // 3. 初始化原有播放器
            if (moveSource != null) { moveSource.loop = true; moveSource.playOnAwake = false; }
            if (sfxSource != null) { sfxSource.loop = false; sfxSource.playOnAwake = false; }

            // 4. 🌟 核心：代码动态生成 8 个播放器！
            sfxPool = new AudioSource[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                AudioSource newSource = gameObject.AddComponent<AudioSource>();
                newSource.playOnAwake = false;
                newSource.loop = false;
                sfxPool[i] = newSource;
            }
        }

        // =====================================================
        // 🌟 核心方法：从池子里找一个空闲的播放器播声音
        // =====================================================
        public void PlaySFX(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;

            // 遍历 8 个播放器，找空闲的
            foreach (AudioSource source in sfxPool)
            {
                if (!source.isPlaying)
                {
                    source.clip = clip;
                    source.volume = volume;
                    source.Play();
                    return;
                }
            }

            // 如果 8 个全都在响（极端情况），强制用第 0 个打断播放
            sfxPool[0].Stop();
            sfxPool[0].clip = clip;
            sfxPool[0].volume = volume;
            sfxPool[0].Play();
        }

        // 提供给 UIManager 调用的 BGM 音量控制
        public void SetBGMVolume(float value)
        {
            bgmVolume = Mathf.Clamp01(value);
            if (bgmSource != null) bgmSource.volume = bgmVolume;
            PlayerPrefs.SetFloat(BGMVolumeKey, bgmVolume);
            PlayerPrefs.Save();
        }

        // =====================================================
        // 以下保留原有的核心逻辑
        // =====================================================

        private void PlaySfxInterrupt(AudioClip clip)
        {
            if (sfxSource == null || clip == null) return;
            sfxSource.Stop();
            sfxSource.clip = clip;
            sfxSource.Play();
        }

        private ElementAudioSet GetAudioSet(ElementType element)
        {
            if (audioSets == null) return null;
            foreach (ElementAudioSet set in audioSets)
            {
                if (set != null && set.element == element) return set;
            }
            return null;
        }

        public void UpdateMoveSound(bool isMoving, ElementType currentElement)
        {
            if (moveSource == null) return;
            if (!isMoving) { StopMoveSound(); return; }

            ElementAudioSet currentSet = GetAudioSet(currentElement);
            if (currentSet == null || currentSet.moveClip == null) { StopMoveSound(); return; }

            if (moveSource.clip != currentSet.moveClip)
            {
                moveSource.Stop();
                moveSource.clip = currentSet.moveClip;
                currentMoveElement = currentElement;
            }
            if (!moveSource.isPlaying) moveSource.Play();
        }

        public void StopMoveSound()
        {
            if (moveSource != null && moveSource.isPlaying) moveSource.Stop();
        }

        public void PlayJumpSound(ElementType element)
        {
            ElementAudioSet set = GetAudioSet(element);
            if (sfxSource == null || set == null || set.jumpClip == null) return;
            StopMoveSound();
            PlaySfxInterrupt(set.jumpClip); // 跳跃必须打断其他音效
        }

        public void PlayLandSound(ElementType element)
        {
            ElementAudioSet set = GetAudioSet(element);
            if (sfxSource == null || set == null || set.landClip == null) return;
            StopMoveSound();
            PlaySfxInterrupt(set.landClip); // 落地必须打断
        }

        public void PlayTransformSound(ElementType targetElement)
        {
            StopMoveSound();
            ElementAudioSet set = GetAudioSet(targetElement);
            if (set == null || set.transformClip == null) return;
            PlaySFX(set.transformClip, 1f); // 转换音效交给池子播放
        }

        public void PlayFailureSound()
        {
            StopMoveSound();
            if (failureClip != null) PlaySFX(failureClip, 1f);
        }

        public void PlayVictorySound()
        {
            StopMoveSound();
            if (victoryClip != null) PlaySFX(victoryClip, 1f);
        }

        // ==========================================
        // 存档与UI音效
        // ==========================================
        [Header("存档与UI音效")]
        [SerializeField] private AudioClip saveSuccessClip;
        [SerializeField] private AudioClip saveFailClip;
        [SerializeField] private AudioClip doorLockedClip;
        [SerializeField] private AudioClip uiHoverClip;
        [SerializeField] private AudioClip uiClickClip;

        public void PlaySaveSuccess() => PlaySFX(saveSuccessClip, 1f);
        public void PlaySaveFail() => PlaySFX(saveFailClip, 1f);
        public void PlayDoorLocked() => PlaySFX(doorLockedClip, 1f);
        public void PlayUIHover() => PlaySFX(uiHoverClip, 0.5f);
        public void PlayUIClick() => PlaySFX(uiClickClip, 0.7f);
    }
}