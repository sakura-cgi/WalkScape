using UnityEngine;
using System.Collections.Generic;

public class Sc_Ripple : MonoBehaviour
{
    [Header("Speed")]
    [SerializeField, Min(0.01f)] private float waveSpeed = 1.0f;

    private Sc_Point[] points;

    private Transform pointsParent;

    private Sc_RippleManager rippleManager;

    // 波を発生させるPoint
    private Sc_Point sourcePoint;

    private float rippleTime;
    private bool isRippling;

    private float waveStrength;

    private float endTime;

    private Dictionary<Sc_Point, float> arrivalTimes
        = new Dictionary<Sc_Point, float>();

    private HashSet<Sc_Point> activatedPoints
    = new HashSet<Sc_Point>();

    //=====Unity=====
    private void Update()
    {
        if (!isRippling)
            return;

        rippleTime += Time.deltaTime;

        foreach (var pair in arrivalTimes)
        {
            Sc_Point point = pair.Key;
            float arrivalTime = pair.Value;

            if (rippleTime >= arrivalTime &&
            !activatedPoints.Contains(point))
            {
                point.StartWave(waveStrength);

                activatedPoints.Add(point);
            }
        }

        if (rippleTime >= endTime)
        {
            rippleManager.RemoveRipple(this);
        }
    }

    //=====Public=====

    // Grid生成後に呼び出す
    public void Initialize(
        Transform parent,
        Sc_RippleManager manager
        )
    {
        pointsParent = parent;

        points = pointsParent.GetComponentsInChildren<Sc_Point>();

        rippleManager = manager;

        Debug.Log($"Ripple : {points.Length} Points detected.");
    }


    // 波を開始
    public void StartRipple(Sc_Point point, float strength)
    {
        sourcePoint = point;

        waveStrength = strength;

        activatedPoints.Clear();

        rippleTime = 0f;
        isRippling = true;

        Debug.Log(
            $"Ripple Start : {sourcePoint.name}\n" +
            $"Strength : {strength}"
            );

        sourcePoint.StartWave(strength);

        CalculateDistances();
    }

    //=====Private=====

    private void CalculateDistances()
    {
        arrivalTimes.Clear();

        float maxArrivalTime = 0f;

        foreach (Sc_Point point in points)
        {
            float distance = Vector3.Distance(
                sourcePoint.transform.position,
                point.transform.position
            );

            float arrivalTime = distance / waveSpeed;

            arrivalTimes.Add(point, arrivalTime);

            if (arrivalTime > maxArrivalTime)
            {
                maxArrivalTime = arrivalTime;
            }

            endTime = maxArrivalTime + 5f;

            //Debug.Log(
            //    $"{point.name} : {distance:F2}m"
            //);
        }
    }

}