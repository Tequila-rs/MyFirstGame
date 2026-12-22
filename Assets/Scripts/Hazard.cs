using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Hazard : MonoBehaviour
{
    [Header("音效设置")]
    public AudioClip hazardSound;

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("触发器被触发！碰撞对象: " + other.gameObject.name);
        Debug.Log("对象标签: " + other.tag);

        if (other.CompareTag("Player"))
        {
            Debug.Log("检测到玩家，准备重生...");

            // 播放陷阱音效
            if (hazardSound != null)
                AudioSource.PlayClipAtPoint(hazardSound, transform.position);
            else if (AudioManager.instance != null && AudioManager.instance.hazardClip != null)
                AudioSource.PlayClipAtPoint(AudioManager.instance.hazardClip, transform.position);

            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.Respawn();
                Debug.Log("重生方法已调用");
            }
            else
            {
                Debug.LogError("未找到 PlayerController 组件！");
            }
        }
    }
}
