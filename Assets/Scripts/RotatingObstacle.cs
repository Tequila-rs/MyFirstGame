using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RotatingObstacle : MonoBehaviour
{
    public Vector3 rotationAxis = Vector3.up; // 旋转轴，默认为Y轴
    public float rotationSpeed = 90f; // 旋转速度，度/秒

    void Update()
    {
        transform.Rotate(rotationAxis * rotationSpeed * Time.deltaTime);
    }
}
