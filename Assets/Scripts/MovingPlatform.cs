using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteInEditMode]
public class MovingPlatform : MonoBehaviour
{
    [Header("移动设置")]
    [Tooltip("起点世界坐标")]
    public Vector3 startPoint;

    [Tooltip("终点世界坐标")]
    public Vector3 endPoint;

    public float speed = 2f;

    [Header("等待时间")]
    public float waitTimeAtEnds = 0.5f;

    [Header("阶段激活设置")] // 新增
    [Tooltip("在哪个阶段开始移动 (Start=游戏开始, Middle=收集6个金币后, End=收集所有金币后)")]
    public ActivationPhase activationPhase = ActivationPhase.Middle;
    [Tooltip("是否已激活移动")]
    [SerializeField] private bool isActivated = false;

    // 坐标信息显示（只读）
    [Header("坐标信息")]
    [SerializeField, ReadOnlyInInspector]
    private Vector3 worldPosition;

    [SerializeField, ReadOnlyInInspector]
    private Vector3 localPosition;

    [SerializeField, ReadOnlyInInspector]
    private Vector3 worldStart;

    [SerializeField, ReadOnlyInInspector]
    private Vector3 worldEnd;

    // 移动变量
    private float t = 0f;
    private bool movingToEnd = true;
    private bool isWaiting = false;
    private float waitTimer = 0f;
    private bool hasInitialized = false;

    // 新增：阶段枚举
    public enum ActivationPhase
    {
        Start,   // 游戏开始时激活
        Middle,  // 收集6个金币后激活
        End      // 收集所有金币后激活
    }

    void Awake()
    {
        // 新增：根据激活阶段设置初始状态
        if (Application.isPlaying)
        {
            // 默认所有平台开始时都未激活
            isActivated = false;

            // 强制将平台放置在起点位置
            transform.position = startPoint;
        }
    }

    void Update()
    {
        // 在编辑模式和运行模式都更新坐标信息
        UpdatePositionInfo();

        // 只在游戏运行时执行移动逻辑
        if (!Application.isPlaying)
        {
            // 编辑模式下更新可视化
#if UNITY_EDITOR
            SceneView.RepaintAll();
#endif
            return;
        }

        // 新增：检查是否应该激活移动
        if (!isActivated)
        {
            // 如果未激活，保持静止在起点位置
            if (!hasInitialized)
            {
                InitializePlatform();
            }
            // 确保平台静止在起点
            if (transform.position != startPoint)
            {
                transform.position = startPoint;
            }
            return;
        }

        // 运行时的移动逻辑
        if (!hasInitialized)
        {
            InitializePlatform();
        }

        if (isWaiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                isWaiting = false;
                waitTimer = 0f;
            }
            return;
        }

        // 移动计算
        if (movingToEnd)
        {
            t += Time.deltaTime * speed;
            if (t >= 1f)
            {
                t = 1f;
                movingToEnd = false;
                StartWaiting();
            }
        }
        else
        {
            t -= Time.deltaTime * speed;
            if (t <= 0f)
            {
                t = 0f;
                movingToEnd = true;
                StartWaiting();
            }
        }

