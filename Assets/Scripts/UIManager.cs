using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement; // 新增：用于场景管理

public class UIManager : MonoBehaviour
{
    [Header("UI引用")]
    public Text collectInfoText;

    [Header("新增UI组件")]
    public Text textHint;
    public Text textWin;
    public Text textPhase; // 新增：阶段文字显示

    [Header("按钮组件")] // 新增
    public Button restartButton; // 重新开始按钮
    public Button nextLevelButton; // 下一关按钮

    [Header("阶段显示设置")] // 新增
    public Color startColor = Color.white;
    public Color middleColor = Color.yellow;
    public Color endColor = Color.green;
    public float phaseEffectDuration = 0.5f;
    public float phaseStayDuration = 1.0f;

    void Start()
    {
        Debug.Log("UIManager启动");

        // 如果没有手动赋值，尝试自动查找
        if (collectInfoText == null)
        {
            collectInfoText = GameObject.Find("Text_CollectInfo")?.GetComponent<Text>();
            Debug.Log($"自动查找到收集文本组件: {collectInfoText != null}");
        }

        // === 新增：自动查找新UI组件 ===
        if (textHint == null)
        {
            textHint = GameObject.Find("TextHint")?.GetComponent<Text>();
            Debug.Log($"自动查找到提示文本组件: {textHint != null}");
        }

        if (textWin == null)
        {
            textWin = GameObject.Find("TextWin")?.GetComponent<Text>();
            Debug.Log($"自动查找到胜利文本组件: {textWin != null}");
        }

        // 新增：自动查找阶段文本组件
        if (textPhase == null)
        {
            // 尝试多个可能的名称
            textPhase = GameObject.Find("TextPhase")?.GetComponent<Text>();
            Debug.Log($"自动查找到阶段文本组件: {textPhase != null}");
        }

        // 新增：自动查找按钮组件
        if (restartButton == null)
        {
            restartButton = GameObject.Find("RestartButton")?.GetComponent<Button>();
            Debug.Log($"自动查找到重新开始按钮: {restartButton != null}");
        }

        if (nextLevelButton == null)
        {
            nextLevelButton = GameObject.Find("NextLevelButton")?.GetComponent<Button>();
            Debug.Log($"自动查找到下一关按钮: {nextLevelButton != null}");
        }

        // === 新增：初始化新UI状态 ===
        if (textHint != null)
        {
            textHint.gameObject.SetActive(false);
        }

        if (textWin != null)
        {
            textWin.gameObject.SetActive(false);
        }

        // 新增：初始化按钮状态
        if (restartButton != null)
        {
            restartButton.gameObject.SetActive(true); // 重新开始按钮始终显示
            restartButton.onClick.AddListener(RestartGame); // 绑定点击事件
            Debug.Log("重新开始按钮已初始化并绑定事件");
        }

        if (nextLevelButton != null)
        {
            nextLevelButton.gameObject.SetActive(false); // 下一关按钮默认隐藏
            nextLevelButton.onClick.AddListener(NextLevel); // 绑定点击事件
            Debug.Log("下一关按钮已初始化并绑定事件");
        }

        // 新增：初始化阶段文本状态
        if (textPhase != null)
        {
            // 初始阶段显示"Start"
            textPhase.text = "Start";
            Debug.Log("阶段文本初始化完成，初始显示: Start");
        }
        else
        {
            Debug.LogWarning("未找到阶段文本组件!");
        }

        // 强制设置初始文本（保持原有功能）
        if (collectInfoText != null)
        {
            collectInfoText.text = "收集: 0 / 0";
            Debug.Log("已设置初始文本");
        }
        else
        {
            Debug.LogError("未找到收集文本组件！");
        }
    }

    // === 保持原有方法不变 ===
    public void UpdateCollectInfo(int current, int total)
    {
        Debug.Log($"更新UI: {current} / {total}");

        if (collectInfoText != null)
        {
            collectInfoText.text = $"收集: {current} / {total}";
            Debug.Log("UI文本已更新");
        }
        else
        {
            Debug.LogError("CollectInfoText 为null！");
        }
    }

    // === 新增：SetInfo方法（实验要求）===
    public void SetInfo(string message)
    {
        Debug.Log($"SetInfo调用: {message}");
        if (collectInfoText != null)
        {
            collectInfoText.text = message;
        }
    }

