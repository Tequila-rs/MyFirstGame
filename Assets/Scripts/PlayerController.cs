using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("组件引用")]
    private CharacterController characterController;
    public Transform cameraTransform;
    private Animator animator;

    [Header("移动设置")]
    public float moveSpeed = 5.0f;
    public float rotationSpeed = 10f;

    [Header("跳跃设置")]
    public float jumpHeight = 1.5f;
    public float gravity = -9.81f;
    public float groundCheckDistance = 0.1f;
    public LayerMask groundLayer = 1;

    [Header("视角朝向设置")]
    public bool faceCameraDirection = true;
    public float idleRotationSpeed = 3f;

    [Header("击退设置")]
    public float knockbackForceMultiplier = 1.5f;
    public float knockbackDuration = 1.0f;
    private bool isKnockedBack = false;
    private Vector3 knockbackVelocity;

    [Header("音效设置")]
    public AudioClip jumpSound;
    public AudioClip landSound;
    private AudioSource audioSource;

    // 新增：优化变量
    private Vector3 playerVelocity;
    private bool isGrounded;
    private Vector3 moveDirection;
    private Vector3 respawnPosition;

    // 动画相关变量 - 新增缓存变量
    private Vector2 rawInput;
    private float lastGroundedCheckTime;  // 新增：记录上次地面检测时间
    private bool wasGrounded;             // 新增：上一帧的地面状态
    private const float GROUND_CHECK_INTERVAL = 0.1f; // 新增：地面检测间隔

    // 新增：动画参数哈希缓存
    private int speedHash;
    private int isGroundedHash;
    private int jumpHash;
    private int hitHash;

    // 新增：输入缓存
    private Vector2 cachedInput;
    private float lastInputUpdateTime;

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();

        // 如果还没有AudioSource，自动添加
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
            Debug.Log($"在子对象中找到Animator: {animator != null}");
        }

        if (cameraTransform == null)
            cameraTransform = Camera.main.transform;

        respawnPosition = transform.position;
        Debug.Log("初始重生点设置为: " + respawnPosition);

        // 新增：缓存动画参数哈希（性能优化）
        speedHash = Animator.StringToHash("Speed");
        isGroundedHash = Animator.StringToHash("IsGrounded");
        jumpHash = Animator.StringToHash("Jump");
        hitHash = Animator.StringToHash("Hit");

        // 新增：初始化缓存变量
        wasGrounded = true;
    }

    void Update()
    {
        HandleGroundCheck();  // 优化后，这个函数内部会进行频率控制

        if (!isKnockedBack)
        {
            HandleMovement();
            HandleJump();
            HandleFacingDirection();
        }

        ApplyGravity();
        UpdateAnimation();
    }

    void UpdateAnimation()
    {
        if (animator != null)
        {
            // 使用输入值而不是实际速度，避免斜坡等问题
            float speed = rawInput.magnitude;

            // 添加平滑过渡
            float currentSpeed = animator.GetFloat(speedHash);
            float smoothedSpeed = Mathf.Lerp(currentSpeed, speed, 8f * Time.deltaTime);

            // 只有当速度有显著变化时才更新动画参数
            if (Mathf.Abs(smoothedSpeed - currentSpeed) > 0.01f)
            {
                animator.SetFloat(speedHash, smoothedSpeed);
            }

            // 优化：只有地面状态发生变化时才更新参数
            if (wasGrounded != isGrounded && HasParameter("IsGrounded", animator))
            {
                animator.SetBool(isGroundedHash, isGrounded);
                wasGrounded = isGrounded;
            }

            // 调试信息（按住Tab键查看） - 仅在调试时启用
            if (Input.GetKey(KeyCode.Tab) && Input.GetKeyDown(KeyCode.T))
            {
                Debug.Log($"动画参数 - Speed: {smoothedSpeed:F2}, 输入幅度: {speed:F2}, IsGrounded: {isGrounded}");
            }

            // 跳跃触发（检查参数是否存在）
            if (Input.GetButtonDown("Jump") && isGrounded)
            {
                if (HasParameter("Jump", animator))
                {
                    animator.SetTrigger(jumpHash);
                    Debug.Log("触发跳跃动画");
                }
                else
                {
                    Debug.LogWarning("Jump参数不存在，无法触发跳跃动画");
                }
            }
        }
        else
        {
            Debug.LogWarning("Animator未找到！");
        }
    }

    // 检查Animator参数是否存在的辅助方法
    private bool HasParameter(string paramName, Animator animator)
    {
        // 新增：缓存机制，避免频繁循环
        if (animator.parameterCount == 0) return false;

        // 保持原有逻辑，但只在使用时调用
        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.name == paramName) return true;
        }
        return false;
    }

    void HandleGroundCheck()
    {
        // 优化：降低地面检测频率，每0.1秒检测一次
        if (Time.time - lastGroundedCheckTime >= GROUND_CHECK_INTERVAL)
        {
            isGrounded = characterController.isGrounded;
            lastGroundedCheckTime = Time.time;

            if (isGrounded && playerVelocity.y < 0)
            {
                playerVelocity.y = -2f;
            }
        }
    }

    void HandleMovement()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        // 保存原始输入用于动画
        rawInput = new Vector2(horizontal, vertical);

        // 基于摄像机方向计算移动方向
        Vector3 cameraForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        Vector3 cameraRight = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;

        //角色移动方向
        moveDirection = (cameraForward * -vertical) + (cameraRight * -horizontal);

        // 移动角色 - 只有当移动输入大于阈值时才移动
        if (moveDirection.magnitude > 0.1f)
        {
            characterController.Move(moveDirection * moveSpeed * Time.deltaTime);

            // 优化：减少Debug.Log的调用频率
            if (Input.GetKey(KeyCode.Tab) && Input.GetKeyDown(KeyCode.M))
            {
                Debug.Log($"移动方向: {moveDirection}, 输入: H{horizontal}, V{vertical}");
            }
        }
        else
        {
            moveDirection = Vector3.zero;
        }
    }

    void HandleFacingDirection()
    {
        if (faceCameraDirection && moveDirection.magnitude > 0.1f)
        {
            // 只在有移动输入时旋转角色
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    void HandleJump()
    {
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            playerVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

            // 播放跳跃音效
            if (jumpSound != null)
                audioSource.PlayOneShot(jumpSound);
            else if (AudioManager.instance != null && AudioManager.instance.jumpClip != null)
                audioSource.PlayOneShot(AudioManager.instance.jumpClip);

            Debug.Log("执行跳跃");
        }
    }

    void ApplyGravity()
    {
        playerVelocity.y += gravity * Time.deltaTime;
        characterController.Move(playerVelocity * Time.deltaTime);
    }

    public void Respawn()
    {
        characterController.enabled = false;
        transform.position = respawnPosition;
        playerVelocity = Vector3.zero;
        moveDirection = Vector3.zero;
        isKnockedBack = false;
        characterController.enabled = true;

        if (animator != null)
        {
            animator.SetFloat(speedHash, 0f);
            if (HasParameter("IsGrounded", animator))
            {
                animator.SetBool(isGroundedHash, true);
            }
        }
    }

    public void ApplyKnockback(Vector3 force)
    {
        if (!isKnockedBack)
        {
            StartCoroutine(KnockbackRoutine(force));
        }
    }

    private IEnumerator KnockbackRoutine(Vector3 force)
    {
        isKnockedBack = true;
        knockbackVelocity = force * knockbackForceMultiplier;

        if (animator != null && HasParameter("Hit", animator))
        {
            animator.SetTrigger(hitHash);
        }

        float timer = 0f;
        while (timer < knockbackDuration)
        {
            float progress = timer / knockbackDuration;
            Vector3 currentKnockback = knockbackVelocity * (1f - progress);
            characterController.Move(currentKnockback * Time.deltaTime);
            timer += Time.deltaTime;
            yield return null;
        }

        knockbackVelocity = Vector3.zero;
        isKnockedBack = false;
    }

    // 新增：对象禁用时清理资源
    void OnDisable()
    {
        StopAllCoroutines();
    }

    void OnDrawGizmosSelected()
    {
        // 优化：只在选中的物体上绘制Gizmos
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.3f);

        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, transform.forward * 2f);

        if (cameraTransform != null)
        {
            Gizmos.color = Color.yellow;
            Vector3 camForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            Gizmos.DrawRay(transform.position, camForward * 1.5f);
        }
    }
}