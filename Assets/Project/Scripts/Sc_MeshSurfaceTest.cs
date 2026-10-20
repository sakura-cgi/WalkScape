
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class Sc_MeshSurfaceTest : MonoBehaviour
{
    [Header("Grid Settings")]
    [Min(1)] public int resolution = 50;
    [Min(0.01f)] public float spacing = 0.2f;

    [Header("Test Deformation")]
    public bool animateWave = false;
    public float amplitude = 0.5f;
    public float frequency = 2f;
    public float speed = 2f;

    private Mesh mesh;
    private Vector3[] vertices;
    private Vector3[] baseVertices;

    void Start()
    {
        GenerateMesh();
    }

    void GenerateMesh()
    {
        mesh = new Mesh();
        mesh.name = "WalkscapeSurface";
        mesh.indexFormat =
            UnityEngine.Rendering.IndexFormat.UInt32;

        int count = (resolution + 1) * (resolution + 1);

        vertices = new Vector3[count];
        int[] triangles = new int[resolution * resolution * 6];

        // 頂点を格子状に配置
        for (int z = 0; z <= resolution; z++)
        {
            for (int x = 0; x <= resolution; x++)
            {
                int i = z * (resolution + 1) + x;

                vertices[i] = new Vector3(
                    x * spacing, 0f, z * spacing
                );
            }
        }

        // 隣接する4頂点を2枚の三角形で接続
        int t = 0;

        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                int i = z * (resolution + 1) + x;

                triangles[t++] = i;
                triangles[t++] = i + resolution + 1;
                triangles[t++] = i + 1;

                triangles[t++] = i + 1;
                triangles[t++] = i + resolution + 1;
                triangles[t++] = i + resolution + 2;
            }
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;

        baseVertices = (Vector3[])vertices.Clone();
    }

    void Update()
    {
        if (!animateWave || mesh == null)
            return;

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 p = baseVertices[i];

            float wave = Mathf.Sin(
                p.x * frequency + Time.time * speed
            ) * amplitude;

            vertices[i] = new Vector3(
                p.x, wave, p.z
            );
        }

        mesh.vertices = vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);
    }
}
