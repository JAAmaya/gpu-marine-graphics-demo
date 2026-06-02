using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public static class MarineDemoBootstrapper
{
    const string AssetRoot = "Assets/00_JAmaya";
    const string ScenePath = AssetRoot + "/Scenes/MarineDemo.unity";
    const string MarineTextureFolder = AssetRoot + "/Textures/Marine";
    const string MarineMaterialFolder = AssetRoot + "/Materials/Marine";
    const string MarineMeshFolder = AssetRoot + "/Mesh/Marine";
    const string CreatureComputePath = AssetRoot + "/Shaders/Marine/CreatureMovement.compute";

    [MenuItem("PGATR/Build Marine Demo Scene")]
    public static void BuildScene()
    {
        EnsureFolders();
        AssetDatabase.Refresh();

        Texture2D seagullTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{MarineTextureFolder}/Textura Gaviota.png");
        Texture2D fishTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{MarineTextureFolder}/Textura Pez.png");
        Texture2D oceanDisplacement = CreateOceanDisplacementTexture();

        Material seagullMaterial = CreateMaterial(
            $"{MarineMaterialFolder}/SeagullGeometry.mat",
            "PGATR/Marine/Seagull Geometry",
            seagullTexture);
        seagullMaterial.SetFloat("_Scale", 1.3f);
        seagullMaterial.SetFloat("_WingSpeed", 7.5f);
        seagullMaterial.SetFloat("_WingAmplitude", 0.55f);
        seagullMaterial.SetColor("_Tint", Color.white);

        Material fishMaterial = CreateMaterial(
            $"{MarineMaterialFolder}/FishGeometry.mat",
            "PGATR/Marine/Fish Geometry",
            fishTexture);
        fishMaterial.SetFloat("_Scale", 1.1f);
        fishMaterial.SetFloat("_TailSpeed", 11f);
        fishMaterial.SetFloat("_TailAmplitude", 0.68f);
        fishMaterial.SetColor("_Tint", new Color(1f, 0.92f, 0.82f, 1f));

        Material oceanMaterial = CreateMaterial(
            $"{MarineMaterialFolder}/OceanTessellation.mat",
            "PGATR/Marine/Ocean Tessellation",
            null);
        oceanMaterial.SetTexture("_DisplacementTex", oceanDisplacement);
        oceanMaterial.SetColor("_WaterColor", new Color(0.02f, 0.28f, 0.52f, 1f));
        oceanMaterial.SetColor("_FoamColor", new Color(0.72f, 0.95f, 1f, 1f));
        oceanMaterial.SetFloat("_WaveSpeed", 0.12f);
        oceanMaterial.SetFloat("_WaveScale", 0.09f);
        oceanMaterial.SetFloat("_WaveHeight", 1.35f);
        oceanMaterial.SetFloat("_Alpha", 0.84f);
        oceanMaterial.SetFloat("_FoamStart", 0.67f);
        oceanMaterial.SetFloat("_FoamEnd", 0.95f);
        oceanMaterial.SetFloat("_FoamIntensity", 1f);
        oceanMaterial.SetFloat("_BrightnessMin", 0.72f);
        oceanMaterial.SetFloat("_BrightnessMax", 1.18f);
        oceanMaterial.SetFloat("_FresnelPower", 4f);
        oceanMaterial.SetFloat("_FresnelIntensity", 0.45f);
        oceanMaterial.SetFloat("_SpecularIntensity", 0.35f);
        oceanMaterial.SetFloat("_Smoothness", 48f);
        oceanMaterial.SetFloat("_DepthFadeDistance", 1.5f);
        oceanMaterial.SetFloat("_DepthFadeMinAlpha", 0.15f);
        oceanMaterial.SetFloat("_ShoreFoamDistance", 2.5f);
        oceanMaterial.SetFloat("_ShoreFoamIntensity", 1f);
        oceanMaterial.SetColor("_ShoreFoamColor", new Color(0.85f, 0.97f, 1f, 1f));
        oceanMaterial.SetColor("_WireColor", new Color(0.02f, 0.95f, 1f, 1f));
        oceanMaterial.SetFloat("_TessellationNear", 18f);
        oceanMaterial.SetFloat("_TessellationFar", 3f);
        oceanMaterial.SetFloat("_TessellationNearDistance", 10f);
        oceanMaterial.SetFloat("_TessellationFarDistance", 75f);
        oceanMaterial.SetFloat("_WireframeEnabled", 0f);
        oceanMaterial.SetFloat("_WireThickness", 0.018f);

        AssetDatabase.SaveAssets();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "MarineDemo";

        CreateCamera();
        CreateLight();
        CreateOcean(oceanMaterial);
        CreatePointCloud("SeagullPoints", seagullMaterial, PointCloudGenerator.SurfaceMode.Air, 54, 101, new Vector2(75f, 65f), new Vector2(8f, 19f), 1.25f);
        CreatePointCloud("FishPoints", fishMaterial, PointCloudGenerator.SurfaceMode.Underwater, 72, 202, new Vector2(48f, 38f), new Vector2(0.7f, 4.2f), 1.05f);
        CreateController(oceanMaterial);
        UpgradeSceneToComputeMovement(oceanMaterial);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.48f, 0.58f, 0.66f);
        Camera.main.clearFlags = CameraClearFlags.SolidColor;
        Camera.main.backgroundColor = new Color(0.56f, 0.78f, 0.94f);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log($"Marine demo scene generated at {ScenePath}");
    }

    [MenuItem("PGATR/Regenerate Ocean Displacement Texture")]
    public static void RegenerateOceanDisplacementTexture()
    {
        EnsureFolders();
        Texture2D texture = CreateOceanDisplacementTexture();
        Debug.Log($"Ocean displacement texture regenerated: {AssetDatabase.GetAssetPath(texture)}");
    }

    [MenuItem("PGATR/Upgrade Marine Demo Compute Movement")]
    public static void UpgradeSceneToComputeMovement()
    {
        Material oceanMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MarineMaterialFolder}/OceanTessellation.mat");
        UpgradeSceneToComputeMovement(oceanMaterial);
    }

    static void UpgradeSceneToComputeMovement(Material oceanMaterial)
    {
        EnsureFolders();
        AssetDatabase.Refresh();

        ComputeShader movementCompute = AssetDatabase.LoadAssetAtPath<ComputeShader>(CreatureComputePath);
        if (movementCompute == null)
            throw new System.InvalidOperationException($"Compute shader not found: {CreatureComputePath}");

        Texture2D seagullTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{MarineTextureFolder}/Textura Gaviota.png");
        Texture2D fishTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{MarineTextureFolder}/Textura Pez.png");

        Material seagullComputeMaterial = CreateMaterial(
            $"{MarineMaterialFolder}/SeagullComputeGeometry.mat",
            "PGATR/Marine/Seagull Compute Geometry",
            seagullTexture);
        seagullComputeMaterial.SetFloat("_Scale", 1.3f);
        seagullComputeMaterial.SetFloat("_WingSpeed", 7.5f);
        seagullComputeMaterial.SetFloat("_WingAmplitude", 0.55f);
        seagullComputeMaterial.SetColor("_Tint", Color.white);

        Material fishComputeMaterial = CreateMaterial(
            $"{MarineMaterialFolder}/FishComputeGeometry.mat",
            "PGATR/Marine/Fish Compute Geometry",
            fishTexture);
        fishComputeMaterial.SetTextureScale("_MainTex", new Vector2(-1f, 1f));
        fishComputeMaterial.SetFloat("_Scale", 1.1f);
        fishComputeMaterial.SetFloat("_TailSpeed", 4.48f);
        fishComputeMaterial.SetFloat("_TailAmplitude", 0.17f);
        fishComputeMaterial.SetColor("_Tint", new Color(1f, 0.92f, 0.82f, 1f));

        ConfigureCreatureRenderer(
            "SeagullPoints",
            ComputeCreatureRenderer.CreatureType.Seagull,
            movementCompute,
            seagullComputeMaterial,
            oceanMaterial,
            54,
            101,
            new Vector2(75f, 65f),
            new Vector2(8f, 19f),
            1.25f,
            4.2f,
            0.75f,
            1.2f,
            0.85f);

        ConfigureCreatureRenderer(
            "FishPoints",
            ComputeCreatureRenderer.CreatureType.Fish,
            movementCompute,
            fishComputeMaterial,
            oceanMaterial,
            72,
            202,
            new Vector2(48f, 38f),
            new Vector2(0.7f, 4.2f),
            1.05f,
            2.4f,
            0.65f,
            0.35f,
            1.15f);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Marine demo compute movement enabled for SeagullPoints and FishPoints.");
    }

    static void EnsureFolders()
    {
        EnsureFolder(AssetRoot + "/Scripts");
        EnsureFolder(AssetRoot + "/Scripts/Editor");
        EnsureFolder(AssetRoot + "/Shaders");
        EnsureFolder(AssetRoot + "/Shaders/Marine");
        EnsureFolder(AssetRoot + "/Materials");
        EnsureFolder(MarineMaterialFolder);
        EnsureFolder(AssetRoot + "/Textures");
        EnsureFolder(MarineTextureFolder);
        EnsureFolder(AssetRoot + "/Mesh");
        EnsureFolder(MarineMeshFolder);
        EnsureFolder(AssetRoot + "/Scenes");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent ?? "Assets", name);
    }

    static Material CreateMaterial(string path, string shaderName, Texture texture)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null)
            throw new System.InvalidOperationException($"Shader not found: {shaderName}");

        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.shader = shader;
        }

        if (texture != null)
            material.SetTexture("_MainTex", texture);

        EditorUtility.SetDirty(material);
        return material;
    }

    static Texture2D CreateOceanDisplacementTexture()
    {
        const string path = MarineTextureFolder + "/OceanDisplacement.png";
        const int size = 256;

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float n1 = TileablePerlin(u, v, 5.0f, 5.0f, 0f, 0f);
                float n2 = TileablePerlin(u, v, 13.0f, 9.0f, 17.2f, 4.1f);
                float waves = Mathf.Sin((u * 6f + v * 4f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                float value = Mathf.Clamp01(n1 * 0.58f + n2 * 0.28f + waves * 0.14f);
                texture.SetPixel(x, y, new Color(value, value, value, 1f));
            }
        }

        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float TileablePerlin(float u, float v, float frequencyX, float frequencyY, float offsetX, float offsetY)
    {
        float x = u * frequencyX + offsetX;
        float y = v * frequencyY + offsetY;

        float n00 = Mathf.PerlinNoise(x, y);
        float n10 = Mathf.PerlinNoise(x - frequencyX, y);
        float n01 = Mathf.PerlinNoise(x, y - frequencyY);
        float n11 = Mathf.PerlinNoise(x - frequencyX, y - frequencyY);

        float nx0 = Mathf.Lerp(n00, n10, u);
        float nx1 = Mathf.Lerp(n01, n11, u);
        return Mathf.Lerp(nx0, nx1, v);
    }

    static void CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.position = new Vector3(0f, 10f, -24f);
        camera.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
        camera.fieldOfView = 62f;
        camera.farClipPlane = 300f;

        FreeCameraController controller = cameraObject.AddComponent<FreeCameraController>();
        controller.moveSpeed = 12f;
        controller.fastMultiplier = 3f;
        controller.verticalSpeed = 8f;
        controller.mouseSensitivity = 2.2f;
        controller.cursorLockedOnStart = true;
    }

    static void CreateLight()
    {
        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        light.color = new Color(1f, 0.96f, 0.88f);
        lightObject.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
    }

    static void CreateOcean(Material oceanMaterial)
    {
        GameObject ocean = new GameObject("Ocean");
        MeshFilter meshFilter = ocean.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = ocean.AddComponent<MeshRenderer>();
        meshFilter.sharedMesh = CreateOceanMeshAsset();
        meshRenderer.sharedMaterial = oceanMaterial;
    }

    static Mesh CreateOceanMeshAsset()
    {
        const string path = MarineMeshFolder + "/OceanLowPoly.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
            return existing;

        const int cells = 8;
        const float size = 100f;
        int vertsPerSide = cells + 1;
        Vector3[] vertices = new Vector3[vertsPerSide * vertsPerSide];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[cells * cells * 6];

        for (int z = 0; z < vertsPerSide; z++)
        {
            for (int x = 0; x < vertsPerSide; x++)
            {
                int i = z * vertsPerSide + x;
                float fx = x / (float)cells;
                float fz = z / (float)cells;
                vertices[i] = new Vector3((fx - 0.5f) * size, 0f, (fz - 0.5f) * size);
                uvs[i] = new Vector2(fx * size, fz * size);
            }
        }

        int t = 0;
        for (int z = 0; z < cells; z++)
        {
            for (int x = 0; x < cells; x++)
            {
                int i = z * vertsPerSide + x;
                triangles[t++] = i;
                triangles[t++] = i + vertsPerSide;
                triangles[t++] = i + 1;
                triangles[t++] = i + 1;
                triangles[t++] = i + vertsPerSide;
                triangles[t++] = i + vertsPerSide + 1;
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "OceanLowPoly";
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static void CreatePointCloud(string objectName, Material material, PointCloudGenerator.SurfaceMode mode, int count, int seed, Vector2 area, Vector2 height, float scale)
    {
        GameObject pointCloud = new GameObject(objectName);
        MeshRenderer renderer = pointCloud.AddComponent<MeshRenderer>();
        PointCloudGenerator generator = pointCloud.AddComponent<PointCloudGenerator>();
        renderer.sharedMaterial = material;
        generator.surfaceMode = mode;
        generator.count = count;
        generator.seed = seed;
        generator.areaSize = area;
        generator.heightRange = height;
        generator.baseScale = scale;
        generator.Regenerate();
    }

    static void ConfigureCreatureRenderer(
        string objectName,
        ComputeCreatureRenderer.CreatureType creatureType,
        ComputeShader movementCompute,
        Material renderMaterial,
        Material oceanMaterial,
        int count,
        int seed,
        Vector2 areaSize,
        Vector2 heightRange,
        float baseScale,
        float moveSpeed,
        float turnSpeed,
        float verticalAmplitude,
        float verticalSpeed)
    {
        GameObject target = GameObject.Find(objectName);
        if (target == null)
            target = new GameObject(objectName);

        MeshRenderer meshRenderer = target.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
            meshRenderer.enabled = false;

        PointCloudGenerator pointCloudGenerator = target.GetComponent<PointCloudGenerator>();
        if (pointCloudGenerator != null)
            pointCloudGenerator.enabled = false;

        ComputeCreatureRenderer renderer = target.GetComponent<ComputeCreatureRenderer>();
        if (renderer == null)
            renderer = target.AddComponent<ComputeCreatureRenderer>();

        renderer.creatureType = creatureType;
        renderer.count = count;
        renderer.seed = seed;
        renderer.areaSize = areaSize;
        renderer.heightRange = heightRange;
        renderer.baseScale = baseScale;
        renderer.moveSpeed = moveSpeed;
        renderer.turnSpeed = turnSpeed;
        renderer.verticalAmplitude = verticalAmplitude;
        renderer.verticalSpeed = verticalSpeed;
        renderer.movementCompute = movementCompute;
        renderer.renderMaterial = renderMaterial;
        renderer.oceanMaterial = oceanMaterial;
        EditorUtility.SetDirty(target);
    }

    static void CreateController(Material oceanMaterial)
    {
        GameObject controllerObject = new GameObject("MarineDemoController");
        MarineDemoController controller = controllerObject.AddComponent<MarineDemoController>();
        controller.oceanMaterial = oceanMaterial;
        controller.wireframeKey = Key.Tab;
        controller.alternateWireframeKey = Key.F1;
        controller.wireframeEnabled = false;
        controller.showHelp = true;
    }
}
