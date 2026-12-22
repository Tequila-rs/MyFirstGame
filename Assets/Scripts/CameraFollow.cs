using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("跟随目标")]
    public Transform target; // 在Inspector中分配Player

    [Header("跟随设置")]
    public Vector3 offset = new Vector3(0, 2, -5);
    public float followSmoothness = 0.1f;
    public float rotationSmoothness = 0.1f;

    [Header("视角控制")]
    public bool enableMouseRotation = true;
    public float mouseSensitivity = 2f;
    public float minVerticalAngle = -30f;
    public float maxVerticalAngle = 60f;

    private Vector3 currentOffset;
    private float currentYRotation = 0f;
    private float currentXRotation = 0f;
    private Vector3 currentVelocity = Vector3.zero;

    void Start()
    {
        // 初始化偏移量
        if (target != null)
        {
            currentOffset = offset;
            transform.position = target.position + currentOffset;
        }

        // 初始化摄像机旋转
        Vector3 startRotation = transform.eulerAngles;
        currentYRotation = startRotation.y;
        currentXRotation = startRotation.x;
    }

    void LateUpdate()
    {
        if (target == null) return;

        HandleCameraRotation();
        UpdateCameraPosition();
        UpdateCameraRotation();
    }

    void HandleCameraRotation()
    {
        if (!enableMouseRotation) return;

        // 鼠标右键拖拽旋转
        if (Input.GetMouseButton(1))
        {
            currentYRotation += Input.GetAxis("Mouse X") * mouseSensitivity;
            currentXRotation -= Input.GetAxis("Mouse Y") * mouseSensitivity;

            // 限制垂直旋转范围，防止穿模
            currentXRotation = Mathf.Clamp(currentXRotation, minVerticalAngle, maxVerticalAngle);

            // 增加一个限制，防止摄像机垂直旋转过度
            if (currentXRotation < -90f) currentXRotation = -90f;  // 调整为合理的角度
            if (currentXRotation > 90f) currentXRotation = 90f;    // 调整为合理的角度
        }
    }


    void UpdateCameraPosition()
    {
        // 计算旋转后的偏移量
        Quaternion rotation = Quaternion.Euler(currentXRotation, currentYRotation, 0);
        Vector3 rotatedOffset = rotation * offset;

        // 目标位置
        Vector3 targetPosition = target.position + rotatedOffset;

        // 平滑移动
        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref currentVelocity, followSmoothness);
    }

    void UpdateCameraRotation()
    {
        // 计算目标旋转
        Quaternion targetRotation = Quaternion.Euler(currentXRotation, currentYRotation, 0);

        // 平滑旋转
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSmoothness);
    }

    [ContextMenu("设置当前视角为偏移量")]
    public void SetCurrentViewAsOffset()
    {
        if (target != null)
        {
            offset = transform.position - target.position;
            Debug.Log($"已设置偏移量: {offset}");
        }
    }

    // 在Inspector中显示当前偏移量（只读）
    public Vector3 CurrentOffset
    {
        get { return offset; }
    }
}