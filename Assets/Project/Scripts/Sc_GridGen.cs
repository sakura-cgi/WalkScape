using UnityEngine;

public class Sc_GridGen : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private Transform cornerA;
    [SerializeField] private Transform cornerB;
    [SerializeField] private Transform pointsParent;
    [SerializeField] private Sc_Point pointPrefab;
    [SerializeField] private Sc_MeshSurface meshSurface;
    [SerializeField] private Sc_RippleManager rippleManager;

    [Header("Grid")]
    [SerializeField, Min(0.001f)] private float spacing = 0.2f;
    [SerializeField] private bool autoUpdateGrid;
    [SerializeField] private bool showGridInfo = true;
    [SerializeField] private bool showPoints = true;

    [Header("Floor Projection")]
    [SerializeField] private Camera projectionCamera;
    [SerializeField, Min(0.01f)] private float projectionDepth = 14.05f;
    [SerializeField, Min(0.01f)] private float projectionCameraHeight = 20f;

    [Header("Manual Corner Offsets (X, Z in metres)")]
    [Tooltip("The two offsets along each edge are averaged to keep the grid rectangular.")]
    [SerializeField] private Vector2 lowerLeftOffset;
    [SerializeField] private Vector2 lowerRightOffset;
    [SerializeField] private Vector2 upperLeftOffset;
    [SerializeField] private Vector2 upperRightOffset;

    private struct GridLayout
    {
        public Vector3 Origin;
        public float Spacing;
        public int XCount;
        public int ZCount;

        public Vector3 Size => new Vector3((XCount - 1) * Spacing, 0f, (ZCount - 1) * Spacing);

        public bool Matches(GridLayout other)
        {
            return XCount == other.XCount && ZCount == other.ZCount
                && Spacing == other.Spacing && Origin == other.Origin;
        }
    }

    private const float ResizeSettleSeconds = 0.2f;

    private Vector3 projectionCenter;
    private GridLayout layout;
    private Vector2Int lastViewportSize;
    private float viewportSettlesAt;
    private bool lastShowPoints;

    private void Start()
    {
        if (rippleManager == null)
            rippleManager = GetComponentInChildren<Sc_RippleManager>();

        if (cornerA == null || cornerB == null || pointsParent == null || pointPrefab == null)
        {
            Debug.LogError("Sc_GridGen: Assign both corners, PointsParent and the point prefab.", this);
            enabled = false;
            return;
        }

        projectionCenter = (cornerA.position + cornerB.position) * 0.5f;
        projectionCenter.y = cornerA.position.y;
        GenerateGrid();
    }

    private void LateUpdate()
    {
        if (showPoints != lastShowPoints)
            UpdatePointVisibility();

        if (projectionCamera != null && !projectionCamera.isActiveAndEnabled)
        {
            SetRebuildPending(false);
            return;
        }

        if (projectionCamera != null || autoUpdateGrid)
            GenerateGrid(waitForResize: true);
    }

    private void OnDisable()
    {
        SetRebuildPending(false);
    }

    public void GenerateGrid()
    {
        GenerateGrid(waitForResize: false);
    }

    private void GenerateGrid(bool waitForResize)
    {
        bool fitProjection = projectionCamera != null;
        float aspect = 1f;
        Vector3 a = cornerA.position;
        Vector3 b = cornerB.position;
        if (fitProjection)
        {
            var viewportSize = new Vector2Int(projectionCamera.pixelWidth, projectionCamera.pixelHeight);
            if (viewportSize.x <= 0 || viewportSize.y <= 0)
            {
                lastViewportSize = default;
                SetRebuildPending(false);
                return;
            }

            if (viewportSize != lastViewportSize)
            {
                lastViewportSize = viewportSize;
                viewportSettlesAt = Time.unscaledTime + ResizeSettleSeconds;
            }

            aspect = (float)viewportSize.x / viewportSize.y;
            if (!TryGetProjectionCorners(aspect, out a, out b))
            {
                SetRebuildPending(false);
                FitProjectionCamera(aspect);
                return;
            }
        }

        GridLayout requested = CalculateLayout(a, b, fitProjection);
        bool needsRebuild = !layout.Matches(requested);
        if (needsRebuild && fitProjection && waitForResize && layout.XCount > 0 && Time.unscaledTime < viewportSettlesAt)
        {
            SetRebuildPending(true);
            FitProjectionCamera(aspect);
            return;
        }

        if (fitProjection)
        {
            cornerA.position = a;
            cornerB.position = b;
        }

        if (needsRebuild)
            RebuildGrid(requested);

        if (fitProjection)
            FitProjectionCamera(aspect);

        SetRebuildPending(false);
    }

    public void ClearGrid()
    {
        if (rippleManager != null && rippleManager.HasActiveRipples)
            return;

        SetRebuildPending(true);
        RemovePoints();
        layout = default;

        if (meshSurface != null)
            meshSurface.RebuildFromPoints(pointsParent);
        if (rippleManager != null)
            rippleManager.SetGridPoints(pointsParent, System.Array.Empty<Sc_Point>());

        SetRebuildPending(false);
    }

    private void SetRebuildPending(bool pending)
    {
        if (rippleManager != null)
            rippleManager.SetGridChangePending(pending);
    }

    private void RebuildGrid(GridLayout requested)
    {
        if (rippleManager != null)
            rippleManager.BeginGridRebuild();

        RemovePoints();
        Sc_Point[] points = CreatePoints(requested);
        if (meshSurface != null)
            meshSurface.RebuildFromPoints(pointsParent);

        Physics.SyncTransforms();
        layout = requested;
        if (rippleManager != null)
            rippleManager.SetGridPoints(pointsParent, points);

        if (showGridInfo)
            Debug.Log($"Grid: {layout.XCount} x {layout.ZCount}, {layout.Size.x:F2} x {layout.Size.z:F2} m", this);
    }

    private bool TryGetProjectionCorners(float aspect, out Vector3 a, out Vector3 b)
    {
        float halfDepth = projectionDepth * 0.5f;
        float halfWidth = Mathf.Max(halfDepth * aspect, spacing * 0.5f);

        float left = (lowerLeftOffset.x + upperLeftOffset.x) * 0.5f;
        float right = (lowerRightOffset.x + upperRightOffset.x) * 0.5f;
        float bottom = (lowerLeftOffset.y + lowerRightOffset.y) * 0.5f;
        float top = (upperLeftOffset.y + upperRightOffset.y) * 0.5f;
        float width = 2f * halfWidth + right - left;
        float depth = projectionDepth + top - bottom;
        a = projectionCenter + new Vector3(-halfWidth + left, 0f, -halfDepth + bottom);
        b = projectionCenter + new Vector3(halfWidth + right, 0f, halfDepth + top);

        return width >= spacing && depth >= spacing;
    }

    private GridLayout CalculateLayout(Vector3 a, Vector3 b, bool centerPoints)
    {
        float minX = Mathf.Min(a.x, b.x);
        float minZ = Mathf.Min(a.z, b.z);
        float width = Mathf.Abs(b.x - a.x);
        float depth = Mathf.Abs(b.z - a.z);
        int xCells = Mathf.FloorToInt(width / spacing + 0.0001f);
        int zCells = Mathf.FloorToInt(depth / spacing + 0.0001f);

        if (centerPoints)
        {
            minX += (width - xCells * spacing) * 0.5f;
            minZ += (depth - zCells * spacing) * 0.5f;
        }

        return new GridLayout
        {
            Origin = new Vector3(minX, a.y, minZ),
            Spacing = spacing,
            XCount = xCells + 1,
            ZCount = zCells + 1
        };
    }

    private void FitProjectionCamera(float aspect)
    {
        if (layout.XCount == 0)
            return;

        Vector3 size = layout.Size;
        Vector3 center = layout.Origin + size * 0.5f;
        projectionCamera.transform.SetPositionAndRotation(
            center + Vector3.up * projectionCameraHeight,
            Quaternion.Euler(90f, 0f, 0f));
        projectionCamera.orthographic = true;
        projectionCamera.aspect = aspect;
        projectionCamera.orthographicSize = Mathf.Max(
            projectionDepth * 0.5f, Mathf.Max(size.z * 0.5f, size.x / (2f * aspect)));
    }

    private void RemovePoints()
    {
        for (int i = pointsParent.childCount - 1; i >= 0; i--)
        {
            Transform child = pointsParent.GetChild(i);
            if (!child.TryGetComponent<Sc_Point>(out _))
                continue;

            child.gameObject.SetActive(false);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }
    }

    private Sc_Point[] CreatePoints(GridLayout grid)
    {
        var points = new Sc_Point[grid.XCount * grid.ZCount];
        for (int z = 0; z < grid.ZCount; z++)
        {
            for (int x = 0; x < grid.XCount; x++)
            {
                Vector3 position = grid.Origin + new Vector3(x * grid.Spacing, 0f, z * grid.Spacing);
                Sc_Point point = Instantiate(pointPrefab, position, Quaternion.identity, pointsParent);
                point.Initialize(x, z);
                points[z * grid.XCount + x] = point;
            }
        }

        UpdatePointVisibility();
        return points;
    }

    private void UpdatePointVisibility()
    {
        foreach (Transform child in pointsParent)
        {
            foreach (Renderer renderer in child.GetComponentsInChildren<Renderer>())
                renderer.enabled = showPoints;
        }

        lastShowPoints = showPoints;
    }
}
