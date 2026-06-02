using System;
using System.Runtime.InteropServices;
using UnityEngine;

[ExecuteAlways]
public sealed class ComputeCreatureRenderer : MonoBehaviour
{
    public enum CreatureType
    {
        Seagull,
        Fish
    }

    [StructLayout(LayoutKind.Sequential)]
    struct CreatureState
    {
        public Vector3 position;
        public Vector3 velocity;
        public float scale;
        public float phase;
        public float variation;
    }

    const int ThreadGroupSize = 64;
    const int CreatureStateStride = 36;

    public CreatureType creatureType;
    [Min(1)] public int count = 64;
    public Vector2 areaSize = new Vector2(60f, 60f);
    public Vector2 heightRange = new Vector2(6f, 18f);
    [Min(0.01f)] public float baseScale = 1f;
    public int seed = 1234;
    public float moveSpeed = 2f;
    public float turnSpeed = 0.6f;
    public float verticalAmplitude = 1f;
    public float verticalSpeed = 1f;
    [Header("Seagull Boids")]
    [Min(0.01f)] public float perceptionRadius = 11f;
    [Min(0.01f)] public float separationRadius = 3.2f;
    [Min(0f)] public float separationWeight = 2.4f;
    [Min(0f)] public float alignmentWeight = 1.1f;
    [Min(0f)] public float cohesionWeight = 0.8f;
    [Min(0f)] public float boundsWeight = 1.7f;
    [Min(0f)] public float wanderWeight = 0.25f;
    [Min(0f)] public float minSpeed = 2.2f;
    [Min(0.01f)] public float maxSpeed = 6.2f;
    [Min(0.01f)] public float maxSteerForce = 4f;
    public ComputeShader movementCompute;
    public Material renderMaterial;
    [Header("Ocean Waves")]
    public Material oceanMaterial;

    ComputeBuffer readBuffer;
    ComputeBuffer writeBuffer;
    int kernel;
    int cachedCount = -1;
    int cachedSeed;
    Vector2 cachedAreaSize;
    Vector2 cachedHeightRange;
    Vector3 cachedPosition;
    float cachedBaseScale;
    CreatureType cachedCreatureType;
    bool isInitialized;

    static readonly int CreaturesId = Shader.PropertyToID("_Creatures");
    static readonly int CountId = Shader.PropertyToID("_Count");
    static readonly int DeltaTimeId = Shader.PropertyToID("_DeltaTime");
    static readonly int TimeId = Shader.PropertyToID("_TimeValue");
    static readonly int AreaCenterId = Shader.PropertyToID("_AreaCenter");
    static readonly int AreaSizeId = Shader.PropertyToID("_AreaSize");
    static readonly int HeightRangeId = Shader.PropertyToID("_HeightRange");
    static readonly int DisplacementTexId = Shader.PropertyToID("_DisplacementTex");
    static readonly int DisplacementTexSTId = Shader.PropertyToID("_DisplacementTex_ST");
    static readonly int MoveSpeedId = Shader.PropertyToID("_MoveSpeed");
    static readonly int TurnSpeedId = Shader.PropertyToID("_TurnSpeed");
    static readonly int VerticalAmplitudeId = Shader.PropertyToID("_VerticalAmplitude");
    static readonly int VerticalSpeedId = Shader.PropertyToID("_VerticalSpeed");
    static readonly int WaveSpeedId = Shader.PropertyToID("_WaveSpeed");
    static readonly int WaveScaleId = Shader.PropertyToID("_WaveScale");
    static readonly int WaveHeightId = Shader.PropertyToID("_WaveHeight");
    static readonly int CreatureReadId = Shader.PropertyToID("_CreatureRead");
    static readonly int CreatureWriteId = Shader.PropertyToID("_CreatureWrite");
    static readonly int PerceptionRadiusId = Shader.PropertyToID("_PerceptionRadius");
    static readonly int SeparationRadiusId = Shader.PropertyToID("_SeparationRadius");
    static readonly int SeparationWeightId = Shader.PropertyToID("_SeparationWeight");
    static readonly int AlignmentWeightId = Shader.PropertyToID("_AlignmentWeight");
    static readonly int CohesionWeightId = Shader.PropertyToID("_CohesionWeight");
    static readonly int BoundsWeightId = Shader.PropertyToID("_BoundsWeight");
    static readonly int WanderWeightId = Shader.PropertyToID("_WanderWeight");
    static readonly int MinSpeedId = Shader.PropertyToID("_MinSpeed");
    static readonly int MaxSpeedId = Shader.PropertyToID("_MaxSpeed");
    static readonly int MaxSteerForceId = Shader.PropertyToID("_MaxSteerForce");
    const string DisplacementTexName = "_DisplacementTex";

    void OnEnable()
    {
        Initialize();
    }

    void OnDisable()
    {
        ReleaseBuffer();
    }

    void OnDestroy()
    {
        ReleaseBuffer();
    }

