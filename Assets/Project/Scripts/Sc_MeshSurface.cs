using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Sc_MeshSurface : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private Transform pointsParent;

    private MeshFilter meshFilter;
    private Mesh surfaceMesh;

    // 頂点番号とPointを対応させる
    private Sc_Point[] points;
    private Vector3[] vertices;

    private int[,] pointIndices;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();

        surfaceMesh = new Mesh();
        surfaceMesh.name = "Walkscape Surface";
        surfaceMesh.MarkDynamic();

        meshFilter.sharedMesh = surfaceMesh;
    }

    // GridGenからPoint生成後に呼び出す
    public void RebuildFromPoints(Transform parent)
    {
        pointsParent = parent;

        if (pointsParent == null)
        {
            Debug.LogError("Sc_MeshSurface: Points Parent is missing.");
            return;
        }

        points = pointsParent.GetComponentsInChildren<Sc_Point>();

        if (points.Length < 4)
        {
            surfaceMesh.Clear();
            Debug.LogWarning("Sc_MeshSurface: Not enough Points.");
            return;
        }

        // Pointのインデックス範囲を調べる
        int maxX = 0;
        int maxZ = 0;

        foreach (Sc_Point point in points)
        {
            maxX = Mathf.Max(maxX, point.xIndex);
            maxZ = Mathf.Max(maxZ, point.zIndex);
        }

        int xCount = maxX + 1;
        int zCount = maxZ + 1;

        pointIndices = new int[xCount, zCount];

        // 未登録の位置は -1
        for (int z = 0; z < zCount; z++)
        {
            for (int x = 0; x < xCount; x++)
            {
                pointIndices[x, z] = -1;
            }
        }

        // Pointの名前やHierarchy順ではなく、
        // xIndex・zIndexで格子上の位置を特定
        for (int i = 0; i < points.Length; i++)
        {
            Sc_Point point = points[i];

            pointIndices[point.xIndex, point.zIndex] = i;
        }

        vertices = new Vector3[points.Length];

        // 格子の隣接Point同士を三角形で接続
        List<int> triangles = new List<int>();

        for (int z = 0; z < zCount - 1; z++)
        {
            for (int x = 0; x < xCount - 1; x++)
            {
                int p00 = pointIndices[x, z];
                int p10 = pointIndices[x + 1, z];
                int p01 = pointIndices[x, z + 1];
                int p11 = pointIndices[x + 1, z + 1];

                // 4隅すべてが存在する区画だけ接続
                if (p00 < 0 || p10 < 0 ||
                    p01 < 0 || p11 < 0)
                {
                    continue;
                }

                // 表面の法線が上向きになる順序
                triangles.Add(p00);
                triangles.Add(p01);
                triangles.Add(p10);

                triangles.Add(p10);
                triangles.Add(p01);
                triangles.Add(p11);
            }
        }

        surfaceMesh.Clear();
        surfaceMesh.vertices = vertices;
        surfaceMesh.triangles = triangles.ToArray();

        RefreshMesh();

        Debug.Log(
            $"Mesh Surface Created\n" +
            $"Points: {points.Length}\n" +
            $"Grid: {xCount} × {zCount}\n" +
            $"Triangles: {triangles.Count / 3}"
        );
    }

    // 各Pointの現在位置をMeshの頂点へ反映
    public void RefreshMesh()
    {
        if (points == null || vertices == null ||
            points.Length != vertices.Length)
        {
            return;
        }

        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null)
                return;

            // World座標からMeshのローカル座標へ変換
            vertices[i] = transform.InverseTransformPoint(
                points[i].transform.position
            );
        }

        surfaceMesh.vertices = vertices;
        surfaceMesh.RecalculateNormals();
        surfaceMesh.RecalculateBounds();
    }

    private void LateUpdate()
    {
        // RippleManagerによるPointの高さ更新後に反映
        RefreshMesh();
    }

    private void OnDestroy()
    {
        if (surfaceMesh != null)
        {
            Destroy(surfaceMesh);
        }
    }
}