        // 位置插值
        transform.position = Vector3.Lerp(startPoint, endPoint, t);
    }

    void UpdatePositionInfo()
    {
        // 更新所有坐标信息
        worldPosition = transform.position;
        localPosition = transform.localPosition;
        worldStart = startPoint;
        worldEnd = endPoint;
    }

    void InitializePlatform()
    {
        // 确保平台从startPoint开始
        transform.position = startPoint;
        hasInitialized = true;

        Debug.Log($"=== 移动平台初始化 ===");
        Debug.Log($"平台名称: {gameObject.name}");
        Debug.Log($"激活阶段: {activationPhase}");
        Debug.Log($"当前激活状态: {isActivated}");
        Debug.Log($"起点世界坐标: {startPoint}");
        Debug.Log($"终点世界坐标: {endPoint}");
        Debug.Log($"当前世界坐标: {transform.position}");
        if (transform.parent != null)
        {
            Debug.Log($"父对象: {transform.parent.name}");
            Debug.Log($"父对象世界坐标: {transform.parent.position}");
        }
        Debug.Log($"=====================");
    }

    void Start()
    {
        // 防止在编辑模式下初始化
        if (Application.isPlaying)
        {
            InitializePlatform();
        }
    }

    void StartWaiting()
    {
        if (waitTimeAtEnds > 0f)
        {
            isWaiting = true;
            waitTimer = waitTimeAtEnds;
        }
    }

    // 新增：激活平台移动的方法
    public void ActivatePlatform()
    {
        if (!isActivated)
        {
            isActivated = true;
            Debug.Log($"移动平台激活: {gameObject.name}，开始从 {startPoint} 移动到 {endPoint}");

            // 添加激活特效（可选）
            StartCoroutine(PlayActivationEffect());
        }
    }

    // 新增：播放激活特效的协程
    private IEnumerator PlayActivationEffect()
    {
        // 可以在这里添加粒子特效、声音等
        // 例如：改变材质颜色表示激活
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            Color originalColor = renderer.material.color;
            renderer.material.color = Color.green;

            yield return new WaitForSeconds(0.5f);

            renderer.material.color = originalColor;
        }
    }

    // 新增：获取激活状态
    public bool IsActivated()
    {
        return isActivated;
    }

    // 新增：设置激活状态
    public void SetActivated(bool active)
    {
        isActivated = active;
        if (!active)
        {
            // 如果禁用，重置到起点
            transform.position = startPoint;
            t = 0f;
            movingToEnd = true;
            isWaiting = false;
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        // 总是绘制坐标轴（小尺寸）
        DrawCoordinateAxes();
    }
    
    void OnDrawGizmosSelected()
    {
        // 选中时绘制详细信息
        DrawPlatformInfo();
    }
    
    void DrawCoordinateAxes()
    {
        // 在世界坐标位置绘制小坐标轴
        float axisLength = 0.5f;
        
        // X轴（红色）
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, transform.right * axisLength);
        Gizmos.DrawSphere(transform.position + transform.right * axisLength, 0.03f);
        
        // Y轴（绿色）
        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, transform.up * axisLength);
        Gizmos.DrawSphere(transform.position + transform.up * axisLength, 0.03f);
        
        // Z轴（蓝色）
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, transform.forward * axisLength);
        Gizmos.DrawSphere(transform.position + transform.forward * axisLength, 0.03f);
    }
    
    void DrawPlatformInfo()
    {
        // 绘制起点（绿色）
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(startPoint, 0.2f);
        Gizmos.DrawWireSphere(startPoint, 0.25f);
        
        // 绘制终点（红色）
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(endPoint, 0.2f);
        Gizmos.DrawWireSphere(endPoint, 0.25f);
        
        // 绘制路径线（黄色）
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(startPoint, endPoint);
        
        // 绘制当前平台位置（蓝色）
        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(transform.position, 0.15f);
        Gizmos.DrawWireCube(transform.position, Vector3.one * 0.3f);
        
        // 绘制从起点到当前位置的连线
        if (Application.isPlaying)
        {
            Gizmos.color = new Color(0, 1, 1, 0.5f);
            Gizmos.DrawLine(startPoint, transform.position);
        }
        
        // 显示坐标标签
        DrawCoordinateLabels();
    }
    
    void DrawCoordinateLabels()
    {
        GUIStyle style = new GUIStyle();
        style.fontSize = 11;
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.MiddleCenter;
        style.padding = new RectOffset(4, 4, 2, 2);
        
        // 起点坐标标签
        style.normal.textColor = Color.green;
        Handles.Label(
            startPoint + Vector3.up * 0.3f,
            $"起点\nX:{startPoint.x:F2}\nY:{startPoint.y:F2}\nZ:{startPoint.z:F2}",
            style
        );
        
        // 终点坐标标签
        style.normal.textColor = Color.red;
        Handles.Label(
            endPoint + Vector3.up * 0.3f,
            $"终点\nX:{endPoint.x:F2}\nY:{endPoint.y:F2}\nZ:{endPoint.z:F2}",
            style
        );
        
        // 当前位置标签
        style.normal.textColor = Color.cyan;
        style.fontSize = 10;
        Handles.Label(
            transform.position + Vector3.up * 0.5f,
            $"当前坐标\n({transform.position.x:F2}, {transform.position.y:F2}, {transform.position.z:F2})",
            style
        );
        
        // 相对坐标标签
        if (transform.parent != null)
        {
            style.normal.textColor = Color.yellow;
            style.fontSize = 9;
            Handles.Label(
                transform.position - Vector3.up * 0.3f,
                $"相对坐标\n({transform.localPosition.x:F2}, {transform.localPosition.y:F2}, {transform.localPosition.z:F2})",
                style
            );
        }
    }
