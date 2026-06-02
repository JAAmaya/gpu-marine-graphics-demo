using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class PointCloudGenerator : MonoBehaviour
{
    public enum SurfaceMode
    {
        Air,
        Underwater
    }

    [Min(1)] public int count = 64;
    public Vector2 areaSize = new Vector2(60f, 60f);
    public Vector2 heightRange = new Vector2(8f, 18f);
    [Min(0.01f)] public float baseScale = 1f;
    public int seed = 1234;
    public SurfaceMode surfaceMode = SurfaceMode.Air;

    Mesh generatedMesh;

    void Awake()
    {
        Regenerate();
    }

    void OnEnable()
    {
        Regenerate();
    }

    void OnValidate()
    {
        count = Mathf.Max(1, count);
        areaSize.x = Mathf.Max(1f, areaSize.x);
        areaSize.y = Mathf.Max(1f, areaSize.y);
        baseScale = Mathf.Max(0.01f, baseScale);
        Regenerate();
    }

    public void Regenerate()
    {
        MeshFilter meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null)
            return;

        if (generatedMesh == null)
        {
            generatedMesh = new Mesh();
            generatedMesh.name = $"{name}_PointCloud";
            generatedMesh.MarkDynamic();
        }

        var vertices = new List<Vector3>(count);
        var uvs = new List<Vector2>(count);
        var colors = new List<Color>(count);
        int[] indices = new int[count];

        var random = new System.Random(seed);
        for (int i = 0; i < count; i++)
        {
            float x = LerpRandom(random, -areaSize.x * 0.5f, areaSize.x * 0.5f);
            float z = LerpRandom(random, -areaSize.y * 0.5f, areaSize.y * 0.5f);
            float y = LerpRandom(random, heightRange.x, heightRange.y);

            if (surfaceMode == SurfaceMode.Underwater)
                y = -Mathf.Abs(y);

            float scale = baseScale * LerpRandom(random, 0.75f, 1.35f);
            float phase = LerpRandom(random, 0f, Mathf.PI * 2f);
            float heading = LerpRandom(random, 0f, Mathf.PI * 2f);

            vertices.Add(new Vector3(x, y, z));
            uvs.Add(new Vector2(scale, phase));
            colors.Add(new Color(Mathf.Cos(heading), Mathf.Sin(heading), Random01(random), 1f));
            indices[i] = i;
        }

        generatedMesh.Clear();
        generatedMesh.SetVertices(vertices);
        generatedMesh.SetUVs(0, uvs);
        generatedMesh.SetColors(colors);
        generatedMesh.SetIndices(indices, MeshTopology.Points, 0, false);
        generatedMesh.bounds = new Bounds(Vector3.zero, new Vector3(areaSize.x + 20f, Mathf.Abs(heightRange.y - heightRange.x) + 40f, areaSize.y + 20f));

        meshFilter.sharedMesh = generatedMesh;
    }

    static float LerpRandom(System.Random random, float min, float max)
    {
        return Mathf.Lerp(min, max, Random01(random));
    }

    static float Random01(System.Random random)
    {
        return (float)random.NextDouble();
    }
}
