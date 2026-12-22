using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PhysicsDebug : MonoBehaviour
{
    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            Debug.Log("=== 碰撞详细信息 ===");
            Debug.Log("相对速度: " + collision.relativeVelocity.magnitude);
            Debug.Log("碰撞点: " + collision.contacts[0].point);
            Debug.Log("碰撞法线: " + collision.contacts[0].normal);

            Rigidbody playerRB = collision.gameObject.GetComponent<Rigidbody>();
            if (playerRB != null)
            {
                Debug.Log("Player速度: " + playerRB.velocity);
                Debug.Log("Player质量: " + playerRB.mass);
            }
        }
    }
}
