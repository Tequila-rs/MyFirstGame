using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ForceKnockback : MonoBehaviour
{
    public float knockbackForce = 15f;

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerController player = collision.gameObject.GetComponent<PlayerController>();
            if (player != null)
            {
                // 计算击飞方向（从摆锤指向玩家）
                Vector3 direction = (collision.transform.position - transform.position).normalized;
                direction.y = 0.3f; // 添加向上分量
                direction = direction.normalized;

                // 调用玩家的击飞方法
                player.ApplyKnockback(direction * knockbackForce);
                Debug.Log($"摆锤击飞玩家！力度: {knockbackForce}, 方向: {direction}");
            }
        }
    }
}
