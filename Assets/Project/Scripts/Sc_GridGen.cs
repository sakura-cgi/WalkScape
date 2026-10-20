using System.Drawing;
using UnityEngine;

public class Sc_GridGen : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private Transform cornerA;
    [SerializeField] private Transform cornerB;
    [SerializeField] private Transform pointsParent;

    [Header("Prefab")]
    [SerializeField] private Sc_Point pointPrefab;

    [Header("Grid")]
    [SerializeField] private float spacing = 0.2f;

    [Header("Ripple")]
    [SerializeField] private Sc_Ripple ripple;

    [Header("Surface")]
    [SerializeField] private Sc_MeshSurface meshSurface;

    [Space(30f)]

    [Header("Debug")]
    [SerializeField] private bool autoUpdateGrid = false;
    [SerializeField] private bool showGridInfo = true;

    [Header("Debug Display")]
    [SerializeField] private bool showPoints = true;


    // フィールド境界情報
    private float minX;
    private float maxX;
    private float minZ;
    private float maxZ;
    // グリッド情報
    private float gridWidth;
    private float gridDepth;
    private int xCount;
    private int zCount;
    // 直前のコーナー位置
    private Vector3 lastPosA;
    private Vector3 lastPosB;


    //=====Unity=====

    private void Start()
    {
        GenerateGrid();

        lastPosA = cornerA.position;
        lastPosB = cornerB.position;

        if (showGridInfo)
        {
            // デバッグ表示
            Debug.Log(
                $"Grid Bounds\n" +
                $"X : {minX:F2} ～ {maxX:F2}\n" +
                $"Z : {minZ:F2} ～ {maxZ:F2}\n" +
                $"Size : {gridWidth:F2}m × {gridDepth:F2}m\n" +
                $"Count : {xCount} × {zCount}"
            );
        }
    }
    private void Update()
    {
        UpdatePointVisibility();

        if (!autoUpdateGrid)
            return;

        if (cornerA.position != lastPosA ||
            cornerB.position != lastPosB)
        {
            GenerateGrid();

            lastPosA = cornerA.position;
            lastPosB = cornerB.position;

            if (showGridInfo)
            {
                // デバッグ表示
                Debug.Log(
                    $"Grid Bounds\n" +
                    $"X : {minX:F2} ～ {maxX:F2}\n" +
                    $"Z : {minZ:F2} ～ {maxZ:F2}\n" +
                    $"Size : {gridWidth:F2}m × {gridDepth:F2}m\n" +
                    $"Count : {xCount} × {zCount}"
                );
            }

        }


    }


    //=====Public=====

    // グリッドを生成
    public void GenerateGrid()
    {
        CalculateGridInfo();
        ClearGrid();
        CreatePoints();

        // Point生成完了後にMeshを再構築
        if (meshSurface != null)
        {
            meshSurface.RebuildFromPoints(pointsParent);
        }
    }

    // 生成したPointを削除
    public void ClearGrid()
    {
        //子供の数が0なら何もしない
        if (pointsParent.childCount == 0)
            return;

        // 子供を逆順に削除
        for (int i = pointsParent.childCount - 1; i >= 0; i--)
        {
            Destroy(pointsParent.GetChild(i).gameObject);
        }


    }


    //=====Private=====

    // グリッド情報を計算する
    private void CalculateGridInfo()
    {
        minX = Mathf.Min(cornerA.position.x, cornerB.position.x);
        maxX = Mathf.Max(cornerA.position.x, cornerB.position.x);

        minZ = Mathf.Min(cornerA.position.z, cornerB.position.z);
        maxZ = Mathf.Max(cornerA.position.z, cornerB.position.z);

        gridWidth = maxX - minX;
        gridDepth = maxZ - minZ;

        xCount = Mathf.FloorToInt(gridWidth / spacing) + 1;
        zCount = Mathf.FloorToInt(gridDepth / spacing) + 1;
    }

    // Pointを生成する
    private void CreatePoints()
    {
        for (int z = 0; z < zCount; z++)
        {
            for (int x = 0; x < xCount; x++)
            {
                float posX = minX + x * spacing;
                float posZ = minZ + z * spacing;
                
                Vector3 pointPosition = new Vector3(
                    posX,
                    cornerA.position.y,
                    posZ
                    );

                // Pointを生成
                Sc_Point point = Instantiate(
                    pointPrefab,
                    pointPosition, 
                    Quaternion.identity,
                    pointsParent
                    );

                point.Initialize(x, z);
            }
        }


    }

    private void UpdatePointVisibility()
    {
        if (pointsParent == null)
            return;

        foreach (Transform child in pointsParent)
        {
            Renderer[] renderers =
                child.GetComponentsInChildren<Renderer>();

            foreach (Renderer renderer in renderers)
            {
                renderer.enabled = showPoints;
            }
        }
    }

}