    void OnValidate()
    {
        count = Mathf.Max(1, count);
        areaSize.x = Mathf.Max(1f, areaSize.x);
        areaSize.y = Mathf.Max(1f, areaSize.y);
        baseScale = Mathf.Max(0.01f, baseScale);
        moveSpeed = Mathf.Max(0f, moveSpeed);
        turnSpeed = Mathf.Max(0f, turnSpeed);
        verticalSpeed = Mathf.Max(0f, verticalSpeed);
        perceptionRadius = Mathf.Max(0.01f, perceptionRadius);
        separationRadius = Mathf.Clamp(separationRadius, 0.01f, perceptionRadius);
        separationWeight = Mathf.Max(0f, separationWeight);
        alignmentWeight = Mathf.Max(0f, alignmentWeight);
        cohesionWeight = Mathf.Max(0f, cohesionWeight);
        boundsWeight = Mathf.Max(0f, boundsWeight);
        wanderWeight = Mathf.Max(0f, wanderWeight);
        minSpeed = Mathf.Max(0f, minSpeed);
        maxSpeed = Mathf.Max(0.01f, maxSpeed);
        maxSteerForce = Mathf.Max(0.01f, maxSteerForce);
        if (maxSpeed < minSpeed)
            maxSpeed = minSpeed;

        if (isActiveAndEnabled)
            Initialize();
    }

    void Update()
    {
        if (!Application.isPlaying)
        {
            Initialize();
            Draw();
            return;
        }

        if (!Initialize())
            return;

        movementCompute.SetInt(CountId, count);
        movementCompute.SetFloat(DeltaTimeId, Time.deltaTime);
        movementCompute.SetFloat(TimeId, Time.time);
        movementCompute.SetVector(AreaCenterId, new Vector4(transform.position.x, transform.position.y, transform.position.z, 0f));
        movementCompute.SetVector(AreaSizeId, new Vector4(areaSize.x, areaSize.y, 0f, 0f));
        movementCompute.SetVector(HeightRangeId, new Vector4(heightRange.x, heightRange.y, 0f, 0f));
        movementCompute.SetFloat(MoveSpeedId, moveSpeed);
        movementCompute.SetFloat(TurnSpeedId, turnSpeed);
        movementCompute.SetFloat(VerticalAmplitudeId, verticalAmplitude);
        movementCompute.SetFloat(VerticalSpeedId, verticalSpeed);
        ApplyOceanWaveParameters();
        movementCompute.SetFloat(PerceptionRadiusId, perceptionRadius);
        movementCompute.SetFloat(SeparationRadiusId, separationRadius);
        movementCompute.SetFloat(SeparationWeightId, separationWeight);
        movementCompute.SetFloat(AlignmentWeightId, alignmentWeight);
        movementCompute.SetFloat(CohesionWeightId, cohesionWeight);
        movementCompute.SetFloat(BoundsWeightId, boundsWeight);
        movementCompute.SetFloat(WanderWeightId, wanderWeight);
        movementCompute.SetFloat(MinSpeedId, minSpeed);
        movementCompute.SetFloat(MaxSpeedId, maxSpeed);
        movementCompute.SetFloat(MaxSteerForceId, maxSteerForce);
        movementCompute.SetBuffer(kernel, CreatureReadId, readBuffer);
        movementCompute.SetBuffer(kernel, CreatureWriteId, writeBuffer);

        int groups = Mathf.CeilToInt(count / (float)ThreadGroupSize);
        movementCompute.Dispatch(kernel, groups, 1, 1);
        SwapBuffers();

        Draw();
    }

    bool Initialize()
    {
        if (movementCompute == null || renderMaterial == null)
            return false;

        if (readBuffer != null && writeBuffer != null && isInitialized && !NeedsReinitialize())
            return true;

        ReleaseBuffer();
        cachedCount = count;
        cachedSeed = seed;
        cachedAreaSize = areaSize;
        cachedHeightRange = heightRange;
        cachedPosition = transform.position;
        cachedBaseScale = baseScale;
        cachedCreatureType = creatureType;
        readBuffer = new ComputeBuffer(count, CreatureStateStride, ComputeBufferType.Structured);
        writeBuffer = new ComputeBuffer(count, CreatureStateStride, ComputeBufferType.Structured);

        CreatureState[] initialState = CreateInitialState();
        readBuffer.SetData(initialState);
        writeBuffer.SetData(initialState);

        string kernelName = creatureType == CreatureType.Seagull ? "UpdateSeagulls" : "UpdateFish";
        kernel = movementCompute.FindKernel(kernelName);
        renderMaterial.SetBuffer(CreaturesId, readBuffer);
        isInitialized = true;
        return true;
    }