    // 修改：设置阶段文字方法 - 加强效果
    public void SetPhaseText(string phase)
    {
        Debug.Log($"设置阶段文字: {phase}");

        if (textPhase != null)
        {
            // 停止之前的特效协程
            StopAllCoroutines();

            // 开始新的特效
            StartCoroutine(ShowPhaseEffect(phase));
            Debug.Log($"阶段文字已更新为: {phase}");
        }
        else
        {
            Debug.LogWarning("阶段文本组件未找到，无法显示阶段文字");
            // 备用显示方案：使用提示文本显示阶段信息
            if (textHint != null)
            {
                StartCoroutine(ShowHintRoutine($"进入阶段: {phase}", 2f));
            }
        }
    }

    // 修改：阶段切换特效协程 - 增强效果
    private IEnumerator ShowPhaseEffect(string phase)
    {
        if (textPhase == null) yield break;

        // 设置阶段文字
        textPhase.text = phase;

        // 根据阶段设置颜色
        switch (phase)
        {
            case "Start":
                textPhase.color = startColor;
                break;
            case "Middle":
                textPhase.color = middleColor;
                break;
            case "End":
                textPhase.color = endColor;
                break;
            default:
                textPhase.color = Color.white;
                break;
        }

        // 第一步：放大并改变透明度效果
        textPhase.gameObject.SetActive(true);
        Color originalColor = textPhase.color;
        Vector3 originalScale = textPhase.transform.localScale;

        // 初始状态：透明且放大
        textPhase.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0);
        textPhase.transform.localScale = originalScale * 1.5f;

        // 放大到正常大小并变为不透明
        for (float t = 0; t < phaseEffectDuration; t += Time.deltaTime)
        {
            float progress = t / phaseEffectDuration;

            // 缩放效果
            float scale = Mathf.Lerp(1.5f, 1f, progress);
            textPhase.transform.localScale = originalScale * scale;

            // 透明度效果
            float alpha = Mathf.Lerp(0, 1, progress);
            textPhase.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);

