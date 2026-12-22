using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlatformFollower : MonoBehaviour
{
    [Header("跟随设置")]
    public float checkRadius = 0.5f;
    public float checkDistance = 0.5f;
    public LayerMask platformLayer = 1 << 0;
    public float maxSlopeAngle = 45f;

    [Header("调试")]
    public bool showDebug = true;

    private CharacterController controller;
    private Transform currentPlatform;
    private Vector3 lastPlatformPosition;
    private Vector3 lastPlatformRotation;
    private Vector3 platformVelocity;
    private Vector3 platformAngularVelocity;
    private bool wasGrounded = false;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        if (controller == null)
        {
            Debug.LogError("PlatformFollower需要CharacterController组件！");
            enabled = false;
        }
    }

    void Update()
    {
        // 检查是否在平台上
        bool isOnPlatform = CheckIfOnPlatform();

        if (isOnPlatform)
        {
            FollowPlatform();
        }
        else
        {
            currentPlatform = null;
            platformVelocity = Vector3.zero;
            platformAngularVelocity = Vector3.zero;
        }

        wasGrounded = controller.isGrounded;

        // 调试显示
        if (showDebug)
        {
            DebugPlatformInfo();
        }
    }

    bool CheckIfOnPlatform()
    {
        if (!controller.isGrounded) return false;

        // 使用胶囊体检测平台
        Vector3 point1 = transform.position + controller.center -
                        Vector3.up * (controller.height / 2 - controller.radius);
        Vector3 point2 = transform.position + controller.center +
                        Vector3.up * (controller.height / 2 - controller.radius);

        RaycastHit[] hits = Physics.CapsuleCastAll(
            point1, point2, controller.radius * 0.9f,
            Vector3.down, checkDistance, platformLayer
        );

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.CompareTag("MovingPlatform") ||
                hit.collider.GetComponent<MovingPlatform>() != null)
            {
                // 检查坡度是否可站立
                float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
                if (slopeAngle <= maxSlopeAngle)
                {
                    if (currentPlatform != hit.collider.transform)
                    {
                        currentPlatform = hit.collider.transform;
                        lastPlatformPosition = currentPlatform.position;
                        lastPlatformRotation = currentPlatform.eulerAngles;
                    }
                    return true;
                }
            }
        }

        return false;
    }

    void FollowPlatform()
    {
        if (currentPlatform == null) return;

        // 计算平台线速度
        Vector3 positionDelta = currentPlatform.position - lastPlatformPosition;
        platformVelocity = positionDelta / Time.deltaTime;

        // 计算平台角速度
        Vector3 rotationDelta = currentPlatform.eulerAngles - lastPlatformRotation;
        platformAngularVelocity = rotationDelta / Time.deltaTime;

        // 应用平台移动
        if (positionDelta.magnitude > 0.001f)
        {
            // 移动角色控制器
            controller.Move(positionDelta);

            // 如果平台有旋转，调整角色位置
            if (rotationDelta.magnitude > 0.1f)
            {
                Vector3 offsetFromCenter = transform.position - currentPlatform.position;
                Vector3 rotatedOffset = Quaternion.Euler(rotationDelta) * offsetFromCenter;
                Vector3 rotationMovement = rotatedOffset - offsetFromCenter;

                if (rotationMovement.magnitude > 0.001f)
                {
                    controller.Move(rotationMovement);
                }
            }
        }

        // 保存当前平台状态
        lastPlatformPosition = currentPlatform.position;
        lastPlatformRotation = currentPlatform.eulerAngles;
    }

    void DebugPlatformInfo()
    {
        if (currentPlatform != null)
        {
            Debug.DrawLine(transform.position, currentPlatform.position, Color.green);

            // 显示平台速度
            Debug.DrawRay(transform.position, platformVelocity.normalized, Color.blue);
            Debug.DrawRay(transform.position, platformAngularVelocity.normalized, Color.yellow);
        }
    }

    // 提供给其他脚本获取平台速度
    public Vector3 GetPlatformVelocity()
    {
        return platformVelocity;
    }

    // 检查是否在平台上
    public bool IsOnPlatform()
    {
        return currentPlatform != null;
    }

    // 获取当前平台
    public Transform GetCurrentPlatform()
    {
        return currentPlatform;
    }

    void OnDrawGizmosSelected()
    {
        if (!showDebug || controller == null) return;

        Gizmos.color = Color.magenta;

        // 绘制检测胶囊体
        Vector3 point1 = transform.position + controller.center -
                        Vector3.up * (controller.height / 2 - controller.radius);
        Vector3 point2 = transform.position + controller.center +
                        Vector3.up * (controller.height / 2 - controller.radius);

        // 绘制胶囊体
        DrawWireCapsule(point1, point2, controller.radius * 0.9f);

        // 绘制检测范围
        Gizmos.color = new Color(1, 0, 1, 0.3f);
        Gizmos.DrawSphere(transform.position, checkRadius);
    }

    void DrawWireCapsule(Vector3 p1, Vector3 p2, float radius)
    {
        // 绘制圆柱体侧面
        Gizmos.DrawWireSphere(p1, radius);
        Gizmos.DrawWireSphere(p2, radius);

        // 绘制连接线
        Vector3 forward = Vector3.forward * radius;
        Vector3 right = Vector3.right * radius;
        Vector3 up = Vector3.up * radius;

        Gizmos.DrawLine(p1 + forward, p2 + forward);
        Gizmos.DrawLine(p1 - forward, p2 - forward);
        Gizmos.DrawLine(p1 + right, p2 + right);
        Gizmos.DrawLine(p1 - right, p2 - right);
    }
}