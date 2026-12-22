using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Collectible : MonoBehaviour
{
    [Header("收集设置")]
    public int coinValue = 1;
    public float rotationSpeed = 100f;

    [Header("旋转轴")]
    public Vector3 rotationAxis = Vector3.up;

    [Header("音效设置")]
    public AudioClip collectSound;

    [Header("特效设置")] // 新增
    public GameObject collectEffect; // 收集特效预制体

    void Update()
    {
        transform.Rotate(rotationAxis * rotationSpeed * Time.deltaTime, Space.Self);
    }

    void OnTriggerEnter(Collider other)
    {
        Debug.Log($"{gameObject.name} 与 {other.gameObject.name} 碰撞，Tag: {other.tag}");

        if (other.CompareTag("Player"))
        {
            Debug.Log("检测到玩家，开始收集流程");
            CollectCoin();
        }
    }

    void CollectCoin()
    {
        Debug.Log($"收集金币: {gameObject.name}");

        // 播放收集音效
        if (collectSound != null)
        {
            AudioSource.PlayClipAtPoint(collectSound, transform.position);
        }
        else if (AudioManager.instance != null && AudioManager.instance.collectClip != null)
        {
            AudioSource.PlayClipAtPoint(AudioManager.instance.collectClip, transform.position);
        }

        // 播放收集特效 - 新增
        if (collectEffect != null)
        {
            Instantiate(collectEffect, transform.position, Quaternion.identity);
            Debug.Log("生成收集特效");
        }
        else
        {
            Debug.LogWarning("收集特效未设置！");
        }

        if (GameManager.instance != null)
        {
            GameManager.instance.AddCoin(coinValue);
            Debug.Log("已传递数值给GameManager");
        }
        else
        {
            Debug.LogError("GameManager.instance 为 null!");
        }

        Destroy(gameObject);
    }

    // 保留OnDestroy调试
    void OnDestroy()
    {
        Debug.Log($"销毁 {gameObject.name}");
    }
}