using UnityEngine;

public class Sc_GemSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject gemPrefab;
    [SerializeField] private MeshFilter groundPlane;

    [Header("Spawn Settings")]
    [SerializeField] private int gemCount = 100;
    [SerializeField] private float heightOffset = 0.0f;

    [Header("Scale Settings")]
    [SerializeField] private float minScale = 0.5f;
    [SerializeField] private float maxScale = 1.5f;

    private void Start()
    {
        SpawnGems();
    }

    private void SpawnGems()
    {
        if (gemPrefab == null || groundPlane == null)
            return;

        Bounds bounds = groundPlane.sharedMesh.bounds;

        for (int i = 0; i < gemCount; i++)
        {
            // Plane内のランダムな座標
            float x = Random.Range(bounds.min.x, bounds.max.x);
            float z = Random.Range(bounds.min.z, bounds.max.z);

            Vector3 localPos = new Vector3(
                x,
                bounds.max.y,
                z
            );

            // ローカル座標からワールド座標へ変換
            Vector3 worldPos =
                groundPlane.transform.TransformPoint(localPos);

            worldPos += groundPlane.transform.up * heightOffset;

            // ランダムな回転
            Quaternion rotation = Random.rotationUniform;

            // 宝石の生成
            GameObject gem = Instantiate(
                gemPrefab,
                worldPos,
                rotation,
                transform
            );

            // ランダムなスケール
            float scale = Random.Range(minScale, maxScale);

            gem.transform.localScale =
                gemPrefab.transform.localScale * scale;
        }
    }
}