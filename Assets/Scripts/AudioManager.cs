using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [Header("背景音乐")]
    public AudioClip startPhaseBGM;    // 第一阶段背景音乐
    public AudioClip middlePhaseBGM;   // 第二阶段背景音乐
    public AudioClip endPhaseBGM;      // 第三阶段背景音乐

    [Header("背景音乐设置")]
    [Range(0f, 1f)]
    public float bgmVolume = 0.3f;
    [Range(0.5f, 2f)]
    public float bgmPitch = 1.0f;
    public bool bgmLoop = true;

    private AudioSource bgmSource;

    [Header("音效")]
    public AudioClip collectClip;
    public AudioClip jumpClip;
    public AudioClip hazardClip;
    public AudioClip victoryClip; // 胜利到达终点音效

    [Header("全局音量控制")]
    [Range(0f, 1f)]
    public float masterVolume = 1.0f; // 主音量（控制所有声音）
    [Range(0f, 1f)]
    public float sfxVolume = 1.0f; // 音效音量

    void Awake()
    {
        if (instance == null)
            instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);

        // 创建背景音乐AudioSource
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = bgmLoop;
        bgmSource.volume = bgmVolume * masterVolume; // 应用主音量
        bgmSource.pitch = bgmPitch;

        // 注册场景加载事件
        SceneManager.sceneLoaded += OnSceneLoaded;

        Debug.Log("AudioManager初始化完成");
    }

    void OnDestroy()
    {
        // 取消注册事件
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // 新增：场景加载时的回调
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"场景加载: {scene.name}, 当前音乐: {bgmSource.clip?.name}");

        // 重置到初始背景音乐
        ResetToInitialBGM(0.3f); // 使用较短的淡入时间
    }

    void Start()
    {
        PlayStartPhaseBGM();
    }

    // 新增：重置到初始背景音乐
    public void ResetToInitialBGM(float fadeDuration = 0.5f)
    {
        if (bgmSource == null) return;

        // 如果已经在播放初始音乐，不需要重置
        if (bgmSource.clip == startPhaseBGM && bgmSource.isPlaying)
        {
            Debug.Log("已经在播放初始音乐，跳过重置");
            return;
        }

        if (startPhaseBGM != null)
        {
            ChangeBGM(startPhaseBGM, fadeDuration);
            Debug.Log("重置到初始背景音乐");

            // 重置音调和音量到初始值
            ChangeBGMPitch(1.0f);
            ChangeBGMVolume(bgmVolume);
        }
        else if (middlePhaseBGM != null)
        {
            ChangeBGM(middlePhaseBGM, fadeDuration);
            Debug.Log("重置到Middle阶段音乐（作为初始音乐）");
        }
        else if (endPhaseBGM != null)
        {
            ChangeBGM(endPhaseBGM, fadeDuration);
            Debug.Log("重置到End阶段音乐（作为初始音乐）");
        }
        else
        {
            Debug.LogWarning("没有设置任何阶段背景音乐");
        }
    }

    // 播放Start阶段音乐
    public void PlayStartPhaseBGM()
    {
        if (startPhaseBGM != null)
        {
            PlayBGM(startPhaseBGM);
        }
        else if (bgmSource != null && bgmSource.clip != null)
        {
            // 如果没有指定Start阶段音乐，继续播放当前音乐
            bgmSource.Play();
        }
        else
        {
            Debug.LogWarning("Start阶段背景音乐未设置");
        }
    }

    public void PlayBGM(AudioClip clip = null)
    {
        if (bgmSource == null)
        {
            Debug.LogError("bgmSource为空！");
            return;
        }

        // 如果指定了音乐，设置并播放
        if (clip != null)
        {
            bgmSource.clip = clip;
        }

        // 如果还没有设置音乐，使用默认
        if (bgmSource.clip == null)
        {
            if (startPhaseBGM != null)
            {
                bgmSource.clip = startPhaseBGM;
            }
            else if (middlePhaseBGM != null)
            {
                bgmSource.clip = middlePhaseBGM;
            }
            else if (endPhaseBGM != null)
            {
                bgmSource.clip = endPhaseBGM;
            }
            else
            {
                Debug.LogWarning("没有可播放的背景音乐");
                return;
            }
        }

        bgmSource.loop = bgmLoop;
        bgmSource.volume = bgmVolume * masterVolume; // 应用主音量
        bgmSource.pitch = bgmPitch;
        bgmSource.Play();

        Debug.Log($"开始播放背景音乐: {bgmSource.clip.name}");
    }

    // 改变背景音乐
    public void ChangeBGM(AudioClip newBGM, float fadeDuration = 1.0f)
    {
        Debug.Log($"尝试切换背景音乐: 当前={bgmSource.clip?.name}, 新={newBGM?.name}");

        if (bgmSource == null)
        {
            Debug.LogError("bgmSource为空！");
            return;
        }

        if (newBGM == null)
        {
            Debug.LogError("新背景音乐为空！");
            return;
        }

        if (bgmSource.clip == newBGM && bgmSource.isPlaying)
        {
            Debug.Log("背景音乐已经是目标音乐，无需切换");
            return;
        }

        StartCoroutine(FadeChangeBGM(newBGM, fadeDuration));
    }

    // 渐变切换背景音乐
    private System.Collections.IEnumerator FadeChangeBGM(AudioClip newBGM, float fadeDuration)
    {
        // 淡出当前音乐
        float startVolume = bgmSource.volume;
        for (float t = 0; t < fadeDuration; t += Time.deltaTime)
        {
            bgmSource.volume = Mathf.Lerp(startVolume, 0, t / fadeDuration);
            yield return null;
        }
        bgmSource.Stop();

        // 切换音乐并淡入
        bgmSource.clip = newBGM;
        bgmSource.Play();

        for (float t = 0; t < fadeDuration; t += Time.deltaTime)
        {
            bgmSource.volume = Mathf.Lerp(0, bgmVolume * masterVolume, t / fadeDuration); // 应用主音量
            yield return null;
        }

        bgmSource.volume = bgmVolume * masterVolume; // 应用主音量
        Debug.Log($"背景音乐已切换为: {newBGM.name}");
    }

    // 改变背景音乐节奏
    public void ChangeBGMPitch(float pitch)
    {
        if (bgmSource != null)
        {
            bgmPitch = Mathf.Clamp(pitch, 0.5f, 2f);
            bgmSource.pitch = bgmPitch;
            Debug.Log($"背景音乐节奏改为: {pitch}");
        }
    }

    // 改变背景音乐音量（相对音量）
    public void ChangeBGMVolume(float volume)
    {
        if (bgmSource != null)
        {
            bgmVolume = Mathf.Clamp(volume, 0f, 1f);
            bgmSource.volume = bgmVolume * masterVolume; // 应用主音量
            Debug.Log($"背景音乐相对音量改为: {volume} (实际音量: {bgmSource.volume})");
        }
    }

    // 暂停背景音乐
    public void PauseBGM()
    {
        if (bgmSource != null && bgmSource.isPlaying)
        {
            bgmSource.Pause();
            Debug.Log("背景音乐已暂停");
        }
    }

    // 恢复背景音乐
    public void ResumeBGM()
    {
        if (bgmSource != null && !bgmSource.isPlaying)
        {
            bgmSource.UnPause();
            Debug.Log("背景音乐已恢复");
        }
    }

    // 停止背景音乐
    public void StopBGM()
    {
        if (bgmSource != null)
        {
            bgmSource.Stop();
            Debug.Log("背景音乐已停止");
        }
    }

    // ========== 新增：全局音量控制方法 ==========

    // 设置主音量（控制所有声音）
    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp(volume, 0f, 1f);
        UpdateAllVolumes();
        Debug.Log($"主音量设置为: {masterVolume}");
    }

    // 设置音效音量
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp(volume, 0f, 1f);
        Debug.Log($"音效音量设置为: {sfxVolume}");
    }

    // 设置背景音乐音量
    public void SetBGMVolume(float volume)
    {
        bgmVolume = Mathf.Clamp(volume, 0f, 1f);
        if (bgmSource != null)
        {
            bgmSource.volume = bgmVolume * masterVolume; // 应用主音量
        }
        Debug.Log($"背景音乐相对音量设置为: {bgmVolume} (实际音量: {bgmSource?.volume})");
    }

    // 更新所有音量
    private void UpdateAllVolumes()
    {
        if (bgmSource != null)
        {
            bgmSource.volume = bgmVolume * masterVolume;
        }
    }

    // ========== 音效播放方法（已集成音量控制） ==========

    // 播放音效的通用方法
    public void PlaySound(AudioClip clip, Vector3 position, float volume = 1.0f)
    {
        if (clip != null)
        {
            float finalVolume = volume * sfxVolume * masterVolume; // 应用音效音量和主音量
            AudioSource.PlayClipAtPoint(clip, position, finalVolume);
            Debug.Log($"播放音效: {clip.name} 在位置: {position} 最终音量: {finalVolume}");
        }
        else
        {
            Debug.LogWarning("尝试播放空的音效文件");
        }
    }

    public void PlaySound(AudioClip clip, float volume = 1.0f)
    {
        if (clip != null)
        {
            float finalVolume = volume * sfxVolume * masterVolume; // 应用音效音量和主音量
            AudioSource.PlayClipAtPoint(clip, Vector3.zero, finalVolume);
            Debug.Log($"播放音效: {clip.name} 最终音量: {finalVolume}");
        }
        else
        {
            Debug.LogWarning("尝试播放空的音效文件");
        }
    }

    // 专门播放胜利音效的方法
    public void PlayVictorySound()
    {
        if (victoryClip != null)
        {
            PlaySound(victoryClip, 1.0f);
            Debug.Log("播放胜利音效");
        }
        else
        {
            Debug.LogWarning("胜利音效未设置。请在AudioManager的Inspector中设置Victory Clip");
        }
    }

    // 播放收集音效
    public void PlayCollectSound()
    {
        if (collectClip != null)
        {
            PlaySound(collectClip, 0.8f);
        }
    }

    // 播放跳跃音效
    public void PlayJumpSound()
    {
        if (jumpClip != null)
        {
            PlaySound(jumpClip, 0.7f);
        }
    }

    // 播放危险音效
    public void PlayHazardSound()
    {
        if (hazardClip != null)
        {
            PlaySound(hazardClip, 1.0f);
        }
    }
}