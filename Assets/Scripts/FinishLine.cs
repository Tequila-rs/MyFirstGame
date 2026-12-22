using UnityEngine;

public class FinishLine : MonoBehaviour
{
    [Header("胜利音效")]
    public AudioClip victorySound;  // 胜利音效资源

    [Header("胜利特效")]
    public GameObject victoryEffect; // 持续播放的特效
    public GameObject finalVictoryEffect; // 新增：到达终点时的最终特效

    private void Start()
    {
        // 确保音效也设置到AudioManager中
        if (victorySound != null && AudioManager.instance != null)
        {
            AudioManager.instance.victoryClip = victorySound;
            Debug.Log($"FinishLine设置胜利音效: {victorySound.name}");
        }
        else if (victorySound == null)
        {
            Debug.LogWarning("FinishLine的胜利音效未设置");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("玩家进入终点区域");
            GameManager gameManager = GameManager.instance;
            if (gameManager != null)
            {
                gameManager.PlayerReachedFinish();
            }
        }
    }

    // === 可选：玩家离开终点区域 ===
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("玩家离开终点区域");
            GameManager gameManager = GameManager.instance;
            if (gameManager != null)
            {
                gameManager.PlayerLeftFinish();
            }
        }
    }

    // 新增：播放最终胜利特效（到达终点时调用）
    public void PlayFinalVictoryEffect()
    {
        if (finalVictoryEffect != null)
        {
            GameObject effectInstance = Instantiate(finalVictoryEffect, transform.position, Quaternion.identity);
            Debug.Log("播放最终胜利特效");

            // 自动销毁特效
            ParticleSystem ps = effectInstance.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                Destroy(effectInstance, ps.main.duration + 1f);
            }
            else
            {
                Destroy(effectInstance, 3f);
            }
        }
        else if (victoryEffect != null)
        {
            // 如果没有专门设置最终特效，使用普通特效
            PlayVictoryEffect();
        }
    }

    // 播放普通胜利特效（一次性）
    public void PlayVictoryEffect()
    {
        if (victoryEffect != null)
        {
            GameObject effectInstance = Instantiate(victoryEffect, transform.position, Quaternion.identity);
            Debug.Log("生成胜利特效");

            // 自动销毁特效
            ParticleSystem ps = effectInstance.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                Destroy(effectInstance, ps.main.duration + 1f);
            }
            else
            {
                Destroy(effectInstance, 3f);
            }
        }
        else
        {
            Debug.LogWarning("胜利特效未设置！");
        }
    }
}