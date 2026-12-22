using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("收集设置")]
    public int totalCoins = 0;
    public int collectedCoins = 0;
    private bool playerAtFinish = false; // 标记玩家是否在终点
    private GameObject currentVictoryEffect; // 保存当前正在播放的胜利特效

    [Header("UI管理器引用")]
    public UIManager uiManager;

    public enum LevelPhase { Start, Middle, End }

    [Header("关卡节奏控制")]
    private LevelPhase currentPhase = LevelPhase.Start;
    private bool phaseChanged = false;
    public int middlePhaseThreshold = 6; // 进入Middle阶段需要收集的金币数量

    [Header("阶段事件设置")]
    public GameObject[] platformsToActivateInMiddle; // Middle阶段要激活的移动平台
    public string middlePhaseHint = "躲避陷阱到达终点！"; // Middle阶段的提示信息

    public static GameManager instance;

    // 新增：优化变量
    private bool hasCalculatedTotalCoins = false; // 避免重复计算金币总数
    private Collectible[] allCollectiblesCache;   // 缓存所有收集物
    private float lastCoinCheckTime;              // 上次检查金币时间
    private bool isVictoryEffectPlaying = false;  // 记录胜利特效是否在播放
    private bool isPhaseCheckDelayed = false;     // 防止阶段检查过于频繁

    void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }

    void Start()
    {
        Debug.Log("GameManager启动");

        if (uiManager == null)
        {
            uiManager = FindObjectOfType<UIManager>();
            Debug.Log($"查找到UIManager: {uiManager != null}");
        }

        // 检查AudioManager - 优化：避免频繁访问静态实例
        if (AudioManager.instance == null)
        {
            Debug.LogError("AudioManager.instance 为 null! 请确保场景中有AudioManager对象");
        }

        // 初始化关卡阶段
        InitializeLevelPhase();

        // 初始化移动平台状态
        InitializePlatformsForStageControl();

        // 优化：延迟计算金币总数，避免在Start中立即查找所有对象
        StartCoroutine(DelayedCoinCalculation());

        UpdateUI();
    }

    // 新增：延迟计算金币的协程
    private IEnumerator DelayedCoinCalculation()
    {
        // 等待一帧，确保所有对象都已初始化
        yield return null;
        CalculateTotalCoins();
    }

    // 新增：初始化平台状态
    void InitializePlatformsForStageControl()
    {
        if (platformsToActivateInMiddle != null && platformsToActivateInMiddle.Length > 0)
        {
            foreach (GameObject platform in platformsToActivateInMiddle)
            {
                if (platform != null)
                {
                    // 确保平台对象是激活的（可见）
                    platform.SetActive(true);

                    // 获取MovingPlatform组件并设置为静止
                    MovingPlatform movingPlatform = platform.GetComponent<MovingPlatform>();
                    if (movingPlatform != null)
                    {
                        // 强制设置平台静止在起点
                        movingPlatform.SetActivated(false);
                        platform.transform.position = movingPlatform.startPoint;

                        Debug.Log($"初始化移动平台: {platform.name}，设置为静止状态");
                    }
                }
            }
            Debug.Log($"已初始化 {platformsToActivateInMiddle.Length} 个移动平台为静止状态");
        }
    }

    // 新增：初始化关卡阶段
    void InitializeLevelPhase()
    {
        currentPhase = LevelPhase.Start;
        UpdatePhaseDisplay();
        Debug.Log($"关卡阶段初始化: {currentPhase}");
    }

    // 新增：更新阶段显示
    void UpdatePhaseDisplay()
    {
        if (uiManager != null)
        {
            uiManager.SetPhaseText(currentPhase.ToString());
        }
    }

    // 新增：检查并更新关卡阶段 - 添加频率限制
    void CheckAndUpdatePhase()
    {
        // 防止过于频繁的阶段检查
        if (isPhaseCheckDelayed) return;

        LevelPhase newPhase = currentPhase;

        if (collectedCoins < middlePhaseThreshold)
        {
            newPhase = LevelPhase.Start;
        }
        else if (collectedCoins >= middlePhaseThreshold && collectedCoins < totalCoins)
        {
            newPhase = LevelPhase.Middle;
        }
        else if (collectedCoins >= totalCoins && totalCoins > 0)
        {
            newPhase = LevelPhase.End;
        }

        // 如果阶段发生变化
        if (newPhase != currentPhase)
        {
            currentPhase = newPhase;
            phaseChanged = true;
            UpdatePhaseDisplay();

            // 使用协程延迟触发事件，避免在同一帧执行多个操作
            StartCoroutine(DelayedPhaseEvents());
        }

        // 设置延迟检查标记
        StartCoroutine(PhaseCheckDelay());
    }

    // 新增：阶段检查延迟协程
    private IEnumerator PhaseCheckDelay()
    {
        isPhaseCheckDelayed = true;
        yield return new WaitForSeconds(0.5f);
        isPhaseCheckDelayed = false;
    }

    // 修改：延迟触发阶段事件
    private IEnumerator DelayedPhaseEvents()
    {
        // 等待一小段时间，避免帧卡顿
        yield return new WaitForSeconds(0.1f);
        TriggerPhaseEvents();
    }

    // 修改：触发阶段事件 - 全部使用AudioManager中的音乐
    void TriggerPhaseEvents()
    {
        Debug.Log($"进入新阶段: {currentPhase}");

        switch (currentPhase)
        {
            case LevelPhase.Middle:
                // 1. 改变背景音乐 - 使用AudioManager中的音乐
                if (AudioManager.instance != null)
                {
                    // 先检查middlePhaseBGM，如果没有则使用endPhaseBGM作为备用
                    if (AudioManager.instance.middlePhaseBGM != null)
                    {
                        AudioManager.instance.ChangeBGM(AudioManager.instance.middlePhaseBGM, 1.0f);
                        Debug.Log("切换到Middle阶段背景音乐");
                    }
                    else if (AudioManager.instance.endPhaseBGM != null)
                    {
                        // 如果没有middlePhaseBGM，使用endPhaseBGM
                        AudioManager.instance.ChangeBGM(AudioManager.instance.endPhaseBGM, 1.0f);
                        Debug.Log("切换到Middle阶段背景音乐（使用End阶段音乐作为备用）");
                    }
                    else
                    {
                        Debug.LogWarning("AudioManager中没有设置阶段音乐");
                    }
                }

                // 2. 激活移动平台
                ActivatePlatformsInMiddlePhase();

                // 3. 触发屏幕提示
                if (uiManager != null)
                {
                    uiManager.ShowHint(middlePhaseHint, 3f);
                }
                break;

            case LevelPhase.End:
                // 1. 改变背景音乐 - 使用AudioManager中的音乐
                if (AudioManager.instance != null && AudioManager.instance.endPhaseBGM != null)
                {
                    AudioManager.instance.ChangeBGM(AudioManager.instance.endPhaseBGM, 1.0f);
                    Debug.Log("切换到End阶段背景音乐");
                }

                // 2. 可选：改变音乐节奏
                if (AudioManager.instance != null)
                {
                    AudioManager.instance.ChangeBGMPitch(1.2f); // 加快节奏
                    Debug.Log("End阶段音乐节奏加快");
                }
                break;
        }

        phaseChanged = false;
    }

    // 修改：激活Middle阶段的移动平台
    void ActivatePlatformsInMiddlePhase()
    {
        if (platformsToActivateInMiddle != null && platformsToActivateInMiddle.Length > 0)
        {
            // 首先，确保所有平台在开始时都是静止的
            foreach (GameObject platform in platformsToActivateInMiddle)
            {
                if (platform != null)
                {
                    // 确保平台对象是激活的（可见）
                    platform.SetActive(true);

                    // 获取MovingPlatform组件
                    MovingPlatform movingPlatform = platform.GetComponent<MovingPlatform>();
                    if (movingPlatform != null)
                    {
                        // 确保平台在Start阶段是静止的
                        movingPlatform.SetActivated(false);
                        platform.transform.position = movingPlatform.startPoint;

                        Debug.Log($"准备激活的移动平台: {platform.name}，当前静止在起点");
                    }
                }
            }

            // 延迟一小段时间后激活移动
            StartCoroutine(DelayedPlatformActivation());
        }
        else
        {
            Debug.Log("没有需要激活的移动平台");
        }
    }

    // 新增：延迟激活平台的协程
    private IEnumerator DelayedPlatformActivation()
    {
        // 等待0.5秒，让阶段切换的UI效果显示完毕
        yield return new WaitForSeconds(0.5f);

        int activatedCount = 0;

        foreach (GameObject platform in platformsToActivateInMiddle)
        {
            if (platform != null)
            {
                MovingPlatform movingPlatform = platform.GetComponent<MovingPlatform>();
                if (movingPlatform != null && movingPlatform.activationPhase == MovingPlatform.ActivationPhase.Middle)
                {
                    // 激活平台移动
                    movingPlatform.ActivatePlatform();
                    activatedCount++;

                    Debug.Log($"激活移动平台: {platform.name}");
                }
            }
        }

        if (uiManager != null && activatedCount > 0)
        {
            uiManager.ShowHint($"已激活 {activatedCount} 个移动平台！", 3f);
        }

        Debug.Log($"已激活 {activatedCount} 个移动平台");
    }

    // 修改：优化金币总数计算，避免重复调用
    void CalculateTotalCoins()
    {
        if (hasCalculatedTotalCoins) return;

        // 缓存所有收集物
        allCollectiblesCache = FindObjectsOfType<Collectible>();
        List<Collectible> activeCoins = new List<Collectible>();

        foreach (Collectible coin in allCollectiblesCache)
        {
            if (coin.gameObject.activeInHierarchy && coin.enabled)
            {
                activeCoins.Add(coin);
            }
        }

        totalCoins = activeCoins.Count;
        hasCalculatedTotalCoins = true;
        Debug.Log($"找到 {totalCoins} 个有效金币（总共 {allCollectiblesCache.Length} 个Collectible组件）");
    }

    // 修改：收集金币时进行性能优化
    public void AddCoin(int value = 1)
    {
        collectedCoins += value;

        // 优化：只有当UI管理器存在时才更新UI
        if (uiManager != null)
        {
            UpdateUI();
            uiManager.SetInfo($"收集: {collectedCoins}/{totalCoins}");

            // 新增：减少Hint显示的频率
            if (collectedCoins < totalCoins)
            {
                // 只有在前几个金币或特定数量时显示提示
                if (collectedCoins <= 3 || collectedCoins % 3 == 0)
                {
                    uiManager.ShowHint($"获得金币！当前 {collectedCoins}/{totalCoins}", 1.5f);
                }
            }
        }

        // 新增：优化阶段检查频率
        if (Time.time - lastCoinCheckTime > 0.5f)
        {
            CheckAndUpdatePhase();
            lastCoinCheckTime = Time.time;
        }

        if (collectedCoins >= totalCoins && totalCoins > 0)
        {
            Debug.Log($"所有金币收集完成！当前: {collectedCoins}/{totalCoins}");

            // 开始持续播放胜利特效
            if (!isVictoryEffectPlaying)
            {
                StartContinuousVictoryEffect();
            }

            if (uiManager != null)
            {
                uiManager.ShowHint("所有金币收集完成！现在前往终点！", 3f);

                // 检查玩家当前是否在终点
                if (playerAtFinish)
                {
                    ShowVictory();
                }
            }
        }
    }

    // 新增：开始持续播放胜利特效
    private void StartContinuousVictoryEffect()
    {
        FinishLine finishLine = FindObjectOfType<FinishLine>();
        if (finishLine != null && finishLine.victoryEffect != null)
        {
            // 如果已经有特效在播放，先销毁它
            if (currentVictoryEffect != null)
            {
                Destroy(currentVictoryEffect);
            }

            // 创建特效并设置为循环播放
            currentVictoryEffect = Instantiate(finishLine.victoryEffect, finishLine.transform.position, Quaternion.identity);
            ParticleSystem ps = currentVictoryEffect.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                var main = ps.main;
                main.loop = true; // 设置为循环播放
                isVictoryEffectPlaying = true;
                Debug.Log("开始循环播放胜利特效");
            }
        }
    }

    // 新增：停止胜利特效（在到达终点时调用）
    private void StopVictoryEffect()
    {
        if (currentVictoryEffect != null)
        {
            ParticleSystem ps = currentVictoryEffect.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                // 停止粒子发射并等待粒子消失后销毁
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(currentVictoryEffect, ps.main.startLifetime.constantMax + 1f);
                Debug.Log("停止胜利特效");
            }
            else
            {
                Destroy(currentVictoryEffect);
            }
            currentVictoryEffect = null;
            isVictoryEffectPlaying = false;
        }
    }

    // 玩家到达终点方法 - 添加频率限制
    public void PlayerReachedFinish()
    {
        // 防止在短时间内多次调用
        if (Time.time - lastCoinCheckTime < 0.5f) return;

        playerAtFinish = true;
        Debug.Log($"玩家到达终点，金币状态: {collectedCoins}/{totalCoins}");

        if (uiManager != null)
        {
            if (collectedCoins >= totalCoins && totalCoins > 0)
            {
                Debug.Log("满足胜利条件，显示胜利界面");
                ShowVictory();
            }
            else
            {
                int remaining = totalCoins - collectedCoins;
                uiManager.ShowHint($"还需要收集 {remaining} 个金币才能通关！", 3f);
                Debug.Log($"未满足胜利条件，还需 {remaining} 个金币");
            }
        }
        lastCoinCheckTime = Time.time;
    }

    // 玩家离开终点
    public void PlayerLeftFinish()
    {
        playerAtFinish = false;
        Debug.Log("玩家离开终点");
    }

    private void ShowVictory()
    {
        Debug.Log("达成胜利条件！收集所有金币且位于终点");

        // 停止持续播放的胜利特效 - 新增
        StopVictoryEffect();

        // 播放胜利音效 - 新增：只在到达终点时播放
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayVictorySound();
            Debug.Log("到达终点，播放胜利音效");
        }

        // 播放一次性的终点胜利特效（可选）
        FinishLine finishLine = FindObjectOfType<FinishLine>();
        if (finishLine != null)
        {
            finishLine.PlayFinalVictoryEffect();
        }

        if (uiManager != null)
        {
            uiManager.ShowWin(true);
        }
    }

    // 修改：优化UI更新，避免频繁调用
    void UpdateUI()
    {
        // 只有当UI管理器存在时才更新
        if (uiManager != null)
        {
            uiManager.UpdateCollectInfo(collectedCoins, totalCoins);
        }
        // 移除警告日志，减少性能消耗
    }

    // 新增：获取当前阶段（用于其他脚本访问）
    public LevelPhase GetCurrentPhase()
    {
        return currentPhase;
    }

    // 新增：场景销毁时清理资源
    void OnDestroy()
    {
        if (currentVictoryEffect != null)
        {
            Destroy(currentVictoryEffect);
        }
        StopAllCoroutines();
    }
}