            yield return null;
        }

        // 确保最终状态
        textPhase.transform.localScale = originalScale;
        textPhase.color = originalColor;

        // 第三步：保持显示一段时间
        yield return new WaitForSeconds(phaseStayDuration);

        // 第四步：渐隐效果（可选）
        for (float t = 0; t < phaseEffectDuration / 2; t += Time.deltaTime)
        {
            float progress = t / (phaseEffectDuration / 2);
            float alpha = Mathf.Lerp(1, 0.3f, progress); // 不完全消失，保持30%透明度
            textPhase.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
            yield return null;
        }

        Debug.Log($"阶段切换特效完成: {phase}");
    }

    public void TestUI()
    {
        if (collectInfoText != null)
        {
            collectInfoText.text = "测试成功！UI正常显示";
            Debug.Log("测试按钮点击成功");
        }
    }

    // === 新增：实验6所需的方法 ===

    /// <summary>
    /// 显示胜利界面
    /// </summary>
    public void ShowWin(bool active)
    {
        if (textWin != null)
        {
            textWin.gameObject.SetActive(active);

            // 新增：显示或隐藏下一关按钮
            if (nextLevelButton != null)
            {
                nextLevelButton.gameObject.SetActive(active);
            }

            if (active)
            {
                // Time.timeScale = 0; // 注释掉，不再暂停游戏
                Debug.Log("显示胜利界面和下一关按钮");

                // 设置胜利文本
                textWin.text = "恭喜通关！";

                // 添加一个小特效
                StartCoroutine(WinTextEffect());
            }
            else
            {
                // 隐藏下一关按钮
                if (nextLevelButton != null)
                {
                    nextLevelButton.gameObject.SetActive(false);
                }

                // Time.timeScale = 1; // 不再需要恢复游戏
            }
        }
        else
        {
            Debug.LogWarning("胜利文本组件未找到！");
        }
    }

    // 新增：胜利文本特效
    private IEnumerator WinTextEffect()
    {
        if (textWin == null) yield break;

        Color originalColor = textWin.color;
        Vector3 originalScale = textWin.transform.localScale;

        // 闪烁效果
        for (int i = 0; i < 3; i++)
        {
            textWin.color = Color.yellow;
            textWin.transform.localScale = originalScale * 1.2f;
            yield return new WaitForSeconds(0.2f);

            textWin.color = originalColor;
            textWin.transform.localScale = originalScale;
            yield return new WaitForSeconds(0.2f);
        }

        // 恢复原状
        textWin.color = originalColor;
        textWin.transform.localScale = originalScale;
    }

    /// <summary>
    /// 显示临时提示信息
    /// </summary>
    public void ShowHint(string message, float duration)
    {
        if (textHint != null)
        {
            StartCoroutine(ShowHintRoutine(message, duration));
        }
        else
        {
            Debug.LogWarning("提示文本组件未找到！");
        }
    }

    /// <summary>
    /// 提示信息协程（自动隐藏）
    /// </summary>
    private IEnumerator ShowHintRoutine(string message, float duration)
    {
        textHint.text = message;
        textHint.gameObject.SetActive(true);
        Debug.Log($"显示提示: {message}");

        yield return new WaitForSeconds(duration);

        textHint.gameObject.SetActive(false);
        Debug.Log("提示信息已隐藏");
    }

    // === 新增：按钮功能 ===

    /// <summary>
    /// 重新开始游戏
    /// </summary>
    public void RestartGame()
    {
        Debug.Log("重新开始游戏");

        // 恢复游戏时间（如果在胜利时暂停了）
        Time.timeScale = 1;

        // 先重置AudioManager的音乐
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySound(AudioManager.instance.collectClip, 0.5f);
        }

        // 重新加载当前场景
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        // 可选：播放点击音效
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySound(AudioManager.instance.collectClip, 0.5f);
        }
    }

    /// <summary>
    /// 进入下一关
    /// </summary>
    public void NextLevel()
    {
        Debug.Log("进入下一关");

        // 恢复游戏时间
        Time.timeScale = 1;

        // 获取当前场景索引
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;

        // 获取总场景数量
        int totalScenes = SceneManager.sceneCountInBuildSettings;

        // 计算下一场景索引
        int nextSceneIndex = currentSceneIndex + 1;

        if (nextSceneIndex < totalScenes)
        {
            // 加载下一关
            SceneManager.LoadScene(nextSceneIndex);
            Debug.Log($"加载下一关: 场景索引 {nextSceneIndex}");

            // 可选：播放下一关音效
            if (AudioManager.instance != null && AudioManager.instance.victoryClip != null)
            {
                AudioManager.instance.PlaySound(AudioManager.instance.victoryClip, 1.0f);
            }
        }
        else
        {
            // 没有更多关卡，显示提示
            Debug.Log("没有更多关卡，显示完成提示");

            if (textWin != null)
            {
                textWin.text = "恭喜完成所有关卡！\n游戏通关！";

                // 隐藏下一关按钮
                if (nextLevelButton != null)
                {
                    nextLevelButton.gameObject.SetActive(false);
                }

                // 显示重新开始按钮
                if (restartButton != null)
                {
                    restartButton.gameObject.SetActive(true);
                }
            }

            // 显示提示
            ShowHint("恭喜完成所有关卡！", 5f);
        }
    }

    // 新增：手动触发下一关按钮显示（用于测试）
    [ContextMenu("测试显示下一关按钮")]
    public void TestShowNextLevelButton()
    {
        if (nextLevelButton != null)
        {
            nextLevelButton.gameObject.SetActive(true);
            Debug.Log("测试：显示下一关按钮");
        }
    }

    // 新增：手动触发重新开始（用于测试）
    [ContextMenu("测试重新开始")]
    public void TestRestart()
    {
        Debug.Log("测试重新开始功能");
        // 注意：这会实际重新加载场景
        // RestartGame();
    }

    // 新增：测试阶段切换的方法（用于调试）
    [ContextMenu("测试阶段切换")]
    public void TestPhaseSwitch()
    {
        SetPhaseText("Start");
        StartCoroutine(TestPhaseSequence());
    }

    private IEnumerator TestPhaseSequence()
    {
        yield return new WaitForSeconds(1.5f);
        SetPhaseText("Middle");

        yield return new WaitForSeconds(2f);
        SetPhaseText("End");
    }
}