#endif

// ========== 快捷菜单 ==========

[ContextMenu("设置当前位置为起点")]
    void SetCurrentPositionAsStart()
    {
        startPoint = transform.position;
        Debug.Log($"已设置起点: {startPoint}");

#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
    }

    [ContextMenu("设置当前位置为终点")]
    void SetCurrentPositionAsEnd()
    {
        endPoint = transform.position;
        Debug.Log($"已设置终点: {endPoint}");

#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
    }

    [ContextMenu("交换起点和终点")]
    void SwapStartAndEnd()
    {
        Vector3 temp = startPoint;
        startPoint = endPoint;
        endPoint = temp;
        Debug.Log($"已交换起点和终点");

#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
    }

    [ContextMenu("将终点设为起点向前5米")]
    void SetEndAsForward5M()
    {
        endPoint = startPoint + transform.forward * 5f;
        Debug.Log($"已将终点设为起点向前5米: {endPoint}");

#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
    }

    [ContextMenu("将终点设为起点向上2米")]
    void SetEndAsUp2M()
    {
        endPoint = startPoint + Vector3.up * 2f;
        Debug.Log($"已将终点设为起点向上2米: {endPoint}");

#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
    }

    [ContextMenu("打印详细坐标信息")]
    void PrintDetailedPositionInfo()
    {
        Debug.Log("=== 详细坐标信息 ===");
        Debug.Log($"对象名称: {gameObject.name}");
        Debug.Log($"世界坐标: {transform.position}");
        Debug.Log($"相对坐标: {transform.localPosition}");
        Debug.Log($"旋转: {transform.eulerAngles}");
        Debug.Log($"缩放: {transform.lossyScale}");

        if (transform.parent != null)
        {
            Debug.Log($"父对象: {transform.parent.name}");
            Debug.Log($"父对象世界坐标: {transform.parent.position}");
            Debug.Log($"父对象旋转: {transform.parent.eulerAngles}");
            Debug.Log($"相对父对象位置: {transform.localPosition}");
        }

        Debug.Log($"起点世界坐标: {startPoint}");
        Debug.Log($"终点世界坐标: {endPoint}");
        Debug.Log($"移动距离: {Vector3.Distance(startPoint, endPoint):F2}米");
        Debug.Log($"移动方向: {(endPoint - startPoint).normalized}");
        Debug.Log("====================");
    }

    [ContextMenu("将起点终点对齐到网格")]
    void SnapToGrid()
    {
        startPoint = SnapToGrid(startPoint);
        endPoint = SnapToGrid(endPoint);
        Debug.Log($"已将起点终点对齐到网格");

#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
    }

    Vector3 SnapToGrid(Vector3 position)
    {
        return new Vector3(
            Mathf.Round(position.x * 2) / 2,
            Mathf.Round(position.y * 2) / 2,
            Mathf.Round(position.z * 2) / 2
        );
    }
}

// ========== 自定义属性类 ==========

public class ReadOnlyInInspector : PropertyAttribute { }

#if UNITY_EDITOR
[CustomPropertyDrawer(typeof(ReadOnlyInInspector))]
public class ReadOnlyDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        // 保存原始GUI状态
        bool wasEnabled = GUI.enabled;
        
        // 禁用编辑
        GUI.enabled = false;
        
        // 显示属性
        EditorGUI.PropertyField(position, property, label, true);
        
        // 恢复GUI状态
        GUI.enabled = wasEnabled;
    }
    
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUI.GetPropertyHeight(property, label, true);
    }
}
#endif