using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Sc_MeshSurface : MonoBehaviour
{
    private enum SurfaceMode { Normal, HighDensity }
    private enum Subdivision
    {
        [InspectorName("2x")] Double = 2,
        [InspectorName("4x")] Quadruple = 4
    }
    private enum HeightInterpolation { Bilinear, CatmullRom }

    private static readonly ProfilerMarker VertexUpdate = new ProfilerMarker("WalkScape.Surface.UpdateVertices");
    private static readonly ProfilerMarker NormalUpdate = new ProfilerMarker("WalkScape.Surface.RecalculateNormals");

    [SerializeField] private Transform pointsParent;

    [Header("Render Mesh")]
    [SerializeField] private SurfaceMode surfaceMode = SurfaceMode.HighDensity;
    [SerializeField] private Subdivision subdivision = Subdivision.Double;
    [SerializeField] private HeightInterpolation heightInterpolation = HeightInterpolation.CatmullRom;

    private Mesh surfaceMesh;
    private Sc_Point[] points;
    private Vector3[] vertices;
    private int[,] pointIndices;
    private Vector3[] gridSamples;
    private Vector3[] interpolatedRows;
    private AxisSample[] denseX;
    private AxisSample[] denseZ;
    private SurfaceMode builtMode;
    private Subdivision builtSubdivision;

    private struct AxisSample
    {
        public int Previous;
        public int First;
        public int Second;
        public int Following;
        public float Fraction;
    }

    private void Awake()
    {
        surfaceMesh = new Mesh { name = "Walkscape Surface" };
        surfaceMesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = surfaceMesh;
    }

    public void RebuildFromPoints(Transform parent)
    {
        pointsParent = parent;
        builtMode = surfaceMode;
        builtSubdivision = subdivision;
        vertices = null;
        gridSamples = null;
        interpolatedRows = null;
        denseX = null;
        denseZ = null;
        surfaceMesh.Clear();

        if (pointsParent == null)
        {
            points = null;
            Debug.LogError("Sc_MeshSurface: Points Parent is missing.");
            return;
        }

        points = pointsParent.GetComponentsInChildren<Sc_Point>();
        if (points.Length < 4)
        {
            Debug.LogWarning("Sc_MeshSurface: Not enough Points.");
            return;
        }

        int xCount = 1;
        int zCount = 1;
        foreach (Sc_Point point in points)
        {
            xCount = Mathf.Max(xCount, point.xIndex + 1);
            zCount = Mathf.Max(zCount, point.zIndex + 1);
        }

        pointIndices = new int[xCount, zCount];
        for (int z = 0; z < zCount; z++)
        for (int x = 0; x < xCount; x++)
            pointIndices[x, z] = -1;

        var pointUVs = new Vector2[points.Length];
        bool completeGrid = xCount >= 2 && zCount >= 2 && (long)xCount * zCount == points.Length;
        for (int i = 0; i < points.Length; i++)
        {
            Sc_Point point = points[i];
            completeGrid &= pointIndices[point.xIndex, point.zIndex] < 0;
            pointIndices[point.xIndex, point.zIndex] = i;
            pointUVs[i] = new Vector2(point.xIndex, point.zIndex);
        }

        int scale = subdivision == Subdivision.Quadruple ? 4 : 2;
        long width = (xCount - 1L) * scale + 1;
        long depth = (zCount - 1L) * scale + 1;
        long denseVertexCount = width * depth;
        bool canSubdivide = completeGrid && denseVertexCount <= int.MaxValue / 6
            && (denseVertexCount <= ushort.MaxValue || SystemInfo.supports32bitsIndexBuffer);

        var triangles = new List<int>();
        Vector2[] uvs = pointUVs;
        if (surfaceMode == SurfaceMode.HighDensity && canSubdivide)
        {
            denseX = BuildAxisSamples(xCount, scale);
            denseZ = BuildAxisSamples(zCount, scale);
            gridSamples = new Vector3[points.Length];
            interpolatedRows = new Vector3[zCount * denseX.Length];

            uvs = new Vector2[(int)denseVertexCount];
            triangles.Capacity = (denseX.Length - 1) * (denseZ.Length - 1) * 6;
            for (int z = 0; z < denseZ.Length; z++)
            for (int x = 0; x < denseX.Length; x++)
            {
                int i = z * denseX.Length + x;
                uvs[i] = new Vector2((float)x / scale, (float)z / scale);
                if (x + 1 < denseX.Length && z + 1 < denseZ.Length)
                    AddQuad(triangles, i, i + 1, i + denseX.Length, i + denseX.Length + 1);
            }
        }
        else
        {
            if (surfaceMode == SurfaceMode.HighDensity)
                Debug.LogWarning("Sc_MeshSurface: Using the normal mesh because this grid cannot be subdivided.", this);

            for (int z = 0; z < zCount - 1; z++)
            for (int x = 0; x < xCount - 1; x++)
            {
                int p00 = pointIndices[x, z];
                int p10 = pointIndices[x + 1, z];
                int p01 = pointIndices[x, z + 1];
                int p11 = pointIndices[x + 1, z + 1];
                if (p00 >= 0 && p10 >= 0 && p01 >= 0 && p11 >= 0)
                    AddQuad(triangles, p00, p10, p01, p11);
            }
        }

        vertices = new Vector3[uvs.Length];
        surfaceMesh.indexFormat = vertices.Length > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
        surfaceMesh.vertices = vertices;
        surfaceMesh.uv = uvs;
        surfaceMesh.SetTriangles(triangles, 0, false);
        RefreshMesh();

        Debug.Log($"Mesh Surface Created: {points.Length} points, {vertices.Length} vertices, {triangles.Count / 3} triangles.", this);
    }

    private static void AddQuad(List<int> triangles, int p00, int p10, int p01, int p11)
    {
        triangles.Add(p00);
        triangles.Add(p01);
        triangles.Add(p10);
        triangles.Add(p10);
        triangles.Add(p01);
        triangles.Add(p11);
    }

    private static AxisSample[] BuildAxisSamples(int count, int scale)
    {
        var samples = new AxisSample[(count - 1) * scale + 1];
        for (int i = 0; i < samples.Length; i++)
        {
            int first = i / scale;
            samples[i] = new AxisSample
            {
                Previous = Mathf.Max(0, first - 1),
                First = first,
                Second = Mathf.Min(first + 1, count - 1),
                Following = Mathf.Min(first + 2, count - 1),
                Fraction = (float)(i % scale) / scale
            };
        }

        return samples;
    }

    public void RefreshMesh()
    {
        if (vertices == null)
            return;

        using (VertexUpdate.Auto())
        {
            Matrix4x4 worldToLocal = transform.worldToLocalMatrix;
            if (denseX == null)
            {
                for (int i = 0; i < points.Length; i++)
                {
                    if (points[i] == null)
                        return;

                    vertices[i] = worldToLocal.MultiplyPoint3x4(points[i].transform.position);
                }
            }
            else if (!UpdateDenseVertices(worldToLocal))
            {
                return;
            }

            surfaceMesh.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
        }
        using (NormalUpdate.Auto())
            surfaceMesh.RecalculateNormals();
        surfaceMesh.RecalculateBounds();
    }

    private bool UpdateDenseVertices(Matrix4x4 worldToLocal)
    {
        int xCount = pointIndices.GetLength(0);
        int zCount = pointIndices.GetLength(1);
        bool cubic = heightInterpolation == HeightInterpolation.CatmullRom;

        // Interpolate X once per source row, then interpolate the resulting columns along Z.
        for (int z = 0; z < zCount; z++)
        {
            int row = z * xCount;
            for (int x = 0; x < xCount; x++)
            {
                Sc_Point point = points[pointIndices[x, z]];
                if (point == null)
                    return false;

                gridSamples[row + x] = point.transform.position;
            }

            for (int x = 0; x < denseX.Length; x++)
                interpolatedRows[z * denseX.Length + x] = Interpolate(gridSamples, row, 1, denseX[x], cubic);
        }

        for (int z = 0; z < denseZ.Length; z++)
        for (int x = 0; x < denseX.Length; x++)
        {
            Vector3 sample = Interpolate(interpolatedRows, x, denseX.Length, denseZ[z], cubic);
            vertices[z * denseX.Length + x] = worldToLocal.MultiplyPoint3x4(sample);
        }

        return true;
    }

    private static Vector3 Interpolate(Vector3[] values, int start, int stride, AxisSample axis, bool cubic)
    {
        Vector3 first = values[start + axis.First * stride];
        float t = axis.Fraction;
        if (t == 0f)
            return first;

        Vector3 second = values[start + axis.Second * stride];
        Vector3 result = Vector3.LerpUnclamped(first, second, t);
        if (cubic)
        {
            float a = values[start + axis.Previous * stride].y;
            float b = first.y;
            float c = second.y;
            float d = values[start + axis.Following * stride].y;
            float y = b + 0.5f * t * (c - a + t * (2f * a - 5f * b + 4f * c - d
                + t * (3f * b - 3f * c + d - a)));
            result.y = Mathf.Clamp(y, Mathf.Min(b, c), Mathf.Max(b, c));
        }

        return result;
    }

    private void LateUpdate()
    {
        if (points != null && (surfaceMode != builtMode || subdivision != builtSubdivision))
            RebuildFromPoints(pointsParent);
        else
            RefreshMesh();
    }

    private void OnDestroy()
    {
        if (surfaceMesh != null)
            Destroy(surfaceMesh);
    }
}
