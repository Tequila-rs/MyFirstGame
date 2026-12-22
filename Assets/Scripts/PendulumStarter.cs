using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PendulumStarter : MonoBehaviour
{
    [Header("推力设置")]
    public float pushForce = 50f;
    public Vector3 pushDirection = Vector3.right;

    [Header("延迟启动")]
    public float startDelay = 0.5f;

    void Start()
    {
        // 延迟一段时间后推杆
        Invoke("PushPendulum", startDelay);
    }

    void PushPendulum()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.AddForce(pushDirection * pushForce, ForceMode.Impulse);
        Debug.Log("摆锤启动推力：" + pushForce);
    }
}
