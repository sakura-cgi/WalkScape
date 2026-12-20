using System;
using System.Collections.Generic;
using UnityEngine;

public class Sc_RippleManager : MonoBehaviour
{

    [Header("Reference")]
    [SerializeField] private Transform pointsParent;

    [Header("Ripple")]
    [SerializeField] private Sc_Ripple ripplePrefab;

    [Header("Sparkle")]
    [SerializeField]
    private Sc_SparkleManager sparkleManager;

    private List<Sc_Ripple> ripples = new List<Sc_Ripple>();

    private Sc_Point[] points = Array.Empty<Sc_Point>();

    private int nextRippleId = 0;

    private const int MaxRipples = 10;
    private bool gridChangePending;

    public bool HasActiveRipples => ripples.Count > 0;
    public bool CanStartRipple => points.Length > 0 && !gridChangePending && ripples.Count < MaxRipples;

    public void SetGridChangePending(bool pending)
    {
        gridChangePending = pending;
    }

    public void BeginGridRebuild()
    {
        gridChangePending = true;
        foreach (Sc_Ripple ripple in ripples)
        {
            // Stop Update immediately because Destroy runs at the end of the frame.
            ripple.enabled = false;
            Destroy(ripple.gameObject);
        }

        ripples.Clear();
        points = Array.Empty<Sc_Point>();

        if (sparkleManager != null)
        {
            sparkleManager.ClearSparkles();
        }
    }

    public void SetGridPoints(Transform parent, Sc_Point[] gridPoints)
    {
        pointsParent = parent;
        points = gridPoints;
    }

    public Sc_Point FindClosestPointXZ(float x, float z)
    {
        Sc_Point closest = null;
        float bestDistance = float.PositiveInfinity;
        foreach (Sc_Point point in points)
        {
            if (point == null)
                continue;

            Vector3 position = point.transform.position;
            float dx = position.x - x;
            float dz = position.z - z;
            float distance = dx * dx + dz * dz;
            if (distance < bestDistance)
            {
                closest = point;
                bestDistance = distance;
            }
        }

        return closest;
    }

    private void Update()
    {
        foreach (Sc_Point point in points)
        {
            // 前フレームの合成結果をリセット
            point.ResetOffset();

            // 全RippleのOffsetを合成
            foreach (Sc_Ripple ripple in ripples)
            {
                float offset = ripple.GetOffset(point);
                point.AddOffset(offset);
            }

            // 合成した結果をPointへ反映
            point.ApplyOffset();
        }
    }


    public void StartRipple(Sc_Point point, float strength)
    {
        if (!CanStartRipple || point == null || Array.IndexOf(points, point) < 0)
            return;

        //Debug.Log(
        //    $"Create Ripple : {point.name}\n" +
        //    $"Strength : {strength}"
        //);

        Sc_Ripple ripple = Instantiate(
            ripplePrefab,
            transform
            );

        // Rippleに番号を付ける
        ripple.name = $"Ripple_{nextRippleId}";
        nextRippleId++;

        ripples.Add(ripple);

        ripple.Initialize(pointsParent, this);
        ripple.StartRipple(point, strength);

        if (sparkleManager != null)
        {
            sparkleManager.StartSparkle(
                point.transform.position,
                strength,
                ripple.WaveSpeed
            );
        }
    }

    public void RemoveRipple(Sc_Ripple ripple)
    {
        ripples.Remove(ripple);
        Destroy(ripple.gameObject);
    }

}