    void ApplyOceanWaveParameters()
    {
        ResolveOceanMaterial();

        Texture displacement = null;
        Vector4 displacementST = new Vector4(1f, 1f, 0f, 0f);
        float waveSpeed = 0f;
        float waveScale = 0f;
        float waveHeight = 0f;

        if (oceanMaterial != null && oceanMaterial.HasProperty(DisplacementTexId))
        {
            displacement = oceanMaterial.GetTexture(DisplacementTexName);
            Vector2 textureScale = oceanMaterial.GetTextureScale(DisplacementTexName);
            Vector2 textureOffset = oceanMaterial.GetTextureOffset(DisplacementTexName);
            displacementST = new Vector4(textureScale.x, textureScale.y, textureOffset.x, textureOffset.y);

            if (oceanMaterial.HasProperty(WaveSpeedId))
                waveSpeed = oceanMaterial.GetFloat(WaveSpeedId);
            if (oceanMaterial.HasProperty(WaveScaleId))
                waveScale = oceanMaterial.GetFloat(WaveScaleId);
            if (oceanMaterial.HasProperty(WaveHeightId))
                waveHeight = oceanMaterial.GetFloat(WaveHeightId);
        }

        movementCompute.SetTexture(kernel, DisplacementTexId, displacement != null ? displacement : Texture2D.grayTexture);
        movementCompute.SetVector(DisplacementTexSTId, displacementST);
        movementCompute.SetFloat(WaveSpeedId, waveSpeed);
        movementCompute.SetFloat(WaveScaleId, waveScale);
        movementCompute.SetFloat(WaveHeightId, waveHeight);
    }

    void ResolveOceanMaterial()
    {
        if (oceanMaterial != null)
            return;

        GameObject ocean = GameObject.Find("Ocean");
        if (ocean != null && ocean.TryGetComponent(out MeshRenderer oceanRenderer))
            oceanMaterial = oceanRenderer.sharedMaterial;
    }

    CreatureState[] CreateInitialState()
    {
        var states = new CreatureState[count];
        var random = new System.Random(seed);

        for (int i = 0; i < count; i++)
        {
            float x = RandomRange(random, -areaSize.x * 0.5f, areaSize.x * 0.5f);
            float z = RandomRange(random, -areaSize.y * 0.5f, areaSize.y * 0.5f);
            float y = RandomRange(random, heightRange.x, heightRange.y);
            Vector3 center = transform.position;
            if (creatureType == CreatureType.Fish)
                y = center.y - Mathf.Abs(y);
            else
                y += center.y;

            float heading = RandomRange(random, 0f, Mathf.PI * 2f);
            float speedJitter = RandomRange(random, 0.75f, 1.35f);

            states[i] = new CreatureState
            {
                position = new Vector3(center.x + x, y, center.z + z),
                velocity = new Vector3(Mathf.Cos(heading), 0f, Mathf.Sin(heading)) * speedJitter,
                scale = baseScale * RandomRange(random, 0.75f, 1.35f),
                phase = RandomRange(random, 0f, Mathf.PI * 2f),
                variation = RandomRange(random, 0f, 1f)
            };
        }

        return states;
    }

    bool NeedsReinitialize()
    {
        return cachedCount != count
            || cachedSeed != seed
            || cachedAreaSize != areaSize
            || cachedHeightRange != heightRange
            || cachedPosition != transform.position
            || !Mathf.Approximately(cachedBaseScale, baseScale)
            || cachedCreatureType != creatureType;
    }

    void Draw()
    {
        if (readBuffer == null || renderMaterial == null)
            return;

        renderMaterial.SetBuffer(CreaturesId, readBuffer);
        Graphics.DrawProcedural(renderMaterial, CalculateDrawBounds(), MeshTopology.Points, count);
    }

    Bounds CalculateDrawBounds()
    {
        float horizontalPadding = Mathf.Max(8f, baseScale * 4f);
        float verticalPadding = Mathf.Max(8f, baseScale * 4f + verticalAmplitude * 2f);
        float centerY = creatureType == CreatureType.Fish
            ? -(heightRange.x + heightRange.y) * 0.5f
            : (heightRange.x + heightRange.y) * 0.5f;
        Vector3 center = transform.position + new Vector3(0f, centerY, 0f);
        Vector3 size = new Vector3(
            areaSize.x + horizontalPadding * 2f,
            Mathf.Abs(heightRange.y - heightRange.x) + verticalPadding * 2f,
            areaSize.y + horizontalPadding * 2f);
        return new Bounds(center, size);
    }

    void SwapBuffers()
    {
        ComputeBuffer previousReadBuffer = readBuffer;
        readBuffer = writeBuffer;
        writeBuffer = previousReadBuffer;
    }

    void ReleaseBuffer()
    {
        if (readBuffer != null)
        {
            readBuffer.Release();
            readBuffer = null;
        }

        if (writeBuffer != null)
        {
            writeBuffer.Release();
            writeBuffer = null;
        }

        isInitialized = false;
        cachedCount = -1;
    }

    static float RandomRange(System.Random random, float min, float max)
    {
        return Mathf.Lerp(min, max, (float)random.NextDouble());
    }
}
