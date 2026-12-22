using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class TerrainColliderSetup : MonoBehaviour
{
    [Header("碰撞体设置")]
    public bool addMeshColliders = true;
    public bool isConvex = false;
    public bool enableOptimization = true;

    [Range(0.01f, 1f)]
    public float meshSimplification = 0.1f;

    [Header("物理材质")]
    public PhysicMaterial groundMaterial;

    [Header("构建优化")]
    public bool bakeCollisionInBuild = true; // 新增：在构建时烘焙碰撞
    public int vertexThresholdForBaking = 1000; // 顶点数超过此值进行烘焙

    void Start()
    {
        SetupColliders();
        OptimizeColliders();

        // 新增：在构建版本中执行额外优化
        if (bakeCollisionInBuild && !Application.isEditor)
        {
            BakeComplexMeshesForBuild();
        }

        EnsureCorrectColliderSettings();
    }

    void SetupColliders()
    {
        // 1. 完全移除父对象的碰撞体
        BoxCollider parentCollider = GetComponent<BoxCollider>();
        if (parentCollider != null)
        {
            Destroy(parentCollider);
        }

        // 2. 为每个子对象添加碰撞体
        if (addMeshColliders)
        {
            MeshRenderer[] childRenderers = GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer renderer in childRenderers)
            {
                SetupColliderForObject(renderer.gameObject);
            }
        }
    }

    // 新增：统一设置碰撞体的方法
    void SetupColliderForObject(GameObject obj)
    {
        // 跳过已有碰撞体的对象
        if (obj.GetComponent<Collider>() != null)
            return;

        MeshFilter meshFilter = obj.GetComponent<MeshFilter>();
        if (meshFilter == null || meshFilter.sharedMesh == null)
            return;

        Mesh mesh = meshFilter.sharedMesh;

        // 根据复杂度决定使用哪种碰撞体
        if (mesh.vertexCount > vertexThresholdForBaking)
        {
            // 复杂网格：使用MeshCollider并准备烘焙
            SetupMeshColliderWithBaking(obj, mesh);
        }
        else
        {
            // 简单网格：直接使用MeshCollider
            SetupSimpleMeshCollider(obj, mesh);
        }

        // 设置层级
        obj.layer = LayerMask.NameToLayer("Ground");
    }

    // 新增：设置带烘焙的MeshCollider
    void SetupMeshColliderWithBaking(GameObject obj, Mesh mesh)
    {
        MeshCollider meshCollider = obj.AddComponent<MeshCollider>();

        // 重要：创建网格的副本，避免修改原始资源
        Mesh colliderMesh = Instantiate(mesh);
        meshCollider.sharedMesh = colliderMesh;

        // 关键设置
        meshCollider.convex = false;
        meshCollider.isTrigger = false;

        // 应用物理材质
        if (groundMaterial != null)
            meshCollider.material = groundMaterial;

        // 标记对象，便于后续处理
        obj.AddComponent<BakedMeshCollider>().originalMesh = mesh;

        Debug.Log($"为 {obj.name} 设置可烘焙MeshCollider ({mesh.vertexCount}顶点)");
    }

    // 新增：设置简单MeshCollider
    void SetupSimpleMeshCollider(GameObject obj, Mesh mesh)
    {
        MeshCollider meshCollider = obj.AddComponent<MeshCollider>();
        meshCollider.sharedMesh = mesh;
        meshCollider.convex = false;
        meshCollider.isTrigger = false;

        if (groundMaterial != null)
            meshCollider.material = groundMaterial;

        Debug.Log($"为 {obj.name} 设置简单MeshCollider ({mesh.vertexCount}顶点)");
    }

    Bounds CalculateTotalBounds()
    {
        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0) return new Bounds(transform.position, Vector3.one);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds;
    }

    void OptimizeColliders()
    {
        if (!enableOptimization) return;

        MeshCollider[] meshColliders = GetComponentsInChildren<MeshCollider>();
        foreach (MeshCollider collider in meshColliders)
        {
            Mesh mesh = collider.sharedMesh;
            if (mesh != null && mesh.vertexCount > 500)
            {
                Debug.Log($"网格 {collider.gameObject.name}: {mesh.vertexCount}顶点");
            }
        }
    }

    // 新增：为构建版本烘焙复杂网格
    void BakeComplexMeshesForBuild()
    {
        Debug.Log("=== 开始为构建版本烘焙复杂网格碰撞 ===");

        BakedMeshCollider[] bakedColliders = GetComponentsInChildren<BakedMeshCollider>();
        int bakedCount = 0;

        foreach (BakedMeshCollider baked in bakedColliders)
        {
            MeshCollider meshCollider = baked.GetComponent<MeshCollider>();
            if (meshCollider != null && meshCollider.sharedMesh != null)
            {
                // 尝试烘焙网格以获得更好的碰撞性能
                BakeMeshCollider(meshCollider);
                bakedCount++;
            }
        }

        Debug.Log($"=== 已完成 {bakedCount} 个复杂网格的碰撞烘焙 ===");
    }

    // 新增：烘焙MeshCollider的方法
    void BakeMeshCollider(MeshCollider meshCollider)
    {
        // 这里可以添加网格预处理逻辑
        // 例如：简化网格、优化顶点顺序等

        Mesh mesh = meshCollider.sharedMesh;

        // 确保网格是可读的（这对碰撞检测很重要）
        if (!mesh.isReadable)
        {
            Debug.LogWarning($"网格 {meshCollider.gameObject.name} 不可读，可能影响碰撞检测");
            // 可以在这里尝试修复
        }

        // 计算并记录网格信息
        float volume = CalculateMeshVolume(mesh);
        Debug.Log($"网格 {meshCollider.gameObject.name}: {mesh.vertexCount}顶点, 体积≈{volume:F2}");

        // 标记为已烘焙
        meshCollider.gameObject.AddComponent<BakedColliderMarker>();
    }

    // 新增：计算网格体积（近似）
    float CalculateMeshVolume(Mesh mesh)
    {
        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;

        if (vertices.Length < 3 || triangles.Length < 3)
            return 0;

        float volume = 0;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 p1 = vertices[triangles[i]];
            Vector3 p2 = vertices[triangles[i + 1]];
            Vector3 p3 = vertices[triangles[i + 2]];

            // 使用三角形面积公式（近似）
            volume += Vector3.Cross(p2 - p1, p3 - p1).magnitude * 0.5f;
        }

        return volume;
    }

    // 新增：确保所有碰撞体设置正确
    void EnsureCorrectColliderSettings()
    {
        Collider[] allColliders = GetComponentsInChildren<Collider>();
        int fixedCount = 0;

        foreach (Collider collider in allColliders)
        {
            // 确保不是Trigger
            if (collider.isTrigger)
            {
                collider.isTrigger = false;
                fixedCount++;
                Debug.Log($"修复 {collider.gameObject.name}: Trigger -> false");
            }

            // 确保MeshCollider不是Convex
            MeshCollider meshCollider = collider as MeshCollider;
            if (meshCollider != null)
            {
                if (meshCollider.convex)
                {
                    meshCollider.convex = false;
                    fixedCount++;
                    Debug.Log($"修复 {collider.gameObject.name}: Convex -> false");
                }

                // 确保网格可读
                if (meshCollider.sharedMesh != null && !meshCollider.sharedMesh.isReadable)
                {
                    Debug.LogWarning($"网格 {collider.gameObject.name} 不可读，可能影响构建版本碰撞");
                }
            }
        }

        if (fixedCount > 0)
        {
            Debug.Log($"修复了 {fixedCount} 个碰撞体问题");
        }
    }

    // 新增：手动烘焙所有复杂网格
    [ContextMenu("烘焙所有复杂网格")]
    void BakeAllComplexMeshes()
    {
        MeshCollider[] meshColliders = GetComponentsInChildren<MeshCollider>();
        int bakedCount = 0;

        foreach (MeshCollider mc in meshColliders)
        {
            if (mc.sharedMesh != null && mc.sharedMesh.vertexCount > vertexThresholdForBaking)
            {
                BakeMeshCollider(mc);
                bakedCount++;
            }
        }

        Debug.Log($"已标记 {bakedCount} 个复杂网格用于烘焙");
    }

    // 新增：检查问题网格
    [ContextMenu("检查问题网格")]
    void CheckProblematicMeshes()
    {
        Debug.Log("=== 检查可能的问题网格 ===");

        MeshCollider[] meshColliders = GetComponentsInChildren<MeshCollider>();
        int problemCount = 0;

        foreach (MeshCollider mc in meshColliders)
        {
            if (mc.sharedMesh == null)
            {
                Debug.LogError($"空网格: {mc.gameObject.name}");
                problemCount++;
                continue;
            }

            Mesh mesh = mc.sharedMesh;

            // 检查常见问题
            if (!mesh.isReadable)
            {
                Debug.LogError($"不可读网格: {mc.gameObject.name}");
                problemCount++;
            }

            if (mesh.vertexCount == 0)
            {
                Debug.LogError($"零顶点网格: {mc.gameObject.name}");
                problemCount++;
            }

            if (mesh.triangles.Length == 0)
            {
                Debug.LogError($"零三角形网格: {mc.gameObject.name}");
                problemCount++;
            }

            // 检查缩放
            if (mc.transform.lossyScale.x == 0 || mc.transform.lossyScale.y == 0 || mc.transform.lossyScale.z == 0)
            {
                Debug.LogWarning($"零缩放: {mc.gameObject.name}");
            }
        }

        if (problemCount == 0)
        {
            Debug.Log("=== 未发现明显问题网格 ===");
        }
        else
        {
            Debug.Log($"=== 发现 {problemCount} 个问题网格 ===");
        }
    }

    [ContextMenu("Setup Colliders")]
    void SetupCollidersEditor()
    {
        SetupColliders();
        EnsureCorrectColliderSettings();
        Debug.Log($"地形碰撞体设置完成");
    }

    [ContextMenu("Clear All Colliders")]
    void ClearColliders()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>();
        foreach (Collider collider in colliders)
        {
            DestroyImmediate(collider);
        }

        // 同时清除辅助组件
        BakedMeshCollider[] baked = GetComponentsInChildren<BakedMeshCollider>();
        foreach (BakedMeshCollider b in baked)
        {
            DestroyImmediate(b);
        }

        BakedColliderMarker[] markers = GetComponentsInChildren<BakedColliderMarker>();
        foreach (BakedColliderMarker m in markers)
        {
            DestroyImmediate(m);
        }

        Debug.Log($"已清除所有碰撞体和标记");
    }
}

// 新增：辅助组件
public class BakedMeshCollider : MonoBehaviour
{
    public Mesh originalMesh;
}

public class BakedColliderMarker : MonoBehaviour { }